import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-error-page',
  imports: [RouterLink],
  template: `
    <h1>Something went wrong</h1>
    <p>{{ message }}</p>
    <a routerLink="/">Back to home</a>
  `,
})
export class ErrorPage {
  protected readonly message: string =
    history.state?.message ?? 'An unexpected error occurred. Please try again later.';
}
