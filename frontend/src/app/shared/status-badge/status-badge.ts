import { Component, computed, input } from '@angular/core';
import { TASK_STATUS_LABELS, TaskStatus } from '../../core/models/task.models';

@Component({
  selector: 'app-status-badge',
  template: `
    <span class="badge" [class]="tone()">{{ label() }}</span>
    @if (overdue()) {
      <span class="badge danger">Overdue</span>
    }
  `,
  styles: `
    :host {
      display: inline-flex;
      gap: 6px;
      align-items: center;
    }
  `
})
export class StatusBadge {
  readonly status = input.required<TaskStatus>();
  readonly overdue = input(false);

  protected readonly label = computed(() => TASK_STATUS_LABELS[this.status()]);

  protected readonly tone = computed(() => {
    switch (this.status()) {
      case TaskStatus.Done:
        return 'success';
      case TaskStatus.InProgress:
        return 'info';
      case TaskStatus.Archived:
        return 'muted';
      default:
        return 'neutral';
    }
  });
}