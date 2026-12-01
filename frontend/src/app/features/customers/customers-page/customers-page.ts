import { DatePipe } from '@angular/common';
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
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Subject, catchError, debounceTime, distinctUntilChanged, filter, of, switchMap, tap } from 'rxjs';
import { toErrorMessage } from '../../../core/api/api-error';
import { CustomersApi } from '../../../core/api/customers.api';
import { PagedResult } from '../../../core/models/common.models';
import { ArchiveFilter, Customer, CustomerQuery } from '../../../core/models/customer.models';
import { ConfirmService } from '../../../shared/confirm-dialog/confirm.service';
import { CustomerFormDialog } from '../customer-form-dialog/customer-form-dialog';

@Component({
  selector: 'app-customers-page',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    MatTableModule,
    MatSortModule,
    MatPaginatorModule,
    MatFormFieldModule,
    MatInputModule,
    MatIconModule,
    MatButtonModule,
    MatButtonToggleModule,
    MatSlideToggleModule,
    MatProgressBarModule,
    MatCardModule,
    MatTooltipModule
  ],
  templateUrl: './customers-page.html',
  styleUrl: './customers-page.scss'
})
export class CustomersPage {
  private readonly api = inject(CustomersApi);
  private readonly dialog = inject(MatDialog);
  private readonly confirm = inject(ConfirmService);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly columns = ['name', 'phone', 'city', 'address', 'createdAt', 'actions'];

  // Everything the list is currently showing: page, sort and filters.
  protected readonly query = signal<CustomerQuery>({
    page: 1,
    pageSize: 10,
    sortBy: 'name',
    sortDirection: 'asc',
    search: '',
    city: '',
    archive: 'Active',
    hasOpenTasks: false
  });

  protected readonly result = signal<PagedResult<Customer> | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly city = new FormControl('', { nonNullable: true });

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

        // If the last customer on the last page was just archived, step back one page.
        if (result.items.length === 0 && result.page > 1) {
          this.patchQuery({ page: result.totalPages });
          return;
        }

        this.result.set(result);
      });

    this.search.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe(value => this.patchQuery({ search: value }));

    this.city.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe(value => this.patchQuery({ city: value }));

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

  protected onArchiveChange(value: ArchiveFilter): void {
    this.patchQuery({ archive: value });
  }

  protected onOpenTasksChange(checked: boolean): void {
    this.patchQuery({ hasOpenTasks: checked });
  }

  protected refresh(): void {
    this.reload$.next();
  }

  protected add(): void {
    this.dialog
      .open<CustomerFormDialog, Customer | null, Customer>(CustomerFormDialog, {
        data: null,
        width: '640px',
        maxWidth: '95vw'
      })
      .afterClosed()
      .subscribe(saved => {
        if (saved) {
          this.notify('Customer added');
          this.reload$.next();
        }
      });
  }

  protected edit(customer: Customer): void {
    this.dialog
      .open<CustomerFormDialog, Customer | null, Customer>(CustomerFormDialog, {
        data: customer,
        width: '640px',
        maxWidth: '95vw'
      })
      .afterClosed()
      .subscribe(saved => {
        if (saved) {
          this.notify('Customer updated');
          this.reload$.next();
        }
      });
  }

  protected archive(customer: Customer): void {
    this.confirm
      .confirm({
        title: 'Archive customer?',
        message: `${customer.name} will be hidden from the active list. Their tasks and history are kept, and you can restore them at any time.`,
        confirmText: 'Archive',
        danger: true
      })
      .pipe(
        filter(confirmed => confirmed),
        switchMap(() => this.api.archive(customer.id))
      )
      .subscribe({
        next: () => {
          this.notify('Customer archived');
          this.reload$.next();
        },
        error: (error: unknown) => this.notify(toErrorMessage(error))
      });
  }

  protected restore(customer: Customer): void {
    this.api.restore(customer.id).subscribe({
      next: () => {
        this.notify('Customer restored');
        this.reload$.next();
      },
      error: (error: unknown) => this.notify(toErrorMessage(error))
    });
  }

  // Changing a filter or the sort sends the user back to page 1, unless the change itself sets the page.
  private patchQuery(changes: Partial<CustomerQuery>): void {
    this.query.update(current => ({ ...current, page: 1, ...changes }));
    this.reload$.next();
  }

  private notify(message: string): void {
    this.snackBar.open(message, 'OK', { duration: 3500 });
  }
}