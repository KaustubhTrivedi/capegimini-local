# Attendance & Leave Management System (ALMS)

Microservices on ASP.NET Core (.NET 10 LTS) with clean architecture, a YARP API gateway, EF Core
code-first migrations on SQL Server, and an Angular 22 frontend.

Nothing needs to be installed on your machine except Docker (Docker Desktop or OrbStack) and,
for option 2, VS Code with the Dev Containers extension.

## Option 1: run everything with Docker Compose

```bash
docker compose up --build
```

| What                       | URL                     |
| -------------------------- | ----------------------- |
| Angular app (nginx)        | http://localhost:4200   |
| API gateway (YARP)         | http://localhost:5050   |
| SQL Server (user `sa`)     | localhost,1433          |

Each service applies its EF Core migrations on startup, so the five databases are created on
the first run. Data persists in the `mssql-data` volume (`docker compose down -v` wipes it).

Port 5000 is avoided on purpose: macOS AirPlay Receiver listens on it.

## Option 2: develop in the devcontainer

1. Open this folder in VS Code and run **Dev Containers: Reopen in Container**.
2. The first start installs NuGet packages, `dotnet-ef` and `node_modules` (in Docker volumes,
   not on your Mac).
3. Run everything with hot ports forwarded to your Mac:

   ```bash
   ./scripts/dev.sh
   ```

   Or debug the backend from the Run and Debug panel with **Backend (gateway + all services)**,
   and run `npx ng serve` from `frontend/`.

The devcontainer starts only the `workspace` and `sqlserver` containers, under its own compose
project (`alms-devcontainer`), so it can run alongside `docker compose up` without port clashes.

| Process            | Port in devcontainer | API docs (Development)          |
| ------------------ | -------------------- | ------------------------------- |
| Angular `ng serve` | 4200                 |                                 |
| Gateway            | 5050                 |                                 |
| Identity API       | 5101                 | http://localhost:5101/scalar/v1 |
| Employees API      | 5102                 | http://localhost:5102/scalar/v1 |
| Projects API       | 5103                 | http://localhost:5103/scalar/v1 |
| Attendance API     | 5104                 | http://localhost:5104/scalar/v1 |
| Leaves API         | 5105                 | http://localhost:5105/scalar/v1 |

## Layout

```
Alms.slnx
docker-compose.yml               full stack
docker/dotnet.Dockerfile         one Dockerfile for every .NET service (PROJECT/ASSEMBLY build args)
.devcontainer/                   devcontainer.json + compose override (workspace container)
scripts/dev.sh                   runs all services + ng serve inside the devcontainer
frontend/                        Angular 22 app (+ Dockerfile, nginx.conf, proxy.conf.json)
src/
  BuildingBlocks/
    Alms.SharedKernel/           Entity, IRepository<T>, domain exceptions (no dependencies)
    Alms.Auth/                   JWT validation + token minting, Roles, AlmsClaims (no EF Core)
    Alms.ServiceDefaults/        ProblemDetails error handler, health, OpenAPI, migrations, EfRepository
  Gateway/Alms.Gateway/          YARP: /api/{auth|employees|projects|attendance|leaves}/** -> service
  Services/<Name>/
    Alms.<Name>.Domain/          Entities/        entity classes and business rules
    Alms.<Name>.Application/     DTOs/            one request/response record per file
                                 Interfaces/      I<X>Service, repository and client interfaces
                                 Services/        implementations, registered in DependencyInjection.cs
    Alms.<Name>.Infrastructure/  Data/            DbContext, Configurations/, Migrations/
                                 Repositories/    service-specific repositories (EfRepository<T> covers the rest)
                                 Clients/         typed HTTP clients for other services
    Alms.<Name>.Api/             Controllers/     depend on Application interfaces only
```

Services and their databases:

| Service    | Gateway route         | Database          |
| ---------- | --------------------- | ----------------- |
| Identity   | `/api/auth/**`        | `alms_identity`   |
| Employees  | `/api/employees/**`   | `alms_employees`  |
| Projects   | `/api/projects/**`    | `alms_projects`   |
| Attendance | `/api/attendance/**`  | `alms_attendance` |
| Leaves     | `/api/leaves/**`      | `alms_leaves`     |

Every service also answers `GET /api/<route>/health` through the gateway. The public Angular status page at `/status` shows these.

## Code-first migrations

Run inside the devcontainer (connection strings are already set as environment variables there):

```bash
dotnet ef migrations add <Name> \
  -p src/Services/Leaves/Alms.Leaves.Infrastructure \
  -s src/Services/Leaves/Alms.Leaves.Api \
  -o Data/Migrations
```

Migrations apply automatically on service start when `Database:MigrateOnStartup` is `true`
(set in `appsettings.Development.json` and in `docker-compose.yml`). To apply them by hand:
`dotnet ef database update -p ... -s ...`.

## Errors

Services return RFC 7807 ProblemDetails with a user-friendly `detail`: 400 for broken business
rules (`DomainException`), 404 for `NotFoundException`, 500 for anything else. The Angular error
interceptor sends 5xx and network failures to the common error page (`/error`).

## Configuration

Copy `.env.example` to `.env` to change the SA password or host ports. SQL Server runs as
`linux/amd64` (no ARM image exists); on Apple Silicon it runs through Rosetta.

## Login and administration

Open http://localhost:4200 and sign in with `admin` / `Admin_Pa55word` on a fresh development database.
Identity creates this administrator only when the user table is empty. Changing the seed settings
does not reset an existing password. Accounts from the original skeleton have no password hash
and cannot sign in until an administrator sets a password. If that is the only data in a disposable
training instance, start with a fresh Compose project to get a seeded administrator.

Set `SEED_ADMIN_USERNAME`, `SEED_ADMIN_PASSWORD`, `JWT_SIGNING_KEY` (at least 32 UTF-8 bytes),
`JWT_ISSUER` and `JWT_AUDIENCE` in `.env` for Compose. Use the same JWT settings across the gateway
and services. The checked-in defaults are for local development only. Replace them before exposing
the stack. The client stores the bearer token in localStorage. Tokens expire after eight hours.
Logout clears the local session. Password changes, deletions and role changes do not revoke issued
tokens, so sign in again to pick up a new role.

Admins land on Employees and can manage logins, projects and project assignments. Managers and
Employees land on a home page and can read employees, projects and assignments. Attendance and
leave workflows, including approvals and monthly leave credits, are still pending.

| Endpoint | Methods | Access |
| --- | --- | --- |
| `/api/auth/login` | POST with `userName` and `password` | Public |
| `/health`, `/api/{service}/health` | GET | Public |
| `/api/auth/users`, `/api/auth/users/{id}` | GET list or one, POST collection, PUT or DELETE one | Admin |
| `/api/employees`, `/api/projects` | GET list, POST create | Signed-in reads, Admin writes |
| `/api/employees/{id}`, `/api/projects/{id}` | GET, PUT, DELETE | Signed-in reads, Admin writes |
| `/api/projects/{id}/assignments` | GET, POST with `employeeId` | Signed-in reads, Admin writes |
| `/api/projects/{id}/assignments/{employeeId}` | DELETE | Admin |
| `/api/projects/assignments?employeeId={id}` | GET | Signed-in users |

Login returns `accessToken`, `expiresAt` and `user`. Send `Authorization: Bearer <accessToken>` on
protected requests. Create a login with `userName`, `email`, `role`, `password` and optional
`employeeId`. Each employee can have one login. PUT replaces email, role and employee link,
and accepts an optional password reset. Usernames are fixed.

### Partial saves

The employee form saves the employee first, then writes the linked login to Identity. The two
requests have no shared transaction. If the second fails, edit the existing employee and retry
the login details. The table shows “No login” for unlinked employees. Deleting through the UI
removes assignments, then the login, then the employee. A failed step may leave earlier changes
in place. Reload and check remaining records before retrying. Direct API callers must handle
this cleanup themselves. Services do not check employee IDs across databases. Deleting a project
cascades to its assignments in the Projects database.
