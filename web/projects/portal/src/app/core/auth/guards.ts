import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionService } from './session.service';

/**
 * Route guards. Each waits for the session to be loaded, then lets the navigation through or redirects:
 * first-run setup wins over everything while it is open.
 */

/**
 * Pages for signed-in people: redirects to `/setup` while setup is open, otherwise to `/sign-in` with a `returnUrl`,
 * so a scanned link (for example connecting a display) opens again after signing in.
 */
export const signedInGuard: CanActivateFn = async (_route, state) => {
  const session = inject(SessionService);
  const router = inject(Router);
  await session.ensureLoaded();
  if (session.options()?.setupOpen) return router.parseUrl('/setup');
  if (session.signedIn()) return true;
  return router.createUrlTree(['/sign-in'], state.url && state.url !== '/' ? { queryParams: { returnUrl: state.url } } : {});
};

/** The sign-in page: redirects to `/setup` while setup is open, and home when already signed in. */
export const signedOutGuard: CanActivateFn = async () => {
  const session = inject(SessionService);
  const router = inject(Router);
  await session.ensureLoaded();
  if (session.options()?.setupOpen) return router.parseUrl('/setup');
  return session.signedIn() ? router.parseUrl('/') : true;
};

/** The setup page: only while setup is open; afterwards it sends people to sign-in. */
export const setupGuard: CanActivateFn = async () => {
  const session = inject(SessionService);
  const router = inject(Router);
  await session.ensureLoaded();
  return session.options()?.setupOpen ? true : router.parseUrl('/sign-in');
};

/** NestSlate Admin: the site administrator only (the API also requires a passkey session). */
export const siteAdminGuard: CanActivateFn = async () => {
  const session = inject(SessionService);
  const router = inject(Router);
  await session.ensureLoaded();
  return session.isSiteAdmin() ? true : router.parseUrl('/');
};
