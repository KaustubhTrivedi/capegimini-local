# Troubleshooting

Find the first failing step before changing configuration. From the repository
root on the host, check the packaged stack with these commands.

```bash
docker compose ps -a
docker compose logs --tail=80 sqlserver identity-api gateway web
curl -i http://localhost:5050/health
for service in auth employees projects attendance leaves; do
  echo "$service"
  curl -sS -w ' HTTP %{http_code}\n' "http://localhost:5050/api/$service/health"
done
curl -i http://localhost:4200/api/auth/health
```

The gateway probe checks the gateway alone. Each service probe includes its
database. If those pass but the last fails, inspect the web proxy and published
port. **Status → Check again** repeats the five checks through the web app.
In the devcontainer use the prefixed output of `./scripts/dev.sh` for application
logs. Only SQL and the workspace run as Compose services there.

## Startup and networking

| Symptom | Next step |
| --- | --- |
| Port 5000 answers unexpectedly on macOS | AirPlay can own 5000. Use gateway 5050. Check `GATEWAY_PORT`, `WEB_PORT` and `MSSQL_PORT` in the packaged stack. |
| Port already allocated | Check `docker compose ps` and VS Code's **Ports** view. Stop duplicate launches, particularly F5 plus the dev script. Check forwarded host ports before changing internal URLs. |
| SQL remains unhealthy | Inspect `docker compose logs sqlserver`. SQL Server uses linux/amd64. On Apple Silicon verify amd64 emulation. Check password complexity and the password used to initialize the volume. Editing the environment does not rotate an existing SQL login. |
| API repeatedly restarts | Read the first migration exception with `docker compose logs --tail=200 attendance-api` or the affected service. Startup tries up to 12 times, five seconds apart. A duplicate-key error needs data review, not more waiting. |
| Direct port 5104 or Scalar unreachable | Full Compose exposes the gateway and web app, not individual APIs. Use Development in the [devcontainer](devcontainer.md) and verify forwarding. |
| Edits have no effect | Rebuild packaged images with `docker compose up -d --build`. In the workspace restart the dev script for .NET changes. Check which stack your host port reaches. |

For a failed AttendanceWorkflow unique index, inspect the old database before
deciding how to reconcile rows. Run this read-only query in `alms_attendance`.

```sql
SELECT EmployeeId, ProjectCode, [Date], COUNT(*) AS Copies
FROM dbo.AttendanceEntries
GROUP BY EmployeeId, ProjectCode, [Date]
HAVING COUNT(*) > 1;
```

Preserve the original rows for review. Avoid deleting the SQL volume as a
diagnostic step. See [migration history and connection instructions](database-and-migrations.md).

## Login and permissions

- **Default login fails.** Identity seeds only an empty account table. Check
  seed overrides, existing accounts and which database volume you reached.
  Changing the seed password does not reset a saved login.
- **401 after login.** Sign in again. For repeated failures compare issuer,
  audience and signing configuration across Identity, gateway and the target
  service without printing secrets. A **403** means check role, direct reports
  and self-review instead. See [error handling](../api/errors.md).
- **Missing personal or review tabs.** Check the employee link, the reports'
  Manager fields and Employees health. Sign in again to refresh the employee
  claim and team lookup. For **No login**, [repair the existing row](../user-guide/admin.md).

## Unexpected results

**Hours stay Pending.** Check assignment by code and Pending or Approved leave
on the exact date. Inspect `docker compose logs --tail=100 attendance-api projects-api leaves-api`.
An unavailable lookup deliberately leaves the entry for review. Restoring the
dependency does not revisit old rows. A reviewer can decide, or the owner can
edit and save to run checks again. A save clears any prior review.

**Zero leave or fewer days than expected.** Check pending reservations, grade
and `docker compose logs --tail=100 leaves-api employees-api`. New employees
may have missed the last scheduled run. Check [monthly credit](../user-guide/admin.md)
and the returned skipped list. The job only handles the current UTC month.

**Review fails or a save times out.** Reload the queue or history before retrying.
Another reviewer may have finished, or one step in a multi-service save may have
succeeded. Record the route, time, response status and error detail for diagnosis.
Remove credentials and personal information before sharing logs.

## Build and mount failures

**OrbStack cannot mount frontend/node_modules.** The workspace mounts the checkout first, then mounts a Linux volume inside it. If the nested mount point is missing, run `mkdir -p frontend/node_modules` from the host checkout and reopen the devcontainer. The [initialization command](../../.devcontainer/devcontainer.json) normally does this for you.

**A parallel build reports a missing .nupkg.** Check that both cache mounts in the [.NET Dockerfile](../../docker/dotnet.Dockerfile) still use `sharing=locked`. The six image builds share a NuGet cache. Concurrent writes caused missing packages during the original build. Check the first restore error for network or version failures before diagnosing a cache problem.

**MSB4025 or CS1504 on files that look intact.** Wait for checkout or editor writes to finish, then retry. To isolate host file sharing, run this from the repository root on the host. It tests a copy of the committed tree in a disposable container and leaves the working directory untouched.

```bash
git archive HEAD | docker run --rm -i mcr.microsoft.com/dotnet/sdk:10.0 \
  sh -c 'mkdir /repo && cd /repo && tar -x && dotnet test Alms.slnx'
```

If only the mounted build fails, check `git status --short` first. The archive excludes local edits and untracked files. When the source is identical, investigate the mount and generated build files. If both builds fail, compare the earliest error in each log before changing Docker settings.
