# Attendance & Leave Management System (ALMS)

ALMS lets employees log attendance against projects and request leave, lets their managers approve
both, and lets an administrator manage employees, projects and assignments. It is built from the
Capgemini ".NET Core Azure Sprint-1" case study as .NET 10 microservices behind a YARP gateway,
with EF Core code-first on SQL Server and an Angular 22 frontend. Everything runs in Docker: you do
not need .NET, Node or SQL Server on your machine.

```mermaid
flowchart LR
    B[Browser] --> W["web (nginx + Angular)<br/>:4200"]
    W -->|/api| G["gateway (YARP)<br/>:5050"]
    G --> I[Identity] --> DI[(alms_identity)]
    G --> E[Employees] --> DE[(alms_employees)]
    G --> P[Projects] --> DP[(alms_projects)]
    G --> A[Attendance] --> DA[(alms_attendance)]
    G --> L[Leaves] --> DL[(alms_leaves)]
    A -. REST .-> P
    A -. REST .-> L
    A -. REST .-> E
    L -. REST .-> E
```

## Run it

You need Docker Desktop or OrbStack.

```bash
docker compose up --build
```

| What | Where |
| --- | --- |
| Web app | http://localhost:4200 (sign in as `admin` / `Admin_Pa55word`) |
| API gateway | http://localhost:5050 |
| SQL Server | `localhost,1433`, user `sa`, password `Alms_Dev_Pa55word` |

These defaults are public. Run the stack on a trusted development machine. Compose publishes ports on all interfaces by default. Set unique credentials and a JWT signing key in `.env` before first startup (see [.env.example](.env.example)). Changing the seed password later does not update an existing account.

For day-to-day development open the folder in VS Code and choose **Reopen in Container**, then run
`./scripts/dev.sh`. Details: [Getting started](docs/guides/getting-started.md) and
[Devcontainer](docs/guides/devcontainer.md).

## What it does

| Role | Can do |
| --- | --- |
| Admin | Manage employees (with grade, manager and login), projects and assignments; see all pending attendance and leave; project attendance and leave reports; run the monthly leave credit. |
| Manager (an employee with direct reports) | Approve or reject the team's attendance and leave; project attendance by day, week or month and leave reports for the team. |
| Employee | Log attendance on a project code (auto-approved when assigned to the project and not on leave that day); request, edit and cancel leave; see the leave balance, credited monthly by grade. |

## Documentation

Start at the [documentation index](docs/README.md). The most useful entry points:

- [Architecture overview](docs/architecture/overview.md)
- [Why it is built this way: decision log](docs/decision-log.md) and [architecture decision records](docs/adr/README.md)
- [API reference](docs/api/README.md)
- [User guide](docs/user-guide/README.md)
- [Troubleshooting](docs/guides/troubleshooting.md)

The same material is summarised in the [project wiki](docs/wiki/Home.md).

## Repository layout

```
docker-compose.yml        full stack: sqlserver, five services, gateway, web
.devcontainer/            devcontainer layered on the compose file
docker/dotnet.Dockerfile  one Dockerfile for every .NET service
src/BuildingBlocks/       Alms.SharedKernel, Alms.Auth, Alms.ServiceDefaults
src/Gateway/              YARP API gateway
src/Services/<Name>/      Alms.<Name>.Domain | Application | Infrastructure | Api
tests/                    xUnit test projects
frontend/                 Angular 22 app, nginx config
docs/                     documentation
scripts/                  dev.sh (run everything in the devcontainer), publish-wiki.sh
```

Full tree with conventions: [project structure](docs/reference/project-structure.md).

## Status

All case-study modules are built and verified end to end through the gateway. Not built yet:
public holidays, back-filling missed leave-credit months, refresh tokens and asymmetric token
signing, events between services, CI and cloud deployment. See
[ADR 0021](docs/adr/0021-deferred-security-work-and-development-secrets.md) and the
[decision log](docs/decision-log.md#not-built-yet).
