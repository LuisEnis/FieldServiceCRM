import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { UserRole } from '../models/auth.models';
import { AuthService } from './auth.service';

// Only logged-in users get in. Everyone else goes to the login page,
// and we remember where they wanted to go.
export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return auth.isLoggedIn()
    ? true
    : router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
};

// The login page is only for people who are not logged in yet.
export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return auth.isLoggedIn() ? router.createUrlTree(['/dashboard']) : true;
};

// Usage: roleGuard('Manager'). Lets in users who have at least one of the given roles.
export function roleGuard(...allowedRoles: UserRole[]): CanActivateFn {
  return () => {
    const auth = inject(AuthService);
    const router = inject(Router);

    return allowedRoles.some(role => auth.hasRole(role))
      ? true
      : router.createUrlTree(['/dashboard']);
  };
}

// The admin has no dashboard of their own: they start at the companies list.
export const dashboardGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return auth.hasRole('Admin') ? router.createUrlTree(['/admin/companies']) : true;
};