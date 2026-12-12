import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { AdminApi } from '../../../core/api/admin.api';
import { toErrorMessage } from '../../../core/api/api-error';
import { CompanySummary, PLAN_LABELS, PlanType } from '../../../core/models/admin.models';
import { generatePassword } from '../../../shared/password-generator';
import {
  SearchableSelect,
  SelectOption,
  SelectValue
} from '../../../shared/searchable-select/searchable-select';
import { notBlank, strongPassword } from '../../../shared/validators';

const PLAN_OPTIONS: SelectOption[] = [
  { value: PlanType.Solo, label: PLAN_LABELS[PlanType.Solo], hint: '1 active worker' },
  { value: PlanType.Team, label: PLAN_LABELS[PlanType.Team], hint: 'unlimited workers' }
];

// The admin picks a day; the subscription lasts until the end of that day, in their local time, sent as UTC.
function endOfDayUtc(date: Date): string {
  const day = new Date(date);
  day.setHours(23, 59, 59, 999);
  return day.toISOString();
}

function startOfToday(): Date {
  const today = new Date();
  today.setHours(0, 0, 0, 0);
  return today;
}

// Stage 1: the form. Stage 2 (after the company exists): the sign-in details to hand to the manager.
@Component({
  selector: 'app-create-company-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatDatepickerModule,
    MatProgressSpinnerModule,
    SearchableSelect
  ],
  providers: [provideNativeDateAdapter()],
  templateUrl: './create-company-dialog.html',
  styleUrl: './create-company-dialog.scss'
})
export class CreateCompanyDialog {
  private readonly api = inject(AdminApi);
  private readonly dialogRef = inject<MatDialogRef<CreateCompanyDialog, CompanySummary>>(MatDialogRef);

  protected readonly planOptions = PLAN_OPTIONS;
  protected readonly today = startOfToday();
  protected readonly address = window.location.origin;

  protected readonly form = new FormGroup({
    companyName: new FormControl('', {
      nonNullable: true,
      validators: [notBlank, Validators.maxLength(200)]
    }),
    plan: new FormControl<SelectValue | null>(PlanType.Solo, Validators.required),
    endDate: new FormControl<Date | null>(null),
    managerFullName: new FormControl('', {
      nonNullable: true,
      validators: [notBlank, Validators.maxLength(150)]
    }),
    managerEmail: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email, Validators.maxLength(256)]
    }),
    managerPassword: new FormControl('', {
      nonNullable: true,
      validators: [
        Validators.required,
        Validators.minLength(8),
        Validators.maxLength(100),
        strongPassword
      ]
    })
  });

  protected readonly hidePassword = signal(true);
  protected readonly saving = signal(false);
  protected readonly created = signal<CompanySummary | null>(null);
  protected readonly copied = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  // The subscription end, counted in months from today. Null means no end date.
  protected setEnd(months: number | null): void {
    if (months === null) {
      this.form.controls.endDate.setValue(null);
    } else {
      const date = new Date();
      date.setMonth(date.getMonth() + months);
      this.form.controls.endDate.setValue(date);
    }

    this.form.controls.endDate.markAsDirty();
  }

  protected generate(): void {
    this.form.controls.managerPassword.setValue(generatePassword());
    this.form.controls.managerPassword.markAsTouched();
    this.hidePassword.set(false);   // show it, so the admin can see what was generated
  }

  protected save(): void {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();   // makes the error messages appear
      return;
    }

    this.saving.set(true);
    this.errorMessage.set(null);
    this.dialogRef.disableClose = true;   // no accidental closing while saving

    const value = this.form.getRawValue();

    this.api
      .create({
        companyName: value.companyName.trim(),
        plan: Number(value.plan) as PlanType,
        subscriptionEndsAtUtc: value.endDate ? endOfDayUtc(value.endDate) : null,
        managerFullName: value.managerFullName.trim(),
        managerEmail: value.managerEmail.trim(),
        managerPassword: value.managerPassword   // never trimmed: spaces can be part of a password
      })
      .subscribe({
        next: company => {
          this.saving.set(false);
          this.dialogRef.disableClose = false;
          this.created.set(company);   // switch to the sign-in details
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.dialogRef.disableClose = false;
          this.errorMessage.set(toErrorMessage(error));
        }
      });
  }

  protected async copy(): Promise<void> {
    const value = this.form.getRawValue();
    const text =
      `Sign in at: ${this.address}\n` +
      `Email: ${value.managerEmail.trim()}\n` +
      `Password: ${value.managerPassword}`;

    try {
      await navigator.clipboard.writeText(text);
      this.copied.set(true);
      setTimeout(() => this.copied.set(false), 2000);
    } catch {
      // Copying can be blocked by the browser; the details are still visible to select by hand.
    }
  }
}