# Develop in the container

Install Docker with recent Compose v2 support for `!reset`, VS Code and its
Dev Containers extension. Open the repository root, run **Dev Containers: Reopen
in Container** and wait for the post-create terminal to print “Ready”.

[Devcontainer configuration](../../.devcontainer/devcontainer.json) starts only
`workspace` and `sqlserver` under the separate Compose project `alms-devcontainer`.
The workspace mounts the checkout at `/workspaces/alms`. Linux dependencies live
in named volumes for `frontend/node_modules` and the NuGet package cache. The
[post-create script](../../.devcontainer/post-create.sh) fixes ownership, restores
the local EF tool and solution, then runs `npm ci`. Allow it to finish first.

## Run or debug

In the container terminal run the following for the normal development loop.

```bash
cd /workspaces/alms
dotnet --version
node --version
./scripts/dev.sh
```

Expect .NET 10 and Node 24. The script builds once, then starts five APIs and
the gateway with the `http` profile and Angular with `ng serve`. Read the service
prefixes in the terminal. Angular rebuilds on edits. Stop with Ctrl+C and restart
for backend changes. The **run all (dev.sh)** task runs the same script.

To debug, stop the script first. In **Run and Debug**, select **Backend (gateway +
all services)** and press F5. Run **Tasks: Run Task → ng serve** separately.
Set a breakpoint in `AttendanceController.Mine` and open **My attendance** as
a linked employee. For one API, choose its individual configuration instead.
A single API launch leaves its HTTP dependencies and gateway for you to start.

| Forwarded port | Process or use |
| --- | --- |
| 4200 | Angular, with `/api` proxied to localhost:5050 |
| 5050 | YARP gateway |
| 5101 / 5102 / 5103 | Identity / Employees / Projects |
| 5104 / 5105 | Attendance / Leaves |
| sqlserver:1433 | SQL Server on the Compose network |

Check VS Code's **Ports** view for the actual host mapping, especially if the
packaged stack is running. In Development, try [Attendance Scalar](http://localhost:5104/scalar/v1)
or [its OpenAPI document](http://localhost:5104/openapi/v1.json) directly.
The packaged stack keeps those API ports internal.

The [override](../../.devcontainer/docker-compose.devcontainer.yml) removes SQL's
host binding. Use `sqlserver,1433` inside the workspace. Each Compose project has
its own data, so accounts created in the packaged stack won't appear here.
After changing container settings, run **Dev Containers: Rebuild Container**.
Closing the remote workspace stops its Compose project.
