import { Component, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { AdminPage, Assignment, Employee, Project, employees, projects } from './admin';

@Component({
  imports: [ReactiveFormsModule],
  template: ` <h1>Project assignments</h1>
    <section class="panel">
      <label
        >Project<select [formControl]="project" (change)="select()">
          <option value="">Choose a project</option>
          @for (p of options(); track p.id) {
            <option [value]="p.id">{{ p.code }} · {{ p.name }}</option>
          }
        </select></label
      >
      @if (error()) {
        <p role="alert">{{ error() }}</p>
      }
    </section>
    @if (links(); as assigned) {
      <div class="table">
        <table>
          <thead>
            <tr>
              <th>Code</th>
              <th>Employee</th>
              <th>Action</th>
            </tr>
          </thead>
          <tbody>
            @for (person of people(); track person.id) {
              <tr>
                <td>{{ person.employeeCode }}</td>
                <td>{{ person.firstName }} {{ person.lastName }}</td>
                <td>
                  <button [disabled]="busy()" (click)="toggle(person.id, assigned.has(person.id))">
                    {{ assigned.has(person.id) ? 'Unassign' : 'Assign' }}
                  </button>
                </td>
              </tr>
            } @empty {
              <tr>
                <td colspan="3">Add employees first.</td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    }`,
})
export class Assignments extends AdminPage {
  project = new FormControl('', { nonNullable: true });
  options = signal<Project[]>([]);
  people = signal<Employee[]>([]);
  links = signal<Set<string> | null>(null);
  constructor() {
    super();
    void this.run(async () => {
      const [ps, es] = await Promise.all([
        this.get<Project>(projects),
        this.get<Employee>(employees),
      ]);
      this.people.set(es);
      this.options.set(ps);
    });
  }
  private async refresh() {
    this.links.set(null);
    if (!this.project.value) return;
    const rows = await this.get<Assignment>(this.url());
    this.links.set(new Set(rows.map((r) => r.employeeId)));
  }
  private url() {
    return projects + '/' + this.project.value + '/assignments';
  }
  select() {
    return this.run(() => this.locked(() => this.refresh()));
  }
  private async locked(action: () => Promise<void>) {
    this.project.disable();
    try {
      await action();
    } finally {
      this.project.enable();
    }
  }
  toggle(employeeId: string, assigned: boolean) {
    return this.run(() =>
      this.locked(async () => {
        await firstValueFrom(
          assigned
            ? this.http.delete(this.url() + '/' + employeeId)
            : this.http.post(this.url(), { employeeId }),
        );
        await this.refresh();
      }),
    );
  }
}
