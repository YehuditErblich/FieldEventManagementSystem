import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { UserRole } from './auth.models';
import { AuthService } from './auth.service';

/**
 * Opens a page only for a signed-in user of the given role; anyone else goes to login or to their own home page.
 * Client-side convenience only: the Server enforces every permission on its own.
 */
export const roleGuard =
  (role: UserRole): CanActivateFn =>
  () => {
    const auth = inject(AuthService);
    const router = inject(Router);
    if (!auth.isLoggedIn()) {
      return router.createUrlTree(['/login']);
    }

    return auth.role() === role || router.createUrlTree([auth.homePath()]);
  };
