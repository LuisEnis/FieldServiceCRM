export interface Customer {
  id: number;
  name: string;
  email: string | null;
  phone: string;
  address: string;
  city: string | null;
  notes: string | null;
  isArchived: boolean;
  createdAtUtc: string;
}

// What the form sends to create or update a customer (the API takes the same fields for both).
export interface CustomerRequest {
  name: string;
  email: string | null;
  phone: string;
  address: string;
  city: string | null;
  notes: string | null;
}

export type ArchiveFilter = 'Active' | 'Archived' | 'All';

// Everything the list can ask for. The API does the filtering, sorting and paging.
export interface CustomerQuery {
  page: number;
  pageSize: number;
  sortBy: string;
  sortDirection: 'asc' | 'desc';
  search: string;
  city: string;
  archive: ArchiveFilter;
  hasOpenTasks: boolean;   // true: only customers who still have open work
}