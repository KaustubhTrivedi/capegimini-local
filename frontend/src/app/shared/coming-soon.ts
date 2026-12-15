import { Component, input } from '@angular/core';

/** Placeholder page. Route data `title` is bound to the input (withComponentInputBinding). */
@Component({
  selector: 'app-coming-soon',
  template: `<h1>{{ title() }}</h1>
    <p>This area is coming soon.</p>`,
})
export class ComingSoon {
  readonly title = input('Coming soon');
}
