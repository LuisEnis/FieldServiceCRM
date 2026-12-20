// The roles a manager can give to a team member. The API sends them as numbers.
export const TeamRole = { Worker: 1, Coordinator: 2 } as const;
export type TeamRole = (typeof TeamRole)[keyof typeof TeamRole];

export const TEAM_ROLE_LABELS: Record<TeamRole, string> = {
  1: 'Worker',
  2: 'Coordinator'
};

export interface Worker {
  id: number;
  fullName: string;
  email: string;
  isActive: boolean;
  role: TeamRole;
}

export interface CreateWorkerRequest {
  fullName: string;
  email: string;
  password: string;
  role: TeamRole;
}

// The email can't be changed for now.
export interface UpdateWorkerRequest {
  fullName: string;
  role: TeamRole;
}

export type WorkerStatusFilter = 'Active' | 'Inactive' | 'All';

export interface WorkerQuery {
  page: number;
  pageSize: number;
  sortBy: string;
  sortDirection: 'asc' | 'desc';
  search: string;
  status: WorkerStatusFilter;
  role: TeamRole | null;   // null shows the whole team
}