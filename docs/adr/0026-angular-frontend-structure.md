# 0026. Angular frontend structure

Angular 22 uses standalone components and feature-owned routes. A shared signal service supplies session and manager state.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-35, D-36, D-37
- Deciders: project owner; lead agent (Claude Opus 5.5)

## Context

Admin, Attendance and Leaves were developed in parallel. Editing one large router and menu for every page would create merge conflicts. Team visibility also depends on employee relationships that the token does not contain.

## Options considered

### Option A: Centralise pages and use a component library

Maintain one navigation list and a shared widget set.

- Pros: Ready-made controls reduce custom styling.
- Cons: Every feature edits the same files and adds library conventions to the course.

### Option B: Use standalone feature folders

Build reactive forms and plain SCSS with Angular signals.

- Pros: Features can change their own tabs and load on demand.
- Cons: The team must maintain styling, keyboard behaviour and form feedback.

## Decision

Keep `features/admin`, `features/attendance` and `features/leaves` independent. Each exports a routes file and navigation definitions. Use one top-level link each for Attendance and Leaves with tabs beneath. Keep authentication in a shared service so every screen reads the same session.

## Consequences

- Positive: A feature can add a page without changing the root router.
- Negative / trade-offs: A new top-level feature still needs shell registration. Cached manager status can lag reporting changes.

## Implementation

[app.routes.ts](../../frontend/src/app/app.routes.ts) loads feature routes via `loadChildren`. [app.nav.ts](../../frontend/src/app/app.nav.ts) combines `NavItem` lists. [Navigation rules](../../frontend/src/app/core/nav.ts) support `roles` and `managerOnly`.

[Auth](../../frontend/src/app/core/auth.ts) restores an unexpired `alms.session` from localStorage. Signals expose `employeeId()` and `isManager()`. A reports lookup after login or refresh determines manager status. Guards include `authenticated`, `adminOnly`, `hasRole` and `managerOnly`. The interceptor attaches a bearer token to relative `/api/` requests except login and signs out on a 401 for the current token.

Compare [Leaves tabs](../../frontend/src/app/features/leaves/leaves.nav.ts) for a linked employee with and without direct reports. The Approvals tab appears only for the employee with direct reports.

## Related

[ADR 0019 — JWT role-based access control with defence in depth](0019-jwt-role-based-access-control-with-defence-in-depth.md) · [ADR 0020 — Managers as a relationship and a System role](0020-managers-as-a-relationship-and-a-system-role.md) · [ADR 0021 — Deferred security work and development secrets](0021-deferred-security-work-and-development-secrets.md) · [project structure](../reference/project-structure.md)
