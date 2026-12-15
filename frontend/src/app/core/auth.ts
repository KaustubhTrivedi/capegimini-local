import { HttpClient, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { computed, effect, inject, Injectable, signal, untracked } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, firstValueFrom, tap, throwError } from 'rxjs';

export type Role = 'Admin' | 'Manager' | 'Employee';
export interface User {
  id: string;
  userName: string;
  email: string;
  role: Role;
  employeeId: string | null;
}
interface Session {
  accessToken: string;
  expiresAt: string;
  user: User;
}
const key = 'alms.session';
function restore(): Session | null {
  try {
    const value = JSON.parse(localStorage.getItem(key) ?? 'null');
    if (value?.accessToken && value.user && Date.parse(value.expiresAt) > Date.now()) return value;
  } catch {
    /* Discard malformed storage. */
  }
  localStorage.removeItem(key);
  return null;
}

@Injectable({ providedIn: 'root' })
export class Auth {
  private readonly session = signal<Session | null>(restore());
  readonly user = computed(() => this.session()?.user);
  readonly token = computed(() => this.session()?.accessToken);
  readonly admin = computed(() => this.user()?.role === 'Admin');
  /** The signed-in user's employee id (also in the token's employeeId claim), or null. */
  readonly employeeId = computed(() => this.user()?.employeeId ?? null);
  /** True when the user has at least one direct report. Loaded after login and on page refresh. */
  readonly isManager = signal(false);
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private managerCheck?: { employeeId: string | null; result: Promise<boolean> };
  constructor() {
    // An effect, not a direct call: the request goes through the auth interceptor, which injects Auth.
    effect(() => {
      this.employeeId();
      untracked(() => void this.managerStatus());
    });
  }
  /** Resolves isManager for the current user, calling GET /api/employees/{id}/reports once per user. */
  managerStatus(): Promise<boolean> {
    const employeeId = this.valid() ? this.employeeId() : null;
    if (this.managerCheck?.employeeId !== employeeId) {
      this.isManager.set(false);
      this.managerCheck = { employeeId, result: this.fetchManagerStatus(employeeId) };
    }
    return this.managerCheck.result;
  }
  private async fetchManagerStatus(employeeId: string | null) {
    if (!employeeId) return false;
    const reports = await firstValueFrom(
      this.http.get<unknown[]>(`/api/employees/${employeeId}/reports`, {
        headers: { 'X-Skip-Error-Page': '1' },
      }),
    ).catch(() => [] as unknown[]);
    const manager = reports.length > 0;
    if (this.managerCheck?.employeeId === employeeId) this.isManager.set(manager);
    return manager;
  }
  valid() {
    return Date.parse(this.session()?.expiresAt ?? '') > Date.now();
  }
  login(credentials: { userName: string; password: string }) {
    return this.http.post<Session>('/api/auth/login', credentials).pipe(
      tap((session) => {
        localStorage.setItem(key, JSON.stringify(session));
        this.session.set(session);
      }),
    );
  }
  logout() {
    localStorage.removeItem(key);
    this.session.set(null);
    void this.router.navigateByUrl('/login');
  }
}
export const authenticated: CanActivateFn = () =>
  inject(Auth).valid() || inject(Router).parseUrl('/login');
export const adminOnly: CanActivateFn = () => inject(Auth).admin() || inject(Router).parseUrl('/');
/** Allows only the given roles, e.g. `canActivate: [hasRole('Manager', 'Admin')]`. */
export const hasRole =
  (...roles: Role[]): CanActivateFn =>
  () => {
    const role = inject(Auth).user()?.role;
    return (!!role && roles.includes(role)) || inject(Router).parseUrl('/');
  };
/** Allows only users with direct reports (waits for the reports check after a page refresh). */
export const managerOnly: CanActivateFn = async () => {
  const auth = inject(Auth);
  const home = inject(Router).parseUrl('/');
  return (await auth.managerStatus()) || home;
};
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  if (!req.url.startsWith('/api/') || req.url === '/api/auth/login') return next(req);
  const auth = inject(Auth);
  const token = auth.token();
  return next(token ? req.clone({ setHeaders: { Authorization: 'Bearer ' + token } }) : req).pipe(
    catchError((err: HttpErrorResponse) => {
      if (err.status === 401 && token === auth.token()) auth.logout();
      return throwError(() => err);
    }),
  );
};
export function detail(err: unknown): string {
  return err instanceof HttpErrorResponse
    ? (err.error?.detail ?? err.error?.title ?? 'Request failed. Please try again.')
    : 'Request failed.';
}
