import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { toErrorMessage } from '../../../core/api/api-error';
import { WorkersApi } from '../../../core/api/workers.api';
import { Worker } from '../../../core/models/worker.models';
import { generatePassword } from '../../../shared/password-generator';
import { strongPassword } from '../../../shared/validators';

// Step 1: the manager chooses (or generates) a new password. Step 2: the dialog shows it once, so it can be copied.
@Component({
  selector: 'app-reset-password-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule
  ],
  templateUrl: './reset-password-dialog.html',
  styleUrl: './reset-password-dialog.scss'
})
export class ResetPasswordDialog {
  private readonly api = inject(WorkersApi);
  private readonly dialogRef = inject<MatDialogRef<ResetPasswordDialog, boolean>>(MatDialogRef);
  protected readonly worker = inject<Worker>(MAT_DIALOG_DATA);

  protected readonly form = new FormGroup({
    password: new FormControl('', {
      nonNullable: true,
      validators: [
        Validators.required,
        Validators.minLength(8),
        Validators.maxLength(100),
        strongPassword
      ]
    })
  });

  protected readonly hide = signal(true);
  protected readonly saving = signal(false);
  protected readonly done = signal(false);
  protected readonly copied = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected generate(): void {
    this.form.controls.password.setValue(generatePassword());
    this.form.controls.password.markAsTouched();
    this.hide.set(false);   // show it, so the manager can see what was generated
  }

  protected save(): void {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();   // makes the error messages appear
      return;
    }

    this.saving.set(true);
    this.errorMessage.set(null);
    this.dialogRef.disableClose = true;   // no accidental closing while saving

    this.api.resetPassword(this.worker.id, this.form.controls.password.value).subscribe({
      next: () => {
        this.saving.set(false);
        this.dialogRef.disableClose = false;
        this.done.set(true);   // switch to the "here is the password" view
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.dialogRef.disableClose = false;
        this.errorMessage.set(toErrorMessage(error));
      }
    });
  }

  protected async copy(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.form.controls.password.value);
      this.copied.set(true);
      setTimeout(() => this.copied.set(false), 2000);
    } catch {
      // Copying can be blocked by the browser; the password is still visible to select by hand.
    }
  }
}