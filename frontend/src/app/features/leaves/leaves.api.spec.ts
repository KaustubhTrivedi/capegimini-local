import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { LeavesApi, workingDays } from './leaves.api';
import { visibleTabs } from './leaves.nav';

describe('workingDays', () => {
  it('counts Monday to Friday, both ends included', () => {
    expect(workingDays('2026-12-07', '2026-12-07')).toBe(1);
    expect(workingDays('2026-12-07', '2026-12-13')).toBe(5);
    expect(workingDays('2026-12-11', '2026-12-14')).toBe(2);
    expect(workingDays('2026-12-12', '2026-12-13')).toBe(0);
    expect(workingDays('2026-12-01', '2026-12-31')).toBe(23);
    expect(workingDays('2026-01-01', '2026-12-31')).toBe(261);
  });
  it('is 0 for missing or reversed dates', () => {
    expect(workingDays('', '2026-12-07')).toBe(0);
    expect(workingDays('2026-12-08', '2026-12-07')).toBe(0);
  });
});

describe('visibleTabs', () => {
  const labels = (...args: Parameters<typeof visibleTabs>) =>
    visibleTabs(...args).map((t) => t.label);
  it('shows each tab to the users it is for', () => {
    expect(labels(undefined, true, true)).toEqual([]);
    expect(labels('Employee', false, true)).toEqual(['My leaves']);
    expect(labels('Employee', true, true)).toEqual(['My leaves', 'Approvals', 'Leave report']);
    expect(labels('Admin', false, false)).toEqual(['All pending', 'Leave report']);
    expect(labels('Admin', true, true)).toEqual([
      'My leaves',
      'Approvals',
      'All pending',
      'Leave report',
    ]);
  });
});

describe('LeavesApi', () => {
  let api: LeavesApi;
  let http: HttpTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(LeavesApi);
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => http.verify());

  it('calls the leaves endpoints', async () => {
    const body = {
      leaveType: 'Sick' as const,
      startDate: '2026-12-14',
      endDate: '2026-12-15',
      reason: '',
    };
    const created = api.create(body);
    const post = http.expectOne({ method: 'POST', url: '/api/leaves' });
    expect(post.request.body).toEqual(body);
    post.flush({ id: '1' });
    expect(await created).toEqual({ id: '1' });

    void api.update('1', body);
    expect(http.expectOne({ method: 'PUT', url: '/api/leaves/1' }).request.body).toEqual(body);
    void api.cancel('1');
    http.expectOne({ method: 'DELETE', url: '/api/leaves/1' });
    void api.mine();
    http.expectOne('/api/leaves/mine');
    void api.balance();
    http.expectOne('/api/leaves/balance');
    void api.pending();
    http.expectOne('/api/leaves/pending');
    void api.approve('1', '');
    expect(http.expectOne({ method: 'POST', url: '/api/leaves/1/approve' }).request.body).toEqual({
      comment: null,
    });
    void api.reject('1', 'Busy');
    expect(http.expectOne('/api/leaves/1/reject').request.body).toEqual({ comment: 'Busy' });
  });

  it('asks for a summary by month or by range', () => {
    void api.summary('e1', { year: 2026, month: 12 });
    http.expectOne('/api/leaves/summary?employeeId=e1&year=2026&month=12');
    void api.summary('e1', { from: '2026-12-01', to: '2026-12-10' });
    http.expectOne('/api/leaves/summary?employeeId=e1&from=2026-12-01&to=2026-12-10');
  });

  it('lists everyone or the reports of a manager', () => {
    void api.employees();
    http.expectOne('/api/employees');
    void api.employees('m1');
    http.expectOne('/api/employees/m1/reports');
  });
});
