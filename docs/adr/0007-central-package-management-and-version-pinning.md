# 0007. Central package management and version pinning

Every NuGet package version in ALMS is set once, in `Directory.Packages.props`, and common build
settings are set once, in `Directory.Build.props`. Versions are pinned exactly, and a few were
chosen deliberately below the newest release or above what the dependency graph would pick.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-07
- Deciders: lead agent (Claude Opus 5.5)

## Context

The solution has 27 projects: 20 service projects (five services with four layers each), three
building blocks, the gateway and three test projects. Many use the same packages (EF Core,
JwtBearer, OpenAPI). If each `.csproj` names its own version, they drift apart, and one service
can end up on an EF Core build that another cannot share.

Three specific version problems came up while setting up the solution:

1. `Scalar.AspNetCore` 3.5.1 was published the same day the project started.
2. `Microsoft.Extensions.Http.Resilience` is released from the `dotnet/extensions` repository with
   its own numbering. There is no 10.0.16 build of it.
3. `Microsoft.AspNetCore.Authentication.JwtBearer` pulled in a version of
   `Microsoft.Bcl.Cryptography` with a known vulnerability, reported by NuGet as warning NU1903.

## Options considered

### Option A: versions in each `.csproj`

- Pros: the default; each project is self-contained.
- Cons: 27 places to update; drift between services; easy to miss one during a security fix.

### Option B: central package management (`Directory.Packages.props`)

- Pros: one file lists every package and version; `.csproj` files only say which packages they
  use. Shared MSBuild properties (`EfCoreVersion`, `AspNetCoreVersion`) keep related packages in
  step.
- Cons: a project that truly needs a different version must use `VersionOverride`, which is easy
  to overlook in review.

### Option C: floating versions (`10.0.*`)

- Pros: picks up patches automatically.
- Cons: builds are not reproducible; a new upstream release can break a build that worked an hour
  earlier, and parallel agents could restore different versions.

## Decision

Option B with exact pins:

| Package | Version | Why this version |
| --- | --- | --- |
| EF Core packages, ASP.NET Core packages | 10.0.16 | Latest .NET 10 servicing release (ADR 0003). |
| `Scalar.AspNetCore` | 3.4.4 | 3.5.1 was published the same day; avoid brand-new releases. |
| `Microsoft.Extensions.Http.Resilience` | 10.11.1 | No 10.0.16 build exists; 10.11.1 depends on `Microsoft.Extensions` 10.0.x. |
| `Microsoft.Bcl.Cryptography` | 10.0.16 | Explicit pin that overrides the vulnerable transitive version (NU1903). |
| `Yarp.ReverseProxy` | 2.3.0 | Gateway (ADR 0017). |
| `xunit.v3`, `Microsoft.NET.Test.Sdk`, `Microsoft.AspNetCore.TestHost` | 3.2.2, 18.0.1, 10.0.16 | Tests (ADR 0027). |

`Directory.Build.props` sets `TargetFramework` `net10.0`, `Nullable` `enable`, `ImplicitUsings`
`enable`, `LangVersion` `latest` and `ManagePackageVersionsCentrally` `true` for every project.

The `dotnet-ef` command-line tool is pinned the same way, as a local tool at 10.0.16 in
`.config/dotnet-tools.json`, so migrations are generated with the same EF Core version the
services run.

## Consequences

- Positive: one file to read to know what the solution depends on; one edit to upgrade EF Core
  everywhere.
- Positive: reproducible restores across the devcontainer, the Docker build and parallel agents.
- Negative / trade-offs: pinned versions do not receive patches by themselves. Someone must bump
  them; there is no automated update bot or CI yet.
- Negative / trade-offs: the `Microsoft.Bcl.Cryptography` pin is a workaround. It can be removed
  once JwtBearer depends on a fixed version; leaving it is harmless but adds a line to explain.
- Follow-ups: add a dependency update check when CI exists (listed under "Not built yet" in the
  decision log).

## Implementation

- [`Directory.Packages.props`](../../Directory.Packages.props): all `PackageVersion` items.
- [`Directory.Build.props`](../../Directory.Build.props): shared build settings.
- [`.config/dotnet-tools.json`](../../.config/dotnet-tools.json): `dotnet-ef` 10.0.16.
- The `Microsoft.Bcl.Cryptography` reference is in
  [`Alms.Auth.csproj`](../../src/BuildingBlocks/Alms.Auth/Alms.Auth.csproj), the project that
  uses JwtBearer.
- The Docker build copies both props files before restore so the restore layer depends on them
  (ADR 0008).

## Related

- [ADR 0003: .NET 10 LTS and Angular 22](0003-net-10-lts-and-angular-22.md)
- [ADR 0008: One Dockerfile for all .NET services](0008-one-dockerfile-for-all-net-services.md)
- [Project structure](../reference/project-structure.md)
