# Project structure

Start with [Alms.slnx](../../Alms.slnx) for .NET projects and [frontend](../../frontend/) for the Angular application. Each service owns its domain, use cases, storage and HTTP interface. This keeps changes to one database inside its owning service.

## Repository map

The tree groups each service's four projects under its module. The next tree expands the repeated folders. Generated build and dependency directories are omitted.

```text
.
├── .config/                     Local dotnet-ef tool manifest
├── .devcontainer/               Workspace definition, Compose overlay and restore script
├── .vscode/                     Debug profiles and build tasks
├── docker/                      Shared .NET image build
├── docs/                        Index, decision log and legacy module links
│   ├── adr/                     Numbered architecture decisions
│   ├── api/                     HTTP contracts and errors
│   ├── architecture/            System design and data flows
│   ├── guides/                  Developer workflows
│   ├── reference/               Configuration and source layout
│   ├── user-guide/              Role-specific walkthroughs
│   └── wiki/                    GitHub wiki pages
├── frontend/                    Angular workspace, image and proxy settings
│   ├── .vscode/                 Frontend editor settings and tasks
│   ├── public/                  Static assets
│   └── src/                     Browser entry point and global styles
│       └── app/                 Shell, routes, navigation and providers
│           ├── core/            Auth, guards, interceptors and navigation types
│           ├── features/        Lazy-loaded business areas
│           │   ├── admin/       Employee, login and project administration
│           │   ├── attendance/  Time entry, review and project reports
│           │   └── leaves/      Requests, balance, review and reports
│           ├── pages/           Login and application-wide pages
│           │   ├── error/       Common failure screen
│           │   └── status/      Service health screen
│           └── shared/          Reusable UI components
├── scripts/                     Development and repository automation
├── src/                         Backend source
│   ├── BuildingBlocks/          Libraries shared by processes
│   │   ├── Alms.Auth/           JWT signing, validation, claims and roles
│   │   ├── Alms.SharedKernel/   Entity base, repository contract and exceptions
│   │   └── Alms.ServiceDefaults/ Error handling, health, OpenAPI and migrations
│   │       ├── Http/            Typed clients, bearer forwarding and job tokens
│   │       └── Persistence/     Generic EF repository
│   ├── Gateway/                 HTTP entry point
│   │   └── Alms.Gateway/       YARP host and route configuration
│   │       └── Properties/     Local HTTP launch profile
│   └── Services/                Five independently hosted modules
│       ├── Identity/           Accounts, password verification and login
│       ├── Employees/          Directory, grades and reporting lines
│       ├── Projects/           Projects and employee assignments
│       ├── Attendance/         Hours, auto-approval and reporting
│       └── Leaves/             Requests, balances and monthly credits
└── tests/                       Backend xUnit projects
    ├── Alms.Attendance.Tests/  Attendance rules and application tests
    ├── Alms.Leaves.Tests/      Leave domain, application and API tests
    └── Alms.ServiceDefaults.Tests/ HTTP clients and exception mapping
```

The root [SDK selection](../../global.json), [build properties](../../Directory.Build.props) and [package versions](../../Directory.Packages.props) keep .NET projects aligned. [Compose](../../docker-compose.yml) connects the services, gateway, SQL Server and web server. See [configuration](configuration.md) for runtime settings.

## Where new backend code belongs

Substitute the module name for `X`. For example, [Leaves](../../src/Services/Leaves/) contains all four projects and the optional job, repository, client and options folders.

```text
src/Services/X/
├── Alms.X.Api/                 Program.cs, middleware, startup and settings
│   ├── Controllers/            HTTP routes, binding, status codes and caller claims
│   └── Properties/             Local HTTP launch profile
├── Alms.X.Application/         Use cases and application registrations
│   ├── DTOs/                   Request, response and caller records
│   ├── Interfaces/             Service, repository and client contracts
│   ├── Options/                Typed policy settings (Leaves)
│   └── Services/               Use cases, relationship checks and DTO mapping
├── Alms.X.Domain/              Business model independent of HTTP and EF
│   └── Entities/               Entities, status enums and invariant checks
└── Alms.X.Infrastructure/      External implementations and registrations
    ├── Clients/                REST adapters (Attendance and Leaves)
    ├── Data/                   Service DbContext and Identity's admin seeder
    │   ├── Configurations/     EF mappings, lengths and indexes
    │   └── Migrations/         EF-generated schema changes and model snapshot
    ├── Jobs/                   Scheduled credit worker (Leaves)
    └── Repositories/           Specialized queries (Projects and Leaves)
```

## Project references

Arrows point from the referencing project to its dependency. The four layer nodes repeat for each service. The test arrows apply only to the named module. These are direct `ProjectReference` edges, so a runtime REST call does not appear here.

```mermaid
flowchart LR
  Api["Alms.X.Api"] --> App["Alms.X.Application"]
  Api --> Infra["Alms.X.Infrastructure"]
  Infra --> App
  App --> Domain["Alms.X.Domain"]
  Domain --> Kernel["Alms.SharedKernel"]
  Infra --> Defaults["Alms.ServiceDefaults"]
  Defaults --> Kernel
  Defaults --> Auth["Alms.Auth"]
  Gateway["Alms.Gateway"] --> Auth
  AttendanceTests["Alms.Attendance.Tests"] --> App
  LeavesTests["Alms.Leaves.Tests"] --> Api
  DefaultsTests["Alms.ServiceDefaults.Tests"] --> Defaults
```

The gateway references only Auth, so it avoids EF dependencies. A new cross-service operation needs an HTTP contract and a typed client in the calling service. Keep the other service's projects and database out of its dependency graph.

## Naming and placement

| Change | Convention and example |
|---|---|
| Namespace | Match project and folder, for example `Alms.Attendance.Application.Services` for [AttendanceService](../../src/Services/Attendance/Alms.Attendance.Application/Services/AttendanceService.cs). |
| Endpoint | Add an action to `XController` in Api. Inject an application interface and keep business rules in the use case or entity. Add a gateway route only for a new prefix. |
| Contract | Use one record per file. `CreateEmployeeRequest` and `UpdateEmployeeRequest` distinguish writes. `SaveAttendanceEntryRequest` shares one shape. Return `EmployeeDto` or a named response such as `LoginResponse`. |
| Business rule | Put single-entity invariants in factory or state-change methods. Use Application services for checks requiring other records or clients. |
| Implementation | Pair `IEmployeeService` with `EmployeeService`. Register use cases in Application `DependencyInjection.cs` and EF, clients and jobs in Infrastructure `DependencyInjection.cs`. |
| Database change | Update the mapping, then add a migration to the owning Infrastructure project. See the [migration guide](../guides/database-and-migrations.md). |
| Browser feature | Add standalone components, API calls, `<feature>.routes.ts` and `<feature>.nav.ts` under [features](../../frontend/src/app/features/). Connect them in `app.routes.ts` and `app.nav.ts`. Keep guards in core and enforce access on the server. |
| Tests | Use `tests/Alms.<Area>.Tests` for xUnit and colocated `*.spec.ts` for Angular Vitest. Add new .NET projects to the solution. See the [testing guide](../guides/testing.md). |
