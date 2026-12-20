import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { Router, RouterLink } from '@angular/router';
import { Observable, Subject, catchError, debounceTime, map, of, switchMap, tap } from 'rxjs';
import { toErrorMessage } from '../../../core/api/api-error';
import { CustomersApi } from '../../../core/api/customers.api';
import { TasksApi } from '../../../core/api/tasks.api';
import { WorkersApi } from '../../../core/api/workers.api';
import { AuthService } from '../../../core/auth/auth.service';
import { PagedResult } from '../../../core/models/common.models';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TaskDetail } from '../../../core/models/task.models';
import { TaskFormDialog } from '../task-form-dialog/task-form-dialog';
import { TeamRole } from '../../../core/models/worker.models';
import {
  SERVICE_CATEGORY_LABELS,
  ServiceCategory,
  TaskListItem,
  TaskPriority,
  TaskQuery,
  TaskStatusFilter
} from '../../../core/models/task.models';
import { PriorityBadge } from '../../../shared/priority-badge/priority-badge';
import {
  SearchableSelect,
  SelectOption,
  SelectValue
} from '../../../shared/searchable-select/searchable-select';
import { StatusBadge } from '../../../shared/status-badge/status-badge';
import {
  CATEGORY_OPTIONS,
  MANAGER_STATUS_FILTER_OPTIONS,
  PRIORITY_OPTIONS,
  WORKER_STATUS_FILTER_OPTIONS
} from '../../../shared/task-options';
import { TaskList } from '../../../shared/task-list/task-list';

function defaultQuery(canManageWork: boolean): TaskQuery {
  return {
    page: 1,
    pageSize: 10,
    sortBy: 'duedate',
    sortDirection: 'asc',
    search: '',
    // A manager starts with everything; a worker starts with what still needs doing.
    status: canManageWork ? 'Active' : 'Open',
    customerId: null,
    assignedWorkerId: null,
    unassigned: false,
    category: null,
    priority: null,
    dueFromUtc: null,
    dueToUtc: null
  };
}

// The user picks local days; the API gets the start of the first day and the end of the last one, in UTC.
function startOfDayUtc(date: Date): string {
  const day = new Date(date);
  day.setHours(0, 0, 0, 0);
  return day.toISOString();
}

function endOfDayUtc(date: Date): string {
  const day = new Date(date);
  day.setHours(23, 59, 59, 999);
  return day.toISOString();
}

@Component({
  selector: 'app-tasks-page',
  imports: [
    DatePipe,
    RouterLink,
    ReactiveFormsModule,
    MatTableModule,
    MatSortModule,
    MatPaginatorModule,
    MatFormFieldModule,
    MatInputModule,
    MatIconModule,
    MatButtonModule,
    MatSlideToggleModule,
    MatProgressBarModule,
    MatCardModule,
    MatDatepickerModule,
    SearchableSelect,
    StatusBadge,
    PriorityBadge,
    TaskList
  ],
  providers: [provideNativeDateAdapter()],
  templateUrl: './tasks-page.html',
  styleUrl: './tasks-page.scss'
})
export class TasksPage {
  private readonly api = inject(TasksApi);
  private readonly customersApi = inject(CustomersApi);
  private readonly workersApi = inject(WorkersApi);
  private readonly auth = inject(AuthService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  private readonly router = inject(Router);

  // The role can't change while this page is open, so it is read once.
  protected readonly canManageWork = this.auth.canManageWork();
  protected readonly title = this.canManageWork ? 'Tasks' : 'My tasks';
  protected readonly columns = this.canManageWork
    ? ['title', 'customer', 'category', 'priority', 'status', 'worker', 'dueDate']
    : ['title', 'customer', 'category', 'priority', 'status', 'dueDate'];

  protected readonly statusOptions = this.canManageWork
    ? MANAGER_STATUS_FILTER_OPTIONS
    : WORKER_STATUS_FILTER_OPTIONS;
  protected readonly categoryOptions = CATEGORY_OPTIONS;
  protected readonly priorityOptions = PRIORITY_OPTIONS;
    protected categoryLabel(category: ServiceCategory): string {
    return SERVICE_CATEGORY_LABELS[category];
  }

  private readonly defaults = defaultQuery(this.canManageWork);

  // Everything the list is currently showing: page, sort and filters.
  protected readonly query = signal<TaskQuery>(this.defaults);
  protected readonly result = signal<PagedResult<TaskListItem> | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  // One form control per filter.
  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly status = new FormControl<SelectValue | null>(this.defaults.status);
  protected readonly customer = new FormControl<SelectValue | null>(null);
  protected readonly worker = new FormControl<SelectValue | null>(null);
  protected readonly category = new FormControl<SelectValue | null>(null);
  protected readonly priority = new FormControl<SelectValue | null>(null);
  protected readonly dateRange = new FormGroup({
    start: new FormControl<Date | null>(null),
    end: new FormControl<Date | null>(null)
  });
  protected readonly unassigned = signal(false);

  // The dropdowns for customers and workers ask the API for matches as the user types.
  protected readonly searchCustomers = (term: string): Observable<SelectOption[]> =>
    this.customersApi
      .list({
        page: 1,
        pageSize: 20,
        sortBy: 'name',
        sortDirection: 'asc',
        search: term,
        city: '',
        archive: 'All',   // an archived customer's tasks can still be looked up
        hasOpenTasks: false
      })
      .pipe(
        map(result =>
          result.items.map(customer => ({
            value: customer.id,
            label: customer.name,
            hint: customer.isArchived ? 'Archived' : (customer.city ?? '')
          }))
        )
      );

  protected readonly searchWorkers = (term: string): Observable<SelectOption[]> =>
    this.workersApi
      .list({
        page: 1,
        pageSize: 20,
        sortBy: 'name',
        sortDirection: 'asc',
        search: term,
        status: 'All',
        role: TeamRole.Worker   // only workers can be assigned tasks
      })
      .pipe(
        map(result =>
          result.items.map(worker => ({
            value: worker.id,
            label: worker.fullName,
            hint: worker.isActive ? '' : 'Inactive'
          }))
        )
      );

  // Firing this stream means "load the list again with the current query".
  private readonly reload$ = new Subject<void>();

  constructor() {
    this.reload$
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.error.set(null);
        }),
        // A new request cancels the previous one, so an old slow answer can never overwrite a newer one.
        switchMap(() =>
          this.api.list(this.query()).pipe(
            catchError((error: unknown) => {
              this.error.set(toErrorMessage(error));
              return of(null);
            })
          )
        ),
        takeUntilDestroyed()
      )
      .subscribe(result => {
        this.loading.set(false);
        if (!result) {
          return;
        }

        // If the last task on the last page just left this list, step back one page.
        if (result.items.length === 0 && result.page > 1) {
          this.patchQuery({ page: result.totalPages });
          return;
        }

        this.result.set(result);
      });

    this.search.valueChanges
      .pipe(debounceTime(300), takeUntilDestroyed())
      .subscribe(value => this.patchQuery({ search: value }));

    this.status.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(value =>
        this.patchQuery({ status: (value as TaskStatusFilter | null) ?? this.defaults.status })
      );

    this.customer.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(value => this.patchQuery({ customerId: value === null ? null : Number(value) }));

    this.worker.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(value =>
        this.patchQuery({ assignedWorkerId: value === null ? null : Number(value) })
      );

    this.category.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(value =>
        this.patchQuery({ category: value === null ? null : (Number(value) as ServiceCategory) })
      );

    this.priority.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(value =>
        this.patchQuery({ priority: value === null ? null : (Number(value) as TaskPriority) })
      );

    // The date filter applies once both dates are chosen, or when both are cleared.
    this.dateRange.valueChanges.pipe(takeUntilDestroyed()).subscribe(range => {
      const start = range.start ?? null;
      const end = range.end ?? null;

      if (start && end) {
        this.patchQuery({ dueFromUtc: startOfDayUtc(start), dueToUtc: endOfDayUtc(end) });
      } else if (!start && !end) {
        this.patchQuery({ dueFromUtc: null, dueToUtc: null });
      }
    });

    this.reload$.next();   // the first load
  }

  protected onSort(sort: Sort): void {
    this.patchQuery({
      sortBy: sort.active,
      sortDirection: sort.direction === 'desc' ? 'desc' : 'asc'
    });
  }

  protected onPage(event: PageEvent): void {
    this.patchQuery({ page: event.pageIndex + 1, pageSize: event.pageSize });
  }

  // "Unassigned only" and "a specific worker" can't both apply, so choosing one switches the other off.
  protected onUnassignedChange(checked: boolean): void {
    this.unassigned.set(checked);

    if (checked) {
      this.worker.setValue(null, { emitEvent: false });
      this.worker.disable({ emitEvent: false });
    } else {
      this.worker.enable({ emitEvent: false });
    }

    this.patchQuery({ unassigned: checked, assignedWorkerId: null });
  }

  protected clearFilters(): void {
    this.search.setValue('', { emitEvent: false });
    this.status.setValue(this.defaults.status, { emitEvent: false });
    this.customer.setValue(null, { emitEvent: false });
    this.worker.setValue(null, { emitEvent: false });
    this.worker.enable({ emitEvent: false });
    this.category.setValue(null, { emitEvent: false });
    this.priority.setValue(null, { emitEvent: false });
    this.dateRange.reset({ start: null, end: null }, { emitEvent: false });
    this.unassigned.set(false);

    this.query.update(current => ({ ...this.defaults, pageSize: current.pageSize }));
    this.reload$.next();
  }

  protected add(): void {
    this.dialog
      .open<TaskFormDialog, TaskDetail | null, TaskDetail>(TaskFormDialog, {
        data: null,
        width: '720px',
        maxWidth: '95vw',
        autoFocus: 'dialog'   // don't jump into the first dropdown
      })
      .afterClosed()
      .subscribe(saved => {
        if (saved) {
          this.snackBar.open('Task created', 'OK', { duration: 3500 });
          void this.router.navigate(['/tasks', saved.id]);
        }
      });
  }

  protected refresh(): void {
    this.reload$.next();
  }

  // Changing a filter or the sort sends the user back to page 1, unless the change itself sets the page.
  private patchQuery(changes: Partial<TaskQuery>): void {
    this.query.update(current => ({ ...current, page: 1, ...changes }));
    this.reload$.next();
  }
}