import { Routes } from '@angular/router';
import { setupGuard, signedInGuard, signedOutGuard, siteAdminGuard } from './core/auth/guards';

/** The portal's routes. Pages are lazy-loaded; guards send people to setup or sign-in as needed. */
export const routes: Routes = [
  { path: 'setup', canActivate: [setupGuard], loadComponent: () => import('./features/setup/setup.page').then((m) => m.SetupPage) },
  { path: 'sign-in', canActivate: [signedOutGuard], loadComponent: () => import('./features/sign-in/sign-in.page').then((m) => m.SignInPage) },
  { path: 'invite/:token', loadComponent: () => import('./features/invite/invite.page').then((m) => m.InvitePage) },
  { path: 'connect', canActivate: [signedInGuard], loadComponent: () => import('./features/connect/connect.page').then((m) => m.ConnectPage) },
  {
    path: 'connect/:code',
    canActivate: [signedInGuard],
    loadComponent: () => import('./features/connect/connect.page').then((m) => m.ConnectPage),
  },
  {
    path: 'families/:familyId/dashboards/:dashboardId',
    canActivate: [signedInGuard],
    loadComponent: () => import('./features/studio/studio.page').then((m) => m.StudioPage),
  },
  {
    path: 'families/:id',
    canActivate: [signedInGuard],
    loadComponent: () => import('./features/families/family.page').then((m) => m.FamilyPage),
  },
  {
    path: 'admin/family-admins',
    canActivate: [signedInGuard, siteAdminGuard],
    loadComponent: () => import('./features/admin/family-admins.page').then((m) => m.FamilyAdminsPage),
  },
  { path: 'admin', pathMatch: 'full', redirectTo: 'admin/overview' },
  {
    path: 'admin/overview',
    canActivate: [signedInGuard, siteAdminGuard],
    loadComponent: () => import('./features/admin/system-overview.page').then((m) => m.SystemOverviewPage),
  },
  {
    path: 'admin/email',
    canActivate: [signedInGuard, siteAdminGuard],
    loadComponent: () => import('./features/admin/email-settings.page').then((m) => m.EmailSettingsPage),
  },
  {
    path: 'admin/sources',
    canActivate: [signedInGuard, siteAdminGuard],
    loadComponent: () => import('./features/admin/source-settings.page').then((m) => m.SourceSettingsPage),
  },
  { path: '', pathMatch: 'full', canActivate: [signedInGuard], loadComponent: () => import('./features/home/home.page').then((m) => m.HomePage) },
  { path: '**', redirectTo: '' },
];
