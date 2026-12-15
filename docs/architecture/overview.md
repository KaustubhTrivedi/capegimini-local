# Architecture overview

ALMS (Attendance and Leave Management System) is a set of five ASP.NET Core 10 services behind a YARP
gateway, with an Angular 22 single-page app served by nginx and one SQL Server 2022 instance that holds
a separate database per service. Everything runs in Docker: `docker compose up --build` starts the full
stack, and the devcontainer gives a development workspace next to the same SQL Server. This page is the
one-page summary; the other files in this folder go into detail, and the
[decision log](../decision-log.md) records why each choice was made.

## Context

```mermaid
flowchart LR
    admin["Admin"]
    manager["Manager<br/>(employee with reports)"]
    employee["Employee"]
    browser["Browser<br/>Angular SPA"]
    nginx["web: nginx<br/>host port 4200"]
    gateway["gateway: YARP<br/>host port 5050"]
    identity["identity-api<br/>/api/auth"]
    employees["employees-api<br/>/api/employees"]
    projects["projects-api<br/>/api/projects"]
    attendance["attendance-api<br/>/api/attendance"]
    leaves["leaves-api<br/>/api/leaves"]
    sql[("sqlserver<br/>SQL Server 2022")]

    admin --> browser
    manager --> browser
    employee --> browser
    browser -->|"static files and /api/*"| nginx
    nginx -->|"/api/* proxied"| gateway
    gateway --> identity
    gateway --> employees
    gateway --> projects
    gateway --> attendance
    gateway --> leaves
    attendance -.->|REST| projects
    attendance -.->|REST| leaves
    attendance -.->|REST| employees
    leaves -.->|REST| employees
    identity --> sql
    employees --> sql
    projects --> sql
    attendance --> sql
    leaves --> sql
```

Solid arrows are the path of a browser request. Dotted arrows are direct service-to-service calls on
the Docker network; they do not go through the gateway (see
[service-communication.md](service-communication.md)).

The three user groups are not three applications. Everyone uses the same SPA. What a user may do
depends on the `role` claim in their token (`Admin`, `Manager`, `Employee`) and, for approvals and team
reports, on whether they are the `ManagerId` of the employee concerned (see [security.md](security.md)).

## The five services

| Service | Route prefix | Database | Owns | Calls |
| --- | --- | --- | --- | --- |
| Identity | `/api/auth` | `alms_identity` | Logins (`UserAccounts`): username, email, role, password hash, link to an employee. Issues JWTs. | none |
| Employees | `/api/employees` | `alms_employees` | Employee records: code, name, email, grade, `ManagerId`. Answers "who reports to whom". | none |
| Projects | `/api/projects` | `alms_projects` | Projects (code, name, start date) and employee-to-project assignments. | none |
| Attendance | `/api/attendance` | `alms_attendance` | Attendance entries (employee, project code, date, hours) and their review state. | Projects, Leaves, Employees |
| Leaves | `/api/leaves` | `alms_leaves` | Leave requests, leave balances and the monthly credit ledger. Runs the monthly credit job. | Employees |

The split follows the modules of the case study (D-14, [ADR 0014](../adr/0014-five-microservices-aligned-to-the-case-study-modules.md)).
"Admin" in the brief is a role, not a service. Details per service are in [services.md](services.md).

Supporting pieces:

| Piece | Where | What it does |
| --- | --- | --- |
| Gateway | [`src/Gateway/Alms.Gateway`](../../src/Gateway/Alms.Gateway/Program.cs) | YARP reverse proxy. Validates the JWT on every route except login and health, then forwards the request unchanged. |
| Alms.SharedKernel | [`src/BuildingBlocks/Alms.SharedKernel`](../../src/BuildingBlocks/Alms.SharedKernel/Entity.cs) | `Entity` base class, `IRepository<T>`, `DomainException`, `NotFoundException`, `ForbiddenException`. No dependencies. |
| Alms.ServiceDefaults | [`src/BuildingBlocks/Alms.ServiceDefaults`](../../src/BuildingBlocks/Alms.ServiceDefaults/ServiceDefaultsExtensions.cs) | Startup defaults for every service: JWT, ProblemDetails, global exception handler, OpenAPI, health checks, migrations at startup, `EfRepository<T>`, service HTTP clients. |
| Alms.Auth | [`src/BuildingBlocks/Alms.Auth`](../../src/BuildingBlocks/Alms.Auth/JwtAuthentication.cs) | JWT validation, token factory, role and claim names. Used by the gateway and all services. |
| Frontend | [`frontend/`](../../frontend/nginx.conf) | Angular 22 SPA, built into an nginx image that also proxies `/api/` to the gateway. |

## Inside a service

Each service has four projects with references pointing inwards (D-15,
[ADR 0015](../adr/0015-clean-architecture-with-mvc-folder-names.md)):

```mermaid
flowchart LR
    api["Api<br/>Controllers, Program.cs"]
    infra["Infrastructure<br/>Data, Repositories, Clients, Jobs"]
    app["Application<br/>DTOs, Interfaces, Services"]
    domain["Domain<br/>Entities"]
    api --> app
    api --> infra
    infra --> app
    app --> domain
```

Business rules sit in the Domain entities (private setters, `Create` factories, methods such as
`Approve` that throw `DomainException`) and in Application services. Infrastructure implements the
interfaces that Application declares: EF Core repositories and typed HTTP clients for other services.
The Api project only maps HTTP to Application calls. The Angular app is the "View" of the MVC naming.

## Key qualities and constraints

- **Docker only.** The host needs Docker and, for development, VS Code with Dev Containers. No .NET SDK
  or Node on the host (D-01, [ADR 0002](../adr/0002-docker-only-development.md)).
- **Database per service, one SQL Server.** No service reads another's tables and there are no
  cross-database foreign keys. One instance keeps memory use acceptable on a laptop where SQL Server
  runs under emulation (D-05, [ADR 0005](../adr/0005-database-per-service-on-one-sql-server-instance.md)).
- **Synchronous REST between services.** Simple and enough at this scale; the price is that a
  service is only as available as the services it calls (D-20,
  [ADR 0018](../adr/0018-synchronous-rest-between-services.md)).
- **Defence in depth for authorization.** The gateway checks that a token is valid; every service
  checks it again and enforces roles and relationships. Angular guards only shape the UI (D-22).
- **One error format.** Services return RFC 7807 ProblemDetails with a readable `detail`; the SPA shows
  5xx and network failures on a common `/error` page, as the brief requires (D-27,
  [ADR 0022](../adr/0022-problemdetails-and-the-common-error-page.md)).
- **Case-study scope.** This is a training project. Not built: refresh tokens, asymmetric signing,
  HttpOnly cookies, events between services, public holidays, CI and a cloud deployment. Development
  secrets are committed defaults (D-25, D-26, [ADR 0021](../adr/0021-deferred-security-work-and-development-secrets.md)).

## Ports at a glance

| What | Host (compose) | Inside the compose network | Devcontainer (`scripts/dev.sh`) |
| --- | --- | --- | --- |
| Web (nginx or `ng serve`) | 4200 | `web:80` | 4200 |
| Gateway | 5050 | `gateway:8080` | 5050 |
| Identity / Employees / Projects / Attendance / Leaves | not published | `<name>-api:8080` | 5101 / 5102 / 5103 / 5104 / 5105 |
| SQL Server | 1433 | `sqlserver:1433` | forwarded `sqlserver:1433` |

The gateway uses 5050 because macOS AirPlay Receiver holds port 5000 (D-09,
[ADR 0009](../adr/0009-host-ports-and-the-macos-airplay-conflict.md)).

## Where to read next

| Topic | Document |
| --- | --- |
| Each service and building block in detail | [services.md](services.md) |
| What happens on login, on a write, on errors | [request-flow.md](request-flow.md) |
| Calls between services, System tokens, resilience | [service-communication.md](service-communication.md) |
| Tables, columns, indexes, migrations | [data-model.md](data-model.md) |
| Authentication, roles, who may do what | [security.md](security.md) |
| Containers, devcontainer, startup order, cloud | [deployment.md](deployment.md) |
| Why each decision was made | [decision log](../decision-log.md) and the [ADR index](../adr/README.md) |
| Endpoint reference | [API reference](../api/README.md) |
| Business rules per module | [Attendance](../attendance.md), [Leaves](../leaves.md) |
| Running the project | [Getting started](../guides/getting-started.md) |
