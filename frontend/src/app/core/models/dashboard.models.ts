import { TaskListItem } from './task.models';

export interface ManagerDashboard {
  generatedAtUtc: string;
  newTasks: number;
  inProgressTasks: number;
  overdueTasks: number;
  unassignedTasks: number;
  completedLast7Days: number;
  customersWithOpenTasks: number;
  overdue: TaskListItem[];
  dueSoon: TaskListItem[];
  unassigned: TaskListItem[];
}

export interface WorkerDashboard {
  generatedAtUtc: string;
  newTasks: number;
  inProgressTasks: number;
  overdueTasks: number;
  completedLast7Days: number;
  nextTasks: TaskListItem[];
}