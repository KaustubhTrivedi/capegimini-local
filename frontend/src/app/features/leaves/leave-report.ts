import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Auth } from '../../core/auth';
import { EmployeeOption, LeaveSummary, LeavesPage, SummaryPeriod } from './leaves.api';

const today = new Date();
const iso = (d: Date) => d.toISOString().slice(0, 10);

/** Approved leave taken by one employee in a month of a year or between two dates. */
@Component({
  imports: [ReactiveFormsModule, DatePipe],
  template: `<h1>Leave report</h1>
    <form [formGroup]="form" (ngSubmit)="show()">
      <fieldset [disabled]="busy()">
        <label
          >Employee<select formControlName="employeeId">
            <option value="">Choose an employee</option>
            @for (person of people(); track person.id) {
              <option [value]="person.id">
                {{ person.firstName }} {{ person.lastName }} · {{ person.employeeCode }}
              </option>
            }
          </select></label
        >
        <label
          >Period<select formControlName="mode">
            <option value="month">Month and year</option>
            <option value="range">Between dates</option>
          </select></label
        >
        @if (form.controls.mode.value === 'month') {
          <label
            >Month<select formControlName="month">
              @for (name of months; track $index) {
                <option [value]="$index + 1">{{ name }}</option>
              }
            </select></label
          >
          <label>Year<input type="number" formControlName="year" min="2000" max="2100" /></label>
        } @else {
          <label>From<input type="date" formControlName="from" /></label>
          <label
            >To<input type="date" formControlName="to" [min]="form.controls.from.value"
          /></label>
        }
      </fieldset>
      @if (error()) {
        <p role="alert">{{ error() }}</p>
      }
      <button class="primary" [disabled]="busy()">Show leave taken</button>
    </form>
    @if (summary(); as s) {
      <h2>
        {{ s.employeeName ?? 'Employee' }}: {{ s.from | date: 'd MMM y' }} to
        {{ s.to | date: 'd MMM y' }}
      </h2>
      <div class="table">
        <table>
          <thead>
            <tr>
              <th>Type</th>
              <th>From</th>
              <th>To</th>
              <th>Days in period</th>
              <th>Reason</th>
              <th>Approved by</th>
            </tr>
          </thead>
          <tbody>
            @for (row of s.leaves; track row.id) {
              <tr>
                <td>{{ row.leaveType }}</td>
                <td>{{ row.startDate | date: 'd MMM y' }}</td>
                <td>{{ row.endDate | date: 'd MMM y' }}</td>
                <td>
                  {{ row.daysInRange }}
                  @if (row.daysInRange !== row.days) {
                    <span class="muted">of {{ row.days }}</span>
                  }
                </td>
                <td>{{ row.reason || '—' }}</td>
                <td>{{ row.reviewedBy ?? '—' }}</td>
              </tr>
            } @empty {
              <tr>
                <td colspan="6">No approved leave in this period.</td>
              </tr>
            }
          </tbody>
          <tfoot>
            <tr class="total">
              <td colspan="3">Total working days taken</td>
              <td colspan="3">{{ s.totalDays }}{{ breakdown() }}</td>
            </tr>
          </tfoot>
        </table>
      </div>
    }`,
  styleUrl: './leaves.scss',
})
export class LeaveReport extends LeavesPage {
  readonly months = Array.from({ length: 12 }, (_, i) =>
    new Date(2000, i, 1).toLocaleString('en', { month: 'long' }),
  );
  private auth = inject(Auth);
  people = signal<EmployeeOption[]>([]);
  summary = signal<LeaveSummary | null>(null);
  breakdown = computed(() => {
    const parts = Object.entries(this.summary()?.daysByType ?? {});
    return parts.length > 1 ? ' (' + parts.map(([t, d]) => `${t} ${d}`).join(', ') + ')' : '';
  });
  form = inject(FormBuilder).nonNullable.group({
    employeeId: '',
    mode: 'month' as 'month' | 'range',
    month: today.getMonth() + 1,
    year: today.getFullYear(),
    from: iso(new Date(today.getFullYear(), today.getMonth(), 1)),
    to: iso(today),
  });

  constructor() {
    super();
    void this.run(async () => {
      // Admins pick from everyone; managers from their direct reports.
      const managerId = this.auth.admin() ? undefined : (this.auth.employeeId() ?? undefined);
      const people = await this.api.employees(managerId);
      this.people.set([...people].sort((a, b) => a.firstName.localeCompare(b.firstName)));
    });
  }
  show() {
    return this.run(async () => {
      const { employeeId, mode, month, year, from, to } = this.form.getRawValue();
      if (!employeeId) {
        this.error.set('Choose an employee.');
        return;
      }
      const period: SummaryPeriod =
        mode === 'month' ? { year: Number(year), month: Number(month) } : { from, to };
      this.summary.set(await this.api.summary(employeeId, period));
    });
  }
}
