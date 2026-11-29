import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { DashboardApi } from '../../../core/api/dashboard.api';
import { toErrorMessage } from '../../../core/api/api-error';
import { ManagerDashboard as ManagerDashboardData } from '../../../core/models/dashboard.models';
import { TaskList } from '../../../shared/task-list/task-list';

@Component({
  selector: 'app-manager-dashboard',
  imports: [DatePipe, MatCardModule, MatButtonModule, MatIconModule, MatProgressBarModule, TaskList],
  templateUrl: './manager-dashboard.html',
  styleUrl: './manager-dashboard.scss'
})
export class ManagerDashboard {
  private readonly api = inject(DashboardApi);

  protected readonly data = signal<ManagerDashboardData | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.error.set(null);

    this.api.getManager().subscribe({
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