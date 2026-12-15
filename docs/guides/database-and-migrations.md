# SQL Server and EF Core migrations

One SQL Server 2022 Developer instance hosts five independent databases.
Identity owns `alms_identity`, Employees `alms_employees`, Projects `alms_projects`,
Attendance `alms_attendance` and Leaves `alms_leaves`. Keep schema changes in
the owning service. Use its API for cross-service reads (D-05 and D-06 in
the [decision log](../decision-log.md)).

## Inspect a local database

For the packaged stack connect a SQL client to `localhost,1433` with SQL login
`sa` and the configured `MSSQL_SA_PASSWORD` (default `Alms_Dev_Pa55word`).
Trust the server certificate for local development. From the host, this uses
the tools already in the running SQL container.

```bash
docker compose exec sqlserver sh -c '
  /opt/mssql-tools18/bin/sqlcmd -C -b -S localhost -U sa -P "$MSSQL_SA_PASSWORD" \
    -d alms_attendance -Q "SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId"'
```

For the devcontainer use `sqlserver,1433` inside the workspace or the SQL
forward in VS Code. Its database volume is separate. To target it from the
host replace `docker compose exec` above with `docker compose -p alms-devcontainer exec`.

## Add a migration

Stop the running API. In the devcontainer terminal, after changing the entity and
its EF configuration, run these commands from the root. This example assumes the
[optional attendance note](adding-a-feature.md) has been implemented.

```bash
dotnet tool restore
service=src/Services/Attendance
infra="$service/Alms.Attendance.Infrastructure"
api="$service/Alms.Attendance.Api"
dotnet ef migrations list --project "$infra" --startup-project "$api"
dotnet ef migrations add AddAttendanceNote --project "$infra" \
  --startup-project "$api" --output-dir Data/Migrations
git status --short "$infra/Data/Migrations"
dotnet ef migrations script --idempotent --project "$infra" --startup-project "$api" \
  --output /tmp/attendance-upgrade.sql
```

Infrastructure contains the context and migrations. Api supplies the startup
configuration and EF Design package. The pinned tool is in
[the manifest](../../.config/dotnet-tools.json). For another service replace
all three Attendance path references and choose a descriptive migration name.

Review `Up`, `Down`, the designer, model snapshot and generated SQL. For this
example expect one nullable column, with existing hours unchanged. Investigate
unexpected drops and renames. Before adding a unique index check existing rows
for duplicates. Remove an incorrect **unapplied local** migration with
`dotnet ef migrations remove --project "$infra" --startup-project "$api"`.
Use a corrective migration for shared or applied history.

## Apply and verify

Confirm the target database and back up any data you need. With the same shell
variables, apply to the local development database and check the model.

```bash
dotnet ef database update --project "$infra" --startup-project "$api"
dotnet ef migrations has-pending-model-changes --project "$infra" --startup-project "$api"
dotnet ef migrations list --project "$infra" --startup-project "$api"
```

The model check compares code with the snapshot. Confirm actual application
in the migration history too. Check both an empty database and an upgrade
with earlier rows. Development settings and full Compose enable
`Database:MigrateOnStartup` (configuration key `Database__MigrateOnStartup`
in the environment). Starting the API applies pending migrations automatically.
Rebuild the packaged image to include new files. A restart cannot repair a
bad migration or load files missing from the image.
