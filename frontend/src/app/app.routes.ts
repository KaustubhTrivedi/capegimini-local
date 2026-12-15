import { inject } from '@angular/core';
import { Router, Routes } from '@angular/router';
import { Auth, authenticated, adminOnly } from './core/auth';

/**
 * Feature areas load lazily from features/<name>/<name>.routes.ts. Their nav links come from
 * features/<name>/<name>.nav.ts via app.nav.ts, so a feature never needs to edit this file.
 */
export const routes: Routes = [
  {
    path: 'login',
    canActivate: [() => !inject(Auth).valid() || inject(Router).parseUrl('/')],
    loadComponent: () => import('./pages/login').then((m) => m.Login),
  },
  {
    path: '',
    pathMatch: 'full',
    canActivate: [
      authenticated,
      () => !inject(Auth).admin() || inject(Router).parseUrl('/admin/employees'),
    ],
    loadComponent: () => import('./pages/login').then((m) => m.Home),
  },
  {
    path: 'admin',
    canActivate: [authenticated, adminOnly],
    loadChildren: () => import('./features/admin/admin.routes').then((m) => m.adminRoutes),
  },
  {
    path: 'attendance',
    canActivate: [authenticated],
    loadChildren: () =>
      import('./features/attendance/attendance.routes').then((m) => m.attendanceRoutes),
  },
  {
    path: 'leaves',
    canActivate: [authenticated],
    loadChildren: () => import('./features/leaves/leaves.routes').then((m) => m.leavesRoutes),
  },
  // Pre-feature URLs of the admin pages.
  { path: 'employees', redirectTo: 'admin/employees' },
  { path: 'projects', redirectTo: 'admin/projects' },
  { path: 'assignments', redirectTo: 'admin/assignments' },
  {
    path: 'status',
    loadComponent: () => import('./pages/status/status').then((m) => m.StatusPage),
  },
  { path: 'error', loadComponent: () => import('./pages/error/error').then((m) => m.ErrorPage) },
  { path: '**', redirectTo: '' },
];
