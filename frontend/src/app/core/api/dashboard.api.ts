import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ManagerDashboard, WorkerDashboard } from '../models/dashboard.models';

@Injectable({ providedIn: 'root' })
export class DashboardApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/dashboard`;

  getManager(): Observable<ManagerDashboard> {
    return this.http.get<ManagerDashboard>(`${this.url}/manager`);
  }

  getWorker(): Observable<WorkerDashboard> {
    return this.http.get<WorkerDashboard>(`${this.url}/worker`);
  }
}