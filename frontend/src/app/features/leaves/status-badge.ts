import { Component, input } from '@angular/core';

/** Coloured pill for a leave status. */
@Component({
  selector: 'app-leave-status',
  template: `<span class="badge" [class]="status().toLowerCase()">{{ status() }}</span>`,
  styles: `
    .badge {
      display: inline-block;
      padding: 0.15rem 0.6rem;
      border-radius: 999px;
      font-size: 0.8rem;
      font-weight: 600;
      background: #eef1f5;
      color: #46536a;
    }
    .pending {
      background: #fff4d6;
      color: #7a5600;
    }
    .approved {
      background: #dff3e4;
      color: #1d6b35;
    }
    .rejected {
      background: #fbe3e4;
      color: #a12027;
    }
  `,
})
export class LeaveStatusBadge {
  readonly status = input.required<string>();
}
