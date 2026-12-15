# Decision log

Every decision taken while building ALMS, in the order it was made, with the reason and the
alternatives that were considered. This is the source record; the ADRs in `docs/adr/` expand on it.
All decisions date from 2026-12-15 unless noted.

"User" means the project owner. "Agent" means an AI coding agent that built part of the system
(see D-40).

## Starting point

The brief is the Capgemini ".NET Core Azure Sprint-1" case study: an Attendance and Leave
Management System used by employees, their managers and an administrator. Modules: Employees,
Admin, Project, Leaves, Attendance, Login. Required stack in the brief: Angular UI, ASP.NET Core
Web API, Entity Framework Core, SQL Server, with "all exceptions captured and a user-friendly
message displayed on a common error page". The brief allows bringing your own project structure.

The user added these constraints: microservices, clean architecture, an API gateway with YARP,
.NET backend, Angular frontend, EF Core code-first, and "I do not want to install ASP.NET Core on
my local machine; everything should run in a devcontainer and with `docker compose up`".

## Platform and tooling

**D-01 Docker-only development.** Nothing but Docker (Docker Desktop or OrbStack) and VS Code
with Dev Containers is installed on the host. Two ways to run: `docker compose up --build` runs
the full stack in containers; the devcontainer gives a workspace container with the .NET SDK and
Node for day-to-day development. Even scaffolding (`dotnet new`, `ng new`, EF migrations) was done
inside `mcr.microsoft.com/dotnet/sdk` and `node` containers. Reason: user requirement.

**D-02 .NET 10 (LTS), not .NET 11.** In December 2026 .NET 11 (STS, Nov 2026) is the newest, but
.NET 10 is the long-term-support release with three years of support. A training project benefits
from stability and from packages that have caught up. EF Core 10.0.16 and ASP.NET Core 10.0.16.
`global.json` pins SDK 10.0.100 with `rollForward: latestFeature`.

**D-03 Angular 22.3 with Node 24 LTS.** The Angular packages require Node `^22.22.3 || ^24.15.0 || >=26.0.0`. We use Node 24 LTS. The generated app uses standalone components, signals,
zoneless change detection and Vitest (Angular CLI defaults), no SSR.

**D-04 SQL Server 2022 Developer edition in a container, `platform: linux/amd64`.** The brief
names SQL Server. Microsoft ships no ARM64 image, so on Apple Silicon it runs under Rosetta
emulation (Docker Desktop or OrbStack). 2022 was chosen over 2025 because it is the version known
to run reliably under Rosetta. A healthcheck runs `sqlcmd ... SELECT 1`; .NET services wait for
`service_healthy`.

**D-05 One database per service, one SQL Server instance.** Each service owns a database
(`alms_identity`, `alms_employees`, `alms_projects`, `alms_attendance`, `alms_leaves`), its own
DbContext, migrations and connection string, and no service reads another's tables. There are no
cross-database foreign keys; an `EmployeeId` stored by Leaves is a plain value. Alternative: one
SQL Server container per service. Rejected because each instance needs about 1.5 to 2 GB RAM under
emulation and the Docker VM has 8 GB; isolation of data and schema is what matters, and moving a
database to its own server later only changes a connection string.

**D-06 EF Core code-first, migrations applied at startup.** Migrations live in each service's
`Infrastructure/Data/Migrations`. `Database:MigrateOnStartup=true` (Development settings and
compose) makes the service apply pending migrations at startup, retrying up to 12 times every 5 s
while SQL Server warms up. Existing migrations are never edited; each change adds a new one
(e.g. `IdentityAccess`, `ProjectsAccess`, `AttendanceWorkflow`, `LeaveWorkflow`). Data migrations
back-fill old rows (e.g. unknown statuses become `Pending`).

**D-07 Central package management with pinned versions.** All NuGet versions in
`Directory.Packages.props`; common settings (net10.0, nullable, implicit usings) in
`Directory.Build.props`. Choices: Scalar.AspNetCore 3.4.4 rather than 3.5.1 because 3.5.1 was
published the same day (avoid brand-new releases); Microsoft.Extensions.Http.Resilience 10.11.1
because there is no 10.0.16 build of it; an explicit `Microsoft.Bcl.Cryptography` 10.0.16 pin
because JwtBearer pulled in a version with a known vulnerability (NuGet warning NU1903).
`dotnet-ef` 10.0.16 is a local tool in `.config/dotnet-tools.json`.

**D-08 One Dockerfile for every .NET service.** `docker/dotnet.Dockerfile` takes build args
`PROJECT` and `ASSEMBLY`. It copies only `*.csproj` files first (`COPY --parents`, dockerfile
1.7-labs syntax) so restore is cached until a project file changes, then publishes to the
`aspnet:10.0` runtime image running as the non-root app user on port 8080. The NuGet cache mount
uses `sharing=locked`: without it, the six images building in parallel corrupted the shared cache
("Could not find file ... .nupkg").

**D-09 Gateway on port 5050, not 5000.** macOS AirPlay Receiver listens on port 5000 and answered
with `403 AirTunes`. Host ports: web 4200, gateway 5050, SQL 1433, all overridable in `.env`.

**D-10 nginx serves the Angular build and proxies `/api/` to the gateway.** The browser talks to
one origin, so no CORS configuration is needed. In development `ng serve` uses `proxy.conf.json`
to forward `/api` to `localhost:5050`. SPA fallback with `try_files ... /index.html`.

**D-11 Devcontainer built on the compose file.** `.devcontainer/devcontainer.json` layers
`docker-compose.devcontainer.yml` on top of `docker-compose.yml` and starts only `workspace` and
`sqlserver` (`runServices`). Details and why:
- Image `mcr.microsoft.com/devcontainers/dotnet:10.0` plus the Node 24 feature.
- The default SQL volumes are separate. Records in `alms_mssql-data` do not appear in `alms-devcontainer_mssql-data`.
- Own compose project name `alms-devcontainer`, and `ports: !reset []` on sqlserver, so the
  devcontainer can run at the same time as `docker compose up` without port clashes;
  `forwardPorts` exposes `sqlserver:1433` instead.
- `frontend/node_modules` and the NuGet cache are named volumes: Linux binaries never land on the
  macOS host and file access is faster.
- `initializeCommand: mkdir -p frontend/node_modules`: OrbStack cannot create the mount point for
  a volume nested in a bind mount if the folder is missing (it is gitignored).
- Connection strings, JWT settings and seed credentials come from environment variables in the
  override; `post-create.sh` restores tools, packages and runs `npm ci`.
- `scripts/dev.sh` builds once and runs all six .NET processes and `ng serve` with prefixed logs;
  `.vscode/launch.json` has a compound "Backend (gateway + all services)" debug configuration.

**D-12 OpenAPI and Scalar UI in Development only.** Each service exposes
`/openapi/v1.json` and `/scalar/v1` when `ASPNETCORE_ENVIRONMENT=Development`. Through compose the
services are not published to the host, so the docs are reachable in the devcontainer
(ports 5101 to 5105).

**D-13 Health endpoints.** Every service maps `/health` and `/api/<prefix>/health` (database check
via `AddDbContextCheck`). The gateway's health routes are anonymous. The Angular `/status` page
calls all five through the gateway.

## Architecture

**D-14 Five microservices aligned to the case-study modules.** Identity (`/api/auth`: Login),
Employees (`/api/employees`), Projects (`/api/projects`), Attendance (`/api/attendance`), Leaves
(`/api/leaves`). "Admin" is a role, not a service. Earlier design sketches used the same split.

**D-15 Clean architecture with MVC folder names.** Each service has four projects:
`Domain` (entities and business rules), `Application` (use cases, DTOs, interfaces),
`Infrastructure` (EF Core, repositories, HTTP clients), `Api` (controllers, Program.cs).
References point inwards: Api → Application + Infrastructure, Infrastructure → Application →
Domain. The user then asked for a "clean MVC architecture" and was offered two layouts: (a) keep
the four projects and use MVC folder names inside them, or (b) one Web API project per service
with Controllers/Models/DTOs/Services/Repositories/Data folders (N-layer). The user chose (a).
Folders: `Domain/Entities`; `Application/DTOs` (one record per file), `Application/Interfaces`,
`Application/Services`; `Infrastructure/Data` (DbContext, Configurations, Migrations),
`Infrastructure/Repositories`, `Infrastructure/Clients`; `Api/Controllers`. The Angular app is the
View.

**D-16 DTOs are records; controllers never expose entities.** Application services map entities
to DTO records and accept request records (`CreateXRequest`, `UpdateXRequest`). The user asked
"there are no DTOs?" when they lived in one file per service; D-15 moved them to one file each.

**D-17 Shared building blocks.** `Alms.SharedKernel` (no dependencies): `Entity` base with a
`Guid.CreateVersion7()` id generated in the domain, `IRepository<T>`, `DomainException`,
`NotFoundException`, `ForbiddenException`. `Alms.ServiceDefaults`: generic `EfRepository<T>`,
global exception handler, health checks, OpenAPI, migration helper, service HTTP clients.
`Alms.Auth`: JWT validation, token factory, role and claim constants. `Alms.Auth` was split out so
the gateway does not pull in EF Core and SqlClient.

**D-18 Entities protect their invariants.** Private setters, a private parameterless constructor
for EF, static `Create` factories and methods such as `Approve`/`Reject` that throw
`DomainException` when a rule is broken.

**D-19 YARP gateway with configuration-driven routes.** Routes `/api/<prefix>/{**catch-all}` map
to clusters whose addresses are `localhost:510x` in appsettings (devcontainer) and are overridden
by environment variables in compose (`http://<service>-api:8080/`). Paths pass through unchanged;
each service owns its full `/api/<prefix>` path.

**D-20 Service-to-service calls are synchronous REST.** Options presented: REST with typed
HttpClient, gRPC, or events through a broker (RabbitMQ/MassTransit). The user chose REST: it is
the simplest, uses the existing HTTP stack and is enough at this scale. Calls go directly between
services on the Docker network, not through the gateway. `AddServiceClient<TInterface, TImpl>`
configures the base address from `Services:<Name>`, adds the standard resilience handler (retries
only for GET/HEAD/OPTIONS) and a handler that forwards the caller's bearer token. Interfaces live
in `Application/Interfaces`, implementations in `Infrastructure/Clients`. A failed downstream call
normally becomes a 503 ProblemDetails response, including a downstream 401 or 403. Attendance saves the entry as Pending when an approval lookup fails. See [failure handling](architecture/service-communication.md#failure-handling). Events remain an option for later (D-29).

## Security

**D-21 RBAC with JWTs.** Identity issues HS256 tokens (8 h) with claims `sub`, `name`, `role`
and `employeeId` (when the login is linked to an employee). Passwords are hashed with ASP.NET
Core's `PasswordHasher<T>`. Roles: `Admin`, `Manager`, `Employee`, plus `System` (D-23).

**D-22 Defence in depth.** The gateway validates every token (except login and health routes,
which are anonymous) and rejects missing or invalid ones with 401. Every service validates the
token again with the same key and enforces roles (`[Authorize(Roles = Roles.Admin)]` on directory and project writes). The Manager role label alone grants no team permissions.
Angular guards and role-based navigation are convenience only.

**D-23 Managers are a relationship, plus a System role for jobs.** The brief says an employee
may approve leave or view project attendance "only if the employee is managing other employees".
Attendance checks the caller’s direct reports through `GET /api/employees/{id}/reports`. Leaves uses that list for its pending queue. For individual reviews and employee summaries, Leaves fetches `GET /api/employees/{employeeId}` and compares the employee’s `ManagerId` with the caller’s employee ID. Nobody can review their own request,
admins included. Background jobs (the monthly leave credit) have no user, so the service client
mints a short-lived (5 min, cached) token with role `System`; endpoints a job needs accept it.

**D-24 Admin seeded from configuration.** On every startup, Identity checks the user table. If it is empty, Identity creates an
admin from `Identity:SeedAdmin:UserName/Password` (dev default `admin` / `Admin_Pa55word`).

**D-25 Deferred security work.** Explicitly left for later by the user: refresh tokens and token
revocation (role changes apply when the 8 h token expires), asymmetric RS256 signing (today all
services share one symmetric key), and moving the browser token from `localStorage` to an HttpOnly
cookie (XSS exposure).

**D-26 Development secrets in plain sight.** The SA password, JWT key and seed admin password have
development defaults in compose, `.env.example` and Development settings, all overridable through
`.env`. The repository is public; these values must never be used outside local development.

The shared HS256 key lets every validator issue tokens for any role. All five APIs use the SQL administrator login in Compose, so database ownership is an application convention. See [security](architecture/security.md#before-shared-deployment).

## Errors

**D-27 ProblemDetails everywhere, friendly messages.** A global `IExceptionHandler` maps
`DomainException` → 400, `NotFoundException` → 404, `ForbiddenException` → 403, SQL unique-index
violations (2601/2627) → 400 "already in use", failed downstream calls → 503, anything else → 500
with a generic message (details only in logs). The Angular error interceptor sends 5xx and network
failures to the common `/error` page (case-study requirement) and leaves 4xx to forms, which show
the `detail` inline. Both module agents first added their own 403 filter; at merge time the
exception moved into SharedKernel and the global handler.

## Features

**D-28 Employees and logins.** Admin creates/updates/deletes employees (code, name, email, grade
and manager). Angular offers G1 through G5 for new employees. The API accepts any nonblank grade up to ten trimmed characters. The credit job skips grades without a configured rate. A manager must be another existing employee. One login per employee;
usernames are immutable.

**D-29 Employee and login are created by two calls from the browser.** To keep services
decoupled in the first slice, the admin screen calls Employees, then Identity. If the second call
fails, the employee exists without a login; retrying the login does not duplicate the employee.
Known limitation; an `EmployeeCreated` event is the cleaner fix if a broker is added later.

**D-30 Projects and assignments.** Admin manages projects and assigns employees (unique pair).
Assignment responses include project code and name because Attendance matches on code.

**D-31 Attendance auto-approval.** An entry (employee, project code, date, hours) is Approved on
save when the employee is assigned to a project with that code AND the Leaves service reports no
Pending or Approved leave that date. Otherwise it is Pending for the manager. If either call fails
(404, 503, timeout), the entry stays Pending and the save still succeeds: a check that cannot be
made never approves and never blocks the user. Other rules: one entry per employee, project code
and date (codes compared case-insensitively); at most 24 hours per employee per day; editing
re-runs the rule; reject needs a comment, approve does not; project attendance for day, week (ISO,
Monday to Sunday) and month, all employees for admins, direct reports for managers.

**D-32 Leaves.** Types Casual, Sick, Earned drawing on one balance. Days are working days Monday to
Friday (no public-holiday calendar). Requests may not overlap other Pending/Approved requests.
A request must fit `available − other pending days`. The balance is deducted on approval only.
Approved requests cannot be edited or cancelled by the employee; cancelling a pending request
keeps the row as `Cancelled`. Optimistic concurrency (`rowversion`) means two simultaneous
approvals produce one success and one "reload" 400. Summary by month/year or date range counts
working days inside the range.

**D-33 Monthly leave credit by grade.** `Leaves:MonthlyCredit` (G1 1.0, G2 1.25, G3 1.5, G4 1.75,
G5 2.0). A BackgroundService runs at startup and after every UTC midnight, credits every employee
for the current month if not yet credited, and retries after a minute on failure. A ledger row per
(employee, year, month) with a unique index makes it idempotent and safe with several instances.
Unknown grades get no credit and a warning, so fixing the grade credits them later that month.
Months when the service was down for the whole month are not back-filled. Admin can trigger
`POST /api/leaves/credits/run?year=&month=`.

**D-34 Leave check contract for Attendance.** `GET /api/leaves/check?employeeId=&date=` returns
`{ "hasLeave": bool }`, callable by any signed-in user and System. It was fixed in advance so the
two modules could be built in parallel.

## Frontend

**D-35 Plain Angular, no UI library.** Standalone components, signals, reactive forms, plain SCSS.
Keeps the bundle small and the code readable for a training project.

**D-36 Feature folders with their own routes and navigation.** `features/admin`,
`features/attendance`, `features/leaves`, each with `<x>.routes.ts` (lazy `loadChildren`) and
`<x>.nav.ts` (`NavItem[]` with `roles` and `managerOnly`). The shell composes navigation from
these files, so modules can be built in parallel without touching shared files. Inside Attendance
and Leaves, pages are tabs under one top-bar link.

**D-37 Auth state in a signal service.** `core/auth.ts` keeps the token and user in
`localStorage` and signals (`employeeId()`, `isManager()` loaded from `/reports`), with guards
`authenticated`, `adminOnly`, `hasRole`, `managerOnly`. An interceptor adds the bearer token and
logs out on 401.

## Testing and verification

**D-38 Test pyramid.** xUnit v3 projects per area (`tests/Alms.ServiceDefaults.Tests`,
`Alms.Attendance.Tests`, `Alms.Leaves.Tests`) cover domain rules, application services with fakes,
and API behaviour on `TestServer`. Vitest covers Angular services, guards and components.

**D-39 Every change is verified end to end.** Each slice was run with `docker compose up --build`
and exercised with curl/Python through the gateway: 401/403 paths, happy paths, validation errors,
migrations applied onto an existing database. After merging Attendance and Leaves, a 26-step
scenario proved real auto-approval across Projects and Leaves, idempotent credit, deduction on
approval, permissions and reports. Real-browser checks were done for Leaves only; the Attendance
screens have not been clicked through in a browser.

## Process

**D-40 Built with AI agents working in parallel.** Claude Opus 5.5 led the work (setup, reviews,
merges, integration testing). Slices were delegated: login and admin screens to GPT-6.3 Astra; the
MVC restructure and shared foundation to Claude Opus 5.5; Attendance and Leaves to two Claude Opus
5.5 agents at the same time in separate git worktrees. Parallel work was made safe by building the
shared foundation first, fixing cross-module contracts (D-34) up front, and giving each agent
exclusive ownership of its folders. Every agent's work was reviewed and re-verified before merging.

**D-41 Git workflow.** One branch per slice (`feat/login-admin`, `refactor/mvc-foundation`,
`feat/attendance`, `feat/leaves`), merged into `main` after review, pushed only after the user
saw the result. Commits carry `Co-Authored-By` lines for the agent that wrote them.

## Not built yet

Public holidays, back-filling missed credit months, refresh tokens/RS256/HttpOnly cookies,
events between services, CI, production deployment (the brief mentions Azure), and a real-browser
pass over the Attendance screens.
