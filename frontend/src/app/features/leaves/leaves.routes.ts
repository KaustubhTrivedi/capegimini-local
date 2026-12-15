import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { Auth, hasRole, managerOnly } from '../../core/auth';

/** Admins and users with direct reports. */
const adminOrManager: CanActivateFn = async () => {
  const auth = inject(Auth);
  const fallback = inject(Router).parseUrl('/leaves');
  return auth.admin() || (await auth.managerStatus()) || fallback;
};

/**
 * Mounted at /leaves by app.routes.ts (lazy, signed-in users only). The shell shows tabs from
 * leavesTabs (leaves.nav.ts) for the pages the user may open.
 */
export const leavesRoutes: Routes = [
  {
    path: '',
    loadComponent: () => import('./leaves').then((m) => m.LeavesShell),
    children: [
      {
        path: '',
        pathMatch: 'full',
        // Admins without an employee record have no own leave; start them on the pending list.
        redirectTo: () => {
          const auth = inject(Auth);
          return auth.admin() && !auth.employeeId() ? 'pending' : 'mine';
        },
      },
      { path: 'mine', loadComponent: () => import('./my-leaves').then((m) => m.MyLeaves) },
      {
        path: 'approvals',
        canActivate: [managerOnly],
        loadComponent: () => import('./review-queue').then((m) => m.ReviewQueue),
        data: { title: 'Approvals', description: 'Pending leave requests of your direct reports.' },
      },
      {
        path: 'pending',
        canActivate: [hasRole('Admin')],
        loadComponent: () => import('./review-queue').then((m) => m.ReviewQueue),
        data: {
          title: 'Pending leave requests',
          description: 'Every pending leave request. Approve or reject any but your own.',
        },
      },
      {
        path: 'report',
        canActivate: [adminOrManager],
        loadComponent: () => import('./leave-report').then((m) => m.LeaveReport),
      },
    ],
  },
];
