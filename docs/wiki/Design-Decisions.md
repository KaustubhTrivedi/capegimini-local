# Design decisions

The 27 architecture decision records explain the major choices. Their numbers differ from the chronological D-01 to D-41 entries in the [decision log](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/decision-log.md). See the [ADR index and template](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/README.md) for the full records.

## Records and platform

| ADR | Decision and reason |
| --- | --- |
| [0001 Record architecture decisions](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0001-record-architecture-decisions.md) | Keep numbered ADRs so reviewers can trace a choice back to its constraints. |
| [0002 Docker-only development](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0002-docker-only-development.md) | Run builds and tools in containers so contributors need no host SDK. |
| [0003 .NET 10 LTS and Angular 22](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0003-net-10-lts-and-angular-22.md) | Pair the long-support .NET release with Angular 22 and Node 24 for a supported toolchain. |
| [0004 SQL Server 2022 in a container](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0004-sql-server-2022-in-a-container.md) | Use the amd64 image to meet the SQL Server brief with a version tested under emulation. |
| [0005 Database per service on one SQL Server instance](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0005-database-per-service-on-one-sql-server-instance.md) | Separate schema ownership while keeping local resource use down. |
| [0006 EF Core code-first with migrations at startup](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0006-ef-core-code-first-with-migrations-at-startup.md) | Apply pending migrations on local startup so new and existing databases follow the model. |
| [0007 Central package management and version pinning](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0007-central-package-management-and-version-pinning.md) | Declare NuGet versions centrally to avoid drift between services. |
| [0008 One Dockerfile for all .NET services](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0008-one-dockerfile-for-all-net-services.md) | Pass the project and assembly as build arguments to keep image steps consistent. |

## Local access and development

| ADR | Decision and reason |
| --- | --- |
| [0009 Host ports and the macOS AirPlay conflict](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0009-host-ports-and-the-macos-airplay-conflict.md) | Expose YARP on 5050 because AirPlay can occupy 5000. |
| [0010 nginx serves the SPA and proxies the API](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0010-nginx-serves-the-spa-and-proxies-the-api.md) | Serve Angular and forward API requests on one origin to simplify browser access. |
| [0011 Devcontainer layered on Docker Compose](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0011-devcontainer-layered-on-docker-compose.md) | Reuse Compose with a workspace override so development shares the database setup. |
| [0012 OpenAPI, Scalar and health endpoints](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0012-openapi-scalar-and-health-endpoints.md) | Expose development API references and public health checks so developers can inspect contracts and readiness. |
| [0013 Building with parallel AI agents](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0013-building-with-parallel-ai-agents.md) | Agree on interfaces and isolate worktrees so independent slices can proceed together. |

## Service boundaries

| ADR | Decision and reason |
| --- | --- |
| [0014 Five microservices aligned to the case-study modules](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0014-five-microservices-aligned-to-the-case-study-modules.md) | Give five business areas their own APIs and spread Admin operations across them to keep writes with the owner. |
| [0015 Clean architecture with MVC folder names](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0015-clean-architecture-with-mvc-folder-names.md) | Use four inward-facing layers with familiar controller and DTO folders so newcomers can locate the rules. |
| [0016 Shared building blocks](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0016-shared-building-blocks.md) | Share kernel, authentication and service defaults so the gateway can use JWT support without EF Core. |
| [0017 YARP API gateway](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0017-yarp-api-gateway.md) | Configure prefix routing in YARP to give the browser a single entry point. |
| [0018 Synchronous REST between services](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0018-synchronous-rest-between-services.md) | Use typed HTTP clients because the current workflows need immediate answers and the stack already supports HTTP. |

## Access and errors

| ADR | Decision and reason |
| --- | --- |
| [0019 JWT role-based access control with defence in depth](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0019-jwt-role-based-access-control-with-defence-in-depth.md) | Validate JWTs at the gateway and APIs because direct internal calls bypass the gateway. |
| [0020 Managers as a relationship and a System role](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0020-managers-as-a-relationship-and-a-system-role.md) | Check direct reports for team access and use System for jobs so neither needs a privileged human login. |
| [0021 Deferred security work and development secrets](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0021-deferred-security-work-and-development-secrets.md) | Keep overridable local defaults to simplify setup while reserving token hardening for later work. |
| [0022 ProblemDetails and the common error page](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0022-problemdetails-and-the-common-error-page.md) | Map exceptions to a common response so Angular can present useful errors consistently. |

## Workflows and verification

| ADR | Decision and reason |
| --- | --- |
| [0023 Creating employees and logins from the browser](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0023-creating-employees-and-logins-from-the-browser.md) | Coordinate two calls in Angular to avoid a service dependency and allow retry after partial success. |
| [0024 Attendance auto-approval](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0024-attendance-auto-approval.md) | Require confirmed assignment and a clear leave check so uncertain entries go to review. |
| [0025 Leave rules and monthly credit](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0025-leave-rules-and-monthly-credit.md) | Reserve pending days and record monthly grants in a ledger to prevent overbooking and duplicate credit. |
| [0026 Angular frontend structure](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0026-angular-frontend-structure.md) | Keep routes and navigation with each feature so teams can change screens independently. |
| [0027 Testing and end-to-end verification](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0027-testing-and-end-to-end-verification.md) | Combine focused tests with gateway scenarios to catch faults at service boundaries. |
