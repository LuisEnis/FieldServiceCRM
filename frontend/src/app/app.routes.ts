import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './core/auth/auth.guards';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Sign in - Field Service',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/login/login').then(m => m.Login)
  },
  {
    // Everything inside the app lives under the shell (menu + top bar), and needs a logged-in user.
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./layout/shell/shell').then(m => m.Shell),
    children: [
      {
        path: 'dashboard',
        title: 'Dashboard - Field Service',
        loadComponent: () =>
          import('./features/dashboard/dashboard-page/dashboard-page').then(m => m.DashboardPage)
      },
      {
        path: 'tasks',
        title: 'Tasks - Field Service',
        data: { title: 'Tasks' },
        loadComponent: () => import('./shared/placeholder').then(m => m.Placeholder)
      },
      {
        path: 'customers',
        title: 'Customers - Field Service',
        canActivate: [roleGuard('Manager')],
        loadComponent: () =>
          import('./features/customers/customers-page/customers-page').then(m => m.CustomersPage)
      },
      {
        path: 'workers',
        title: 'Workers - Field Service',
        data: { title: 'Workers' },
        canActivate: [roleGuard('Manager')],
        loadComponent: () => import('./shared/placeholder').then(m => m.Placeholder)
      },
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' }
    ]
  },
  { path: '**', redirectTo: 'dashboard' }
];