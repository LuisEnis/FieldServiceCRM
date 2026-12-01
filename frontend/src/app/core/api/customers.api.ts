import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Customer, CustomerQuery, CustomerRequest } from '../models/customer.models';
import { PagedResult } from '../models/common.models';

@Injectable({ providedIn: 'root' })
export class CustomersApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/customers`;

  list(query: CustomerQuery): Observable<PagedResult<Customer>> {
    let params = new HttpParams()
      .set('page', query.page)
      .set('pageSize', query.pageSize)
      .set('sortBy', query.sortBy)
      .set('sortDirection', query.sortDirection)
      .set('archive', query.archive);

    // Filters are only sent when they have a value.
    if (query.search.trim()) {
      params = params.set('search', query.search.trim());
    }
    if (query.city.trim()) {
      params = params.set('city', query.city.trim());
    }
    if (query.hasOpenTasks) {
      params = params.set('hasOpenTasks', true);
    }

    return this.http.get<PagedResult<Customer>>(this.url, { params });
  }

  get(id: number): Observable<Customer> {
    return this.http.get<Customer>(`${this.url}/${id}`);
  }

  create(request: CustomerRequest): Observable<Customer> {
    return this.http.post<Customer>(this.url, request);
  }

  update(id: number, request: CustomerRequest): Observable<Customer> {
    return this.http.put<Customer>(`${this.url}/${id}`, request);
  }

  archive(id: number): Observable<void> {
    return this.http.post<void>(`${this.url}/${id}/archive`, {});
  }

  restore(id: number): Observable<void> {
    return this.http.post<void>(`${this.url}/${id}/restore`, {});
  }
}