import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { App } from '../app';
import { routes } from '../app.routes';
import { ComingSoon } from '../shared/coming-soon';
import { authInterceptor } from './auth';
import { NavItem, visibleNav } from './nav';

const items: NavItem[] = [
  { label: 'Everyone', path: '/a' },
  { label: 'Admins', path: '/b', roles: ['Admin'] },
  { label: 'Managers', path: '/c', managerOnly: true },
];
const labels = (list: readonly NavItem[]) => list.map((i) => i.label);

describe('visibleNav', () => {
  it('filters by role and manager status', () => {
    expect(labels(visibleNav(items, undefined, true))).toEqual([]);
    expect(labels(visibleNav(items, 'Employee', false))).toEqual(['Everyone']);
    expect(labels(visibleNav(items, 'Employee', true))).toEqual(['Everyone', 'Managers']);
    expect(labels(visibleNav(items, 'Admin', false))).toEqual(['Everyone', 'Admins']);
  });
});

describe('App shell navigation', () => {
  function signIn(role: string, employeeId: string | null) {
    localStorage.setItem(
      'alms.session',
      JSON.stringify({
        accessToken: 'example',
        expiresAt: new Date(Date.now() + 3600000).toISOString(),
        user: { userName: 'u', role, employeeId },
      }),
    );
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes, withComponentInputBinding()),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
  }
  const links = (el: HTMLElement) =>
    Array.from(el.querySelectorAll('nav a')).map((a) => a.textContent?.trim());
  afterEach(() => localStorage.clear());

  it('shows Attendance and Leaves to an employee, but not admin pages', async () => {
    signIn('Employee', 'e1');
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    TestBed.inject(HttpTestingController).expectOne('/api/employees/e1/reports').flush([]);
    await fixture.whenStable();
    expect(links(fixture.nativeElement)).toEqual(['Attendance', 'Leaves', 'Status']);
  });

  it('shows admin pages to an admin', async () => {
    signIn('Admin', null);
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    expect(links(fixture.nativeElement)).toEqual([
      'Employees',
      'Projects',
      'Assignments',
      'Attendance',
      'Leaves',
      'Status',
    ]);
  });

  it('opens the lazy placeholder pages', async () => {
    signIn('Employee', null);
    const harness = await RouterTestingHarness.create();
    for (const [url, title] of [
      ['/attendance', 'Attendance'],
      ['/leaves', 'Leaves'],
    ]) {
      await harness.navigateByUrl(url, ComingSoon);
      expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toBe(title);
    }
  });
});
