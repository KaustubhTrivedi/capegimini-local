import type { Role } from '../../core/auth';
import { NavItem } from '../../core/nav';

/** Top navigation link. The leaves pages are tabs inside /leaves (see leavesTabs). */
export const leavesNav: NavItem[] = [{ label: 'Leaves', path: '/leaves' }];

export interface LeavesTab {
  label: string;
  path: string;
  /** Needs a login linked to an employee (own requests and balance). */
  employee?: boolean;
  /** Admins see it. */
  admin?: boolean;
  /** Users with direct reports see it. */
  manager?: boolean;
}

/** Tabs of the leaves area. A tab with several flags shows when any of them applies. */
export const leavesTabs: LeavesTab[] = [
  { label: 'My leaves', path: '/leaves/mine', employee: true },
  { label: 'Approvals', path: '/leaves/approvals', manager: true },
  { label: 'All pending', path: '/leaves/pending', admin: true },
  { label: 'Leave report', path: '/leaves/report', admin: true, manager: true },
];

export function visibleTabs(
  role: Role | undefined,
  isManager: boolean,
  hasEmployee: boolean,
): LeavesTab[] {
  if (!role) return [];
  return leavesTabs.filter(
    (tab) =>
      (tab.employee && hasEmployee) ||
      (tab.admin && role === 'Admin') ||
      (tab.manager && isManager),
  );
}
