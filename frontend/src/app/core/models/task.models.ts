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
  Other: 6,
  Production: 7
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
  6: 'Other',
  7: 'Production'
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

// ---------- Task lists ----------

// What the list can show. "Open" means New or In progress, "Active" means everything except archived.
export type TaskStatusFilter =
  | 'Active'
  | 'Open'
  | 'New'
  | 'InProgress'
  | 'Overdue'
  | 'Done'
  | 'Archived'
  | 'All';

// Everything the task list can ask for. The API does the filtering, sorting and paging.
export interface TaskQuery {
  page: number;
  pageSize: number;
  sortBy: string;
  sortDirection: 'asc' | 'desc';
  search: string;
  status: TaskStatusFilter;
  customerId: number | null;
  assignedWorkerId: number | null;
  unassigned: boolean;
  category: ServiceCategory | null;
  priority: TaskPriority | null;
  dueFromUtc: string | null;
  dueToUtc: string | null;
}

// ---------- Requests ----------

// Dates are sent as UTC text, for example "2026-12-05T15:00:00Z".
export interface CreateTaskRequest {
  customerId: number;
  title: string;
  description: string | null;
  siteAddress: string | null;
  category: ServiceCategory;
  priority: TaskPriority;
  scheduledAtUtc: string | null;
  dueDateUtc: string | null;
  assignedWorkerId: number | null;
}

// The details only: the customer, the worker and the status have their own actions.
export interface UpdateTaskRequest {
  title: string;
  description: string | null;
  siteAddress: string | null;
  category: ServiceCategory;
  priority: TaskPriority;
  scheduledAtUtc: string | null;
  dueDateUtc: string | null;
}

export interface AssignTaskRequest {
  workerId: number | null;   // null leaves the task unassigned
}

export interface ChangeTaskStatusRequest {
  status: TaskStatus;
}

export interface AddTaskNoteRequest {
  text: string;
}