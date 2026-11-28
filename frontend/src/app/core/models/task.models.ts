// The API sends these as numbers. Each one is a constant object plus a type of the same name.
export const TaskStatus = { New: 1, InProgress: 2, Done: 3, Archived: 4 } as const;
export type TaskStatus = (typeof TaskStatus)[keyof typeof TaskStatus];

export const TaskPriority = { Low: 1, Medium: 2, High: 3, Urgent: 4 } as const;
export type TaskPriority = (typeof TaskPriority)[keyof typeof TaskPriority];

export const ServiceCategory = {
  Installation: 1,
  Maintenance: 2,
  Repair: 3,
  Cleaning: 4,
  Inspection: 5,
  Other: 6
} as const;
export type ServiceCategory = (typeof ServiceCategory)[keyof typeof ServiceCategory];

// Display text for each number.
export const TASK_STATUS_LABELS: Record<TaskStatus, string> = {
  1: 'New',
  2: 'In progress',
  3: 'Done',
  4: 'Archived'
};

export const TASK_PRIORITY_LABELS: Record<TaskPriority, string> = {
  1: 'Low',
  2: 'Medium',
  3: 'High',
  4: 'Urgent'
};

export const SERVICE_CATEGORY_LABELS: Record<ServiceCategory, string> = {
  1: 'Installation',
  2: 'Maintenance',
  3: 'Repair',
  4: 'Cleaning',
  5: 'Inspection',
  6: 'Other'
};

export interface TaskListItem {
  id: number;
  title: string;
  category: ServiceCategory;
  priority: TaskPriority;
  status: TaskStatus;
  isOverdue: boolean;
  scheduledAtUtc: string | null;
  dueDateUtc: string | null;
  customerId: number;
  customerName: string;
  assignedWorkerId: number | null;
  assignedWorkerName: string | null;
  createdAtUtc: string;
}

export interface TaskNote {
  id: number;
  text: string;
  authorId: number;
  authorName: string;
  createdAtUtc: string;
}

export interface TaskDetail extends TaskListItem {
  description: string | null;
  siteAddress: string | null;
  customerPhone: string;
  customerAddress: string;
  startedAtUtc: string | null;
  completedAtUtc: string | null;
  notes: TaskNote[];
}