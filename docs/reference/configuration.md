# Configuration reference

Compose substitutes a small set of variables from the shell or root `.env`. ASP.NET Core then reads each process's environment over its JSON settings. The distinction matters because a key added only to `.env` has no effect unless Compose passes it to the process.

## Override local defaults

Copy [`.env.example`](../../.env.example) to `.env` if you have no local file. For example, change these lines to avoid a host port conflict.

```dotenv
GATEWAY_PORT=5051
WEB_PORT=4201
MSSQL_PORT=1434
```

Run `docker compose up -d` to apply the new mappings. Use `http://localhost:5051` for direct API calls in this example. Internal addresses stay the same. Shell variables override values in `.env`. Keep local secrets out of Git. The public development defaults below are unsuitable for deployed systems.

The tables use **Compose** for [docker-compose.yml](../../docker-compose.yml), **Workspace** for [.devcontainer/docker-compose.devcontainer.yml](../../.devcontainer/docker-compose.devcontainer.yml), **Base** for the relevant project's `appsettings.json` and **Dev** for `appsettings.Development.json`. A double underscore in a process environment key means a colon in .NET. For example, `Jwt__Issuer` sets `Jwt:Issuer`. “APIs” means all five service processes. The gateway is separate.

## Compose inputs

All ten inputs appear in the example file and have matching Compose fallbacks. Workspace also interpolates the database password, JWT and seed inputs.

| Input | Default | Consumer and purpose | Secret |
|---|---|---|---|
| `MSSQL_SA_PASSWORD` | `Alms_Dev_Pa55word` | SQL Server, its health probe and every API connection string | Yes |
| `MSSQL_PORT` | `1433` | Host port to SQL Server 1433 | No |
| `GATEWAY_PORT` | `5050` | Host port to gateway 8080 | No |
| `WEB_PORT` | `4200` | Host port to nginx 80 | No |
| `ASPNETCORE_ENVIRONMENT` | `Development` | APIs and gateway select environment settings. APIs expose OpenAPI and Scalar in Development. | No |
| `JWT_SIGNING_KEY` | `ALMS-local-development-only-signing-key-2026` | APIs and gateway, `Jwt:SigningKey` | Yes |
| `JWT_ISSUER` | `alms-identity` | APIs and gateway, `Jwt:Issuer` | No |
| `JWT_AUDIENCE` | `alms-api` | APIs and gateway, `Jwt:Audience` | No |
| `SEED_ADMIN_USERNAME` | `admin` | Identity, `Identity:SeedAdmin:UserName` | No |
| `SEED_ADMIN_PASSWORD` | `Admin_Pa55word` | Identity, `Identity:SeedAdmin:Password` | Yes |

[JWT validation](../../src/BuildingBlocks/Alms.Auth/JwtAuthentication.cs) requires all three values to agree across processes. The HS256 key needs at least 32 UTF-8 bytes. Dev supplies the same JWT defaults to all six processes. Base has no JWT values. User lifetime (eight hours) and job lifetime (five minutes) are code constants.

[Identity Dev](../../src/Services/Identity/Alms.Identity.Api/appsettings.Development.json) also supplies the seed defaults. [AdminSeeder](../../src/Services/Identity/Alms.Identity.Infrastructure/Data/AdminSeeder.cs) needs both only when the user table is empty. It creates an unlinked Admin with email `admin@alms.local`. Changing the seed does not reset an existing password.

## SQL Server and migrations

Compose sets `ACCEPT_EULA=Y` and `MSSQL_PID=Developer` for SQL Server 2022. Both are nonsecret. Choose a complex SA password and avoid dollar signs because Compose interpolates them. Changing the variable alone does not rotate a password persisted in the SQL volume.

Each API's Base file starts with its connection string empty. Compose injects the matching secret into each API. Workspace provides all five. Each follows `Server=sqlserver,1433;Database=alms_identity;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=True` with the database below. Host port changes never change `sqlserver,1433`.

| Key | Reader | Database |
|---|---|---|
| `ConnectionStrings:IdentityDb` | Identity | `alms_identity` |
| `ConnectionStrings:EmployeesDb` | Employees | `alms_employees` |
| `ConnectionStrings:ProjectsDb` | Projects | `alms_projects` |
| `ConnectionStrings:AttendanceDb` | Attendance | `alms_attendance` |
| `ConnectionStrings:LeavesDb` | Leaves | `alms_leaves` |

`Database:MigrateOnStartup` is nonsecret. All APIs default to false in Base and true in Dev. Compose explicitly supplies `Database__MigrateOnStartup=true` even outside Development. Workspace relies on Dev. The [migration helper](../../src/BuildingBlocks/Alms.ServiceDefaults/ServiceDefaultsExtensions.cs) makes up to 12 attempts five seconds apart. The gateway has no database.

## Internal HTTP and gateway routes

These addresses are nonsecret. Each API's Dev file defines all five `Services` keys. Compose sets all five on each API. The readers below are the clients currently registered. The [gateway Base file](../../src/Gateway/Alms.Gateway/appsettings.json) defines a separate `ReverseProxy:Clusters:<cluster>:Destinations:primary:Address` for each row. Use the same URLs with a trailing slash for those addresses. Compose overrides them with `ReverseProxy__Clusters__<cluster>__Destinations__primary__Address`.

| API key | Current readers | Dev URL | Compose URL | Cluster | Prefix |
|---|---|---|---|---|---|
| `Services:Identity` | None | `http://localhost:5101` | `http://identity-api:8080` | identity | `/api/auth` |
| `Services:Employees` | Attendance, Leaves | `http://localhost:5102` | `http://employees-api:8080` | employees | `/api/employees` |
| `Services:Projects` | Attendance | `http://localhost:5103` | `http://projects-api:8080` | projects | `/api/projects` |
| `Services:Attendance` | None | `http://localhost:5104` | `http://attendance-api:8080` | attendance | `/api/attendance` |
| `Services:Leaves` | Attendance | `http://localhost:5105` | `http://leaves-api:8080` | leaves | `/api/leaves` |

Under `ReverseProxy:Routes:<route>`, `ClusterId` names the destination, `Match:Path` selects requests and `AuthorizationPolicy` controls authentication. Each `<cluster>-route` matches its prefix plus `/{**catch-all}` with policy `default`. Each `<cluster>-route-health` matches the prefix plus `/health` with policy `anonymous`. Route `login` targets identity with `Match:Path=/api/auth/login`, `Match:Methods:0=POST` and policy `anonymous`. The gateway maps `/health` separately.

## Leave policy

Only Leaves reads these nonsecret [Base settings](../../src/Services/Leaves/Alms.Leaves.Api/appsettings.json). `Leaves:MonthlyCredit` maps case-insensitive grade names to decimal days. The defaults are `G1=1.0`, `G2=1.25`, `G3=1.5`, `G4=1.75` and `G5=2.0`. Unknown grades and nonpositive credits are skipped. `Leaves:CreditJob:Enabled` defaults to true both in Base and in registration. The job runs at startup and around 00:01 UTC, with a one-minute retry after failure. These times are fixed in code. The [manual endpoint](../api/leaves.md) remains available when the job is disabled.

To override keys outside the ten Compose inputs, pass them directly to the process. For example, a Compose override can add these entries under the existing service.

```yaml
services:
  leaves-api:
    environment:
      Leaves__MonthlyCredit__G2: "1.5"
      Leaves__CreditJob__Enabled: "false"
```

## Hosting, logging and browser proxy

These settings are nonsecret.

| Setting | Source and consumer | Default and purpose |
|---|---|---|
| `AllowedHosts` | Base, gateway and APIs | `*` permits all host names |
| `Logging:LogLevel:Default` | Base and Dev, gateway and APIs | `Information` for ordinary logs |
| `Logging:LogLevel:Microsoft.AspNetCore` | Base and Dev, gateway and APIs | `Warning` limits framework noise |
| `Logging:LogLevel:Microsoft.EntityFrameworkCore.Database.Command` | Dev, APIs | `Warning` suppresses routine SQL command logs |
| `Logging:LogLevel:Yarp` | Gateway | Base `Warning`, Dev `Information` for proxy activity |
| `PROJECT`, `ASSEMBLY` | Compose build arguments to the [.NET Dockerfile](../../docker/dotnet.Dockerfile) | Matching project path and published DLL, e.g. `src/Gateway/Alms.Gateway/Alms.Gateway.csproj` and `Alms.Gateway.dll` |
| `APP_ASSEMBLY`, `APP_UID` | .NET runtime image | DLL from `ASSEMBLY` for the entry point and image-provided non-root UID |
| `ASPNETCORE_HTTP_PORTS` | .NET Dockerfile | `8080` inside each API and gateway container |
| `ASPNETCORE_URLS`, `ASPNETCORE_ENVIRONMENT` | [Debugger](../../.vscode/launch.json) and equivalent `http` launch profiles used by [dev.sh](../../scripts/dev.sh) | Development, localhost HTTP at 5050 for gateway and 5101–5105 as above |
| `DOTNET_CLI_TELEMETRY_OPTOUT`, `DOTNET_NOLOGO`, `NG_CLI_ANALYTICS` | Workspace CLI tools | `1`, `1`, `false` disable .NET telemetry, startup logo and Angular analytics |

[Devcontainer forwarding](../../.devcontainer/devcontainer.json) includes 4200, 5050, 5101–5105 and `sqlserver:1433`. Workspace resets SQL's host binding so it can coexist with Compose.

[Angular CLI](../../frontend/angular.json) sets `proxyConfig` to [proxy.conf.json](../../frontend/proxy.conf.json). Its `/api` rule uses `target=http://localhost:5050`, `secure=false` and `changeOrigin=true`. Change the target if the development gateway moves. In Compose, [nginx](../../frontend/nginx.conf) listens on 80 and proxies `/api/` to `http://gateway:8080` with Host, X-Forwarded-For and X-Forwarded-Proto headers. Other paths fall back to `index.html` for client routing. Both setups keep browser calls on one origin.
