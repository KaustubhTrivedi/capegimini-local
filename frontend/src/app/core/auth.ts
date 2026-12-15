import { HttpClient, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, tap, throwError } from 'rxjs';

export interface User {
  id: string;
  userName: string;
  email: string;
  role: 'Admin' | 'Manager' | 'Employee';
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
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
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
