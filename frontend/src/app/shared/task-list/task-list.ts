import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { SERVICE_CATEGORY_LABELS, TaskListItem } from '../../core/models/task.models';
import { PriorityBadge } from '../priority-badge/priority-badge';
import { StatusBadge } from '../status-badge/status-badge';
import { RouterLink } from '@angular/router';

// A compact list of tasks, used on the dashboards and reusable elsewhere.
@Component({
  selector: 'app-task-list',
  imports: [DatePipe, RouterLink, StatusBadge, PriorityBadge],
  templateUrl: './task-list.html',
  styleUrl: './task-list.scss'
})
export class TaskList {
  readonly tasks = input.required<TaskListItem[]>();
  readonly showWorker = input(true);
  readonly emptyText = input('Nothing here.');

  protected readonly categoryLabels = SERVICE_CATEGORY_LABELS;
}