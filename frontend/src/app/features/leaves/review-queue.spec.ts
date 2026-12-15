import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { leavesRoutes } from './leaves.routes';
import { ReviewQueue } from './review-queue';

const request = {
  id: 'r1',
  employeeId: 'e2',
  employeeName: 'Ravi Report',
  leaveType: 'Sick',
  startDate: '2026-12-16',
  endDate: '2026-12-16',
  days: 1,
  reason: 'Flu',
  status: 'Pending',
};

describe('ReviewQueue', () => {
  afterEach(() => localStorage.clear());

  it('shows the route title, needs a comment to reject and approves', async () => {
    localStorage.setItem(
      'alms.session',
      JSON.stringify({
        accessToken: 'token',
        expiresAt: new Date(Date.now() + 3600000).toISOString(),
        user: { userName: 'admin', role: 'Admin', employeeId: null },
      }),
    );
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'leaves', children: leavesRoutes }], withComponentInputBinding()),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    const http = TestBed.inject(HttpTestingController);
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/leaves/pending'); // inside the LeavesShell tabs
    http.expectOne('/api/leaves/pending').flush([request]);
    await harness.fixture.whenStable();
    const queue = harness.fixture.debugElement.query(By.directive(ReviewQueue));
    const page = queue.componentInstance as ReviewQueue;
    const el = queue.nativeElement as HTMLElement;
    expect(el.querySelector('h1')?.textContent).toBe('Pending leave requests');
    expect(el.textContent).toContain('Ravi Report');

    page.reject(request as never, ' ');
    expect(page.error()).toContain('Enter a comment');

    const approving = page.approve(request as never, ' ok ');
    const approve = http.expectOne('/api/leaves/r1/approve');
    expect(approve.request.body).toEqual({ comment: 'ok' });
    approve.flush({});
    await new Promise((r) => setTimeout(r));
    http.expectOne('/api/leaves/pending').flush([]);
    await approving;
    expect(page.message()).toBe('Leave of Ravi Report approved.');
    http.verify();
  });
});
