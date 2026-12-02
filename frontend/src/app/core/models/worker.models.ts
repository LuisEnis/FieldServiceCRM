export interface Worker {
  id: number;
  fullName: string;
  email: string;
  isActive: boolean;
}

export interface CreateWorkerRequest {
  fullName: string;
  email: string;
  password: string;
}

// Only the name can be edited for now.
export interface UpdateWorkerRequest {
  fullName: string;
}

export type WorkerStatusFilter = 'Active' | 'Inactive' | 'All';

export interface WorkerQuery {
  page: number;
  pageSize: number;
  sortBy: string;
  sortDirection: 'asc' | 'desc';
  search: string;
  status: WorkerStatusFilter;
}