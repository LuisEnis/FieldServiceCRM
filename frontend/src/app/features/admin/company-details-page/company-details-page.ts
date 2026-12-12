import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Observable, filter, finalize } from 'rxjs';
import { AdminApi } from '../../../core/api/admin.api';
import { toErrorMessage } from '../../../core/api/api-error';
import {
  COMPANY_STATUS_LABELS,
  CompanyStatus,
  CompanySummary,
  Manager,
  PLAN_LABELS,
  PlanType
} from '../../../core/models/admin.models';
import { ConfirmService } from '../../../shared/confirm-dialog/confirm.service';
import {
  SearchableSelect,
  SelectOption,
  SelectValue
} from '../../../shared/searchable-select/searchable-select';
import { notBlank } from '../../../shared/validators';
import {
  ResetPasswordDialog,
  ResetPasswordDialogData
} from '../../workers/reset-password-dialog/reset-password-dialog';

const PLAN_OPTIONS: SelectOption[] = [
  { value: PlanType.Solo, label: PLAN_LABELS[PlanType.Solo], hint: '1 active worker' },
  { value: PlanType.Team, label: PLAN_LABELS[PlanType.Team], hint: 'unlimited workers' }
];

const DAY_MS = 86_400_000;

// A subscription lasts until the end of the chosen day, in the admin's local time, sent as UTC.
function endOfDayUtc(date: Date): string {
  const day = new Date(date);
  day.setHours(23, 59, 59, 999);
  return day.toISOString();
}

function sameLocalDay(a: Date, b: Date): boolean {
  return (
    a.getFullYear() === b.getFullYear() && a.getMonth() === b.getMonth() && a.getDate() === b.getDate()
  );
}

@Component({
  selector: 'app-company-details-page',
  imports: [
    DatePipe,
    RouterLink,
    ReactiveFormsModule,
    MatCardModule,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
    MatDatepickerModule,
    MatProgressBarModule,
    SearchableSelect
  ],
  providers: [provideNativeDateAdapter()],
  templateUrl: './company-details-page.html',
  styleUrl: './company-details-page.scss'
})
export class CompanyDetailsPage {
  private readonly api = inject(AdminApi);
  private readonly dialog = inject(MatDialog);
  private readonly confirm = inject(ConfirmService);
  private readonly snackBar = inject(MatSnackBar);

  // The ":id" part of the address, for example /admin/companies/12.
  private readonly companyId = Number(inject(ActivatedRoute).snapshot.paramMap.get('id'));

  protected readonly planOptions = PLAN_OPTIONS;
  protected readonly expiredStatus = CompanyStatus.Expired;
  protected readonly disabledStatus = CompanyStatus.Disabled;

  protected readonly company = signal<CompanySummary | null>(null);
  protected readonly managers = signal<Manager[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly busy = signal(false);   // true while an action is running: the buttons are disabled
  protected readonly saveError = signal<string | null>(null);

  // The name and plan form.
  protected readonly details = new FormGroup({
    name: new FormControl('', {
      nonNullable: true,
      validators: [notBlank, Validators.maxLength(200)]
    }),
    plan: new FormControl<SelectValue | null>(null, Validators.required)
  });

  private readonly detailsValue = toSignal(this.details.valueChanges, {
    initialValue: this.details.value
  });

  protected readonly detailsChanged = computed(() => {
    const company = this.company();
    if (!company) {
      return false;
    }

    const value = this.detailsValue();
    return (value.name ?? '').trim() !== company.name || Number(value.plan) !== company.plan;
  });

  // The "choose the last day" field.
  protected readonly endDate = new FormControl<Date | null>(null);
  private readonly endDateValue = toSignal(this.endDate.valueChanges, {
    initialValue: this.endDate.value
  });

  protected readonly dateChanged = computed(() => {
    const company = this.company();
    const date = this.endDateValue();

    if (!company || !date) {
      return false;
    }

    return (
      !company.subscriptionEndsAtUtc || !sameLocalDay(date, new Date(company.subscriptionEndsAtUtc))
    );
  });

  constructor() {
    this.api.get(this.companyId).subscribe({
      next: company => {
        this.setCompany(company);
        this.loading.set(false);
        this.loadManagers();
      },
      error: (error: unknown) => {
        this.error.set(toErrorMessage(error));
        this.loading.set(false);
      }
    });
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

  // "ends in 5 days", "ends today", "ended 3 days ago"
  protected endsText(company: CompanySummary): string {
    if (!company.subscriptionEndsAtUtc) {
      return '';
    }

    const days = Math.ceil((new Date(company.subscriptionEndsAtUtc).getTime() - Date.now()) / DAY_MS);
    const unit = (n: number) => (n === 1 ? 'day' : 'days');

    if (days > 0) {
      return `ends in ${days} ${unit(days)}`;
    }
    if (days === 0) {
      return 'ends today';
    }
    return `ended ${-days} ${unit(-days)} ago`;
  }

  protected saveDetails(): void {
    if (this.details.invalid) {
      this.details.markAllAsTouched();
      return;
    }

    const value = this.details.getRawValue();
    this.saveError.set(null);

    this.run(
      this.api.update(this.companyId, { name: value.name.trim(), plan: Number(value.plan) as PlanType }),
      'Company updated',
      message => this.saveError.set(message)
    );
  }

  // Adds months to the current end date, or to today if there is no end date or it has already passed.
  protected extend(months: number): void {
    const company = this.company();
    if (!company) {
      return;
    }

    const now = new Date();
    const current = company.subscriptionEndsAtUtc ? new Date(company.subscriptionEndsAtUtc) : null;
    const target = new Date(current && current > now ? current : now);
    target.setMonth(target.getMonth() + months);

    this.run(
      this.api.setSubscription(company.id, { endsAtUtc: endOfDayUtc(target) }),
      'Subscription extended'
    );
  }

  protected saveDate(): void {
    const date = this.endDate.value;
    if (!date) {
      return;
    }

    this.run(
      this.api.setSubscription(this.companyId, { endsAtUtc: endOfDayUtc(date) }),
      'End date updated'
    );
  }

  protected removeEndDate(): void {
    this.run(this.api.setSubscription(this.companyId, { endsAtUtc: null }), 'End date removed');
  }

  protected toggleActive(): void {
    const company = this.company();
    if (!company) {
      return;
    }

    if (!company.isActive) {
      this.run(this.api.activate(company.id), 'Company enabled');
      return;
    }

    this.confirm
      .confirm({
        title: 'Disable company?',
        message:
          `${company.name} will be signed out within minutes, and nobody there can sign in until ` +
          'you enable it again. Their data is kept.',
        confirmText: 'Disable',
        danger: true
      })
      .pipe(filter(confirmed => confirmed))
      .subscribe(() => this.run(this.api.deactivate(company.id), 'Company disabled'));
  }

  protected resetPassword(manager: Manager): void {
    this.dialog.open<ResetPasswordDialog, ResetPasswordDialogData, boolean>(ResetPasswordDialog, {
      data: {
        name: manager.fullName,
        reset: password => this.api.resetManagerPassword(this.companyId, manager.id, password)
      },
      width: '480px',
      maxWidth: '95vw',
      autoFocus: 'dialog'
    });
  }

  // Every action does the same: disable the buttons, call the API, show the new state and a message.
  private run(
    call: Observable<CompanySummary>,
    successMessage: string,
    onError?: (message: string) => void
  ): void {
    this.busy.set(true);

    call.pipe(finalize(() => this.busy.set(false))).subscribe({
      next: company => {
        this.setCompany(company);
        this.notify(successMessage);
      },
      error: (error: unknown) => {
        const message = toErrorMessage(error);
        if (onError) {
          onError(message);
        } else {
          this.notify(message);
        }
      }
    });
  }

  private setCompany(company: CompanySummary): void {
    this.company.set(company);
    this.details.reset({ name: company.name, plan: company.plan });
    this.endDate.setValue(company.subscriptionEndsAtUtc ? new Date(company.subscriptionEndsAtUtc) : null);
  }

  private loadManagers(): void {
    this.api.managers(this.companyId).subscribe({
      next: managers => this.managers.set(managers),
      error: (error: unknown) => this.notify(toErrorMessage(error))
    });
  }

  private notify(message: string): void {
    this.snackBar.open(message, 'OK', { duration: 3500 });
  }
}