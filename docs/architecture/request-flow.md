# Request flow

The browser uses one origin. In Compose, [nginx](../../frontend/nginx.conf) serves Angular and
proxies `/api/` to YARP. In development the [Angular proxy](../../frontend/proxy.conf.json)
does the same job. Both preserve the API path. A client calling port 5050 skips the web proxy.

## Sign in

1. Angular posts `{ "userName": "...", "password": "..." }` to `/api/auth/login` without a token.
   The [gateway routes](../../src/Gateway/Alms.Gateway/appsettings.json) give this exact POST
   and the five service health paths anonymous access. Other requests under each service prefix
   match a protected catch-all.
2. Identity's [LoginController](../../src/Services/Identity/Alms.Identity.Api/Controllers/LoginController.cs)
   allows anonymous access. It returns 401 for invalid credentials or 200 with `accessToken`,
   `expiresAt` and `user`. Angular stores the session and checks direct reports for a linked employee.
3. The [auth interceptor](../../frontend/src/app/core/auth.ts) adds the bearer token to subsequent
   relative `/api/` requests except login. See [security](security.md) for claims and permissions.

## Create a project as Admin

The gateway authenticates the request. Projects checks the Admin role before calling the application service. The diagram abbreviates the return path through the two proxies.

```mermaid
sequenceDiagram
    participant B as Browser
    participant N as nginx
    participant G as Gateway
    participant P as projects-api
    participant D as alms_projects
    B->>N: POST /api/projects (Authorization: Bearer token)
    N->>G: proxy_pass http://gateway:8080
    Note over G: JwtBearer validates token, policy default requires an authenticated user
    G->>P: POST /api/projects (forwarded bearer token)
    Note over P: UseAuthentication validates token again
    Note over P: Authorize(Roles = Admin) on ProjectsController.Create
    P->>P: ProjectService.CreateAsync, Project.Create checks code and name
    P->>D: INSERT INTO Projects
    alt success
        D-->>P: ok
        P-->>B: 201 Created, Location header, ProjectDto
    else unique index IX_Projects_Code violated (2601/2627)
        D-->>P: SqlException
        P-->>B: 400 ProblemDetails "Duplicate entry"
    else Project.Create throws DomainException
        P-->>B: 400 ProblemDetails "Invalid request" with the rule's message
    end
```

An invalid project and a duplicate code both produce HTTP 400. The first fails domain validation. The second reaches the unique index. Inspect the response title and detail to distinguish them.

## Save attendance

```mermaid
sequenceDiagram
    participant UI as Angular via web proxy
    participant G as Gateway
    participant A as Attendance
    participant D as Attendance DB
    participant P as Projects
    participant L as Leaves
    UI->>G: POST /api/attendance with bearer token
    G->>G: Validate token
    G->>A: Forward path, body and token
    A->>A: Validate again and identify employee
    A->>D: Read same-day entries
    A->>P: List employee assignments
    opt Matching project code
        A->>L: Check leave on date
    end
    A->>D: Insert Approved or Pending entry
    A-->>G: 201 Created with Location and entry
    G-->>UI: Return response
```

The diagram follows a successful create. [AttendanceService](../../src/Services/Attendance/Alms.Attendance.Application/Services/AttendanceService.cs)
takes the employee from the token, normalizes the code and checks for a duplicate and a daily
total over 24 hours. An edit excludes the current row. A matching assignment and a negative leave
check allow automatic approval. A failed lookup leaves a valid entry Pending
([failure handling](service-communication.md)). The entity validates the date and hours before
the repository saves. A successful PUT returns 200 and reevaluates approval.

To try this on a local test account, set `TOKEN` to a linked employee's access token and choose
an unused date and code. The second command writes a row. Repeating it should give 400.

```sh
base=http://localhost:5050
curl -i "$base/api/attendance/mine"                       # 401 without a token
curl -i "$base/api/attendance" -H "Authorization: Bearer $TOKEN" \
  -H 'Content-Type: application/json' \
  -d '{"projectCode":"DEMO","date":"2026-12-15","hours":7.5}'
```

## Error mapping

A missing, invalid or expired token triggers a 401 challenge before the protected action runs.
A valid token with insufficient permissions can trigger 403 at a role attribute or an explicit
`Forbid()`. Either response can have an empty body. Invalid model binding can return 400 with
validation errors before application code runs.

The [service exception handler](../../src/BuildingBlocks/Alms.ServiceDefaults/GlobalExceptionHandler.cs)
maps exceptions that reach it to ProblemDetails with `status`, `title` and `detail`.

| Cause | HTTP response |
| --- | --- |
| `DomainException` | 400 Invalid request |
| EF update wrapping SQL Server 2601 or 2627 | 400 Duplicate entry |
| `ForbiddenException` (for example self-review) | 403 Forbidden |
| `NotFoundException` | 404 Not found |
| `HttpRequestException` or Polly `ExecutionRejectedException` | 503 Service unavailable |
| Other unhandled exception | 500 Something went wrong |

The handler logs 5xx exceptions. A proxy failure before the service responds can instead produce
a gateway error such as 502. Check the proxy logs if the service never saw the request.

Angular signs out on a 401 for the current token, so a late response for an old token cannot
clear a newer session. Components handle other 4xx responses. The [error interceptor](../../frontend/src/app/core/error.interceptor.ts)
routes status 0 and 5xx to `/error` unless the caller supplied `X-Skip-Error-Page`. It removes
that header before sending and rethrows the error either way. See [API errors](../api/errors.md).
