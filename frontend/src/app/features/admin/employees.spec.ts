import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Employees } from './employees';
import { employees, users } from './admin';

describe('Employees', () => {
  it('keeps passwords out of employee requests and retries a failed login without duplicating the employee', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(Employees);
    const page = fixture.componentInstance;
    http.expectOne(employees).flush([]);
    http.expectOne(users).flush([]);
    await fixture.whenStable();
    const person = {
      employeeCode: '123',
      firstName: 'A',
      lastName: 'B',
      grade: 'A',
      email: 'a@example.org',
      managerId: null,
    };
    page.form.patchValue({ ...person, managerId: '', userName: 'alice', password: 'sample' });
    const saving = page.save();
    const request = http.expectOne(employees);
    expect(request.request.body).toEqual(person);
    request.flush({ ...person, id: '123' });
    await Promise.resolve();
    const account = http.expectOne(users);
    expect(account.request.body.employeeId).toBe('123');
    account.flush({ detail: 'Username taken' }, { status: 400, statusText: 'Bad Request' });
    await saving;
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Username taken');
    expect(page.selected()?.id).toBe('123');
    page.form.patchValue({ userName: 'newname' });
    const retry = page.save();
    http.expectOne({ method: 'PUT', url: employees + '/123' }).flush({ ...person, id: '123' });
    await Promise.resolve();
    http.expectOne(users).flush({ id: 'login' });
    await Promise.resolve();
    http.expectOne(employees).flush([]);
    http.expectOne(users).flush([]);
    await retry;
    expect(page.selected()).toBeNull();
    http.verify();
  });
});
