import { Component, computed, input } from '@angular/core';
import { TASK_PRIORITY_LABELS, TaskPriority } from '../../core/models/task.models';

@Component({
  selector: 'app-priority-badge',
  template: `<span class="badge" [class]="tone()">{{ label() }}</span>`
})
export class PriorityBadge {
  readonly priority = input.required<TaskPriority>();

  protected readonly label = computed(() => TASK_PRIORITY_LABELS[this.priority()]);

  protected readonly tone = computed(() => {
    switch (this.priority()) {
      case TaskPriority.Urgent:
        return 'danger';
      case TaskPriority.High:
        return 'warn';
      case TaskPriority.Medium:
        return 'info';
      default:
        return 'neutral';
    }
  });
}