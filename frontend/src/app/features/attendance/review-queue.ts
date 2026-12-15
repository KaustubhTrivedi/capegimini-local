import { Component, input, signal } from '@angular/core';
import { AttendanceEntry, AttendancePage } from './attendance.api';
import { attendanceStyles } from './attendance.styles';

/**
 * Pending attendance with approve/reject. Route data `scope` is 'manager' (/attendance/approvals: the
 * caller's direct reports) or 'admin' (/attendance/pending: everyone). The API applies the same scope.
 */
@Component({
  styles: attendanceStyles,
  template: `<h1>
      {{ scope() === 'admin' ? 'Pending attendance requests' : 'Attendance approvals' }}
    </h1>
    <p class="muted">
      {{
        scope() === 'admin'
          ? 'Every pending entry. Approve or reject; a rejection needs a reason.'
          : 'Pending entries of your direct reports. A rejection needs a reason.'
      }}
    </p>
    @if (error()) {
      <p role="alert">{{ error() }}</p>
    }
    <div class="table">
      <table>
        <thead>
          <tr>
            <th>Employee</th>
            <th>Date</th>
            <th>Project</th>
            <th class="num">Hours</th>
            <th>Comment</th>
            <th>Actions</th>
          </tr>
        </thead>
        <tbody>
          @for (row of rows(); track row.id) {
            <tr>
              <td>{{ names().get(row.employeeId) ?? row.employeeId }}</td>
              <td>{{ row.date }}</td>
              <td>{{ row.projectCode }}</td>
              <td class="num">{{ row.hours }}</td>
              <td>
                <input
                  [attr.aria-label]="'Comment for ' + row.projectCode + ' on ' + row.date"
                  maxlength="500"
                  [value]="comments[row.id] ?? ''"
                  (input)="comments[row.id] = $any($event.target).value"
                />
              </td>
              <td>
                <button class="primary" [disabled]="busy()" (click)="approve(row)">Approve</button
                ><button class="danger" [disabled]="busy()" (click)="reject(row)">Reject</button>
              </td>
            </tr>
          } @empty {
            <tr>
              <td colspan="6">{{ busy() ? 'Loading…' : 'Nothing is waiting for review.' }}</td>
            </tr>
          }
        </tbody>
      </table>
    </div>`,
})
export class ReviewQueue extends AttendancePage {
  readonly scope = input<'manager' | 'admin'>('manager');
  readonly rows = signal<AttendanceEntry[]>([]);
  readonly names = signal(new Map<string, string>());
  comments: Record<string, string> = {};

  constructor() {
    super();
    void this.run(async () => {
      const [rows, names] = await Promise.all([this.api.pending(), this.api.employeeNames()]);
      this.rows.set(rows);
      this.names.set(names);
    });
  }

  approve(row: AttendanceEntry) {
    return this.review(row, () => this.api.approve(row.id, this.comment(row)));
  }
  reject(row: AttendanceEntry) {
    if (!this.comment(row)) {
      this.error.set('Add a comment explaining the rejection.');
      return;
    }
    return this.review(row, () => this.api.reject(row.id, this.comment(row)));
  }
  private comment(row: AttendanceEntry) {
    return (this.comments[row.id] ?? '').trim();
  }
  private review(row: AttendanceEntry, call: () => Promise<unknown>) {
    return this.run(async () => {
      await call();
      delete this.comments[row.id];
      this.rows.update((rows) => rows.filter((r) => r.id !== row.id));
    });
  }
}
