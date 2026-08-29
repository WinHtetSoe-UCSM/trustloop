import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

export const adminGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (!auth.isAuthenticated()) {
    return router.createUrlTree(['/login'], { queryParams: { returnUrl: '/admin' } });
  }

  const roles = auth.currentUser()?.roles ?? [];
  if (roles.includes('Admin')) {
    return true;
  }

  // User may still be loading — try roles from token payload as fallback is not available;
  // require Admin role on the current user object.
  return router.createUrlTree(['/']);
};
