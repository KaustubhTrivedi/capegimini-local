# 0006. EF Core code-first with migrations at startup

The database schema is defined in C# (entities and EF Core configurations) and changed only
through EF Core migrations kept in each service. When `Database:MigrateOnStartup` is true, a
service applies its pending migrations as it starts, retrying while SQL Server warms up.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-06
- Deciders: project owner (code-first was a stated requirement); lead agent (Claude Opus 5.5)

## Context

- The owner asked for EF Core code-first.
- There are five databases (ADR 0005). A developer who pulls new code must get the matching
  schema in all of them without running five commands by hand.
- SQL Server under emulation can take a while to accept connections. In the devcontainer,
  services are started by `scripts/dev.sh` or the debugger without compose's healthcheck ordering.
- Schemas changed during the build: workflow statuses were added to Attendance and Leaves after
  rows already existed.

## Options considered

### Option A: apply migrations at startup

- Pros: zero manual steps; every environment converges on the code's schema.
- Cons: a broken migration stops the service from starting. With several instances, two could
  try to migrate at once (EF Core 10 takes a migration lock on SQL Server, which reduces this
  risk). Production teams usually prefer a separate, reviewed step.

### Option B: run `dotnet ef database update` by hand

- Pros: explicit; nothing happens without a person deciding.
- Cons: five databases, easy to forget one; needs the SDK and `dotnet-ef` tool, which the compose
  images do not have.

### Option C: generated SQL scripts or migration bundles run by a job

- Pros: the production-grade approach; scripts can be reviewed by a DBA.
- Cons: more moving parts than a local training project needs.

### Option D: `EnsureCreated()`

- Pros: one line.
- Cons: cannot evolve an existing schema; incompatible with migrations.

## Decision

Option A for local development, behind a switch. `MigrateDatabaseAsync<TContext>()` in
`Alms.ServiceDefaults` reads `Database:MigrateOnStartup` (default `false`). The base
`appsettings.json` of each service sets it to `false`; `appsettings.Development.json` and
`docker-compose.yml` set it to `true`. On failure it logs a warning and retries every 5 seconds,
up to 12 attempts, then lets the exception stop the service.

Rules for changing the schema:

- Existing migrations are never edited. Each change adds a new migration
  (for example `IdentityAccess`, `ProjectsAccess`, `AttendanceWorkflow`, `LeaveWorkflow`).
- When a change affects existing rows, the migration back-fills them with SQL. For example,
  `AttendanceWorkflow` sets any status other than `Pending`, `Approved` or `Rejected` to
  `Pending`.

## Consequences

- Positive: `docker compose up` on an old volume upgrades all five databases; this was checked
  during end-to-end testing (ADR 0027).
- Positive: production can turn it off by leaving the base setting at `false`.
- Negative / trade-offs: a bad migration shows up as a service that keeps restarting
  (`restart: unless-stopped`). Read the `Migrations` log category to find out why.
- Negative / trade-offs: the worst-case wait is about 55 seconds (11 waits of 5 s) before a
  service gives up on an unreachable database.
- Follow-ups: for a real deployment (the brief mentions Azure), replace startup migration with
  migration bundles or scripts run by the pipeline.

## Implementation

- Helper: [`ServiceDefaultsExtensions.MigrateDatabaseAsync`](../../src/BuildingBlocks/Alms.ServiceDefaults/ServiceDefaultsExtensions.cs).
- Called last in each `Program.cs`, for example
  [`Alms.Leaves.Api/Program.cs`](../../src/Services/Leaves/Alms.Leaves.Api/Program.cs):
  `await app.MigrateDatabaseAsync<LeavesDbContext>();`.
- Migrations: `src/Services/<Service>/Alms.<Service>.Infrastructure/Data/Migrations/`. Example
  back-fill: [`20261215173215_AttendanceWorkflow.cs`](../../src/Services/Attendance/Alms.Attendance.Infrastructure/Data/Migrations/20261215173215_AttendanceWorkflow.cs).
- Tooling: `dotnet-ef` 10.0.16 as a local tool in
  [`.config/dotnet-tools.json`](../../.config/dotnet-tools.json); `post-create.sh` restores it
  in the devcontainer.
- Current migrations:

| Service | Migrations |
| --- | --- |
| Identity | `InitialCreate`, `IdentityAccess` |
| Employees | `InitialCreate` |
| Projects | `InitialCreate`, `ProjectsAccess` |
| Attendance | `InitialCreate`, `AttendanceWorkflow` |
| Leaves | `InitialCreate`, `LeaveWorkflow` |

- See it working: `docker compose logs leaves-api` shows
  `Database for LeavesDbContext is up to date` on start.

## Related

- [ADR 0004: SQL Server 2022 in a container](0004-sql-server-2022-in-a-container.md)
- [ADR 0005: Database per service on one SQL Server instance](0005-database-per-service-on-one-sql-server-instance.md)
- [Database and migrations guide](../guides/database-and-migrations.md)
- [Configuration reference](../reference/configuration.md)
