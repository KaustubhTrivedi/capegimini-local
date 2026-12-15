import { NavItem } from '../../core/nav';

export const adminNav: NavItem[] = [
  { label: 'Employees', path: '/admin/employees', roles: ['Admin'] },
  { label: 'Projects', path: '/admin/projects', roles: ['Admin'] },
  { label: 'Assignments', path: '/admin/assignments', roles: ['Admin'] },
];
