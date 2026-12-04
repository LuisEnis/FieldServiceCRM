import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { PagedResult } from '../models/common.models';
import {
  AddTaskNoteRequest,
  AssignTaskRequest,
  ChangeTaskStatusRequest,
  CreateTaskRequest,
  TaskDetail,
  TaskListItem,
  TaskNote,
  TaskQuery,
  UpdateTaskRequest
} from '../models/task.models';

@Injectable({ providedIn: 'root' })
export class TasksApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/tasks`;

  list(query: TaskQuery): Observable<PagedResult<TaskListItem>> {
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
    if (query.customerId !== null) {
      params = params.set('customerId', query.customerId);
    }
    if (query.unassigned) {
      params = params.set('unassigned', true);
    } else if (query.assignedWorkerId !== null) {
      params = params.set('assignedWorkerId', query.assignedWorkerId);
    }
    if (query.category !== null) {
      params = params.set('category', query.category);
    }
    if (query.priority !== null) {
      params = params.set('priority', query.priority);
    }
    if (query.dueFromUtc) {
      params = params.set('dueFromUtc', query.dueFromUtc);
    }
    if (query.dueToUtc) {
      params = params.set('dueToUtc', query.dueToUtc);
    }

    return this.http.get<PagedResult<TaskListItem>>(this.url, { params });
  }

  get(id: number): Observable<TaskDetail> {
    return this.http.get<TaskDetail>(`${this.url}/${id}`);
  }

  create(request: CreateTaskRequest): Observable<TaskDetail> {
    return this.http.post<TaskDetail>(this.url, request);
  }

  update(id: number, request: UpdateTaskRequest): Observable<TaskDetail> {
    return this.http.put<TaskDetail>(`${this.url}/${id}`, request);
  }

  assign(id: number, request: AssignTaskRequest): Observable<TaskDetail> {
    return this.http.post<TaskDetail>(`${this.url}/${id}/assign`, request);
  }

  changeStatus(id: number, request: ChangeTaskStatusRequest): Observable<TaskDetail> {
    return this.http.post<TaskDetail>(`${this.url}/${id}/status`, request);
  }

  archive(id: number): Observable<void> {
    return this.http.post<void>(`${this.url}/${id}/archive`, {});
  }

  restore(id: number): Observable<void> {
    return this.http.post<void>(`${this.url}/${id}/restore`, {});
  }

  addNote(id: number, request: AddTaskNoteRequest): Observable<TaskNote> {
    return this.http.post<TaskNote>(`${this.url}/${id}/notes`, request);
  }
}