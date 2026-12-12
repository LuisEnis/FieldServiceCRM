import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CompanyQuery,
  CompanySummary,
  CreateCompanyRequest,
  Manager,
  SetSubscriptionRequest,
  UpdateCompanyRequest
} from '../models/admin.models';
import { PagedResult } from '../models/common.models';

@Injectable({ providedIn: 'root' })
export class AdminApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/admin/companies`;

  list(query: CompanyQuery): Observable<PagedResult<CompanySummary>> {
    let params = new HttpParams()
      .set('page', query.page)
      .set('pageSize', query.pageSize)
      .set('sortBy', query.sortBy)
      .set('sortDirection', query.sortDirection)
      .set('status', query.status);

    // Filters are only sent when they have a value.
    if (query.search.trim()) {
      params = params.set('search', query.search.trim());
    }
    if (query.plan !== null) {
      params = params.set('plan', query.plan);
    }

    return this.http.get<PagedResult<CompanySummary>>(this.url, { params });
  }

  get(id: number): Observable<CompanySummary> {
    return this.http.get<CompanySummary>(`${this.url}/${id}`);
  }

  create(request: CreateCompanyRequest): Observable<CompanySummary> {
    return this.http.post<CompanySummary>(this.url, request);
  }

  update(id: number, request: UpdateCompanyRequest): Observable<CompanySummary> {
    return this.http.put<CompanySummary>(`${this.url}/${id}`, request);
  }

  setSubscription(id: number, request: SetSubscriptionRequest): Observable<CompanySummary> {
    return this.http.put<CompanySummary>(`${this.url}/${id}/subscription`, request);
  }

  activate(id: number): Observable<CompanySummary> {
    return this.http.post<CompanySummary>(`${this.url}/${id}/activate`, {});
  }

  deactivate(id: number): Observable<CompanySummary> {
    return this.http.post<CompanySummary>(`${this.url}/${id}/deactivate`, {});
  }

  managers(id: number): Observable<Manager[]> {
    return this.http.get<Manager[]>(`${this.url}/${id}/managers`);
  }

  resetManagerPassword(companyId: number, managerId: number, newPassword: string): Observable<void> {
    return this.http.post<void>(`${this.url}/${companyId}/managers/${managerId}/reset-password`, {
      newPassword
    });
  }
}