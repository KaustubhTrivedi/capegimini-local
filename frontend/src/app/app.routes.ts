import { inject } from '@angular/core';
import { Router, Routes } from '@angular/router';
import { Auth, authenticated, adminOnly } from './core/auth';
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
      () => !inject(Auth).admin() || inject(Router).parseUrl('/employees'),
    ],
    loadComponent: () => import('./pages/login').then((m) => m.Home),
  },
  {
    path: 'employees',
    canActivate: [authenticated, adminOnly],
    loadComponent: () => import('./pages/employees').then((m) => m.Employees),
  },
  {
    path: 'projects',
    canActivate: [authenticated, adminOnly],
    loadComponent: () => import('./pages/projects').then((m) => m.Projects),
  },
  {
    path: 'assignments',
    canActivate: [authenticated, adminOnly],
    loadComponent: () => import('./pages/assignments').then((m) => m.Assignments),
  },
  {
    path: 'status',
    loadComponent: () => import('./pages/status/status').then((m) => m.StatusPage),
  },
  { path: 'error', loadComponent: () => import('./pages/error/error').then((m) => m.ErrorPage) },
  { path: '**', redirectTo: '' },
];
