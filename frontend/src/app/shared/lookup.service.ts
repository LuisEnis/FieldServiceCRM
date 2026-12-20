import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { CustomersApi } from '../core/api/customers.api';
import { WorkersApi } from '../core/api/workers.api';
import { SelectOption } from './searchable-select/searchable-select';
import { TeamRole } from '../core/models/worker.models';

// Answers "which customers or workers match what the user typed?" for the searchable dropdowns.
@Injectable({ providedIn: 'root' })
export class LookupService {
  private readonly customersApi = inject(CustomersApi);
  private readonly workersApi = inject(WorkersApi);

  customers(term: string, includeArchived: boolean): Observable<SelectOption[]> {
    return this.customersApi
      .list({
        page: 1,
        pageSize: 20,
        sortBy: 'name',
        sortDirection: 'asc',
        search: term,
        city: '',
        archive: includeArchived ? 'All' : 'Active',
        hasOpenTasks: false
      })
      .pipe(
        map(result =>
          result.items.map(customer => ({
            value: customer.id,
            label: customer.name,
            hint: customer.isArchived ? 'Archived' : (customer.city ?? '')
          }))
        )
      );
  }

  workers(term: string, includeInactive: boolean): Observable<SelectOption[]> {
    return this.workersApi
      .list({
        page: 1,
        pageSize: 20,
        sortBy: 'name',
        sortDirection: 'asc',
        search: term,
        status: includeInactive ? 'All' : 'Active',
        role: TeamRole.Worker   // only workers can be assigned tasks
      })
      .pipe(
        map(result =>
          result.items.map(worker => ({
            value: worker.id,
            label: worker.fullName,
            hint: worker.isActive ? '' : 'Inactive'
          }))
        )
      );
  }
}