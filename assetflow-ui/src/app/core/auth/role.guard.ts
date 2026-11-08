import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

import { Role } from '../api/types';
import { AuthService } from './auth.service';

/**
 * Builds a route guard that requires one of the supplied roles.
 *
 * A user passes when they hold any of the listed roles exactly, or
 * when they are an Admin — Admin outranks every other role. Anyone
 * else is redirected to the dashboard with a `denied` marker so the
 * shell can explain why the navigation was refused.
 */
export const roleGuard =
  (roles: readonly Role[]): CanActivateFn =>
  (_route, _state) => {
    const auth = inject(AuthService);
    const router = inject(Router);

    const user = auth.currentUser();
    const allowed = user?.roles.includes('Admin') ?? false;
    const matches = user?.roles.some((role) => roles.includes(role)) ?? false;

    return allowed || matches
      ? true
      : router.createUrlTree(['/dashboard'], { queryParams: { denied: 'true' } });
  };