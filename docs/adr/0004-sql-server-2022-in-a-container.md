# 0004. SQL Server 2022 in a container

ALMS uses SQL Server 2022 Developer edition from the `mcr.microsoft.com/mssql/server:2022-latest`
image, forced to `platform: linux/amd64` so it runs under Rosetta emulation on Apple Silicon.
A `sqlcmd` healthcheck makes the .NET services wait until the database answers.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-04
- Deciders: lead agent (Claude Opus 5.5); SQL Server itself is required by the brief

## Context

- The case study names SQL Server as the database.
- The owner's Mac uses Apple Silicon (ARM64). Microsoft publishes SQL Server Linux images for
  amd64 only. On ARM64 the image runs through Rosetta emulation in Docker Desktop or OrbStack.
- Nothing may be installed on the host (ADR 0002), so the database must be a container.
- SQL Server takes tens of seconds to accept connections after the container starts, longer
  under emulation. Services that connect too early fail.

## Options considered

### Option A: SQL Server 2025 container

- Pros: newest version.
- Cons: newer image, less known about how it behaves under Rosetta. A database that crashes under
  emulation blocks every developer.

### Option B: SQL Server 2022 container (amd64 under Rosetta)

- Pros: the version known to run reliably under Rosetta; Developer edition is free for
  development.
- Cons: emulation costs CPU and memory (roughly 1.5 to 2 GB per instance); slower first start.

### Option C: Azure SQL Edge

- Pros: had a native ARM64 image.
- Cons: retired by Microsoft; not full SQL Server, so features can differ.

### Option D: PostgreSQL or SQLite

- Pros: native ARM64 images, light.
- Cons: the brief requires SQL Server. EF Core migrations and SQL (for example the unique-index
  error numbers 2601/2627 used in ADR 0022) would differ from what the trainer expects.

### Option E: a hosted Azure SQL database

- Pros: no emulation.
- Cons: needs an Azure subscription, network access and shared credentials for every developer;
  not "everything in Docker".

## Decision

Option B: SQL Server 2022 Developer edition in a container with `platform: linux/amd64`. 2022 was
chosen over 2025 because it is the version known to run reliably under Rosetta.

Startup ordering is handled in two layers. Compose has a healthcheck that runs
`sqlcmd -Q 'SELECT 1'`, and every .NET service `depends_on` the database with
`condition: service_healthy`. Each service also retries its migrations (ADR 0006), which covers
the devcontainer where services start by hand.

## Consequences

- Positive: same database engine as the brief and as a future Azure deployment; Developer edition
  has all features.
- Positive: `docker compose up` starts services only after SQL Server answers queries.
- Negative / trade-offs: on Apple Silicon the container is emulated. First start can take a
  minute; the healthcheck allows a 30 s start period and 20 retries at 10 s intervals.
- Negative / trade-offs: one emulated instance uses a large share of the Docker VM's memory, which
  is why all databases share one instance (ADR 0005).
- Follow-ups: re-evaluate SQL Server 2025 when it is known to run well under Rosetta, or when a
  native ARM64 image exists.

## Implementation

- [`docker-compose.yml`](../../docker-compose.yml), service `sqlserver`: image
  `mcr.microsoft.com/mssql/server:2022-latest`, `platform: linux/amd64`, `MSSQL_PID: Developer`,
  SA password from `MSSQL_SA_PASSWORD` (default `Alms_Dev_Pa55word`), host port `MSSQL_PORT`
  (default 1433), data in the named volume `mssql-data`.
- Healthcheck: `/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -Q 'SELECT 1' -b`,
  interval 10 s, timeout 5 s, 20 retries, start period 30 s.
- The anchor `x-dotnet-service` in the same file gives each .NET service
  `depends_on: sqlserver: condition: service_healthy`.
- See it working: `docker compose ps` shows `sqlserver` as `healthy` before the services start.

## Related

- [ADR 0005: Database per service on one SQL Server instance](0005-database-per-service-on-one-sql-server-instance.md)
- [ADR 0006: EF Core code-first with migrations at startup](0006-ef-core-code-first-with-migrations-at-startup.md)
- [ADR 0021: Deferred security work and development secrets](0021-deferred-security-work-and-development-secrets.md)
- [Database and migrations guide](../guides/database-and-migrations.md)
- [Troubleshooting](../guides/troubleshooting.md)
