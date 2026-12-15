import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { User } from '../../core/auth';
import { AdminPage, Assignment, Employee, employees, users, projects } from './admin';

/** Grades used for monthly leave credit. Grade stays a free string; older records keep their value. */
export const GRADES = ['G1', 'G2', 'G3', 'G4', 'G5'];

@Component({ imports: [ReactiveFormsModule], templateUrl: './employees.html' })
export class Employees extends AdminPage {
  rows = signal<Employee[]>([]);
  accounts = signal<User[]>([]);
  selected = signal<Employee | null>(null);
  warning = signal('');
  grades = computed(() => {
    const current = this.selected()?.grade;
    return current && !GRADES.includes(current) ? [...GRADES, current] : GRADES;
  });
  form = inject(FormBuilder).nonNullable.group({
    employeeCode: ['', Validators.required],
    firstName: ['', Validators.required],
    lastName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    grade: ['', Validators.required],
    managerId: '',
    userName: ['', Validators.required],
    role: 'Employee',
    password: '',
  });
  constructor() {
    super();
    void this.run(() => this.load());
  }
  private async load() {
    const [people, accounts] = await Promise.all([
      this.get<Employee>(employees),
      this.get<User>(users),
    ]);
    this.rows.set(people);
    this.accounts.set(accounts);
  }
  managerName(id: string | null) {
    const manager = id ? this.rows().find((r) => r.id === id) : undefined;
    return manager ? manager.firstName + ' ' + manager.lastName : '—';
  }
  account(id?: string) {
    return this.accounts().find((u) => u.employeeId === id);
  }
  edit(row: Employee | null) {
    this.selected.set(row);
    this.warning.set('');
    this.error.set('');
    this.form.reset();
    if (row) {
      const user = this.account(row.id);
      this.form.patchValue({
        ...row,
        managerId: row.managerId ?? '',
        userName: user?.userName ?? '',
        role: user?.role ?? 'Employee',
      });
    }
  }
  save() {
    return this.run(async () => {
      const { userName, password, role, managerId, ...fields } = this.form.getRawValue();
      const selected = this.selected(),
        account = this.account(selected?.id);
      if (this.form.invalid || (!account && !password.trim())) {
        this.error.set(
          'Complete all required fields and enter a valid email. New logins require a password.',
        );
        return;
      }
      const body = { ...fields, managerId: managerId || null };
      const person = await firstValueFrom(
        selected
          ? this.http.put<Employee>(employees + '/' + selected.id, body)
          : this.http.post<Employee>(employees, body),
      );
      this.selected.set(person);
      this.rows.update((rows) => [...rows.filter((r) => r.id !== person.id), person]);
      const login = {
        role,
        email: person.email,
        employeeId: person.id,
        password: password || undefined,
      };
      try {
        await firstValueFrom(
          account
            ? this.http.put(users + '/' + account.id, login)
            : this.http.post(users, { ...login, userName }),
        );
      } catch (e) {
        this.warning.set(
          'Employee saved. Login was not confirmed. Correct the details and save again.',
        );
        throw e;
      }
      this.edit(null);
      await this.load();
    });
  }
  remove(row: Employee) {
    if (!confirm('Delete ' + row.firstName + ' ' + row.lastName + ', their login and assignments?'))
      return;
    return this.run(async () => {
      const account = this.account(row.id);
      try {
        const links = await this.get<Assignment>(projects + '/assignments?employeeId=' + row.id);
        for (const link of links)
          await firstValueFrom(
            this.http.delete(projects + '/' + link.projectId + '/assignments/' + row.id),
          );
        if (account) await firstValueFrom(this.http.delete(users + '/' + account.id));
        await firstValueFrom(this.http.delete(employees + '/' + row.id));
        this.edit(null);
      } catch (e) {
        this.warning.set('Deletion incomplete. Check remaining records before retrying.');
        throw e;
      } finally {
        await this.load();
      }
    });
  }
}
