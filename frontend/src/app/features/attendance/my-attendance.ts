import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Auth } from '../../core/auth';
import {
  AttendanceEntry,
  AttendancePage,
  periodRange,
  ProjectOption,
  shiftDate,
  sumHours,
  today,
} from './attendance.api';
import { attendanceStyles } from './attendance.styles';

type View = 'week' | 'month';

@Component({
  imports: [ReactiveFormsModule],
  styles: attendanceStyles,
  template: `<h1>My attendance</h1>
    @if (!employeeId()) {
      <p class="panel">
        Your login is not linked to an employee, so you have no attendance to record. Ask an
        administrator to link it.
      </p>
    } @else {
      <form [formGroup]="form" (ngSubmit)="save()">
        <h2>{{ editing() ? 'Edit attendance' : 'Log attendance' }}</h2>
        <fieldset [disabled]="busy()">
          <label
            >Project
            <select formControlName="projectCode">
              <option value="">Choose a project</option>
              @if (assigned().length) {
                <optgroup label="My projects (auto-approved unless on leave)">
                  @for (p of assigned(); track p.code) {
                    <option [value]="p.code">{{ p.code }} · {{ p.name }}</option>
                  }
                </optgroup>
              }
              @if (others().length) {
                <optgroup label="Other projects (needs approval)">
                  @for (p of others(); track p.code) {
                    <option [value]="p.code">{{ p.code }} · {{ p.name }}</option>
                  }
                </optgroup>
              }
            </select>
          </label>
          <label>Date<input type="date" formControlName="date" /></label>
          <label
            >Hours<input type="number" formControlName="hours" min="0.25" max="24" step="0.25"
          /></label>
        </fieldset>
        @if (error()) {
          <p role="alert">{{ error() }}</p>
        }
        <button class="primary" [disabled]="busy() || form.invalid">
          {{ editing() ? 'Save changes' : 'Log hours' }}
        </button>
        @if (editing()) {
          <button type="button" [disabled]="busy()" (click)="edit(null)">Cancel</button>
        }
      </form>

      <section class="panel toolbar">
        <label
          >Show
          <select
            [disabled]="busy()"
            [value]="view()"
            (change)="setView($any($event.target).value)"
          >
            <option value="week">Week</option>
            <option value="month">Month</option>
          </select>
        </label>
        <div>
          <button type="button" [disabled]="busy()" (click)="move(-1)" aria-label="Previous">
            ‹</button
          ><button type="button" [disabled]="busy()" (click)="move(1)" aria-label="Next">›</button
          ><button type="button" [disabled]="busy()" (click)="setAnchor(todayValue)">Today</button>
        </div>
        <span class="muted">{{ range().from }} to {{ range().to }}</span>
      </section>

      <div class="table">
        <table>
          <thead>
            <tr>
              <th>Date</th>
              <th>Project</th>
              <th class="num">Hours</th>
              <th>Status</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            @for (row of rows(); track row.id) {
              <tr>
                <td>{{ row.date }}</td>
                <td>{{ row.projectCode }}</td>
                <td class="num">{{ row.hours }}</td>
                <td>
                  <span class="badge" [class]="row.status">{{ row.status }}</span>
                  @if (row.autoApproved) {
                    <span class="muted"> auto</span>
                  }
                  @if (row.reviewComment) {
                    <div class="muted">“{{ row.reviewComment }}”</div>
                  }
                </td>
                <td>
                  <button [disabled]="busy()" (click)="edit(row)">Edit</button
                  ><button class="danger" [disabled]="busy()" (click)="remove(row)">Delete</button>
                </td>
              </tr>
            } @empty {
              <tr>
                <td colspan="5">{{ busy() ? 'Loading…' : 'No attendance in this period.' }}</td>
              </tr>
            }
          </tbody>
          @if (rows().length) {
            <tfoot>
              <tr>
                <td colspan="2">Total</td>
                <td class="num">{{ total() }}</td>
                <td colspan="2"></td>
              </tr>
            </tfoot>
          }
        </table>
      </div>
    }`,
})
export class MyAttendance extends AttendancePage {
  readonly employeeId = inject(Auth).employeeId;
  readonly todayValue = today();
  readonly view = signal<View>('week');
  readonly anchor = signal(this.todayValue);
  readonly range = computed(() => periodRange(this.view(), this.anchor()));
  readonly rows = signal<AttendanceEntry[]>([]);
  readonly total = computed(() => sumHours(this.rows()));
  readonly editing = signal<AttendanceEntry | null>(null);
  readonly assigned = signal<ProjectOption[]>([]);
  private readonly allProjects = signal<ProjectOption[]>([]);
  readonly others = computed(() => {
    const mine = new Set(this.assigned().map((p) => p.code.toLowerCase()));
    return this.allProjects().filter((p) => !mine.has(p.code.toLowerCase()));
  });
  readonly form = inject(FormBuilder).nonNullable.group({
    projectCode: ['', Validators.required],
    date: [this.todayValue, Validators.required],
    hours: [8, [Validators.required, Validators.min(0.01), Validators.max(24)]],
  });

  constructor() {
    super();
    const employeeId = this.employeeId();
    if (employeeId)
      void this.run(async () => {
        const [assigned, all] = await Promise.all([
          this.api.assignments(employeeId),
          this.api.projects(),
          this.load(),
        ]);
        this.assigned.set(assigned);
        this.allProjects.set(all);
      });
  }

  private async load() {
    const { from, to } = this.range();
    this.rows.set(await this.api.mine(from, to));
  }
  setView(view: View) {
    this.view.set(view);
    return this.run(() => this.load());
  }
  setAnchor(date: string) {
    this.anchor.set(date);
    return this.run(() => this.load());
  }
  move(steps: number) {
    return this.setAnchor(shiftDate(this.view(), this.anchor(), steps));
  }
  edit(row: AttendanceEntry | null) {
    this.editing.set(row);
    this.error.set('');
    this.form.reset(
      row
        ? { projectCode: row.projectCode, date: row.date, hours: row.hours }
        : { projectCode: '', date: this.todayValue, hours: 8 },
    );
  }
  save() {
    return this.run(async () => {
      const body = this.form.getRawValue();
      const row = this.editing();
      if (row) await this.api.update(row.id, body);
      else await this.api.create(body);
      this.edit(null);
      await this.load();
    });
  }
  remove(row: AttendanceEntry) {
    if (!confirm(`Delete ${row.hours} h on ${row.projectCode} for ${row.date}?`)) return;
    return this.run(async () => {
      await this.api.remove(row.id);
      if (this.editing()?.id === row.id) this.edit(null);
      await this.load();
    });
  }
}
