import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', loadComponent: () => import('./pages/status/status').then((m) => m.StatusPage) },
  { path: 'error', loadComponent: () => import('./pages/error/error').then((m) => m.ErrorPage) },
  { path: '**', redirectTo: '' },
];
