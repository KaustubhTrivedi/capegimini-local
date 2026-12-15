import { DatePipe } from '@angular/common';
import { Component, input, signal } from '@angular/core';
import { LeaveRequest, LeavesPage } from './leaves.api';

/**
 * Pending requests to approve or reject. The server decides the scope: everything for an Admin,
 * the direct reports' requests for a manager. Used by /leaves/approvals and /leaves/pending.
 */
@Component({
  imports: [DatePipe],
  template: `<h1>{{ title() }}</h1>
    <p class="hint">{{ description() }}</p>
    @if (error()) {
      <p role="alert">{{ error() }}</p>
    }
    @if (message()) {
      <p role="status">{{ message() }}</p>
    }
    <div class="table">
      <table>
        <thead>
          <tr>
            <th>Employee</th>
            <th>Type</th>
            <th>From</th>
            <th>To</th>
            <th>Days</th>
            <th>Reason</th>
            <th>Comment</th>
            <th>Actions</th>
          </tr>
        </thead>
        <tbody>
          @for (row of rows(); track row.id) {
            <tr>
              <td>{{ row.employeeName ?? row.employeeId }}</td>
              <td>{{ row.leaveType }}</td>
              <td>{{ row.startDate | date: 'd MMM y' }}</td>
              <td>{{ row.endDate | date: 'd MMM y' }}</td>
              <td>{{ row.days }}</td>
              <td>{{ row.reason || '—' }}</td>
              <td>
                <input
                  #comment
                  maxlength="500"
                  placeholder="Required to reject"
                  [attr.aria-label]="'Comment for ' + (row.employeeName ?? 'request')"
                  [disabled]="busy()"
                />
              </td>
              <td>
                <button class="primary" [disabled]="busy()" (click)="approve(row, comment.value)">
                  Approve</button
                ><button class="danger" [disabled]="busy()" (click)="reject(row, comment.value)">
                  Reject
                </button>
              </td>
            </tr>
          } @empty {
            <tr>
              <td colspan="8">{{ busy() ? 'Loading…' : 'No pending leave requests.' }}</td>
            </tr>
          }
        </tbody>
      </table>
    </div>`,
  styleUrl: './leaves.scss',
})
export class ReviewQueue extends LeavesPage {
  // Bound from route data (withComponentInputBinding sets inputs missing from the data to undefined).
  readonly title = input<string | undefined>('Approvals');
  readonly description = input<string | undefined>('');
  rows = signal<LeaveRequest[]>([]);
  message = signal('');

  constructor() {
    super();
    void this.run(() => this.load());
  }
  private async load() {
    this.rows.set(await this.api.pending());
  }
  approve(row: LeaveRequest, comment: string) {
    return this.review(row, () => this.api.approve(row.id, comment.trim()), 'approved');
  }
  reject(row: LeaveRequest, comment: string) {
    if (!comment.trim()) {
      this.error.set('Enter a comment to reject a leave request.');
      return;
    }
    return this.review(row, () => this.api.reject(row.id, comment.trim()), 'rejected');
  }
  private review(row: LeaveRequest, action: () => Promise<unknown>, verb: string) {
    this.message.set('');
    return this.run(async () => {
      await action();
      this.message.set(`Leave of ${row.employeeName ?? 'the employee'} ${verb}.`);
      await this.load();
    });
  }
}
