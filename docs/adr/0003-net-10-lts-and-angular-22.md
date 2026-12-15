# 0003. .NET 10 LTS and Angular 22

The backend targets .NET 10, the long-term-support release, rather than the newer .NET 11. The
frontend uses Angular 22.3 on Node 24 LTS with the Angular CLI defaults: standalone components,
signals, zoneless change detection and Vitest, with no server-side rendering.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-02, D-03
- Deciders: project owner; lead agent (Claude Opus 5.5)

## Context

The case study asks for ASP.NET Core Web API, Entity Framework Core and an Angular UI. It does not
name versions. In December 2026:

- .NET 11 (released November 2026) is a Standard Term Support (STS) release.
- .NET 10 (November 2025) is Long Term Support, supported for three years.
- Angular 22.3 is the newest Angular. It requires Node `^22.22` or `^24.15`. Node 24 is the
  active LTS line.

This is a training project. Readers will look up documentation, answers and package versions.
Libraries used here (EF Core SQL Server provider, YARP, Scalar, `Microsoft.Extensions.Http.Resilience`)
must have stable releases for the chosen runtime.

## Options considered

### Option A: .NET 11 (newest)

- Pros: newest language and runtime features.
- Cons: STS, so shorter support. Released a month earlier: third-party packages and guidance had
  not all caught up.

### Option B: .NET 10 LTS

- Pros: three years of support; mature package ecosystem (EF Core 10.0.16, ASP.NET Core 10.0.16).
- Cons: misses .NET 11 features; a later upgrade will be needed.

### Option C: Angular 22.3 with Node 24 LTS

- Pros: current Angular; its defaults (standalone, signals, zoneless, Vitest) are what new
  Angular documentation teaches.
- Cons: very recent; some older tutorials (NgModules, Zone.js, Karma) no longer match.

### Option D: an older Angular major

- Pros: more existing examples online.
- Cons: would start the project on a version with a shorter remaining support window, and would
  need non-default setup (Karma, Zone.js) that new Angular has moved away from.

## Decision

.NET 10 LTS (Option B) and Angular 22.3 on Node 24 (Option C). The main reason for .NET 10 is
stability for a training project: LTS support and packages that have caught up. Angular has no
LTS line that gives the same benefit, so the newest version with an LTS Node was chosen.

[`global.json`](../../global.json) pins SDK `10.0.100` with `rollForward: latestFeature`, so any
10.0.x feature band SDK (the devcontainer and `sdk:10.0` images) can build it but a .NET 11 SDK
cannot silently take over.

## Consequences

- Positive: support until late 2028 for the backend runtime; all pinned packages have 10.0.x
  builds except `Microsoft.Extensions.Http.Resilience` (ADR 0007).
- Positive: the frontend has no Zone.js and no NgModules, which keeps the code short.
- Negative / trade-offs: a move to .NET 12 (the next LTS) will be needed before .NET 10 support
  ends. Angular majors move every six months, so frontend upgrades are more frequent.
- Negative / trade-offs: no SSR, so the first page load renders on the client. Acceptable for an
  internal tool behind a login.

## Implementation

- [`global.json`](../../global.json): SDK `10.0.100`, `rollForward: latestFeature`.
- [`Directory.Build.props`](../../Directory.Build.props): `TargetFramework` `net10.0`,
  nullable and implicit usings for every project.
- [`Directory.Packages.props`](../../Directory.Packages.props): `EfCoreVersion` and
  `AspNetCoreVersion` both `10.0.16`.
- [`frontend/package.json`](../../frontend/package.json): `@angular/core` `^22.3.0`,
  `vitest` `^5.0.0`, TypeScript `~6.0.2`.
- [`frontend/angular.json`](../../frontend/angular.json): `@angular/build:application` (no SSR)
  and `@angular/build:unit-test` (Vitest).
- [`frontend/src/app/app.config.ts`](../../frontend/src/app/app.config.ts): no Zone.js provider;
  zoneless is the Angular 22 default.
- Images: `mcr.microsoft.com/dotnet/sdk:10.0`, `mcr.microsoft.com/dotnet/aspnet:10.0`,
  `node:24-alpine`, devcontainer `mcr.microsoft.com/devcontainers/dotnet:10.0` with the Node 24
  feature.

## Related

- [ADR 0007: Central package management and version pinning](0007-central-package-management-and-version-pinning.md)
- [ADR 0026: Angular frontend structure](0026-angular-frontend-structure.md)
- [Project structure](../reference/project-structure.md)
