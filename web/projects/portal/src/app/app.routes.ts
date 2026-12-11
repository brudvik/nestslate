import { Routes } from '@angular/router';
import { setupGuard, signedInGuard, signedOutGuard, siteAdminGuard } from './core/auth/guards';

/**
 * The portal's routes. Pages are lazy-loaded; guards send people to setup or sign-in as needed. Every working page
 * sits in the {@link Shell} (side menu and work area); setup, sign-in, invitations and Studio, which needs the whole
 * window, stand alone.
 */
export const routes: Routes = [
  { path: 'setup', canActivate: [setupGuard], loadComponent: () => import('./features/setup/setup.page').then((m) => m.SetupPage) },
  { path: 'sign-in', canActivate: [signedOutGuard], loadComponent: () => import('./features/sign-in/sign-in.page').then((m) => m.SignInPage) },
  { path: 'invite/:token', loadComponent: () => import('./features/invite/invite.page').then((m) => m.InvitePage) },
  {
    path: 'families/:familyId/dashboards/:dashboardId',
    canActivate: [signedInGuard],
    loadComponent: () => import('./features/studio/studio.page').then((m) => m.StudioPage),
  },
  {
    path: '',
    canActivate: [signedInGuard],
    loadComponent: () => import('./shared/shell/shell').then((m) => m.Shell),
    children: [
      { path: '', pathMatch: 'full', loadComponent: () => import('./features/home/home.page').then((m) => m.HomePage) },
      { path: 'account', loadComponent: () => import('./features/home/account.page').then((m) => m.AccountPage) },
      { path: 'connect', loadComponent: () => import('./features/connect/connect.page').then((m) => m.ConnectPage) },
      { path: 'smarthome/homey/callback', loadComponent: () => import('./features/families/homey-callback.page').then((m) => m.HomeyCallbackPage) },
      { path: 'connect/:code', loadComponent: () => import('./features/connect/connect.page').then((m) => m.ConnectPage) },
      {
        path: 'families/new',
        data: { creating: true },
        loadComponent: () => import('./features/home/home.page').then((m) => m.HomePage),
      },
      {
        path: 'families/:id',
        loadComponent: () => import('./features/families/family.page').then((m) => m.FamilyPage),
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'boards' },
          { path: 'boards', loadComponent: () => import('./features/families/family-dashboards').then((m) => m.FamilyDashboards) },
          { path: 'screens', loadComponent: () => import('./features/families/family-devices').then((m) => m.FamilyDevices) },
          { path: 'messages', loadComponent: () => import('./features/families/family-messages').then((m) => m.FamilyMessages) },
          { path: 'lists', loadComponent: () => import('./features/families/family-lists').then((m) => m.FamilyLists) },
          { path: 'meals', loadComponent: () => import('./features/families/family-meals').then((m) => m.FamilyMeals) },
          { path: 'occasions', loadComponent: () => import('./features/families/family-occasions').then((m) => m.FamilyOccasions) },
          { path: 'photos', loadComponent: () => import('./features/families/family-photos').then((m) => m.FamilyPhotos) },
          { path: 'smarthome', loadComponent: () => import('./features/families/family-smart-home').then((m) => m.FamilySmartHome) },
          { path: 'sources', loadComponent: () => import('./features/families/family-sources').then((m) => m.FamilySources) },
          { path: 'members', loadComponent: () => import('./features/families/family-members').then((m) => m.FamilyMembers) },
        ],
      },
      {
        path: 'admin',
        canActivate: [siteAdminGuard],
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'overview' },
          { path: 'overview', loadComponent: () => import('./features/admin/system-overview.page').then((m) => m.SystemOverviewPage) },
          { path: 'family-admins', loadComponent: () => import('./features/admin/family-admins.page').then((m) => m.FamilyAdminsPage) },
          { path: 'email', loadComponent: () => import('./features/admin/email-settings.page').then((m) => m.EmailSettingsPage) },
          { path: 'sources', loadComponent: () => import('./features/admin/source-settings.page').then((m) => m.SourceSettingsPage) },
        ],
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
