import { Routes } from '@angular/router';
import { ComingSoon } from '../../shared/coming-soon';

/**
 * Mounted at /leaves by app.routes.ts (lazy, signed-in users only).
 * Replace the placeholder with the leaves pages; use hasRole(...) or managerOnly from core/auth for guards.
 */
export const leavesRoutes: Routes = [
  { path: '', component: ComingSoon, data: { title: 'Leaves' } },
];
