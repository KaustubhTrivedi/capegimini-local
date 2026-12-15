import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MyLeaves } from './my-leaves';

const balance = {
  employeeId: 'e1',
  year: 2026,
  available: 2.5,
  pendingDays: 1,
  requestable: 1.5,
  creditedThisYear: 2.5,
  takenThisYear: 0,
};
const pending = {
  id: 'r1',
  employeeId: 'e1',
  employeeName: null,
  leaveType: 'Casual',
  startDate: '2026-12-21',
  endDate: '2026-12-21',
  days: 1,
  reason: 'Dentist',
  status: 'Pending',
  reviewedBy: null,
  reviewedAt: null,
  reviewComment: null,
  createdAt: '',
  updatedAt: '',
};

describe('MyLeaves', () => {
  function setup(employeeId: string | null) {
    localStorage.setItem(
      'alms.session',
      JSON.stringify({
        accessToken: 'token',
        expiresAt: new Date(Date.now() + 3600000).toISOString(),
        user: { userName: 'u', role: 'Employee', employeeId },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(MyLeaves);
    // Auth checks manager status for signed-in employees.
    const flushReports = () =>
      http.match((r) => r.url.endsWith('/reports')).forEach((r) => r.flush([]));
    void fixture.whenStable().then(flushReports);
    return {
      http,
      fixture,
      page: fixture.componentInstance,
      el: fixture.nativeElement as HTMLElement,
    };
  }
  afterEach(() => localStorage.clear());

  it('shows the balance and requests, counts working days live and shows server errors inline', async () => {
    const { http, fixture, page, el } = setup('e1');
    http.expectOne('/api/leaves/mine').flush([pending]);
    http.expectOne('/api/leaves/balance').flush(balance);
    await fixture.whenStable();
    expect(el.textContent).toContain('2.5days available');
    expect(el.textContent).toContain('1.5days you can request');
    expect(el.querySelector('app-leave-status')?.textContent).toBe('Pending');

    page.form.patchValue({ startDate: '2026-12-11' });
    page.startChanged();
    expect(page.form.controls.endDate.value).toBe('2026-12-11');
    page.form.patchValue({ endDate: '2026-12-14' });
    await fixture.whenStable();
    expect(page.days()).toBe(2);
    expect(el.querySelector('.hint')?.textContent).toContain('2 working days');
    expect(el.querySelector('.hint')?.textContent).toContain('more than the 1.5 days');

    const saving = page.save();
    const post = http.expectOne({ method: 'POST', url: '/api/leaves' });
    expect(post.request.body).toEqual({
      leaveType: 'Casual',
      startDate: '2026-12-11',
      endDate: '2026-12-14',
      reason: '',
    });
    post.flush(
      { status: 400, detail: 'Not enough leave balance: you can request up to 1.5 days.' },
      { status: 400, statusText: 'Bad Request' },
    );
    await saving;
    await fixture.whenStable();
    http.match((r) => r.url.endsWith('/reports')).forEach((r) => r.flush([]));
    expect(el.querySelector('[role=alert]')?.textContent).toContain('Not enough leave balance');
    http.verify();
  });

  it('edits and cancels a pending request', async () => {
    const { http, fixture, page } = setup('e1');
    const reload = (rows: unknown[]) => {
      http.expectOne('/api/leaves/mine').flush(rows);
      http.expectOne('/api/leaves/balance').flush(balance);
    };
    reload([pending]);
    await fixture.whenStable();

    page.edit(page.rows()[0]);
    expect(page.allowance()).toBe(2.5); // its own day is not counted against it
    page.form.patchValue({ leaveType: 'Sick' });
    const saving = page.save();
    const put = http.expectOne({ method: 'PUT', url: '/api/leaves/r1' });
    expect(put.request.body.leaveType).toBe('Sick');
    put.flush({ ...pending, leaveType: 'Sick' });
    await new Promise((r) => setTimeout(r));
    reload([{ ...pending, leaveType: 'Sick' }]);
    await saving;
    expect(page.selected()).toBeNull();

    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(true);
    const cancelling = page.cancel(page.rows()[0]);
    expect(confirm).toHaveBeenCalledWith('Cancel your sick leave from 2026-12-21 to 2026-12-21?');
    http.expectOne({ method: 'DELETE', url: '/api/leaves/r1' }).flush(null);
    await new Promise((r) => setTimeout(r));
    reload([{ ...pending, status: 'Cancelled' }]);
    await cancelling;
    expect(page.rows()[0].status).toBe('Cancelled');
    confirm.mockRestore();
  });

  it('explains when the login has no employee', async () => {
    const { http, fixture, el } = setup(null);
    await fixture.whenStable();
    expect(el.textContent).toContain('not linked to an employee');
    http.verify();
  });
});
