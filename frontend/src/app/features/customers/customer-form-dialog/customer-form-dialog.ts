import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { toErrorMessage } from '../../../core/api/api-error';
import { CustomersApi } from '../../../core/api/customers.api';
import { Customer, CustomerRequest } from '../../../core/models/customer.models';
import { notBlank } from '../../../shared/validators';

// The dialog receives the customer to edit, or null to create a new one.
// It closes with the saved customer, so the page that opened it knows to reload.
@Component({
  selector: 'app-customer-form-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatProgressSpinnerModule
  ],
  templateUrl: './customer-form-dialog.html',
  styleUrl: './customer-form-dialog.scss'
})
export class CustomerFormDialog {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(CustomersApi);
  private readonly dialogRef = inject<MatDialogRef<CustomerFormDialog, Customer>>(MatDialogRef);
  private readonly data = inject<Customer | null>(MAT_DIALOG_DATA);

  protected readonly isEdit = this.data !== null;

  protected readonly form = this.fb.nonNullable.group({
    name: [this.data?.name ?? '', [notBlank, Validators.maxLength(200)]],
    email: [this.data?.email ?? '', [Validators.email, Validators.maxLength(200)]],
    phone: [this.data?.phone ?? '', [notBlank, Validators.maxLength(50)]],
    address: [this.data?.address ?? '', [notBlank, Validators.maxLength(300)]],
    city: [this.data?.city ?? '', [Validators.maxLength(100)]],
    notes: [this.data?.notes ?? '', [Validators.maxLength(2000)]]
  });

  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected save(): void {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();   // makes the error messages appear
      return;
    }

    this.saving.set(true);
    this.errorMessage.set(null);
    this.dialogRef.disableClose = true;   // no accidental closing while saving

    const value = this.form.getRawValue();

    // Empty optional fields are sent as null, not as empty text.
    const request: CustomerRequest = {
      name: value.name.trim(),
      email: value.email.trim() || null,
      phone: value.phone.trim(),
      address: value.address.trim(),
      city: value.city.trim() || null,
      notes: value.notes.trim() || null
    };

    const call = this.data
      ? this.api.update(this.data.id, request)
      : this.api.create(request);

    call.subscribe({
      next: saved => this.dialogRef.close(saved),
      error: (error: unknown) => {
        this.saving.set(false);
        this.dialogRef.disableClose = false;
        this.errorMessage.set(toErrorMessage(error));
      }
    });
  }
}