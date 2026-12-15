# 0009. Host ports and the macOS AirPlay conflict

The gateway is published on host port 5050, not the usual 5000, because macOS AirPlay Receiver
already listens on 5000. The web app uses 4200 and SQL Server 1433, and all three can be changed
in `.env`.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-09
- Deciders: lead agent (Claude Opus 5.5)

## Context

ASP.NET Core examples often use port 5000. When the gateway was first published on 5000, requests
from the Mac to `http://localhost:5000` got `403` responses with a `Server: AirTunes` header. The
AirPlay Receiver in macOS (Monterey and later) listens on port 5000 and answered instead of the
gateway. The error looks like an authorization bug in the API, which makes it hard to diagnose.

Other developers may also have something on 4200 (another Angular app) or 1433 (a local SQL
Server).

## Options considered

### Option A: keep 5000 and tell macOS users to turn off AirPlay Receiver

- Pros: matches common .NET examples.
- Cons: every Mac user hits the confusing 403 first; changing system settings for a project is
  unfriendly.

### Option B: a fixed port that macOS does not use (5050)

- Pros: works on a default Mac; close enough to 5000 to be recognisable.
- Cons: differs from .NET examples; still fixed, so another clash is possible.

### Option C: Option B plus overrides in `.env`

- Pros: defaults work for most people; anyone with a clash changes one variable.
- Cons: docs and the devcontainer still assume the defaults; a changed port must be passed to
  anything that hard-codes it (for example `proxy.conf.json` for `ng serve`).

## Decision

Option C. Host ports and their variables:

| Component | Host port | `.env` variable | Container port |
| --- | --- | --- | --- |
| Web (nginx) | 4200 | `WEB_PORT` | 80 |
| Gateway (YARP) | 5050 | `GATEWAY_PORT` | 8080 |
| SQL Server | 1433 | `MSSQL_PORT` | 1433 |

The five services are not published to the host in compose; they are reached through the gateway.
In the devcontainer and with `scripts/dev.sh`, the gateway listens on `localhost:5050` and the
services on 5101 to 5105 (Identity, Employees, Projects, Attendance, Leaves), from each service's
`Properties/launchSettings.json`.

## Consequences

- Positive: `docker compose up` works on a default macOS install.
- Positive: one place (`.env`) to move a port.
- Negative / trade-offs: the devcontainer port numbers (5050, 5101 to 5105) are fixed in
  `launchSettings.json`, `.vscode/launch.json`, the gateway's `appsettings.json` and each
  service's `appsettings.Development.json`. Changing them means editing several files.
- Negative / trade-offs: `frontend/proxy.conf.json` points at `localhost:5050`; it does not read
  `GATEWAY_PORT`.

## Implementation

- [`docker-compose.yml`](../../docker-compose.yml): `"${GATEWAY_PORT:-5050}:8080"`,
  `"${WEB_PORT:-4200}:80"`, `"${MSSQL_PORT:-1433}:1433"`.
- [`.env.example`](../../.env.example): copy to `.env` to override.
- Devcontainer ports: [`launchSettings.json`](../../src/Gateway/Alms.Gateway/Properties/launchSettings.json)
  for the gateway, and the same file under each service's `Api` project; forwarded in
  [`.devcontainer/devcontainer.json`](../../.devcontainer/devcontainer.json).
- See it working: `curl -i http://localhost:5050/health` returns `200 Healthy`.
  `curl -i http://localhost:5000/` on a Mac with AirPlay Receiver on returns `403` from AirTunes.

## Related

- [ADR 0010: nginx serves the SPA and proxies the API](0010-nginx-serves-the-spa-and-proxies-the-api.md)
- [ADR 0011: Devcontainer layered on Docker Compose](0011-devcontainer-layered-on-docker-compose.md)
- [Configuration reference](../reference/configuration.md)
- [Troubleshooting](../guides/troubleshooting.md)
