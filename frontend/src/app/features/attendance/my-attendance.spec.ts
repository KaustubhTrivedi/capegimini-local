import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { periodRange, today } from './attendance.api';
import { MyAttendance } from './my-attendance';

const entry = {
  id: 'a1',
  employeeId: 'emp-1',
  projectCode: 'ALPHA',
  date: today(),
  hours: 8,
  status: 'Approved',
  autoApproved: true,
  reviewedBy: null,
  reviewedAt: null,
  reviewComment: null,
  createdAt: '2026-12-15T09:00:00Z',
  updatedAt: null,
};

describe('MyAttendance', () => {
  afterEach(() => {
    localStorage.clear();
    vi.restoreAllMocks();
  });

  async function setup() {
    localStorage.setItem(
      'alms.session',
      JSON.stringify({
        accessToken: 'token',
        expiresAt: new Date(Date.now() + 3600000).toISOString(),
        user: { id: 'u1', userName: 'ada', email: '', role: 'Employee', employeeId: 'emp-1' },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(MyAttendance);
    const week = periodRange('week', today());
    http
      .expectOne('/api/projects/assignments?employeeId=emp-1')
      .flush([
        { projectId: 'p1', projectCode: 'ALPHA', projectName: 'Alpha', employeeId: 'emp-1' },
      ]);
    http.expectOne('/api/projects').flush([
      { id: 'p1', code: 'ALPHA', name: 'Alpha' },
      { id: 'p2', code: 'BETA', name: 'Beta' },
    ]);
    http.expectOne(`/api/attendance/mine?from=${week.from}&to=${week.to}`).flush([entry]);
    await fixture.whenStable();
    // Auth's manager check (GET /api/employees/emp-1/reports) is not part of this page.
    http.match('/api/employees/emp-1/reports').forEach((r) => r.flush([]));
    return { http, fixture, page: fixture.componentInstance, week };
  }

  it('lists entries with status and splits assigned from other projects', async () => {
    const { fixture, page, http } = await setup();
    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Approved');
    expect(text).toContain('auto');
    expect(page.assigned().map((p) => p.code)).toEqual(['ALPHA']);
    expect(page.others().map((p) => p.code)).toEqual(['BETA']);
    http.verify();
  });

  it('logs hours, reloads, and shows the API detail inline when a save fails', async () => {
    const { fixture, page, http, week } = await setup();
    page.form.setValue({ projectCode: 'BETA', date: today(), hours: 20 });

    let saving = page.save();
    const failed = http.expectOne({ method: 'POST', url: '/api/attendance' });
    expect(failed.request.body).toEqual({ projectCode: 'BETA', date: today(), hours: 20 });
    failed.flush(
      { detail: 'A day cannot exceed 24 hours.' },
      { status: 400, statusText: 'Bad Request' },
    );
    await saving;
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('[role=alert]').textContent).toContain(
      'A day cannot exceed 24 hours.',
    );

    page.form.patchValue({ hours: 2 });
    saving = page.save();
    http.expectOne({ method: 'POST', url: '/api/attendance' }).flush({ ...entry, id: 'a2' });
    await Promise.resolve();
    http.expectOne(`/api/attendance/mine?from=${week.from}&to=${week.to}`).flush([entry]);
    await saving;
    expect(page.error()).toBe('');
    expect(page.form.getRawValue().projectCode).toBe('');
    http.verify();
  });

  it('deletes only after confirmation', async () => {
    const { page, http, week } = await setup();
    vi.spyOn(window, 'confirm').mockReturnValueOnce(false).mockReturnValueOnce(true);
    const row = page.rows()[0];

    await page.remove(row);
    http.expectNone({ method: 'DELETE' });

    const removing = page.remove(row);
    http.expectOne({ method: 'DELETE', url: '/api/attendance/a1' }).flush(null);
    await Promise.resolve();
    http.expectOne(`/api/attendance/mine?from=${week.from}&to=${week.to}`).flush([]);
    await removing;
    expect(page.rows()).toEqual([]);
    http.verify();
  });
});
