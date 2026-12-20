import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Observable, filter, finalize, switchMap } from 'rxjs';
import { toErrorMessage } from '../../../core/api/api-error';
import { TasksApi } from '../../../core/api/tasks.api';
import { AuthService } from '../../../core/auth/auth.service';
import {
  SERVICE_CATEGORY_LABELS,
  ServiceCategory,
  TaskDetail,
  TaskStatus
} from '../../../core/models/task.models';
import { ConfirmService } from '../../../shared/confirm-dialog/confirm.service';
import { LookupService } from '../../../shared/lookup.service';
import { PriorityBadge } from '../../../shared/priority-badge/priority-badge';
import {
  SearchableSelect,
  SelectValue
} from '../../../shared/searchable-select/searchable-select';
import { StatusBadge } from '../../../shared/status-badge/status-badge';
import { notBlank } from '../../../shared/validators';
import { TaskFormDialog } from '../task-form-dialog/task-form-dialog';

interface StatusAction {
  label: string;
  icon: string;
  status: TaskStatus;
  primary: boolean;
}

@Component({
  selector: 'app-task-details-page',
  imports: [
    DatePipe,
    RouterLink,
    ReactiveFormsModule,
    MatCardModule,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    SearchableSelect,
    StatusBadge,
    PriorityBadge
  ],
  templateUrl: './task-details-page.html',
  styleUrl: './task-details-page.scss'
})
export class TaskDetailsPage {
  private readonly api = inject(TasksApi);
  private readonly auth = inject(AuthService);
  private readonly lookup = inject(LookupService);
  private readonly dialog = inject(MatDialog);
  private readonly confirm = inject(ConfirmService);
  private readonly snackBar = inject(MatSnackBar);

  // The ":id" part of the address, for example /tasks/12.
  private readonly taskId = Number(inject(ActivatedRoute).snapshot.paramMap.get('id'));

  protected readonly canManageWork = this.auth.canManageWork();
  protected readonly backLabel = this.canManageWork ? 'Tasks' : 'My tasks';
  protected readonly archivedStatus = TaskStatus.Archived;

  protected readonly productionCategory = ServiceCategory.Production;

  protected readonly task = signal<TaskDetail | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly busy = signal(false);   // true while an action is running: the buttons are disabled
  protected readonly addingNote = signal(false);

  // Assigning a worker (managers only).
  protected readonly searchWorkers = (term: string) => this.lookup.workers(term, false);
  protected readonly assignControl = new FormControl<SelectValue | null>(null);
  private readonly assignValue = toSignal(this.assignControl.valueChanges, {
    initialValue: this.assignControl.value
  });

  protected readonly assignChanged = computed(() => {
    const task = this.task();
    if (!task) {
      return false;
    }

    const value = this.assignValue();
    return (value === null ? null : Number(value)) !== task.assignedWorkerId;
  });

  protected readonly canAssign = computed(() => {
    const task = this.task();
    return (
      this.canManageWork &&
      task !== null &&
      (task.status === TaskStatus.New || task.status === TaskStatus.InProgress)
    );
  });

  // The status buttons depend on where the task is now, and on the role.
  protected readonly statusActions = computed<StatusAction[]>(() => {
    const task = this.task();
    if (!task) {
      return [];
    }

    switch (task.status) {
      case TaskStatus.New:
        return [
          { label: 'Start work', icon: 'play_arrow', status: TaskStatus.InProgress, primary: true },
          { label: 'Mark as done', icon: 'check_circle', status: TaskStatus.Done, primary: false }
        ];
      case TaskStatus.InProgress:
        return [
          { label: 'Mark as done', icon: 'check_circle', status: TaskStatus.Done, primary: true },
          ...(this.canManageWork
            ? [{ label: 'Back to new', icon: 'undo', status: TaskStatus.New, primary: false }]
            : [])
        ];
      case TaskStatus.Done:
        return this.canManageWork
          ? [{ label: 'Reopen', icon: 'replay', status: TaskStatus.InProgress, primary: false }]
          : [];
      default:
        return [];
    }
  });

  protected readonly noteControl = new FormControl('', {
    nonNullable: true,
    validators: [notBlank, Validators.maxLength(2000)]
  });

  constructor() {
    this.api.get(this.taskId).subscribe({
      next: task => {
        this.setTask(task);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.error.set(toErrorMessage(error));
        this.loading.set(false);
      }
    });
  }

  protected categoryLabel(category: ServiceCategory): string {
    return SERVICE_CATEGORY_LABELS[category];
  }

  // A phone dials this when tapped.
  protected phoneUrl(task: TaskDetail): string {
    return `tel:${task.customerPhone.replace(/[^\d+]/g, '')}`;
  }

  // Opens the map app at the job location, or the customer's address if there is no separate site address.
  protected mapsUrl(task: TaskDetail): string {
    const place = task.siteAddress || task.customerAddress;
    return `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(place)}`;
  }

  protected edit(): void {
    const task = this.task();
    if (!task) {
      return;
    }

    this.dialog
      .open<TaskFormDialog, TaskDetail | null, TaskDetail>(TaskFormDialog, {
        data: task,
        width: '720px',
        maxWidth: '95vw',
        autoFocus: 'dialog'
      })
      .afterClosed()
      .subscribe(saved => {
        if (saved) {
          this.setTask(saved);
          this.notify('Task updated');
        }
      });
  }

  protected changeStatus(status: TaskStatus): void {
    this.run(this.api.changeStatus(this.taskId, { status }), 'Status updated');
  }

  protected assign(): void {
    const value = this.assignControl.value;

    this.run(
      this.api.assign(this.taskId, { workerId: value === null ? null : Number(value) }),
      value === null ? 'Task unassigned' : 'Worker assigned'
    );
  }

  protected archive(): void {
    this.confirm
      .confirm({
        title: 'Archive task?',
        message:
          'The task will be hidden from the lists and workers will no longer see it. ' +
          'Its notes and history are kept, and you can restore it at any time.',
        confirmText: 'Archive',
        danger: true
      })
      .pipe(filter(confirmed => confirmed))
      .subscribe(() =>
        this.run(
          this.api.archive(this.taskId).pipe(switchMap(() => this.api.get(this.taskId))),
          'Task archived'
        )
      );
  }

  protected restore(): void {
    this.run(
      this.api.restore(this.taskId).pipe(switchMap(() => this.api.get(this.taskId))),
      'Task restored'
    );
  }

  protected addNote(): void {
    const task = this.task();

    if (!task || this.noteControl.invalid || this.addingNote()) {
      this.noteControl.markAsTouched();   // shows the error if the note is empty
      return;
    }

    this.addingNote.set(true);

    this.api.addNote(task.id, { text: this.noteControl.value.trim() }).subscribe({
      next: note => {
        this.task.update(current => (current ? { ...current, notes: [...current.notes, note] } : current));
        this.noteControl.reset('');
        this.addingNote.set(false);
      },
      error: (error: unknown) => {
        this.notify(toErrorMessage(error));
        this.addingNote.set(false);
      }
    });
  }

  // Every action does the same: disable the buttons, call the API, show the new task and a message.
  private run(call: Observable<TaskDetail>, message: string): void {
    this.busy.set(true);

    call.pipe(finalize(() => this.busy.set(false))).subscribe({
      next: task => {
        this.setTask(task);
        this.notify(message);
      },
      error: (error: unknown) => this.notify(toErrorMessage(error))
    });
  }

  private setTask(task: TaskDetail): void {
    this.task.set(task);
    this.assignControl.setValue(task.assignedWorkerId);
  }

  private notify(message: string): void {
    this.snackBar.open(message, 'OK', { duration: 3500 });
  }
}