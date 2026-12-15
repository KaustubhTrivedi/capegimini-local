# 0010. nginx serves the SPA and proxies the API

In the compose stack, an nginx container serves the built Angular app and forwards every request
under `/api/` to the YARP gateway. The browser sees one origin, so the API needs no CORS
configuration. In development, `ng serve` does the same forwarding with `proxy.conf.json`.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-10
- Deciders: lead agent (Claude Opus 5.5)

## Context

The Angular app is static files after `ng build`. Something must serve them, and the app must
reach the API. If the app is on `http://localhost:4200` and the API on `http://localhost:5050`,
the browser treats them as different origins and blocks API calls unless the API sends CORS
headers. The Authorization header with the JWT also triggers CORS preflight requests.

Angular uses client-side routing. A browser refresh on `/leaves/mine` asks the server for that path;
a plain static server returns 404.

## Options considered

### Option A: separate origins plus CORS on the gateway

- Pros: frontend and API fully independent.
- Cons: CORS policy to maintain (allowed origins per environment); preflight request on every
  authenticated call; the frontend needs the API's absolute URL per environment.

### Option B: ASP.NET Core (the gateway) serves the static files

- Pros: one container fewer.
- Cons: mixes frontend build output into a .NET image; the gateway would need the Angular build
  in its Dockerfile, which couples the two builds.

### Option C: nginx serves the SPA and reverse-proxies `/api/`

- Pros: same origin, no CORS; relative URLs (`/api/...`) work in every environment; nginx handles
  the SPA fallback and static caching well.
- Cons: one more hop for API calls; two configurations to keep in step (nginx for compose,
  `proxy.conf.json` for `ng serve`).

## Decision

Option C. The Angular code calls relative paths such as `/api/leaves/requests`.

- In compose, `web` (nginx) proxies `/api/` to `http://gateway:8080` on the compose network and
  sets `Host`, `X-Forwarded-For` and `X-Forwarded-Proto`. All other paths use
  `try_files $uri $uri/ /index.html`, so Angular routes survive a refresh.
- In development, `ng serve` reads `frontend/proxy.conf.json`, which forwards `/api` to
  `http://localhost:5050`.

## Consequences

- Positive: no CORS code anywhere in the backend.
- Positive: the same frontend build works behind any host name.
- Negative / trade-offs: the gateway port is only reachable from the host for tools like curl; the
  browser always goes through nginx (or `ng serve`).
- Negative / trade-offs: unknown paths return `index.html` with status 200, not 404. The Angular
  router decides what to show.
- Follow-ups: nginx has no caching headers or gzip settings yet; add them before any real
  deployment.

## Implementation

- [`frontend/nginx.conf`](../../frontend/nginx.conf): `location /api/` and `location /`.
- [`frontend/Dockerfile`](../../frontend/Dockerfile): `node:24-alpine` build stage runs
  `npm ci` and `ng build --configuration production`; `nginx:1.29-alpine` serves
  `dist/alms-web/browser`.
- [`frontend/proxy.conf.json`](../../frontend/proxy.conf.json): development proxy.
- See it working: open http://localhost:4200/status (served by nginx); the page calls
  `/api/<service>/health` on the same origin.

```mermaid
flowchart LR
  browser[Browser] -->|"/ , /leaves/..."| nginx["web: nginx :80<br/>(host 4200)"]
  browser -->|"/api/..."| nginx
  nginx -->|"static files, fallback index.html"| files[(Angular build)]
  nginx -->|"proxy_pass /api/"| gw["gateway :8080<br/>(host 5050)"]
  gw --> svc[Services]
```

## Related

- [ADR 0009: Host ports and the macOS AirPlay conflict](0009-host-ports-and-the-macos-airplay-conflict.md)
- [ADR 0017: YARP API gateway](0017-yarp-api-gateway.md)
- [ADR 0026: Angular frontend structure](0026-angular-frontend-structure.md)
- [Request flow](../architecture/request-flow.md)
