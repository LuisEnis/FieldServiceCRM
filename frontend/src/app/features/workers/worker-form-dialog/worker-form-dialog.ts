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
import { TEAM_ROLE_LABELS, TeamRole, Worker } from '../../../core/models/worker.models';
import {
  SearchableSelect,
  SelectOption,
  SelectValue
} from '../../../shared/searchable-select/searchable-select';
import { notBlank, strongPassword } from '../../../shared/validators';

const ROLE_OPTIONS: SelectOption[] = [
  { value: TeamRole.Worker, label: TEAM_ROLE_LABELS[TeamRole.Worker], hint: 'does the field work' },
  {
    value: TeamRole.Coordinator,
    label: TEAM_ROLE_LABELS[TeamRole.Coordinator],
    hint: 'runs customers and tasks'
  }
];

// The dialog receives the team member to edit, or null to add a new one.
// It closes with the saved person, so the page that opened it knows to reload.
@Component({
  selector: 'app-worker-form-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule,
    SearchableSelect
  ],
  templateUrl: './worker-form-dialog.html',
  styleUrl: './worker-form-dialog.scss'
})
export class WorkerFormDialog {
  private readonly api = inject(WorkersApi);
  private readonly dialogRef = inject<MatDialogRef<WorkerFormDialog, Worker>>(MatDialogRef);
  private readonly data = inject<Worker | null>(MAT_DIALOG_DATA);

  protected readonly isEdit = this.data !== null;
  protected readonly roleOptions = ROLE_OPTIONS;

  protected readonly form = new FormGroup({
    fullName: new FormControl(this.data?.fullName ?? '', {
      nonNullable: true,
      validators: [notBlank, Validators.maxLength(150)]
    }),
    email: new FormControl(this.data?.email ?? '', {
      nonNullable: true,
      validators: [Validators.required, Validators.email, Validators.maxLength(256)]
    }),
    password: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.minLength(8), Validators.maxLength(100), strongPassword]
    }),
    role: new FormControl<SelectValue | null>(this.data?.role ?? TeamRole.Worker, Validators.required)
  });

  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly hidePassword = signal(true);

  constructor() {
    if (this.isEdit) {
      // Editing changes the name and the role: the other two fields are switched off, and a disabled field is not validated.
      this.form.controls.email.disable();
      this.form.controls.password.disable();
    }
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
    const role = Number(value.role) as TeamRole;

    const call = this.data
      ? this.api.update(this.data.id, { fullName: value.fullName.trim(), role })
      : this.api.create({
          fullName: value.fullName.trim(),
          email: value.email.trim(),
          password: value.password,   // never trimmed: spaces can be part of a password
          role
        });

    call.subscribe({
      next: saved => this.dialogRef.close(saved),
      error: (error: unknown) => {
        // For example: "still has 2 open tasks" or "your Solo plan allows 1 active worker".
        this.saving.set(false);
        this.dialogRef.disableClose = false;
        this.errorMessage.set(toErrorMessage(error));
      }
    });
  }
}