# 0005. Database per service on one SQL Server instance

Each of the five services owns its own database, DbContext, migrations and connection string, and
no service reads another service's tables. All five databases live on one SQL Server container,
because a container per service would not fit in the Docker VM's memory under emulation.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-05
- Deciders: lead agent (Claude Opus 5.5)

## Context

ALMS is split into five microservices (ADR 0014). A microservice that shares tables with another
cannot change its schema or be deployed on its own: the two are one system with two processes.
So each service needs its own data.

At the same time, SQL Server runs under Rosetta emulation on Apple Silicon (ADR 0004). One
emulated instance needs about 1.5 to 2 GB of RAM. The Docker VM on the owner's machine has 8 GB,
which must also hold six .NET containers, nginx, and the devcontainer workspace with its SDK and
Node tooling.

## Options considered

### Option A: one shared database for all services

- Pros: simplest; foreign keys and joins across modules.
- Cons: couples services through the schema. A migration in one service can break another. It is
  a distributed monolith, which defeats the point of microservices.

### Option B: one SQL Server container per service

- Pros: full isolation of process, memory and version; closest to a production layout.
- Cons: five emulated instances need roughly 7.5 to 10 GB, more than the 8 GB VM. Startup time
  multiplies.

### Option C: one database per service on one shared instance

- Pros: data and schema isolation (what matters for independent change) at the cost of one
  instance. Moving a database to its own server later only changes a connection string.
- Cons: no resource isolation: one heavy query or a crashed instance affects every service. All
  services use the `sa` login in development, so isolation is by convention, not enforced by SQL
  permissions.

### Option D: schema per service in one database

- Pros: one database to back up.
- Cons: easy to cross schemas by accident; EF Core migrations history tables would need extra
  configuration per schema.

## Decision

Option C. Each service owns one database on the shared `sqlserver` container:

| Service | Database | Connection string key | DbContext |
| --- | --- | --- | --- |
| Identity | `alms_identity` | `ConnectionStrings:IdentityDb` | `IdentityDbContext` |
| Employees | `alms_employees` | `ConnectionStrings:EmployeesDb` | `EmployeesDbContext` |
| Projects | `alms_projects` | `ConnectionStrings:ProjectsDb` | `ProjectsDbContext` |
| Attendance | `alms_attendance` | `ConnectionStrings:AttendanceDb` | `AttendanceDbContext` |
| Leaves | `alms_leaves` | `ConnectionStrings:LeavesDb` | `LeavesDbContext` |

There are no cross-database foreign keys. An `EmployeeId` stored by Leaves or Attendance is a
plain `Guid` value. When a service needs another service's data (an employee's manager, a
project assignment), it asks that service over REST (ADR 0018).

## Consequences

- Positive: each service can change its schema with its own migrations, without coordination.
- Positive: fits the memory budget; one instance to start and health-check.
- Negative / trade-offs: no referential integrity across services. Deleting an employee does not
  remove their leave rows; a stored `EmployeeId` can point at an employee that no longer exists.
  Services must handle "not found" from each other.
- Negative / trade-offs: reports that span modules need API calls, not SQL joins.
- Negative / trade-offs: every service connects as `sa` in development. A production setup should
  give each service its own login limited to its own database.

## Implementation

- Connection strings: environment variables `ConnectionStrings__<Name>Db` in
  [`docker-compose.yml`](../../docker-compose.yml) (host `sqlserver,1433`) and in
  [`.devcontainer/docker-compose.devcontainer.yml`](../../.devcontainer/docker-compose.devcontainer.yml)
  for the workspace container.
- Each service reads its key in `Infrastructure/DependencyInjection.cs`, for example
  [`Alms.Leaves.Infrastructure/DependencyInjection.cs`](../../src/Services/Leaves/Alms.Leaves.Infrastructure/DependencyInjection.cs).
- DbContexts and migrations: `src/Services/<Service>/Alms.<Service>.Infrastructure/Data/`, for
  example [`LeavesDbContext.cs`](../../src/Services/Leaves/Alms.Leaves.Infrastructure/Data/LeavesDbContext.cs).
- See it working: connect to `localhost,1433` as `sa` (for example with the VS Code SQL Server
  extension) and list databases: the five `alms_*` databases appear after first start.

```mermaid
flowchart TB
  subgraph sql["sqlserver container (one instance)"]
    d1[(alms_identity)]
    d2[(alms_employees)]
    d3[(alms_projects)]
    d4[(alms_attendance)]
    d5[(alms_leaves)]
  end
  identity[Identity API] --> d1
  employees[Employees API] --> d2
  projects[Projects API] --> d3
  attendance[Attendance API] --> d4
  leaves[Leaves API] --> d5
```

## Related

- [ADR 0004: SQL Server 2022 in a container](0004-sql-server-2022-in-a-container.md)
- [ADR 0006: EF Core code-first with migrations at startup](0006-ef-core-code-first-with-migrations-at-startup.md)
- [ADR 0014: Five microservices aligned to the case-study modules](0014-five-microservices-aligned-to-the-case-study-modules.md)
- [ADR 0018: Synchronous REST between services](0018-synchronous-rest-between-services.md)
- [Data model](../architecture/data-model.md)
