# Troubleshooting

Start with `docker compose ps` and `docker compose logs --tail=100` from the repository root. Check `http://localhost:5050/health` for the gateway and `/api/auth/health` through the same port for Identity. A healthy gateway alone says nothing about database readiness.

| Symptom | What to check or do |
| --- | --- |
| Port 5000 answers with an unexpected response on macOS | AirPlay can own that port. Use 5050 for YARP and 4200 for the web app. Check `GATEWAY_PORT` and `WEB_PORT` overrides |
| APIs wait for SQL Server | Inspect `docker compose logs sqlserver`. On Apple Silicon verify amd64 emulation. Check the configured password against the existing volume before changing anything |
| Scalar on port 5101 is unreachable | Full Compose keeps service ports internal. Use the devcontainer with the Development environment and check port forwarding |
| Default admin password fails | Check seed overrides. Identity seeds only an empty account table. Use the existing account on a retained volume |
| Personal forms fail or `/api/employees/me` returns 404 | Ask an Admin to link the login, then sign in again to obtain an employee claim |
| 401 or 403 | Sign in again for an expired token. For 403 check the required role, direct reports and self-review restriction |
| Hours stay pending | Check assignment code and pending or approved leave on that date. Check Attendance logs for failed calls. Ask a reviewer or save an edit to rerun checks |
| A new employee has zero leave | Check the grade against `Leaves:MonthlyCredit` and inspect Leaves logs. Employees accepts grades outside the default G1–G5 list, which earn nothing unless configured. An Admin can run `POST /api/leaves/credits/run` for the current month. Existing ledger rows prevent duplicate grants |
| Review fails after another reviewer acts | Reload the pending list before retrying. The request may already be final |

See [troubleshooting](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/guides/troubleshooting.md) and [configuration](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/reference/configuration.md).
