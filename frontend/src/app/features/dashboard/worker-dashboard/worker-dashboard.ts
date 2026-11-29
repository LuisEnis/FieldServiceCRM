import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { toErrorMessage } from '../../../core/api/api-error';
import { DashboardApi } from '../../../core/api/dashboard.api';
import { WorkerDashboard as WorkerDashboardData } from '../../../core/models/dashboard.models';
import { TaskList } from '../../../shared/task-list/task-list';

@Component({
  selector: 'app-worker-dashboard',
  imports: [DatePipe, MatCardModule, MatButtonModule, MatIconModule, MatProgressBarModule, TaskList],
  templateUrl: './worker-dashboard.html',
  styleUrl: './worker-dashboard.scss'
})
export class WorkerDashboard {
  private readonly api = inject(DashboardApi);

  protected readonly data = signal<WorkerDashboardData | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.error.set(null);

    this.api.getWorker().subscribe({
      next: result => {
        this.data.set(result);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.error.set(toErrorMessage(error));
        this.loading.set(false);
      }
    });
  }
}