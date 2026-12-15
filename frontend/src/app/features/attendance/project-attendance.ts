import { Component, computed, signal } from '@angular/core';
import {
  AttendancePage,
  Period,
  ProjectAttendance,
  ProjectOption,
  shiftDate,
  today,
} from './attendance.api';
import { attendanceStyles } from './attendance.styles';

/** Attendance on one project for a day, ISO week or month. Admin: everyone; manager: direct reports. */
@Component({
  styles: attendanceStyles,
  template: `<h1>Project attendance</h1>
    <section class="panel toolbar">
      <label
        >Project
        <select
          [disabled]="busy()"
          [value]="code()"
          (change)="set('code', $any($event.target).value)"
        >
          <option value="">Choose a project</option>
          @for (p of projects(); track p.code) {
            <option [value]="p.code">{{ p.code }} · {{ p.name }}</option>
          }
        </select>
      </label>
      <label
        >Period
        <select
          [disabled]="busy()"
          [value]="period()"
          (change)="set('period', $any($event.target).value)"
        >
          <option value="day">Day</option>
          <option value="week">Week</option>
          <option value="month">Month</option>
        </select>
      </label>
      <label
        >Date<input
          type="date"
          [disabled]="busy()"
          [value]="date()"
          (change)="set('date', $any($event.target).value)"
      /></label>
      <div>
        <button
          type="button"
          [disabled]="busy() || !ready()"
          (click)="move(-1)"
          aria-label="Previous"
        >
          ‹</button
        ><button type="button" [disabled]="busy() || !ready()" (click)="move(1)" aria-label="Next">
          ›
        </button>
      </div>
    </section>
    @if (error()) {
      <p role="alert">{{ error() }}</p>
    }
    @if (report(); as r) {
      <p class="muted">
        {{ r.projectCode }}, {{ r.from }}{{ r.from === r.to ? '' : ' to ' + r.to }}. Totals count
        pending and approved hours; rejected entries are listed only.
      </p>
      <h2>Totals by employee</h2>
      <div class="table">
        <table>
          <thead>
            <tr>
              <th>Employee</th>
              <th class="num">Hours</th>
              <th class="num">Approved</th>
            </tr>
          </thead>
          <tbody>
            @for (t of r.totals; track t.employeeId) {
              <tr>
                <td>{{ name(t.employeeId) }}</td>
                <td class="num">{{ t.totalHours }}</td>
                <td class="num">{{ t.approvedHours }}</td>
              </tr>
            } @empty {
              <tr>
                <td colspan="3">No attendance on this project in this period.</td>
              </tr>
            }
          </tbody>
          @if (r.totals.length) {
            <tfoot>
              <tr>
                <td>All employees</td>
                <td class="num">{{ r.totalHours }}</td>
                <td class="num">{{ r.approvedHours }}</td>
              </tr>
            </tfoot>
          }
        </table>
      </div>
      @if (r.entries.length) {
        <h2>Entries</h2>
        <div class="table">
          <table>
            <thead>
              <tr>
                <th>Date</th>
                <th>Employee</th>
                <th class="num">Hours</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              @for (e of r.entries; track e.id) {
                <tr>
                  <td>{{ e.date }}</td>
                  <td>{{ name(e.employeeId) }}</td>
                  <td class="num">{{ e.hours }}</td>
                  <td>
                    <span class="badge" [class]="e.status">{{ e.status }}</span>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    } @else if (busy()) {
      <p>Loading…</p>
    }`,
})
export class ProjectAttendancePage extends AttendancePage {
  readonly projects = signal<ProjectOption[]>([]);
  readonly names = signal(new Map<string, string>());
  readonly code = signal('');
  readonly period = signal<Period>('week');
  readonly date = signal(today());
  readonly report = signal<ProjectAttendance | null>(null);
  readonly ready = computed(() => !!this.code() && !!this.date());

  constructor() {
    super();
    void this.run(async () => {
      const [projects, names] = await Promise.all([this.api.projects(), this.api.employeeNames()]);
      this.projects.set(projects);
      this.names.set(names);
    });
  }

  name(id: string) {
    return this.names().get(id) ?? id;
  }
  set(field: 'code' | 'period' | 'date', value: string) {
    if (field === 'code') this.code.set(value);
    else if (field === 'period') this.period.set(value as Period);
    else this.date.set(value);
    return this.load();
  }
  move(steps: number) {
    this.date.set(shiftDate(this.period(), this.date(), steps));
    return this.load();
  }
  load() {
    this.report.set(null);
    if (!this.ready()) return;
    return this.run(async () => {
      this.report.set(await this.api.project(this.code(), this.period(), this.date()));
    });
  }
}
