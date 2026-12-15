import { NavItem } from '../../core/nav';

/**
 * Top navigation links for Attendance. A single entry: the pages inside (My attendance, Approvals,
 * Pending requests, Project attendance) are tabs in AttendanceShell, shown by role and manager status.
 */
export const attendanceNav: NavItem[] = [{ label: 'Attendance', path: '/attendance' }];
