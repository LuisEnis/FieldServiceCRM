import { Component, inject } from '@angular/core';
import { AuthService } from '../../../core/auth/auth.service';
import { ManagerDashboard } from '../manager-dashboard/manager-dashboard';
import { WorkerDashboard } from '../worker-dashboard/worker-dashboard';

// One address (/dashboard), two different screens: the role decides which one is shown.
@Component({
  selector: 'app-dashboard-page',
  imports: [ManagerDashboard, WorkerDashboard],
  template: `
    @if (auth.canManageWork()) {
      <app-manager-dashboard />
    } @else {
      <app-worker-dashboard />
    }
  `
})
export class DashboardPage {
  protected readonly auth = inject(AuthService);
}