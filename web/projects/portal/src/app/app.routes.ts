import { Routes } from '@angular/router';
import { setupGuard, signedInGuard, signedOutGuard, siteAdminGuard } from './core/auth/guards';

/** The portal's routes. Pages are lazy-loaded; guards send people to setup or sign-in as needed. */
export const routes: Routes = [
  { path: 'setup', canActivate: [setupGuard], loadComponent: () => import('./features/setup/setup.page').then((m) => m.SetupPage) },
  { path: 'sign-in', canActivate: [signedOutGuard], loadComponent: () => import('./features/sign-in/sign-in.page').then((m) => m.SignInPage) },
  {
    path: 'admin/email',
    canActivate: [signedInGuard, siteAdminGuard],
    loadComponent: () => import('./features/admin/email-settings.page').then((m) => m.EmailSettingsPage),
  },
  { path: '', pathMatch: 'full', canActivate: [signedInGuard], loadComponent: () => import('./features/home/home.page').then((m) => m.HomePage) },
  { path: '**', redirectTo: '' },
];
