import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { Subject, catchError, debounceTime, of, switchMap, tap } from 'rxjs';
import { AdminApi } from '../../../core/api/admin.api';
import { toErrorMessage } from '../../../core/api/api-error';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { CreateCompanyDialog } from '../create-company-dialog/create-company-dialog';

import {
  COMPANY_STATUS_LABELS,
  CompanyQuery,
  CompanyStatus,
  CompanyStatusFilter,
  CompanySummary,
  PLAN_LABELS,
  PlanType
} from '../../../core/models/admin.models';
import { PagedResult } from '../../../core/models/common.models';
import {
  SearchableSelect,
  SelectOption,
  SelectValue
} from '../../../shared/searchable-select/searchable-select';

const STATUS_OPTIONS: SelectOption[] = [
  { value: 'All', label: 'All companies' },
  { value: 'Active', label: 'Active' },
  { value: 'ExpiringSoon', label: 'Expiring in 14 days' },
  { value: 'Expired', label: 'Expired' },
  { value: 'Disabled', label: 'Disabled' }
];

const PLAN_OPTIONS: SelectOption[] = [
  { value: PlanType.Solo, label: PLAN_LABELS[PlanType.Solo] },
  { value: PlanType.Team, label: PLAN_LABELS[PlanType.Team] }
];

const DAY_MS = 86_400_000;

@Component({
  selector: 'app-companies-page',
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
    MatProgressBarModule,
    MatCardModule,
    SearchableSelect
  ],
  templateUrl: './companies-page.html',
  styleUrl: './companies-page.scss'
})
export class CompaniesPage {
  private readonly api = inject(AdminApi);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly columns = [
    'name',
    'plan',
    'status',
    'endsAt',
    'managers',
    'workers',
    'customers',
    'tasks'
  ];

  protected readonly statusOptions = STATUS_OPTIONS;
  protected readonly planOptions = PLAN_OPTIONS;

  // Everything the list is currently showing: page, sort and filters.
  protected readonly query = signal<CompanyQuery>({
    page: 1,
    pageSize: 10,
    sortBy: 'name',
    sortDirection: 'asc',
    search: '',
    status: 'All',
    plan: null
  });

  protected readonly result = signal<PagedResult<CompanySummary> | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly status = new FormControl<SelectValue | null>('All');
  protected readonly plan = new FormControl<SelectValue | null>(null);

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

        // If the last company on the last page just left this list, step back one page.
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
      .subscribe(value => this.patchQuery({ status: (value as CompanyStatusFilter | null) ?? 'All' }));

    this.plan.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(value =>
        this.patchQuery({ plan: value === null ? null : (Number(value) as PlanType) })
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

  protected clearFilters(): void {
    this.search.setValue('', { emitEvent: false });
    this.status.setValue('All', { emitEvent: false });
    this.plan.setValue(null, { emitEvent: false });

    this.query.update(current => ({
      ...current,
      page: 1,
      search: '',
      status: 'All',
      plan: null
    }));
    this.reload$.next();
  }

  protected add(): void {
    this.dialog
      .open<CreateCompanyDialog, null, CompanySummary>(CreateCompanyDialog, {
        width: '640px',
        maxWidth: '95vw',
        autoFocus: 'dialog'
      })
      .afterClosed()
      .subscribe(created => {
        // Reload however the dialog was closed: the company may already exist.
        this.reload$.next();

        if (created) {
          this.snackBar.open('Company created', 'OK', { duration: 3500 });
        }
      });
  }

  protected refresh(): void {
    this.reload$.next();
  }

  protected planLabel(plan: PlanType): string {
    return PLAN_LABELS[plan];
  }

  protected statusLabel(status: CompanyStatus): string {
    return COMPANY_STATUS_LABELS[status];
  }

  protected statusTone(status: CompanyStatus): string {
    switch (status) {
      case CompanyStatus.Active:
        return 'success';
      case CompanyStatus.Expired:
        return 'danger';
      default:
        return 'muted';
    }
  }

  // "in 5 days", "today", "3 days ago"
  protected endsHint(company: CompanySummary): string {
    const days = this.daysUntilEnd(company);
    if (days === null) {
      return '';
    }

    const unit = (n: number) => (n === 1 ? 'day' : 'days');

    if (days > 0) {
      return `in ${days} ${unit(days)}`;
    }
    if (days === 0) {
      return 'today';
    }
    return `${-days} ${unit(-days)} ago`;
  }

  // An active company whose end date is within two weeks.
  protected isExpiringSoon(company: CompanySummary): boolean {
    const days = this.daysUntilEnd(company);
    return company.status === CompanyStatus.Active && days !== null && days >= 0 && days <= 14;
  }

  private daysUntilEnd(company: CompanySummary): number | null {
    if (!company.subscriptionEndsAtUtc) {
      return null;
    }

    return Math.ceil((new Date(company.subscriptionEndsAtUtc).getTime() - Date.now()) / DAY_MS);
  }

  // Changing a filter or the sort sends the user back to page 1, unless the change itself sets the page.
  private patchQuery(changes: Partial<CompanyQuery>): void {
    this.query.update(current => ({ ...current, page: 1, ...changes }));
    this.reload$.next();
  }
}