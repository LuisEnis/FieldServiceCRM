import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Subject, catchError, debounceTime, filter, of, switchMap, tap } from 'rxjs';
import { toErrorMessage } from '../../../core/api/api-error';
import { WorkersApi } from '../../../core/api/workers.api';
import { AuthService } from '../../../core/auth/auth.service';
import { PagedResult } from '../../../core/models/common.models';
import {
  TEAM_ROLE_LABELS,
  TeamRole,
  Worker,
  WorkerQuery,
  WorkerStatusFilter
} from '../../../core/models/worker.models';
import { ConfirmService } from '../../../shared/confirm-dialog/confirm.service';
import {
  SearchableSelect,
  SelectOption,
  SelectValue
} from '../../../shared/searchable-select/searchable-select';
import {
  ResetPasswordDialog,
  ResetPasswordDialogData
} from '../reset-password-dialog/reset-password-dialog';
import { WorkerFormDialog } from '../worker-form-dialog/worker-form-dialog';

const ROLE_FILTER_OPTIONS: SelectOption[] = [
  { value: TeamRole.Worker, label: 'Workers' },
  { value: TeamRole.Coordinator, label: 'Coordinators' }
];

@Component({
  selector: 'app-workers-page',
  imports: [
    ReactiveFormsModule,
    MatTableModule,
    MatSortModule,
    MatPaginatorModule,
    MatFormFieldModule,
    MatInputModule,
    MatIconModule,
    MatButtonModule,
    MatButtonToggleModule,
    MatProgressBarModule,
    MatCardModule,
    MatTooltipModule,
    SearchableSelect
  ],
  templateUrl: './workers-page.html',
  styleUrl: './workers-page.scss'
})
export class WorkersPage {
  private readonly api = inject(WorkersApi);
  private readonly dialog = inject(MatDialog);
  private readonly confirm = inject(ConfirmService);
  private readonly snackBar = inject(MatSnackBar);
  private readonly auth = inject(AuthService);

  // Only a manager can change the team. A coordinator can look at it, so the actions column is left out.
  protected readonly canManageTeam = this.auth.isManager();

  protected readonly columns = this.canManageTeam
    ? ['name', 'email', 'role', 'status', 'actions']
    : ['name', 'email', 'role', 'status'];

  protected readonly roleOptions = ROLE_FILTER_OPTIONS;

  // Everything the list is currently showing: page, sort and filters.
  protected readonly query = signal<WorkerQuery>({
    page: 1,
    pageSize: 10,
    sortBy: 'name',
    sortDirection: 'asc',
    search: '',
    status: 'Active',
    role: null
  });

  protected readonly result = signal<PagedResult<Worker> | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly role = new FormControl<SelectValue | null>(null);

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

        // If the last person on the last page just left this list, step back one page.
        if (result.items.length === 0 && result.page > 1) {
          this.patchQuery({ page: result.totalPages });
          return;
        }

        this.result.set(result);
      });

    this.search.valueChanges
      .pipe(debounceTime(300), takeUntilDestroyed())
      .subscribe(value => this.patchQuery({ search: value }));

    this.role.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(value =>
        this.patchQuery({ role: value === null ? null : (Number(value) as TeamRole) })
      );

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

  protected onStatusChange(value: WorkerStatusFilter): void {
    this.patchQuery({ status: value });
  }

  protected refresh(): void {
    this.reload$.next();
  }

  protected roleLabel(role: TeamRole): string {
    return TEAM_ROLE_LABELS[role];
  }

  protected roleTone(role: TeamRole): string {
    return role === TeamRole.Coordinator ? 'info' : 'neutral';
  }

  protected add(): void {
    this.dialog
      .open<WorkerFormDialog, Worker | null, Worker>(WorkerFormDialog, {
        data: null,
        width: '520px',
        maxWidth: '95vw',
        autoFocus: 'dialog'
      })
      .afterClosed()
      .subscribe(saved => {
        if (saved) {
          this.notify('Team member added');
          this.reload$.next();
        }
      });
  }

  protected edit(worker: Worker): void {
    this.dialog
      .open<WorkerFormDialog, Worker | null, Worker>(WorkerFormDialog, {
        data: worker,
        width: '520px',
        maxWidth: '95vw',
        autoFocus: 'dialog'
      })
      .afterClosed()
      .subscribe(saved => {
        if (saved) {
          this.notify('Team member updated');
          this.reload$.next();
        }
      });
  }

  protected resetPassword(worker: Worker): void {
    this.dialog.open<ResetPasswordDialog, ResetPasswordDialogData, boolean>(ResetPasswordDialog, {
      data: {
        name: worker.fullName,
        reset: password => this.api.resetPassword(worker.id, password)
      },
      width: '480px',
      maxWidth: '95vw',
      autoFocus: 'dialog'
    });
  }

  protected deactivate(worker: Worker): void {
    this.confirm
      .confirm({
        title: 'Deactivate team member?',
        message:
          `${worker.fullName} will no longer be able to sign in, and any open session ends within minutes. ` +
          'Their tasks stay assigned to them until you reassign them. You can activate them again at any time.',
        confirmText: 'Deactivate',
        danger: true
      })
      .pipe(
        filter(confirmed => confirmed),
        switchMap(() => this.api.deactivate(worker.id))
      )
      .subscribe({
        next: () => {
          this.notify('Team member deactivated');
          this.reload$.next();
        },
        error: (error: unknown) => this.notify(toErrorMessage(error))
      });
  }

  protected activate(worker: Worker): void {
    // The server refuses (with a readable message) if the company's plan has no free worker slot.
    this.api.activate(worker.id).subscribe({
      next: () => {
        this.notify('Team member activated');
        this.reload$.next();
      },
      error: (error: unknown) => this.notify(toErrorMessage(error))
    });
  }

  // Changing a filter or the sort sends the user back to page 1, unless the change itself sets the page.
  private patchQuery(changes: Partial<WorkerQuery>): void {
    this.query.update(current => ({ ...current, page: 1, ...changes }));
    this.reload$.next();
  }

  private notify(message: string): void {
    this.snackBar.open(message, 'OK', { duration: 5000 });
  }
}