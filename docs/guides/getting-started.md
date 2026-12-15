# Getting started

Use Docker Desktop or OrbStack with Compose v2 to run the packaged app. The images
supply .NET, Node and SQL Server. For editing and debugging use the
[devcontainer](devcontainer.md) instead. Run commands from the repository root.

## Start the stack

```bash
docker compose version
docker compose config --quiet
docker compose up --build -d
docker compose ps
docker compose logs --tail=50 identity-api
```

The first build downloads images. SQL Server must pass its health check before
the five APIs start migrating their databases. The gateway can answer while
the APIs are still starting. Open [Status](http://localhost:4200/status) and
select **Check again** until all five services are healthy.

By default the web app uses port 4200, the gateway 5050 and SQL Server 1433.
For overrides, copy [the example](../../.env.example) to `.env` before first
startup if you have no existing file. Adjust the URLs below accordingly.
Keep these development credentials and services on a trusted local machine.

## Five-minute tour

Use a disposable local database. This creates real records.

1. Open [the app](http://localhost:4200). Select **Log in** and use `admin` /
   `Admin_Pa55word` on a fresh default install.
2. In **Employees**, add a lead with code `M01`, grade G2, Manager **None**
   and Role **Manager**. Add `E01` with grade G1, that lead as **Manager**
   and Role **Employee**. Give each a name, different email, username and
   initial password. Select **Save employee** for each.
3. In **Projects**, create `DEMO` and `OTHER` with names and today's start date.
   In **Assignments**, select `DEMO` and **Assign** E01. Leave OTHER unassigned.
4. **Log out** and sign in as E01. In **Attendance → My attendance**, log
   6 hours on DEMO and 2 on OTHER today. With healthy services and no leave,
   expect Approved with **auto** and Pending respectively.
5. Sign in as M01. In **Attendance → Approvals**, approve the 2 hours.
   Under **Project attendance**, select OTHER and **Day** for today. Expect
   2 approved hours. For a leave walkthrough, [run the monthly credit](../user-guide/admin.md)
   as Admin, then [request a weekday](../user-guide/employee.md) as E01.

## Stop and resume

```bash
docker compose down
# Later, reuse the saved databases
docker compose up -d
```

The SQL volume survives shutdown. Avoid `down -v` unless you intend to erase
the data. Rebuild with `--build` after source changes. For startup failures see
[troubleshooting](troubleshooting.md).
