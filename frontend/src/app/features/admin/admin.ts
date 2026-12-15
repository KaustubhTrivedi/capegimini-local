import { HttpClient } from '@angular/common/http';
import { inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { detail } from '../../core/auth';

export interface Employee {
  id: string;
  employeeCode: string;
  firstName: string;
  lastName: string;
  email: string;
  grade: string;
  managerId: string | null;
}
export interface Project {
  id: string;
  code: string;
  name: string;
  startDate: string;
}
export interface Assignment {
  employeeId: string;
  projectId: string;
}
export const employees = '/api/employees',
  projects = '/api/projects',
  users = '/api/auth/users';

export abstract class AdminPage {
  protected http = inject(HttpClient);
  busy = signal(false);
  error = signal('');
  protected get<T>(url: string) {
    return firstValueFrom(this.http.get<T[]>(url));
  }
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
