import { Routes } from '@angular/router';
import { ComingSoon } from '../../shared/coming-soon';

/**
 * Mounted at /attendance by app.routes.ts (lazy, signed-in users only).
 * Replace the placeholder with the attendance pages; use hasRole(...) or managerOnly from core/auth for guards.
 */
export const attendanceRoutes: Routes = [
  { path: '', component: ComingSoon, data: { title: 'Attendance' } },
];
