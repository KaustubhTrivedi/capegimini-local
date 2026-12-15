import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Auth } from '../../core/auth';
import { visibleTabs } from './leaves.nav';

/** Frame of /leaves: tabs for the pages the user may open, then the page. */
@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  template: `<nav class="tabs" aria-label="Leaves">
      @for (tab of tabs(); track tab.path) {
        <a [routerLink]="tab.path" routerLinkActive="active" ariaCurrentWhenActive="page">{{
          tab.label
        }}</a>
      }
    </nav>
    <router-outlet />`,
  styles: `
    .tabs {
      display: flex;
      flex-wrap: wrap;
      gap: 0.25rem;
      margin-bottom: 1.5rem;
      border-bottom: 1px solid #dce3ed;
    }
    .tabs a {
      padding: 0.6rem 0.9rem;
      color: #0b3d91;
      font-weight: 600;
      text-decoration: none;
      border-bottom: 3px solid transparent;
    }
    .tabs a.active {
      border-bottom-color: #0b3d91;
      color: #16325a;
    }
  `,
})
export class LeavesShell {
  private auth = inject(Auth);
  tabs = computed(() =>
    visibleTabs(this.auth.user()?.role, this.auth.isManager(), !!this.auth.employeeId()),
  );
}
