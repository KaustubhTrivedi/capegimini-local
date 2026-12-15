import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../app.routes';
import { Auth, authInterceptor } from './auth';
import { Login, Home } from '../pages/login';
import { Employees } from '../features/admin/employees';

const session = {
  accessToken: 'example',
  expiresAt: new Date(Date.now() + 3600000).toISOString(),
  user: { userName: 'test', role: 'Admin' },
};
describe('Authentication and route guards', () => {
  let http: HttpTestingController;
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => {
    http.verify();
    localStorage.clear();
  });
  it('redirects guests to login, then opens the employee screen for admins', async () => {
    const harness = await RouterTestingHarness.create();
    const login = await harness.navigateByUrl('/', Login);
    login.form.setValue({ userName: 'test', password: 'example' });
    login.submit();
    const req = http.expectOne('/api/auth/login');
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush(session);
    await harness.fixture.whenStable();
    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(Employees);
    expect(TestBed.inject(Auth).user()?.userName).toBe('test');
    expect(JSON.parse(localStorage.getItem('alms.session')!).accessToken).toBe('example');
    for (const url of ['/api/employees', '/api/auth/users']) {
      const request = http.expectOne(url);
      expect(request.request.headers.get('Authorization')).toBe('Bearer example');
      request.flush([]);
    }
  });
  it('restores a non-admin session and blocks admin pages', async () => {
    localStorage.setItem(
      'alms.session',
      JSON.stringify({ ...session, user: { role: 'Employee' } }),
    );
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/projects', Home);
    expect(TestBed.inject(Router).url).toBe('/');
  });
  it('loads manager status for a login linked to an employee', async () => {
    localStorage.setItem(
      'alms.session',
      JSON.stringify({ ...session, user: { role: 'Employee', employeeId: 'e1' } }),
    );
    const auth = TestBed.inject(Auth);
    expect(auth.employeeId()).toBe('e1');
    TestBed.tick();
    const req = http.expectOne('/api/employees/e1/reports');
    expect(req.request.headers.get('Authorization')).toBe('Bearer example');
    req.flush([{ id: 'report' }]);
    expect(await auth.managerStatus()).toBe(true);
    expect(auth.isManager()).toBe(true);
  });
  it('discards an expired session', () => {
    localStorage.setItem('alms.session', JSON.stringify({ ...session, expiresAt: '2000-01-01' }));
    expect(TestBed.inject(Auth).token()).toBeUndefined();
  });
  it('clears the session and redirects on 401', async () => {
    localStorage.setItem('alms.session', JSON.stringify(session));
    const harness = await RouterTestingHarness.create();
    TestBed.inject(HttpClient)
      .get('/api/projects')
      .subscribe({ error: () => {} });
    http.expectOne('/api/projects').flush(null, { status: 401, statusText: 'Unauthorized' });
    await harness.fixture.whenStable();
    expect(TestBed.inject(Auth).user()).toBeUndefined();
    expect(localStorage.getItem('alms.session')).toBeNull();
    expect(TestBed.inject(Router).url).toBe('/login');
  });
});
