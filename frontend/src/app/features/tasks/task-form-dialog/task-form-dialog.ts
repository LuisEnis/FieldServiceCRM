import { Component, inject, signal } from '@angular/core';
import {
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { toErrorMessage } from '../../../core/api/api-error';
import { TasksApi } from '../../../core/api/tasks.api';
import {
  ServiceCategory,
  TaskDetail,
  TaskPriority,
  UpdateTaskRequest
} from '../../../core/models/task.models';
import { LookupService } from '../../../shared/lookup.service';
import {
  SearchableSelect,
  SelectValue
} from '../../../shared/searchable-select/searchable-select';
import { CATEGORY_OPTIONS, PRIORITY_OPTIONS } from '../../../shared/task-options';
import { notBlank } from '../../../shared/validators';

const DEFAULT_SCHEDULED_TIME = '09:00';
const DEFAULT_DUE_TIME = '17:00';

// A chosen day plus a time of day, both in the user's local time, becomes one UTC moment as text.
function toUtcIso(date: Date | null, time: string, defaultTime: string): string | null {
  if (!date) {
    return null;
  }

  const [hours, minutes] = (time || defaultTime).split(':').map(Number);
  const local = new Date(date.getFullYear(), date.getMonth(), date.getDate(), hours || 0, minutes || 0);
  return local.toISOString();
}

// The reverse: a stored UTC moment becomes a local day and a local "HH:mm" for the form.
function splitLocal(iso: string | null): { date: Date | null; time: string } {
  if (!iso) {
    return { date: null, time: '' };
  }

  const value = new Date(iso);
  const pad = (n: number) => String(n).padStart(2, '0');

  return {
    date: new Date(value.getFullYear(), value.getMonth(), value.getDate()),
    time: `${pad(value.getHours())}:${pad(value.getMinutes())}`
  };
}

// The dialog receives the task to edit, or null to create a new one.
// It closes with the saved task, so the page that opened it knows what to do next.
@Component({
  selector: 'app-task-form-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatDatepickerModule,
    MatProgressSpinnerModule,
    SearchableSelect
  ],
  providers: [provideNativeDateAdapter()],
  templateUrl: './task-form-dialog.html',
  styleUrl: './task-form-dialog.scss'
})
export class TaskFormDialog {
  private readonly api = inject(TasksApi);
  private readonly lookup = inject(LookupService);
  private readonly dialogRef = inject<MatDialogRef<TaskFormDialog, TaskDetail>>(MatDialogRef);
  private readonly task = inject<TaskDetail | null>(MAT_DIALOG_DATA);

  protected readonly isEdit = this.task !== null;
  protected readonly customerName = this.task?.customerName ?? null;

  protected readonly categoryOptions = CATEGORY_OPTIONS;
  protected readonly priorityOptions = PRIORITY_OPTIONS;

  // Archived customers and inactive workers can't be chosen for a task.
  protected readonly searchCustomers = (term: string) => this.lookup.customers(term, false);
  protected readonly searchWorkers = (term: string) => this.lookup.workers(term, false);

  private readonly scheduled = splitLocal(this.task?.scheduledAtUtc ?? null);
  private readonly due = splitLocal(this.task?.dueDateUtc ?? null);

  protected readonly form = new FormGroup(
    {
      customerId: new FormControl<SelectValue | null>(this.task?.customerId ?? null, Validators.required),
      title: new FormControl(this.task?.title ?? '', {
        nonNullable: true,
        validators: [notBlank, Validators.maxLength(200)]
      }),
      description: new FormControl(this.task?.description ?? '', {
        nonNullable: true,
        validators: [Validators.maxLength(4000)]
      }),
      siteAddress: new FormControl(this.task?.siteAddress ?? '', {
        nonNullable: true,
        validators: [Validators.maxLength(300)]
      }),
      category: new FormControl<SelectValue | null>(this.task?.category ?? null, Validators.required),
      priority: new FormControl<SelectValue | null>(
        this.task?.priority ?? TaskPriority.Medium,
        Validators.required
      ),
      scheduledDate: new FormControl<Date | null>(this.scheduled.date),
      scheduledTime: new FormControl(this.scheduled.time, { nonNullable: true }),
      dueDate: new FormControl<Date | null>(this.due.date),
      dueTime: new FormControl(this.due.time, { nonNullable: true }),
      assignedWorkerId: new FormControl<SelectValue | null>(null)
    },
    { validators: this.datesValidator() }
  );

  protected readonly saving = signal(false);
  protected readonly submitted = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  constructor() {
    if (this.isEdit) {
      // The customer can't change, and assigning a worker has its own action on the details page.
      this.form.controls.customerId.disable();
      this.form.controls.assignedWorkerId.disable();
    }
  }

  protected save(): void {
    this.submitted.set(true);

    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();   // makes the error messages appear
      return;
    }

    this.saving.set(true);
    this.errorMessage.set(null);
    this.dialogRef.disableClose = true;   // no accidental closing while saving

    const value = this.form.getRawValue();

    const details: UpdateTaskRequest = {
      title: value.title.trim(),
      description: value.description.trim() || null,
      siteAddress: value.siteAddress.trim() || null,
      category: Number(value.category) as ServiceCategory,
      priority: Number(value.priority) as TaskPriority,
      scheduledAtUtc: this.resolveDate(
        value.scheduledDate,
        value.scheduledTime,
        DEFAULT_SCHEDULED_TIME,
        this.task?.scheduledAtUtc ?? null
      ),
      dueDateUtc: this.resolveDate(
        value.dueDate,
        value.dueTime,
        DEFAULT_DUE_TIME,
        this.task?.dueDateUtc ?? null
      )
    };

    const call = this.task
      ? this.api.update(this.task.id, details)
      : this.api.create({
          ...details,
          customerId: Number(value.customerId),
          assignedWorkerId: value.assignedWorkerId === null ? null : Number(value.assignedWorkerId)
        });

    call.subscribe({
      next: saved => this.dialogRef.close(saved),
      error: (error: unknown) => {
        this.saving.set(false);
        this.dialogRef.disableClose = false;
        this.errorMessage.set(toErrorMessage(error));
      }
    });
  }

  // Combines a day and a time into UTC text. If nothing changed from the stored value
  // (down to the minute), the stored value is returned exactly as it was, seconds included.
  private resolveDate(
    date: Date | null,
    time: string,
    defaultTime: string,
    original: string | null
  ): string | null {
    const chosen = toUtcIso(date, time, defaultTime);

    if (
      chosen &&
      original &&
      Math.floor(new Date(chosen).getTime() / 60000) === Math.floor(new Date(original).getTime() / 60000)
    ) {
      return original;
    }

    return chosen;
  }

  // Rules that look at several fields together. They mirror what the API checks.
  private datesValidator(): ValidatorFn {
    return (group): ValidationErrors | null => {
      const scheduled = this.resolveDate(
        group.get('scheduledDate')?.value ?? null,
        group.get('scheduledTime')?.value ?? '',
        DEFAULT_SCHEDULED_TIME,
        this.task?.scheduledAtUtc ?? null
      );
      const due = this.resolveDate(
        group.get('dueDate')?.value ?? null,
        group.get('dueTime')?.value ?? '',
        DEFAULT_DUE_TIME,
        this.task?.dueDateUtc ?? null
      );

      if (!due) {
        return null;
      }

      const errors: ValidationErrors = {};

      if (scheduled && new Date(due).getTime() < new Date(scheduled).getTime()) {
        errors['dueBeforeScheduled'] = true;
      }

      // The past-date rule only applies when the due date is new or changed, so an overdue task can still be edited.
      const unchanged = due === (this.task?.dueDateUtc ?? null);
      if (!unchanged && new Date(due).getTime() < Date.now() - 5 * 60 * 1000) {
        errors['dueInPast'] = true;
      }

      return Object.keys(errors).length > 0 ? errors : null;
    };
  }
}