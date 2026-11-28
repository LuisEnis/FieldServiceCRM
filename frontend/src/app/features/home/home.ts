import { JsonPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { Observable } from 'rxjs';
import { DashboardApi } from '../../core/api/dashboard.api';
import { AuthService } from '../../core/auth/auth.service';

// TEMPORARY: shows the raw dashboard data to prove the API calls work.
// Replaced by the real manager and worker dashboards in the next steps.
@Component({
  selector: 'app-home',
  imports: [MatButtonModule, JsonPipe],
  templateUrl: './home.html',
  styleUrl: './home.scss'
})
export class Home {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(DashboardApi);

  protected readonly data = signal<unknown>(null);
  protected readonly error = signal<string | null>(null);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.error.set(null);

    const request: Observable<unknown> = this.auth.isManager()
      ? this.api.getManager()
      : this.api.getWorker();

    request.subscribe({
      next: result => this.data.set(result),
      error: (error: HttpErrorResponse) =>
        this.error.set(`${error.status}: ${error.error?.message ?? error.message}`)
    });
  }
}