import { Routes } from '@angular/router';
import { authGuard, dashboardGuard, guestGuard, roleGuard } from './core/auth/auth.guards';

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
        canActivate: [dashboardGuard],
        loadComponent: () =>
          import('./features/dashboard/dashboard-page/dashboard-page').then(m => m.DashboardPage)
      },
      {
        path: 'tasks',
        title: 'Tasks - Field Service',
        canActivate: [roleGuard('Manager', 'Coordinator', 'Worker')],
        loadComponent: () => import('./features/tasks/tasks-page/tasks-page').then(m => m.TasksPage)
      },
      {
        path: 'tasks/:id',
        title: 'Task - Field Service',
        canActivate: [roleGuard('Manager', 'Coordinator', 'Worker')],
        loadComponent: () =>
          import('./features/tasks/task-details-page/task-details-page').then(m => m.TaskDetailsPage)
      },
      {
        path: 'account',
        title: 'Account - Field Service',
        loadComponent: () =>
          import('./features/account/account-page/account-page').then(m => m.AccountPage)
      },
      {
        path: 'customers',
        title: 'Customers - Field Service',
        canActivate: [roleGuard('Manager', 'Coordinator')],
        loadComponent: () =>
          import('./features/customers/customers-page/customers-page').then(m => m.CustomersPage)
      },
      {
        path: 'team',
        title: 'Team - Field Service',
        canActivate: [roleGuard('Manager', 'Coordinator')],
        loadComponent: () =>
          import('./features/workers/workers-page/workers-page').then(m => m.WorkersPage)
      },
      {
        path: 'admin/companies',
        title: 'Companies - Field Service',
        canActivate: [roleGuard('Admin')],
        loadComponent: () =>
          import('./features/admin/companies-page/companies-page').then(m => m.CompaniesPage)
      },
      {
        path: 'admin/companies/:id',
        title: 'Company - Field Service',
        canActivate: [roleGuard('Admin')],
        loadComponent: () =>
          import('./features/admin/company-details-page/company-details-page').then(
            m => m.CompanyDetailsPage
          )
      },
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' }
    ]
  },
  { path: '**', redirectTo: 'dashboard' }
];