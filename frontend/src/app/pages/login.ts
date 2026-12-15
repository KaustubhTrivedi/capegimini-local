import { Component, inject, signal } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { Auth, detail } from '../core/auth';

@Component({
  imports: [ReactiveFormsModule],
  template: ` <form class="login" [formGroup]="form" (ngSubmit)="submit()">
    <h1>Log in</h1>
    <label>Username<input autocomplete="username" formControlName="userName" /></label>
    <label
      >Password<input type="password" autocomplete="current-password" formControlName="password"
    /></label>
    @if (error()) {
      <p role="alert">{{ error() }}</p>
    }
    <button class="primary" [disabled]="busy() || form.invalid">
      {{ busy() ? 'Signing in…' : 'Log in' }}
    </button>
  </form>`,
})
export class Login {
  private auth = inject(Auth);
  private router = inject(Router);
  form = inject(FormBuilder).nonNullable.group({
    userName: ['', Validators.required],
    password: ['', Validators.required],
  });
  busy = signal(false);
  error = signal('');
  submit() {
    if (this.busy() || this.form.invalid) return;
    this.busy.set(true);
    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => void this.router.navigateByUrl('/'),
      error: (e) => {
        this.busy.set(false);
        this.error.set(detail(e));
      },
    });
  }
}
@Component({
  template:
    '<h1>Welcome, {{auth.user()?.userName}}</h1><p>Attendance tracking and leave requests are coming soon.</p>',
})
export class Home {
  readonly auth = inject(Auth);
}
