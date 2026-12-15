# ALMS API reference

Use the [YARP gateway](../../src/Gateway/Alms.Gateway/appsettings.json) at `http://localhost:5050` in Compose. It forwards each full path unchanged. The web app uses same-origin `/api/` through `http://localhost:4200`. Only the devcontainer setup forwards individual service ports to the host.

## Sign in and make a request

With curl and jq, try the seeded development account on a fresh database. Use your configured credentials if they differ.

```bash
base=http://localhost:5050
token=$(curl -fsS "$base/api/auth/login" \
  -H 'Content-Type: application/json' \
  -d '{"userName":"admin","password":"Admin_Pa55word"}' | jq -er .accessToken)
curl -fsS "$base/api/projects" -H "Authorization: Bearer $token"
```

Send `Authorization: Bearer <accessToken>` for every protected request. Both gateway and service validate the JWT. Sign in again after eight hours. Only POST login and health probes are anonymous through the gateway.

| Access | Meaning |
|---|---|
| Signed in | Admin, Manager, Employee or System |
| Linked caller, self or owner | The token has an `employeeId`. Self and owner must match the target. |
| Manager | The target reports directly to the caller. The Manager role alone does not grant this access. An Employee can manage reports. |
| Admin | Manages directory, accounts and projects and sees all teams. Cannot review own records. |
| System | Five-minute service token for background work. Cannot be assigned to a login. |

## Direct addresses and discovery

| Service | Devcontainer base | Contract |
|---|---|---|
| [Identity](identity.md) | `http://localhost:5101` | `/api/auth` |
| [Employees](employees.md) | `http://localhost:5102` | `/api/employees` |
| [Projects](projects.md) | `http://localhost:5103` | `/api/projects` |
| [Attendance](attendance.md) | `http://localhost:5104` | `/api/attendance` |
| [Leaves](leaves.md) | `http://localhost:5105` | `/api/leaves` |

In Development each direct address also exposes anonymous `GET /openapi/v1.json` and `GET /scalar/v1` for schema and interactive documentation. For example, open [Leaves Scalar](http://localhost:5105/scalar/v1). The gateway does not forward these paths.

## Conventions

Send `application/json` with camelCase properties. Dates use `yyyy-MM-dd`. Timestamps represent UTC and may include a time offset. New [entity IDs](../../src/BuildingBlocks/Alms.SharedKernel/Entity.cs) are version 7 GUIDs. Use GUIDs in ID path segments. Invalid GUID routes generally miss the route (404). Malformed JSON or query values generally yield 400. PUT replaces editable fields. Collections are JSON arrays, including `[]` when empty. Creation returns 201 with a Location header. A 204 has no body.

Unless marked live, examples illustrate DTOs. Read [errors](errors.md) for ProblemDetails, empty authorization responses and shared failures including 500. Query names shown with an empty value indicate parameters described on the service page. Omit unused optional parameters.

## Endpoint index

Health checks return plain text such as `Healthy` (200) or `Unhealthy` (503). Each API checks its database. The gateway's own probe only checks the gateway.

| Method | Path | Access | Purpose |
|---|---|---|---|
| GET | `/health` | Public | Probe gateway or the directly addressed API |
| GET | `/api/auth/health` | Public | Probe Identity |
| GET | `/api/employees/health` | Public | Probe Employees |
| GET | `/api/projects/health` | Public | Probe Projects |
| GET | `/api/attendance/health` | Public | Probe Attendance |
| GET | `/api/leaves/health` | Public | Probe Leaves |

### [Identity](identity.md)

| Method | Path | Access | Result |
|---|---|---|---|
| POST | `/api/auth/login` | Public | 200 Session for valid credentials |
| GET | `/api/auth/users` | Admin | 200 User[] listing logins |
| GET | `/api/auth/users/{id}` | Admin | 200 User by login ID |
| POST | `/api/auth/users` | Admin | 201 User with a new login ID |
| PUT | `/api/auth/users/{id}` | Admin | 200 User after replacement |
| DELETE | `/api/auth/users/{id}` | Admin | 204 removes login only |

### [Employees](employees.md)

| Method | Path | Access | Result |
|---|---|---|---|
| GET | `/api/employees` | Signed in | 200 Employee[] for the directory |
| GET | `/api/employees/me` | Signed in | 200 Employee from the token |
| GET | `/api/employees/{id}` | Signed in | 200 Employee by ID |
| GET | `/api/employees/{id}/reports` | Self, Admin or System | 200 Employee[] whose managerId equals id |
| POST | `/api/employees` | Admin | 201 Employee with generated ID |
| PUT | `/api/employees/{id}` | Admin | 200 Employee after replacement |
| DELETE | `/api/employees/{id}` | Admin | 204 removes one directory row |

### [Projects](projects.md)

| Method | Path | Access | Result |
|---|---|---|---|
| GET | `/api/projects` | Signed in | 200 Project[] listing projects |
| GET | `/api/projects/{id}` | Signed in | 200 Project by ID |
| POST | `/api/projects` | Admin | 201 Project with generated ID |
| PUT | `/api/projects/{id}` | Admin | 200 Project after replacement |
| DELETE | `/api/projects/{id}` | Admin | 204 removes project and assignments |
| GET | `/api/projects/assignments?employeeId={employeeId}` | Signed in | 200 Assignment[] for employee |
| GET | `/api/projects/{id}/assignments` | Signed in | 200 Assignment[] for project |
| POST | `/api/projects/{id}/assignments` | Admin | 201 Assignment linking one employee |
| DELETE | `/api/projects/{id}/assignments/{employeeId}` | Admin | 204 removes assignment |

### [Attendance](attendance.md)

| Method | Path | Access | Result |
|---|---|---|---|
| GET | `/api/attendance/mine?from=&to=` | Linked caller | 200 Entry[] for own dates |
| GET | `/api/attendance/{id}` | Owner, manager or Admin | 200 Entry by ID |
| POST | `/api/attendance` | Linked caller | 201 Entry after automatic checks |
| PUT | `/api/attendance/{id}` | Owner | 200 Entry rechecked after edit |
| DELETE | `/api/attendance/{id}` | Owner | 204 removes entry in any state |
| GET | `/api/attendance/pending` | Signed in | 200 Entry[] for reports or all for Admin |
| POST | `/api/attendance/{id}/approve` | Manager or Admin, never owner | 200 Approved Entry |
| POST | `/api/attendance/{id}/reject` | Manager or Admin, never owner | 200 Rejected Entry |
| GET | `/api/attendance/projects/{projectCode}?period=&date=` | Manager or Admin | 200 Report for reports or all for Admin |

### [Leaves](leaves.md)

| Method | Path | Access | Result |
|---|---|---|---|
| GET | `/api/leaves/mine` | Linked caller | 200 Leave[] for self, latest start first |
| GET | `/api/leaves/balance` | Linked caller | 200 Balance for self |
| GET | `/api/leaves/{id}` | Owner, manager or Admin | 200 Leave by ID |
| POST | `/api/leaves` | Linked caller | 201 Pending Leave |
| PUT | `/api/leaves/{id}` | Owner | 200 replaces Pending Leave |
| DELETE | `/api/leaves/{id}` | Owner | 204 marks Pending Leave Cancelled |
| GET | `/api/leaves/pending` | Signed in | 200 Leave[] for reports or all for Admin |
| POST | `/api/leaves/{id}/approve` | Manager or Admin, never owner | 200 Approved Leave and deduction |
| POST | `/api/leaves/{id}/reject` | Manager or Admin, never owner | 200 Rejected Leave without deduction |
| GET | `/api/leaves/summary` | Self, manager or Admin | 200 Summary of approved days |
| GET | `/api/leaves/check?employeeId=&date=` | Signed in | 200 active leave flag for any employee |
| POST | `/api/leaves/credits/run?year=&month=` | Admin or System | 200 CreditRun for all employees |
