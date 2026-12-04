import {
  SERVICE_CATEGORY_LABELS,
  TASK_PRIORITY_LABELS,
  TaskStatusFilter
} from '../core/models/task.models';
import { SelectOption } from './searchable-select/searchable-select';

// Ready-made option lists for the searchable dropdowns, shared by the list filters and the task form.
export const CATEGORY_OPTIONS: SelectOption[] = Object.entries(SERVICE_CATEGORY_LABELS).map(
  ([value, label]) => ({ value: Number(value), label })
);

export const PRIORITY_OPTIONS: SelectOption[] = Object.entries(TASK_PRIORITY_LABELS).map(
  ([value, label]) => ({ value: Number(value), label })
);

const STATUS_FILTER_LABELS: Record<TaskStatusFilter, string> = {
  Active: 'All except archived',
  Open: 'Open (new and in progress)',
  New: 'New',
  InProgress: 'In progress',
  Overdue: 'Overdue',
  Done: 'Done',
  Archived: 'Archived',
  All: 'Everything'
};

function statusOptions(values: TaskStatusFilter[]): SelectOption[] {
  return values.map(value => ({ value, label: STATUS_FILTER_LABELS[value] }));
}

export const MANAGER_STATUS_FILTER_OPTIONS = statusOptions([
  'Active', 'Open', 'New', 'InProgress', 'Overdue', 'Done', 'Archived', 'All'
]);

// Workers never see archived tasks, so those two choices are left out for them.
export const WORKER_STATUS_FILTER_OPTIONS = statusOptions([
  'Open', 'Active', 'New', 'InProgress', 'Overdue', 'Done'
]);