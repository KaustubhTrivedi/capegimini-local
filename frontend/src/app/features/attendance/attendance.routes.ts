import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { adminOnly, Auth, managerOnly } from '../../core/auth';
import { AttendanceShell } from './attendance-shell';

/** Admins, and users with direct reports (waits for the reports check after a page refresh). */
const adminOrManager: CanActivateFn = async () => {
  const auth = inject(Auth);
  const home = inject(Router).parseUrl('/attendance');
  return auth.admin() || (await auth.managerStatus()) || home;
};

/** Mounted at /attendance by app.routes.ts (lazy, signed-in users only). */
export const attendanceRoutes: Routes = [
  {
    path: '',
    component: AttendanceShell,
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: () => {
          const auth = inject(Auth);
          return auth.admin() && !auth.employeeId() ? 'pending' : 'mine';
        },
      },
      {
        path: 'mine',
        title: 'My attendance',
        loadComponent: () => import('./my-attendance').then((m) => m.MyAttendance),
      },
      {
        path: 'approvals',
        title: 'Attendance approvals',
        canActivate: [managerOnly],
        data: { scope: 'manager' },
        loadComponent: () => import('./review-queue').then((m) => m.ReviewQueue),
      },
      {
        path: 'pending',
        title: 'Pending attendance',
        canActivate: [adminOnly],
        data: { scope: 'admin' },
        loadComponent: () => import('./review-queue').then((m) => m.ReviewQueue),
      },
      {
        path: 'projects',
        title: 'Project attendance',
        canActivate: [adminOrManager],
        loadComponent: () => import('./project-attendance').then((m) => m.ProjectAttendancePage),
      },
    ],
  },
];
