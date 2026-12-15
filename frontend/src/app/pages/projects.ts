import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { AdminPage, Project, projects } from './admin';

@Component({
  imports: [ReactiveFormsModule],
  template: ` <h1>Projects</h1>
    <form [formGroup]="form" (ngSubmit)="save()">
      <h2>{{ selected() ? 'Edit project' : 'Add project' }}</h2>
      <fieldset [disabled]="busy()">
        <label>Project code<input formControlName="code" maxlength="20" /></label>
        <label>Name<input formControlName="name" maxlength="200" /></label>
        <label>Start date<input type="date" formControlName="startDate" /></label>
      </fieldset>
      @if (error()) {
        <p role="alert">{{ error() }}</p>
      }
      <button class="primary" [disabled]="busy() || form.invalid">Save project</button>
      @if (selected()) {
        <button type="button" [disabled]="busy()" (click)="edit(null)">Cancel</button>
      }
    </form>
    <div class="table">
      <table>
        <thead>
          <tr>
            <th>Code</th>
            <th>Name</th>
            <th>Start date</th>
            <th>Actions</th>
          </tr>
        </thead>
        <tbody>
          @for (row of rows(); track row.id) {
            <tr>
              <td>{{ row.code }}</td>
              <td>{{ row.name }}</td>
              <td>{{ row.startDate }}</td>
              <td>
                <button [disabled]="busy()" (click)="edit(row)">Edit</button
                ><button class="danger" [disabled]="busy()" (click)="remove(row)">Delete</button>
              </td>
            </tr>
          } @empty {
            <tr>
              <td colspan="4">{{ busy() ? 'Loading…' : 'No projects yet.' }}</td>
            </tr>
          }
        </tbody>
      </table>
    </div>`,
})
export class Projects extends AdminPage {
  rows = signal<Project[]>([]);
  selected = signal<Project | null>(null);
  form = inject(FormBuilder).nonNullable.group({
    code: ['', Validators.required],
    name: ['', Validators.required],
    startDate: ['', Validators.required],
  });
  constructor() {
    super();
    void this.run(() => this.load());
  }
  private async load() {
    this.rows.set(await this.get<Project>(projects));
  }
  edit(row: Project | null) {
    this.selected.set(row);
    this.form.reset(row ?? {});
    this.error.set('');
  }
  save() {
    return this.run(async () => {
      if (this.form.invalid) return;
      const row = this.selected(),
        body = this.form.getRawValue();
      await firstValueFrom(
        row ? this.http.put(projects + '/' + row.id, body) : this.http.post(projects, body),
      );
      this.edit(null);
      await this.load();
    });
  }
  remove(row: Project) {
    if (!confirm('Delete ' + row.name + ' and all its assignments?')) return;
    return this.run(async () => {
      await firstValueFrom(this.http.delete(projects + '/' + row.id));
      this.edit(null);
      await this.load();
    });
  }
}
