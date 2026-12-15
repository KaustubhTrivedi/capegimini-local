import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Auth } from '../../core/auth';

/** One "Attendance" link in the top bar; the pages the user may open are tabs here. */
@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  styles: `
    .tabs {
      display: flex;
      flex-wrap: wrap;
      gap: 0.25rem;
      margin-bottom: 1.25rem;
      border-bottom: 1px solid #dce3ed;
    }
    .tabs a {
      padding: 0.5rem 0.9rem;
      color: #0b3d91;
      text-decoration: none;
      font-weight: 600;
      border-bottom: 3px solid transparent;
    }
    .tabs a.active {
      border-bottom-color: #0b3d91;
    }
  `,
  template: `<nav class="tabs" aria-label="Attendance pages">
      @for (tab of tabs(); track tab.path) {
        <a [routerLink]="tab.path" routerLinkActive="active">{{ tab.label }}</a>
      }
    </nav>
    <router-outlet />`,
})
export class AttendanceShell {
  private readonly auth = inject(Auth);
  readonly tabs = computed(() => {
    const admin = this.auth.admin();
    const manager = this.auth.isManager();
    return [
      {
        label: 'My attendance',
        path: '/attendance/mine',
        show: !!this.auth.employeeId() || !admin,
      },
      { label: 'Approvals', path: '/attendance/approvals', show: manager },
      { label: 'Pending requests', path: '/attendance/pending', show: admin },
      { label: 'Project attendance', path: '/attendance/projects', show: admin || manager },
    ].filter((t) => t.show);
  });
}
