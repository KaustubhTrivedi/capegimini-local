# Services and building blocks

This page describes each of the five services, the gateway and the three shared libraries: what each
is responsible for, which data it owns, the routes it serves, what it calls, what runs in the
background, and which classes sit in each layer. Endpoint lists here are summaries; the request and
response formats are in the [API reference](../api/README.md).

Each service registers shared defaults, Application, Infrastructure and controllers. After
building the app, it calls `MapServiceDefaults(routePrefix)` and then
`MapControllers().RequireAuthorization()`. Controller actions require authentication unless
marked `[AllowAnonymous]`. Each service calls `MigrateDatabaseAsync<TContext>()` before
`RunAsync()`. [Identity](../../src/Services/Identity/Alms.Identity.Api/Program.cs) also runs
the admin seeder between those calls.

In the endpoint tables, “manager” means the employee's direct manager. A Manager role alone
does not grant review rights. See [security](security.md) for the checks.

## Layer layout (all services)

| Project | Folders | Contains | References |
| --- | --- | --- | --- |
| `Alms.<Svc>.Domain` | `Entities/` | Entities and enums with their rules | Alms.SharedKernel |
| `Alms.<Svc>.Application` | `DTOs/`, `Interfaces/`, `Services/`, `DependencyInjection.cs` | Use cases, request and response records, interfaces for repositories and other services | Domain |
| `Alms.<Svc>.Infrastructure` | `Data/` (DbContext, `Configurations/`, `Migrations/`), `Repositories/`, `Clients/`, `Jobs/` | EF Core, repositories, typed HTTP clients, background jobs | Application, Alms.ServiceDefaults |
| `Alms.<Svc>.Api` | `Controllers/`, `Program.cs`, `appsettings*.json` | HTTP endpoints and startup | Application, Infrastructure |

Folders that a service does not need are absent (for example only Attendance and Leaves have
`Clients/`, and only Leaves has `Jobs/`).

## Identity

| | |
| --- | --- |
| Responsibility | Logins and token issuance. Admin management of logins. |
| Owned data | `alms_identity.UserAccounts` |
| Route prefix | `/api/auth` |
| Connection string | `ConnectionStrings:IdentityDb` |
| Outbound calls | None |
| Background work | `AdminSeeder` checks at startup and creates an Admin only when the user table is empty |

Main endpoints ([details](../api/identity.md)):

| Method and path | Who | Purpose |
| --- | --- | --- |
| `POST /api/auth/login` | Anonymous | Check username and password, return `{ accessToken, expiresAt, user }` |
| `GET /api/auth/users`, `GET /api/auth/users/{id}` | Admin | List or read logins |
| `POST /api/auth/users` | Admin | Create a login (username, email, role, password, optional employee id) |
| `PUT /api/auth/users/{id}` | Admin | Change email, role, employee link, optionally the password. The username cannot change. |
| `DELETE /api/auth/users/{id}` | Admin | Delete a login |

Layers:

| Layer | Main classes |
| --- | --- |
| Domain | [`UserAccount`](../../src/Services/Identity/Alms.Identity.Domain/Entities/UserAccount.cs): `Create`, `Update` (role must be Admin, Manager or Employee), `SetPasswordHash` |
| Application | [`UserAccountService`](../../src/Services/Identity/Alms.Identity.Application/Services/UserAccountService.cs) (`IUserAccountService`): CRUD, `AuthenticateAsync` with `IPasswordHasher<UserAccount>`; DTOs `LoginRequest`, `LoginResponse`, `UserAccountDto`, `CreateUserAccountRequest`, `UpdateUserAccountRequest` |
| Infrastructure | `IdentityDbContext`, `UserAccountConfiguration`, [`AdminSeeder`](../../src/Services/Identity/Alms.Identity.Infrastructure/Data/AdminSeeder.cs), `EfRepository<UserAccount>` registered as `IRepository<UserAccount>` |
| Api | [`LoginController`](../../src/Services/Identity/Alms.Identity.Api/Controllers/LoginController.cs) (8-hour tokens through `JwtTokenFactory`), [`UserAccountsController`](../../src/Services/Identity/Alms.Identity.Api/Controllers/UserAccountsController.cs) (`[Authorize(Roles = Roles.Admin)]`) |

Identity does not call Employees to check that `EmployeeId` exists. The admin screen creates the
employee first and then the login with the new id (D-29,
[ADR 0023](../adr/0023-creating-employees-and-logins-from-the-browser.md)).

## Employees

| | |
| --- | --- |
| Responsibility | Employee master data and the manager relationship |
| Owned data | `alms_employees.Employees` |
| Route prefix | `/api/employees` |
| Connection string | `ConnectionStrings:EmployeesDb` |
| Outbound calls | None |
| Background work | None |

Main endpoints ([details](../api/employees.md)):

| Method and path | Who | Purpose |
| --- | --- | --- |
| `GET /api/employees`, `GET /api/employees/{id}` | Any signed-in caller, including System | List or read employees |
| `GET /api/employees/me` | Signed-in user | The caller's own record from the `employeeId` claim; 404 when the login has none |
| `GET /api/employees/{id}/reports` | The employee themselves, Admin, System | Direct reports (employees whose `ManagerId` is `id`) |
| `POST`, `PUT /{id}`, `DELETE /{id}` | Admin | Maintain employees. A manager must be an existing employee and not the employee themselves. |

Layers:

| Layer | Main classes |
| --- | --- |
| Domain | [`Employee`](../../src/Services/Employees/Alms.Employees.Domain/Entities/Employee.cs): `Create`, `Update` (required fields, length limits, not own manager) |
| Application | [`EmployeeService`](../../src/Services/Employees/Alms.Employees.Application/Services/EmployeeService.cs) (`IEmployeeService`): CRUD, `ListReportsAsync`, manager-exists check; DTOs `EmployeeDto`, `CreateEmployeeRequest`, `UpdateEmployeeRequest` |
| Infrastructure | `EmployeesDbContext`, `EmployeeConfiguration`, `EfRepository<Employee>` |
| Api | [`EmployeesController`](../../src/Services/Employees/Alms.Employees.Api/Controllers/EmployeesController.cs) |

The grade is stored as free text of up to 10 characters. The server does not restrict it to G1 to G5;
the Angular form offers only those values, and the Leaves credit job skips grades it has no rate for.

## Projects

| | |
| --- | --- |
| Responsibility | Projects and which employees are assigned to them |
| Owned data | `alms_projects.Projects`, `alms_projects.Assignments` |
| Route prefix | `/api/projects` |
| Connection string | `ConnectionStrings:ProjectsDb` |
| Outbound calls | None |
| Background work | None |

Main endpoints ([details](../api/projects.md)):

| Method and path | Who | Purpose |
| --- | --- | --- |
| `GET /api/projects`, `GET /api/projects/{id}` | Any signed-in caller | List or read projects |
| `POST`, `PUT /{id}`, `DELETE /{id}` | Admin | Maintain projects. Deleting a project deletes its assignments (cascade). |
| `GET /api/projects/assignments?employeeId=` | Any signed-in caller, including System | The projects an employee is assigned to, with `projectCode` and `projectName` |
| `GET /api/projects/{id}/assignments` | Any signed-in caller | The employees assigned to a project |
| `POST /api/projects/{id}/assignments` | Admin | Assign an employee (`{ employeeId }`); a duplicate pair is a 400 |
| `DELETE /api/projects/{id}/assignments/{employeeId}` | Admin | Remove an assignment |

Layers:

| Layer | Main classes |
| --- | --- |
| Domain | [`Project`](../../src/Services/Projects/Alms.Projects.Domain/Entities/Project.cs), [`ProjectAssignment`](../../src/Services/Projects/Alms.Projects.Domain/Entities/ProjectAssignment.cs) (composite key, no `Entity` base) |
| Application | `ProjectService` (`IProjectService`), [`AssignmentService`](../../src/Services/Projects/Alms.Projects.Application/Services/AssignmentService.cs) (`IAssignmentService`), `IAssignmentRepository`; DTOs `ProjectDto`, `AssignmentDto`, `CreateProjectRequest`, `UpdateProjectRequest`, `AssignEmployeeRequest` |
| Infrastructure | [`ProjectsDbContext`](../../src/Services/Projects/Alms.Projects.Infrastructure/Data/ProjectsDbContext.cs) (assignment mapping is in `OnModelCreating`), `ProjectConfiguration`, [`AssignmentRepository`](../../src/Services/Projects/Alms.Projects.Infrastructure/Repositories/AssignmentRepository.cs) (joins projects to return code and name) |
| Api | [`ProjectsController`](../../src/Services/Projects/Alms.Projects.Api/Controllers/ProjectsController.cs), [`AssignmentsController`](../../src/Services/Projects/Alms.Projects.Api/Controllers/AssignmentsController.cs) |

Projects does not check with Employees that an assigned `employeeId` exists.

## Attendance

| | |
| --- | --- |
| Responsibility | Daily hours per project code, auto-approval, manager review, project attendance reports |
| Owned data | `alms_attendance.AttendanceEntries` |
| Route prefix | `/api/attendance` |
| Connection string | `ConnectionStrings:AttendanceDb` |
| Outbound calls | Projects (`GET api/projects/assignments`), Leaves (`GET api/leaves/check`), Employees (`GET api/employees/{id}/reports`) |
| Background work | None |

Main endpoints ([details](../api/attendance.md), rules in [attendance.md](../attendance.md)):

| Method and path | Who | Purpose |
| --- | --- | --- |
| `GET /api/attendance/mine?from=&to=` | Login linked to an employee | Own entries, default the current month, at most 366 days |
| `POST /api/attendance`, `PUT /{id}`, `DELETE /{id}` | The entry's employee | Save `{ projectCode, date, hours }`; the auto-approval rule runs on every save |
| `GET /api/attendance/{id}` | Owner, their manager, Admin | One entry |
| `GET /api/attendance/pending` | Admin sees all, others see direct reports only (possibly empty) | Entries waiting for review |
| `POST /api/attendance/{id}/approve`, `/reject` | Admin or the employee's manager, never the employee | Review; reject needs a comment |
| `GET /api/attendance/projects/{projectCode}?period=day\|week\|month&date=` | Admin (all), manager (direct reports) | Entries and hour totals for a project code |

Layers:

| Layer | Main classes |
| --- | --- |
| Domain | [`AttendanceEntry`](../../src/Services/Attendance/Alms.Attendance.Domain/Entities/AttendanceEntry.cs) (`Create`, `Update`, `Approve`, `Reject`, `NormalizeProjectCode`, `IsAutoApproved`), `AttendanceStatus` |
| Application | [`AttendanceService`](../../src/Services/Attendance/Alms.Attendance.Application/Services/AttendanceService.cs) (`IAttendanceService`), [`AutoApprovalPolicy`](../../src/Services/Attendance/Alms.Attendance.Application/Services/AutoApprovalPolicy.cs) (`IAutoApprovalPolicy`), client interfaces `IProjectsClient`, `ILeavesClient`, `IEmployeesClient`; DTOs including `Caller`, `SaveAttendanceEntryRequest`, `ReviewAttendanceRequest`, `AttendanceEntryDto`, `ProjectAttendanceDto` |
| Infrastructure | `AttendanceDbContext`, `AttendanceEntryConfiguration`, `EfRepository<AttendanceEntry>`, clients [`ProjectsClient`](../../src/Services/Attendance/Alms.Attendance.Infrastructure/Clients/ProjectsClient.cs), [`LeavesClient`](../../src/Services/Attendance/Alms.Attendance.Infrastructure/Clients/LeavesClient.cs), [`EmployeesClient`](../../src/Services/Attendance/Alms.Attendance.Infrastructure/Clients/EmployeesClient.cs) |
| Api | [`AttendanceController`](../../src/Services/Attendance/Alms.Attendance.Api/Controllers/AttendanceController.cs): builds a `Caller` (login id from `sub`, `employeeId` claim, `IsAdmin`) and passes it to the service |

`IEmployeesClient.GetAsync` (read one employee) is implemented but not called by any Attendance code
today; only `GetReportsAsync` is used.

## Leaves

| | |
| --- | --- |
| Responsibility | Leave requests, balances, review with deduction, reports, the leave check for Attendance, monthly credit by grade |
| Owned data | `alms_leaves.LeaveRequests`, `alms_leaves.LeaveBalances`, `alms_leaves.LeaveCredits` |
| Route prefix | `/api/leaves` |
| Connection string | `ConnectionStrings:LeavesDb` |
| Outbound calls | Employees (`GET api/employees`, `GET api/employees/{id}`, `GET api/employees/{id}/reports`) |
| Background work | `MonthlyCreditJob` (a `BackgroundService`), on unless `Leaves:CreditJob:Enabled` is `false` |

Main endpoints ([details](../api/leaves.md), rules in [leaves.md](../leaves.md)):

| Method and path | Who | Purpose |
| --- | --- | --- |
| `GET /api/leaves/mine`, `GET /api/leaves/balance` | Login linked to an employee | Own requests; balance with available, pending, requestable, credited and taken days |
| `POST /api/leaves`, `PUT /{id}`, `DELETE /{id}` | The request's employee | Create, change or cancel a Pending request |
| `GET /api/leaves/{id}` | Owner, their manager, Admin | One request |
| `GET /api/leaves/pending` | Admin sees all, others see direct reports only (possibly empty) | Requests waiting for review, with employee names |
| `POST /api/leaves/{id}/approve`, `/reject` | Admin or the employee's manager, never the employee | Approve deducts the days; reject needs a comment |
| `GET /api/leaves/summary?employeeId=&year=&month=&from=&to=` | Self, the employee's manager, Admin | Approved leave in a range |
| `GET /api/leaves/check?employeeId=&date=` | Any signed-in caller, including System | `{ "hasLeave": bool }` for Attendance |
| `POST /api/leaves/credits/run?year=&month=` | Admin, System | Run the monthly credit now |

Layers:

| Layer | Main classes |
| --- | --- |
| Domain | [`LeaveRequest`](../../src/Services/Leaves/Alms.Leaves.Domain/Entities/LeaveRequest.cs), [`LeaveBalance`](../../src/Services/Leaves/Alms.Leaves.Domain/Entities/LeaveBalance.cs) (`Credit`, `Deduct`), [`LeaveCredit`](../../src/Services/Leaves/Alms.Leaves.Domain/Entities/LeaveCredit.cs), `LeaveStatus`, `LeaveType`, [`WorkingDays`](../../src/Services/Leaves/Alms.Leaves.Domain/Entities/WorkingDays.cs) |
| Application | [`LeaveRequestService`](../../src/Services/Leaves/Alms.Leaves.Application/Services/LeaveRequestService.cs), [`LeaveCreditService`](../../src/Services/Leaves/Alms.Leaves.Application/Services/LeaveCreditService.cs), [`LeaveCreditOptions`](../../src/Services/Leaves/Alms.Leaves.Application/Options/LeaveCreditOptions.cs) (`Leaves:MonthlyCredit`), interfaces `ILeaveRequestRepository`, `ILeaveBalanceRepository`, `IEmployeesClient`; DTOs including `LeaveActor`, `LeaveBalanceDto`, `LeaveCheckDto`, `CreditRunResultDto` |
| Infrastructure | `LeavesDbContext` (stores `DateTime` as UTC), configurations for the three tables, [`LeaveRequestRepository`](../../src/Services/Leaves/Alms.Leaves.Infrastructure/Repositories/LeaveRequestRepository.cs), [`LeaveBalanceRepository`](../../src/Services/Leaves/Alms.Leaves.Infrastructure/Repositories/LeaveBalanceRepository.cs), [`EmployeesClient`](../../src/Services/Leaves/Alms.Leaves.Infrastructure/Clients/EmployeesClient.cs), [`MonthlyCreditJob`](../../src/Services/Leaves/Alms.Leaves.Infrastructure/Jobs/MonthlyCreditJob.cs) |
| Api | [`LeaveRequestsController`](../../src/Services/Leaves/Alms.Leaves.Api/Controllers/LeaveRequestsController.cs) (builds a `LeaveActor`: employee id, user name, `IsAdmin`), [`LeaveCreditsController`](../../src/Services/Leaves/Alms.Leaves.Api/Controllers/LeaveCreditsController.cs) (`[Authorize(Roles = Roles.AdminOrSystem)]`) |

Leaves uses its own repository interfaces instead of the generic `IRepository<T>` because requests and
balances share one unit of work (approval changes both in one `SaveChanges`) and because concurrency
and duplicate-key errors need special handling.

## Gateway

| | |
| --- | --- |
| Responsibility | Single entry point for `/api/*`. Validates tokens, then forwards to the owning service. |
| Code | [`src/Gateway/Alms.Gateway/Program.cs`](../../src/Gateway/Alms.Gateway/Program.cs), routes in [`appsettings.json`](../../src/Gateway/Alms.Gateway/appsettings.json) |
| Owned data | None |
| References | Alms.Auth and `Yarp.ReverseProxy` 2.3.0 only, so no EF Core or SqlClient in the image |

`Program.cs` adds YARP with `LoadFromConfig(ReverseProxy)`, a health check, and
`AddJwtAuthentication()`; it maps `/health` and the proxy. The route table:

| Route | Match | Cluster | Authorization policy |
| --- | --- | --- | --- |
| `login` | `POST /api/auth/login` | identity | `anonymous` |
| `<svc>-route-health` (5 routes) | `/api/<prefix>/health` | the service | `anonymous` |
| `<svc>-route` (5 routes) | `/api/<prefix>/{**catch-all}` | the service | `default` (authenticated user) |

YARP picks the most specific route, so the login and health routes win over the catch-all. Paths are
not rewritten: each service owns its full `/api/<prefix>` path. Cluster addresses are
`http://localhost:5101/` to `http://localhost:5105/` in `appsettings.json` (devcontainer) and
`http://<service>-api:8080/` in compose through `ReverseProxy__Clusters__<name>__Destinations__primary__Address`
environment variables. The gateway has no exception handler and no retries of its own.

## Alms.SharedKernel

[`src/BuildingBlocks/Alms.SharedKernel`](../../src/BuildingBlocks/Alms.SharedKernel/Alms.SharedKernel.csproj), no package or project references.

| Type | Purpose |
| --- | --- |
| [`Entity`](../../src/BuildingBlocks/Alms.SharedKernel/Entity.cs) | Base class with `Guid Id = Guid.CreateVersion7()`, so ids are created in the domain, are time-ordered and need no database round trip |
| [`IRepository<T>`](../../src/BuildingBlocks/Alms.SharedKernel/IRepository.cs) | List, find, get by id, exists, add, remove, save |
| [`DomainException`, `NotFoundException`, `ForbiddenException`](../../src/BuildingBlocks/Alms.SharedKernel/Exceptions.cs) | Mapped to 400, 404 and 403 by the global exception handler |

## Alms.ServiceDefaults

[`src/BuildingBlocks/Alms.ServiceDefaults`](../../src/BuildingBlocks/Alms.ServiceDefaults/Alms.ServiceDefaults.csproj), references Alms.Auth and Alms.SharedKernel.

| Type | Purpose |
| --- | --- |
| [`ServiceDefaultsExtensions.AddServiceDefaults`](../../src/BuildingBlocks/Alms.ServiceDefaults/ServiceDefaultsExtensions.cs) | JWT authentication, ProblemDetails, `GlobalExceptionHandler`, OpenAPI, health checks |
| `MapServiceDefaults(routePrefix)` | Exception handler, authentication, authorization middleware; `/openapi/v1.json` and `/scalar/v1` in Development only; health at `/health` and `/api/<prefix>/health` |
| `MigrateDatabaseAsync<TContext>()` | Applies migrations when `Database:MigrateOnStartup` is true; 12 attempts, 5 s apart |
| [`GlobalExceptionHandler`](../../src/BuildingBlocks/Alms.ServiceDefaults/GlobalExceptionHandler.cs) | Exception to ProblemDetails mapping (see [request-flow.md](request-flow.md#error-mapping)) |
| [`EfRepository<T>`](../../src/BuildingBlocks/Alms.ServiceDefaults/Persistence/EfRepository.cs) | Generic `IRepository<T>` over any `DbContext`; list queries use `AsNoTracking` |
| [`ServiceClientExtensions.AddServiceClient`](../../src/BuildingBlocks/Alms.ServiceDefaults/Http/ServiceClientExtensions.cs), [`ServiceAuthorizationHandler`](../../src/BuildingBlocks/Alms.ServiceDefaults/Http/ServiceAuthorizationHandler.cs), [`SystemTokenProvider`](../../src/BuildingBlocks/Alms.ServiceDefaults/Http/SystemTokenProvider.cs) | Typed HTTP clients to other services (see [service-communication.md](service-communication.md)) |

Each service's Infrastructure adds the database check: `AddHealthChecks().AddDbContextCheck<TContext>("database")`.

## Alms.Auth

[`src/BuildingBlocks/Alms.Auth`](../../src/BuildingBlocks/Alms.Auth/Alms.Auth.csproj), references `Microsoft.AspNetCore.Authentication.JwtBearer` and a pinned `Microsoft.Bcl.Cryptography` 10.0.16 (overrides a vulnerable transitive version, NuGet warning NU1903).

| Type | Purpose |
| --- | --- |
| [`JwtAuthentication.AddJwtAuthentication`](../../src/BuildingBlocks/Alms.Auth/JwtAuthentication.cs) | Reads `Jwt:SigningKey` (at least 32 bytes), `Jwt:Issuer`, `Jwt:Audience`; sets up JWT bearer validation; registers `JwtSettings` and `JwtTokenFactory` |
| [`JwtTokenFactory`](../../src/BuildingBlocks/Alms.Auth/JwtTokenFactory.cs) | Signs tokens with HS256 |
| [`AlmsClaims`](../../src/BuildingBlocks/Alms.Auth/AlmsClaims.cs) | Claim names `sub`, `name`, `role`, `employeeId`; helpers `GetEmployeeId()` and `IsAdminOrSystem()` |
| [`Roles`](../../src/BuildingBlocks/Alms.Auth/Roles.cs) | `Admin`, `Manager`, `Employee`, `System`, and `AdminOrSystem` for attributes |

The split from ServiceDefaults exists so the gateway can validate tokens without pulling in EF Core
(D-17, [ADR 0016](../adr/0016-shared-building-blocks.md)).

## Frontend

The Angular app is not a service but it is the only client. It lives in [`frontend/src/app`](../../frontend/src/app/app.routes.ts):
`core/` (auth service, guards, interceptors, nav types), `features/admin`, `features/attendance`,
`features/leaves` (each with `<x>.routes.ts` and `<x>.nav.ts`), and `pages/` (login, status, error).
All API calls use relative `/api/...` URLs, so the same build works behind nginx and behind
`ng serve` with [`proxy.conf.json`](../../frontend/proxy.conf.json). See
[ADR 0026](../adr/0026-angular-frontend-structure.md).
