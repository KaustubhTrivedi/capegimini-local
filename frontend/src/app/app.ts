import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { navItems } from './app.nav';
import { Auth } from './core/auth';
import { visibleNav } from './core/nav';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  readonly auth = inject(Auth);
  /** Feature links for the signed-in user's role and manager status. */
  readonly nav = computed(() =>
    this.auth.valid() ? visibleNav(navItems, this.auth.user()?.role, this.auth.isManager()) : [],
  );
}
