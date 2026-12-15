import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { detail } from '../../core/auth';

export const LEAVE_TYPES = ['Casual', 'Sick', 'Earned'] as const;
export type LeaveType = (typeof LEAVE_TYPES)[number];
export type LeaveStatus = 'Pending' | 'Approved' | 'Rejected' | 'Cancelled';

export interface LeaveRequest {
  id: string;
  employeeId: string;
  /** Filled in on the pending lists only. */
  employeeName: string | null;
  leaveType: LeaveType;
  startDate: string;
  endDate: string;
  days: number;
  reason: string;
  status: LeaveStatus;
  reviewedBy: string | null;
  reviewedAt: string | null;
  reviewComment: string | null;
  createdAt: string;
  updatedAt: string;
}
export interface LeaveBalance {
  employeeId: string;
  year: number;
  available: number;
  pendingDays: number;
  requestable: number;
  creditedThisYear: number;
  takenThisYear: number;
}
export interface SaveLeave {
  leaveType: LeaveType;
  startDate: string;
  endDate: string;
  reason: string;
}
export interface LeaveSummaryItem {
  id: string;
  leaveType: LeaveType;
  startDate: string;
  endDate: string;
  days: number;
  daysInRange: number;
  reason: string;
  reviewedBy: string | null;
  reviewedAt: string | null;
}
export interface LeaveSummary {
  employeeId: string;
  employeeName: string | null;
  from: string;
  to: string;
  totalDays: number;
  daysByType: Record<string, number>;
  leaves: LeaveSummaryItem[];
}
/** Either a month of a year, or a from/to date range (yyyy-MM-dd). */
export type SummaryPeriod = { year: number; month: number } | { from: string; to: string };
export interface EmployeeOption {
  id: string;
  employeeCode: string;
  firstName: string;
  lastName: string;
}

export const leavesUrl = '/api/leaves';

/** REST calls to the Leaves service. Errors are HttpErrorResponse with a ProblemDetails body. */
@Injectable({ providedIn: 'root' })
export class LeavesApi {
  private http = inject(HttpClient);

  mine() {
    return firstValueFrom(this.http.get<LeaveRequest[]>(`${leavesUrl}/mine`));
  }
  balance() {
    return firstValueFrom(this.http.get<LeaveBalance>(`${leavesUrl}/balance`));
  }
  create(body: SaveLeave) {
    return firstValueFrom(this.http.post<LeaveRequest>(leavesUrl, body));
  }
  update(id: string, body: SaveLeave) {
    return firstValueFrom(this.http.put<LeaveRequest>(`${leavesUrl}/${id}`, body));
  }
  cancel(id: string) {
    return firstValueFrom(this.http.delete<void>(`${leavesUrl}/${id}`));
  }
  pending() {
    return firstValueFrom(this.http.get<LeaveRequest[]>(`${leavesUrl}/pending`));
  }
  approve(id: string, comment: string) {
    return firstValueFrom(
      this.http.post<LeaveRequest>(`${leavesUrl}/${id}/approve`, { comment: comment || null }),
    );
  }
  reject(id: string, comment: string) {
    return firstValueFrom(
      this.http.post<LeaveRequest>(`${leavesUrl}/${id}/reject`, { comment: comment || null }),
    );
  }
  summary(employeeId: string, period: SummaryPeriod) {
    let params = new HttpParams().set('employeeId', employeeId);
    for (const [key, value] of Object.entries(period)) params = params.set(key, String(value));
    return firstValueFrom(this.http.get<LeaveSummary>(`${leavesUrl}/summary`, { params }));
  }
  /** Everyone (admins) or the direct reports of `managerId`. */
  employees(managerId?: string) {
    const url = managerId ? `/api/employees/${managerId}/reports` : '/api/employees';
    return firstValueFrom(this.http.get<EmployeeOption[]>(url));
  }
}

/** Working days (Monday to Friday) from start to end, both included; 0 when invalid. Mirrors the server. */
export function workingDays(start: string, end: string): number {
  const from = Date.parse(start + 'T00:00:00Z'),
    to = Date.parse(end + 'T00:00:00Z');
  if (isNaN(from) || isNaN(to) || to < from) return 0;
  const day = 86_400_000,
    total = Math.round((to - from) / day) + 1;
  let count = Math.floor(total / 7) * 5;
  for (let t = from + Math.floor(total / 7) * 7 * day; t <= to; t += day) {
    const weekday = new Date(t).getUTCDay();
    if (weekday !== 0 && weekday !== 6) count++;
  }
  return count;
}

/** Busy flag and inline error (ProblemDetails `detail`) shared by the leaves pages. */
export abstract class LeavesPage {
  protected api = inject(LeavesApi);
  busy = signal(false);
  error = signal('');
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
