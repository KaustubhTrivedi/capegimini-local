import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { map } from 'rxjs';
import { Auth } from '../../core/auth';
import {
  LEAVE_TYPES,
  LeaveBalance,
  LeaveRequest,
  LeavesPage,
  LeaveType,
  workingDays,
} from './leaves.api';
import { LeaveStatusBadge } from './status-badge';

/** The employee's balance, their requests, and the form to add or change a pending one. */
@Component({
  imports: [ReactiveFormsModule, DatePipe, DecimalPipe, LeaveStatusBadge],
  templateUrl: './my-leaves.html',
  styleUrl: './leaves.scss',
})
export class MyLeaves extends LeavesPage {
  readonly types = LEAVE_TYPES;
  readonly linked = !!inject(Auth).employeeId();
  rows = signal<LeaveRequest[]>([]);
  balance = signal<LeaveBalance | null>(null);
  selected = signal<LeaveRequest | null>(null);
  form = inject(FormBuilder).nonNullable.group({
    leaveType: ['Casual' as LeaveType, Validators.required],
    startDate: ['', Validators.required],
    endDate: ['', Validators.required],
    reason: ['', Validators.maxLength(500)],
  });
  protected value = toSignal(this.form.valueChanges.pipe(map(() => this.form.getRawValue())), {
    initialValue: this.form.getRawValue(),
  });
  /** Live count of working days in the chosen dates. */
  days = computed(() => workingDays(this.value().startDate, this.value().endDate));
  /** Days the request may use: requestable balance, plus its own days when editing. */
  allowance = computed(() => {
    const balance = this.balance();
    if (!balance) return null;
    return balance.requestable + (this.selected()?.days ?? 0);
  });

  constructor() {
    super();
    if (this.linked) void this.run(() => this.load());
  }
  private async load() {
    const [rows, balance] = await Promise.all([this.api.mine(), this.api.balance()]);
    this.rows.set(rows);
    this.balance.set(balance);
  }
  /** Keeps the end date on or after the start date. */
  startChanged() {
    const { startDate, endDate } = this.form.getRawValue();
    if (startDate && (!endDate || endDate < startDate))
      this.form.patchValue({ endDate: startDate });
  }
  edit(row: LeaveRequest | null) {
    this.selected.set(row);
    this.error.set('');
    this.form.reset(
      row
        ? {
            leaveType: row.leaveType,
            startDate: row.startDate,
            endDate: row.endDate,
            reason: row.reason,
          }
        : {},
    );
  }
  save() {
    return this.run(async () => {
      if (this.form.invalid) {
        this.error.set('Choose a leave type, a start date and an end date.');
        return;
      }
      const row = this.selected(),
        body = this.form.getRawValue();
      await (row ? this.api.update(row.id, body) : this.api.create(body));
      this.edit(null);
      await this.load();
    });
  }
  cancel(row: LeaveRequest) {
    if (
      !confirm(
        `Cancel your ${row.leaveType.toLowerCase()} leave from ${row.startDate} to ${row.endDate}?`,
      )
    )
      return;
    return this.run(async () => {
      await this.api.cancel(row.id);
      if (this.selected()?.id === row.id) this.edit(null);
      await this.load();
    });
  }
}
