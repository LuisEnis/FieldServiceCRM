import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { PagedResult } from '../models/common.models';
import { CreateWorkerRequest, UpdateWorkerRequest, Worker, WorkerQuery } from '../models/worker.models';

@Injectable({ providedIn: 'root' })
export class WorkersApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/workers`;

  list(query: WorkerQuery): Observable<PagedResult<Worker>> {
    let params = new HttpParams()
      .set('page', query.page)
      .set('pageSize', query.pageSize)
      .set('sortBy', query.sortBy)
      .set('sortDirection', query.sortDirection)
      .set('status', query.status);

    if (query.search.trim()) {
      params = params.set('search', query.search.trim());
    }

    if (query.role !== null) {
      params = params.set('role', query.role);
    }

    return this.http.get<PagedResult<Worker>>(this.url, { params });
  }

  create(request: CreateWorkerRequest): Observable<Worker> {
    return this.http.post<Worker>(this.url, request);
  }

  update(id: number, request: UpdateWorkerRequest): Observable<Worker> {
    return this.http.put<Worker>(`${this.url}/${id}`, request);
  }

  deactivate(id: number): Observable<void> {
    return this.http.post<void>(`${this.url}/${id}/deactivate`, {});
  }

  activate(id: number): Observable<void> {
    return this.http.post<void>(`${this.url}/${id}/activate`, {});
  }

    resetPassword(id: number, newPassword: string): Observable<void> {
    return this.http.post<void>(`${this.url}/${id}/reset-password`, { newPassword });
  }
}