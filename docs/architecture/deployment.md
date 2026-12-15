# Deployment

Use Compose to run the built application and the devcontainer to edit and debug it.
Both use SQL Server 2022 Developer on Linux amd64. Apple Silicon needs amd64 emulation.
The two Compose projects have separate data volumes by default.

```mermaid
flowchart TB
    subgraph Full_stack
        W[web 80] --> G[gateway 8080]
        G --> A[Five API containers on 8080 each]
        A --> S[(sqlserver 1433)]
        S --- V[alms_mssql-data]
    end
    subgraph Devcontainer
        subgraph workspace
            N[ng serve 4200] --> Y[YARP 5050]
            Y --> D[Five API processes on 5101 to 5105]
        end
        D --> Q[(sqlserver 1433)]
        Q --- U[alms-devcontainer_mssql-data]
    end
```

## Full stack

From the repository root, use a recent Docker Compose with BuildKit. Optional local
overrides are listed in [.env.example](../../.env.example).

```sh
docker compose config --quiet
docker compose up --build -d
docker compose ps
curl -i http://localhost:5050/health
for prefix in auth employees projects attendance leaves; do
  curl -sS -w " $prefix %{http_code}\n" "http://localhost:4200/api/$prefix/health"
done
```

[Compose](../../docker-compose.yml) builds six .NET images with a [shared Dockerfile](../../docker/dotnet.Dockerfile).
It restores dependencies, publishes the selected project in Release and runs its assembly
as a non-root user on ASP.NET 10. The [web build](../../frontend/Dockerfile) runs Node 24
and copies the Angular production output into nginx. A Release build can still run with
`ASPNETCORE_ENVIRONMENT=Development`, the Compose default.

| Component | Host port by default | Compose destination | Devcontainer forward |
| --- | --- | --- | --- |
| Web | 4200 (`WEB_PORT`) | `web:80` | 4200 |
| Gateway | 5050 (`GATEWAY_PORT`) | `gateway:8080` | 5050 |
| Identity, Employees, Projects, Attendance, Leaves | Unpublished | `<name>-api:8080` | 5101, 5102, 5103, 5104, 5105 respectively |
| SQL Server | 1433 (`MSSQL_PORT`) | `sqlserver:1433` | `sqlserver:1433` |

Host overrides leave container ports unchanged. If both stacks run, check VS Code's Ports
panel for remapped local ports before diagnosing a missing account.

## Startup and persistence

1. SQL Server mounts `mssql-data` at `/var/opt/mssql`. Its health probe runs `SELECT 1`.
2. All five APIs wait for healthy SQL, then independently apply [migrations](data-model.md)
   before listening. Identity also checks whether it should seed the first administrator.
3. The gateway waits for the API containers to start and web waits for the gateway to start.
   Neither dependency checks HTTP readiness. A healthy gateway only proves its own health.
   The five prefixed probes above exercise nginx, YARP and each API's database check.

For early 502s or a failing probe, inspect `docker compose logs gateway identity-api sqlserver`
(substitute the affected API). Check migration failures and SQL credentials. Use
`docker compose down` to stop and remove containers while retaining data. Removing the volume
would destroy all five databases together.

## Development workspace

[Dev Containers](../../.devcontainer/devcontainer.json) layers an [override](../../.devcontainer/docker-compose.devcontainer.yml)
on Compose, starts only `workspace` and `sqlserver`, and removes the SQL host binding with
`!reset []`. The workspace mounts the checkout at `/workspaces/alms`. Named volumes
`frontend-node-modules` and `nuget-packages` keep Linux dependencies off the host checkout.

After [post-create setup](../../.devcontainer/post-create.sh), run `bash scripts/dev.sh` inside
the workspace. The [script](../../scripts/dev.sh) builds the solution and launches the HTTP
profiles and Angular development server together. Ctrl+C stops the processes. YARP and typed
clients use localhost here because the processes share a network namespace. SQL still uses
the Compose service name. For direct Development API docs try `http://localhost:5104/scalar/v1`.

## Hosting boundary

This repository describes local deployment. A shared environment would need TLS at ingress,
private API and database networking, managed secrets, backups and a migration rollout plan.
Use separate least-privilege database identities in place of the shared SQL administrator.
See [security](security.md#before-shared-deployment) before exposing any endpoint.
