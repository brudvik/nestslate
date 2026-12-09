import { Routes } from '@angular/router';

/** NestSlate Display's routes: the locked screen until the display is paired. */
export const routes: Routes = [
  { path: '', loadComponent: () => import('./locked/locked.screen').then((m) => m.LockedScreen) },
  { path: '**', redirectTo: '' },
];
