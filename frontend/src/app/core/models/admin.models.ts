// The API sends these as numbers. Each one is a constant object plus a type of the same name.
export const PlanType = { Solo: 1, Team: 2 } as const;
export type PlanType = (typeof PlanType)[keyof typeof PlanType];

export const PLAN_LABELS: Record<PlanType, string> = {
  1: 'Solo',
  2: 'Team'
};

export const CompanyStatus = { Active: 1, Expired: 2, Disabled: 3 } as const;
export type CompanyStatus = (typeof CompanyStatus)[keyof typeof CompanyStatus];

export const COMPANY_STATUS_LABELS: Record<CompanyStatus, string> = {
  1: 'Active',
  2: 'Expired',
  3: 'Disabled'
};

// "ExpiringSoon" means active, with an end date within the next 14 days.
export type CompanyStatusFilter = 'All' | 'Active' | 'ExpiringSoon' | 'Expired' | 'Disabled';

export interface CompanySummary {
  id: number;
  name: string;
  plan: PlanType;
  status: CompanyStatus;
  isActive: boolean;
  subscriptionEndsAtUtc: string | null;
  createdAtUtc: string;

  // Usage numbers only, never the company's data.
  managerCount: number;
  activeWorkerCount: number;
  customerCount: number;
  openTaskCount: number;
}

export interface Manager {
  id: number;
  fullName: string;
  email: string;
  isActive: boolean;
}

export interface CompanyQuery {
  page: number;
  pageSize: number;
  sortBy: string;
  sortDirection: 'asc' | 'desc';
  search: string;
  status: CompanyStatusFilter;
  plan: PlanType | null;
}

export interface CreateCompanyRequest {
  companyName: string;
  plan: PlanType;
  subscriptionEndsAtUtc: string | null;
  managerFullName: string;
  managerEmail: string;
  managerPassword: string;
}

export interface UpdateCompanyRequest {
  name: string;
  plan: PlanType;
}

export interface SetSubscriptionRequest {
  endsAtUtc: string | null;   // null removes the end date
}