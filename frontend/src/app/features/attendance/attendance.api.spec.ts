import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AttendanceApi, periodRange, shiftDate, sumHours } from './attendance.api';

describe('attendance date helpers', () => {
  it('uses ISO weeks (Monday to Sunday) and calendar months like the API', () => {
    expect(periodRange('day', '2026-12-15')).toEqual({ from: '2026-12-15', to: '2026-12-15' });
    expect(periodRange('week', '2026-12-15')).toEqual({ from: '2026-12-14', to: '2026-12-20' });
    expect(periodRange('week', '2026-12-20')).toEqual({ from: '2026-12-14', to: '2026-12-20' });
    expect(periodRange('week', '2027-01-01')).toEqual({ from: '2026-12-28', to: '2027-01-03' });
    expect(periodRange('month', '2024-02-10')).toEqual({ from: '2024-02-01', to: '2024-02-29' });
  });

  it('moves by days, weeks and months', () => {
    expect(shiftDate('day', '2026-12-31', 1)).toBe('2027-01-01');
    expect(shiftDate('week', '2026-12-15', -1)).toBe('2026-12-08');
    expect(shiftDate('month', '2026-01-31', 1)).toBe('2026-02-01');
  });

  it('adds hours without floating point noise', () => {
    expect(sumHours([{ hours: 0.1 }, { hours: 0.2 }])).toBe(0.3);
  });
});

describe('AttendanceApi', () => {
  function setup() {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    return { api: TestBed.inject(AttendanceApi), http: TestBed.inject(HttpTestingController) };
  }

  it('sends the documented requests', async () => {
    const { api, http } = setup();

    const mine = api.mine('2026-12-14', '2026-12-20');
    http.expectOne('/api/attendance/mine?from=2026-12-14&to=2026-12-20').flush([]);
    expect(await mine).toEqual([]);

    const body = { projectCode: 'ALPHA', date: '2026-12-15', hours: 8 };
    void api.create(body);
    const create = http.expectOne({ method: 'POST', url: '/api/attendance' });
    expect(create.request.body).toEqual(body);
    create.flush({});

    void api.update('e1', body);
    http.expectOne({ method: 'PUT', url: '/api/attendance/e1' }).flush({});
    void api.remove('e1');
    http.expectOne({ method: 'DELETE', url: '/api/attendance/e1' }).flush(null);

    void api.approve('e1', '');
    expect(http.expectOne('/api/attendance/e1/approve').request.body).toEqual({ comment: null });
    void api.reject('e1', 'Wrong project');
    expect(http.expectOne('/api/attendance/e1/reject').request.body).toEqual({
      comment: 'Wrong project',
    });

    void api.project('A/B 1', 'month', '2026-12-15');
    http.expectOne('/api/attendance/projects/A%2FB%201?period=month&date=2026-12-15').flush({});
    http.verify();
  });

  it('maps assignments and employee names', async () => {
    const { api, http } = setup();
    const assignments = api.assignments('emp-1');
    http
      .expectOne('/api/projects/assignments?employeeId=emp-1')
      .flush([{ projectId: 'p', projectCode: 'ALPHA', projectName: 'Alpha', employeeId: 'emp-1' }]);
    expect(await assignments).toEqual([{ code: 'ALPHA', name: 'Alpha' }]);

    const names = api.employeeNames();
    http
      .expectOne('/api/employees')
      .flush([{ id: 'emp-1', employeeCode: 'E1', firstName: 'Ada', lastName: 'L' }]);
    expect((await names).get('emp-1')).toBe('Ada L (E1)');
  });
});
