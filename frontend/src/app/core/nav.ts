import type { Role } from './auth';

/**
 * One link in the top navigation. Each feature exports its own list from `<feature>.nav.ts`;
 * `app.nav.ts` combines them and the shell shows the items the signed-in user may see.
 */
export interface NavItem {
  label: string;
  /** Absolute router path, e.g. `/leaves/approvals`. */
  path: string;
  /** Show only to these roles. Omit to show to every signed-in user. */
  roles?: Role[];
  /** Show only to users with at least one direct report (Auth.isManager). */
  managerOnly?: boolean;
}

export function visibleNav(items: readonly NavItem[], role: Role | undefined, isManager: boolean) {
  if (!role) return [];
  return items.filter(
    (item) => (!item.roles || item.roles.includes(role)) && (!item.managerOnly || isManager),
  );
}
