import { Routes } from '@angular/router';

/** Mounted at /admin by app.routes.ts behind the authenticated + adminOnly guards. */
export const adminRoutes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'employees' },
  { path: 'employees', loadComponent: () => import('./employees').then((m) => m.Employees) },
  { path: 'projects', loadComponent: () => import('./projects').then((m) => m.Projects) },
  { path: 'assignments', loadComponent: () => import('./assignments').then((m) => m.Assignments) },
];
