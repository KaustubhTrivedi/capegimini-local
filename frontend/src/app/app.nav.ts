import { NavItem } from './core/nav';
import { adminNav } from './features/admin/admin.nav';
import { attendanceNav } from './features/attendance/attendance.nav';
import { leavesNav } from './features/leaves/leaves.nav';

/** Every feature's nav items, in display order. Features edit their own *.nav.ts, not this file. */
export const navItems: readonly NavItem[] = [...adminNav, ...attendanceNav, ...leavesNav];
