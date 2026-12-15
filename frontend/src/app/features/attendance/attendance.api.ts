import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { detail } from '../../core/auth';

export type AttendanceStatus = 'Pending' | 'Approved' | 'Rejected';
export type Period = 'day' | 'week' | 'month';

export interface AttendanceEntry {
  id: string;
  employeeId: string;
  projectCode: string;
  date: string;
  hours: number;
  status: AttendanceStatus;
  autoApproved: boolean;
  reviewedBy: string | null;
  reviewedAt: string | null;
  reviewComment: string | null;
  createdAt: string;
  updatedAt: string | null;
}
export interface SaveAttendance {
  projectCode: string;
  date: string;
  hours: number;
}
export interface EmployeeHours {
  employeeId: string;
  totalHours: number;
  approvedHours: number;
}
export interface ProjectAttendance {
  projectCode: string;
  period: Period;
  from: string;
  to: string;
  entries: AttendanceEntry[];
  totals: EmployeeHours[];
  totalHours: number;
  approvedHours: number;
}
export interface ProjectOption {
  code: string;
  name: string;
}
interface EmployeeRow {
  id: string;
  employeeCode: string;
  firstName: string;
  lastName: string;
}

const base = '/api/attendance';

/** Calls the Attendance API (and the Projects/Employees reads the attendance pages need). */
@Injectable({ providedIn: 'root' })
export class AttendanceApi {
  private readonly http = inject(HttpClient);

  mine(from: string, to: string) {
    const params = new HttpParams().set('from', from).set('to', to);
    return firstValueFrom(this.http.get<AttendanceEntry[]>(`${base}/mine`, { params }));
  }
  create(body: SaveAttendance) {
    return firstValueFrom(this.http.post<AttendanceEntry>(base, body));
  }
  update(id: string, body: SaveAttendance) {
    return firstValueFrom(this.http.put<AttendanceEntry>(`${base}/${id}`, body));
  }
  remove(id: string) {
    return firstValueFrom(this.http.delete<void>(`${base}/${id}`));
  }
  pending() {
    return firstValueFrom(this.http.get<AttendanceEntry[]>(`${base}/pending`));
  }
  approve(id: string, comment: string) {
    return firstValueFrom(
      this.http.post<AttendanceEntry>(`${base}/${id}/approve`, { comment: comment || null }),
    );
  }
  reject(id: string, comment: string) {
    return firstValueFrom(this.http.post<AttendanceEntry>(`${base}/${id}/reject`, { comment }));
  }
  project(code: string, period: Period, date: string) {
    const params = new HttpParams().set('period', period).set('date', date);
    return firstValueFrom(
      this.http.get<ProjectAttendance>(`${base}/projects/${encodeURIComponent(code)}`, { params }),
    );
  }
  /** Projects the employee is assigned to (attendance on these is auto-approved unless on leave). */
  async assignments(employeeId: string): Promise<ProjectOption[]> {
    const params = new HttpParams().set('employeeId', employeeId);
    const rows = await firstValueFrom(
      this.http.get<{ projectCode: string; projectName: string }[]>('/api/projects/assignments', {
        params,
      }),
    );
    return rows.map((r) => ({ code: r.projectCode, name: r.projectName }));
  }
  projects() {
    return firstValueFrom(this.http.get<ProjectOption[]>('/api/projects'));
  }
  /** Employee display names by id ("Code · First Last"). */
  async employeeNames(): Promise<Map<string, string>> {
    const rows = await firstValueFrom(this.http.get<EmployeeRow[]>('/api/employees'));
    return new Map(rows.map((e) => [e.id, `${e.firstName} ${e.lastName} (${e.employeeCode})`]));
  }
}

/** busy/error state shared by the attendance pages; errors show the ProblemDetails detail inline. */
export abstract class AttendancePage {
  protected readonly api = inject(AttendanceApi);
  readonly busy = signal(false);
  readonly error = signal('');
  protected async run(action: () => Promise<void>) {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    try {
      await action();
    } catch (e) {
      this.error.set(detail(e));
    } finally {
      this.busy.set(false);
    }
  }
}

const pad = (n: number) => String(n).padStart(2, '0');
/** yyyy-MM-dd in local time (toISOString would shift to UTC). */
export function isoDate(d: Date) {
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}
export function parseDate(value: string) {
  const [y, m, d] = value.split('-').map(Number);
  return new Date(y, m - 1, d);
}
export function today() {
  return isoDate(new Date());
}
/** The day, ISO week (Monday to Sunday) or calendar month containing `date`, as the API computes it. */
export function periodRange(period: Period, date: string) {
  const d = parseDate(date);
  if (period === 'week') {
    const monday = new Date(d.getFullYear(), d.getMonth(), d.getDate() - ((d.getDay() + 6) % 7));
    const sunday = new Date(monday.getFullYear(), monday.getMonth(), monday.getDate() + 6);
    return { from: isoDate(monday), to: isoDate(sunday) };
  }
  if (period === 'month') {
    return {
      from: isoDate(new Date(d.getFullYear(), d.getMonth(), 1)),
      to: isoDate(new Date(d.getFullYear(), d.getMonth() + 1, 0)),
    };
  }
  return { from: date, to: date };
}
/** Moves `date` by `steps` days, weeks or months. */
export function shiftDate(period: Period, date: string, steps: number) {
  const d = parseDate(date);
  if (period === 'month') return isoDate(new Date(d.getFullYear(), d.getMonth() + steps, 1));
  return isoDate(
    new Date(d.getFullYear(), d.getMonth(), d.getDate() + steps * (period === 'week' ? 7 : 1)),
  );
}
export function sumHours(rows: { hours: number }[]) {
  return Math.round(rows.reduce((total, r) => total + r.hours, 0) * 100) / 100;
}
