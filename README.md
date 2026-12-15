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
    Alms.ServiceDefaults/        ProblemDetails error handler, health, OpenAPI, migrations, EfRepository
  Gateway/Alms.Gateway/          YARP: /api/{auth|employees|projects|attendance|leaves}/** -> service
  Services/<Name>/
    Alms.<Name>.Domain/          entities and business rules
    Alms.<Name>.Application/     use cases, DTOs (depends on Domain)
    Alms.<Name>.Infrastructure/  EF Core DbContext, configurations, Migrations/
    Alms.<Name>.Api/             controllers, Program.cs
```

Services and their databases:

| Service    | Gateway route         | Database          |
| ---------- | --------------------- | ----------------- |
| Identity   | `/api/auth/**`        | `alms_identity`   |
| Employees  | `/api/employees/**`   | `alms_employees`  |
| Projects   | `/api/projects/**`    | `alms_projects`   |
| Attendance | `/api/attendance/**`  | `alms_attendance` |
| Leaves     | `/api/leaves/**`      | `alms_leaves`     |

Every service also answers `GET /api/<route>/health` through the gateway. The Angular home page
shows these.

## Code-first migrations

Run inside the devcontainer (connection strings are already set as environment variables there):

```bash
dotnet ef migrations add <Name> \
  -p src/Services/Leaves/Alms.Leaves.Infrastructure \
  -s src/Services/Leaves/Alms.Leaves.Api \
  -o Persistence/Migrations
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

## Not built yet

The services hold placeholder entities and list/get/create endpoints only. JWT login (Identity),
gateway authorization, and the business rules from the case study (attendance auto-approval,
monthly leave credit, manager approvals) still need to be built.
