# Getting started

Use Compose to try the application or the devcontainer to edit and debug it. Both paths run the SDK and database in containers. Start Docker Desktop or OrbStack and open the repository root.

## Run the packaged app

```bash
docker compose up --build
```

Wait for SQL Server to pass its health check and the APIs to apply migrations. In another terminal, run `curl -i http://localhost:5050/api/auth/health`. Expect HTTP 200. Open [ALMS](http://localhost:4200). The gateway listens on port 5050 and SQL Server on 1433 by default.

Stop with `docker compose down`. The `mssql-data` volume retains records. Adding `-v` deletes that data.

## Develop in VS Code

Install Dev Containers and choose **Dev Containers: Reopen in Container**. The workspace and SQL Server start together. Wait for dependency installation, then run `./scripts/dev.sh` in the container terminal. It builds the solution and runs the APIs, gateway and Angular dev server. Use the forwarded ports in VS Code. Identity's interactive reference is at [Scalar](http://localhost:5101/scalar/v1) with default forwarding.

## First login

On an empty Identity database the local defaults are `admin` and `Admin_Pa55word`. Compose overrides are `SEED_ADMIN_USERNAME` and `SEED_ADMIN_PASSWORD`. Keep these development credentials local. Create a linked employee login and a project assignment using the [User Guide](User-Guide.md) before trying personal attendance.

Read the [setup guide](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/guides/getting-started.md) and [devcontainer guide](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/guides/devcontainer.md) for more detail.
