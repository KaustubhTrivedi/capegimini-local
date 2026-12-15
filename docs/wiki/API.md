# API

Use the gateway at `http://localhost:5050`. Send `Authorization: Bearer <token>` after login. IDs are GUIDs, dates use `yyyy-MM-dd`, and “linked” means the token carries an employee ID. See the [API reference](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/api/README.md) for bodies and responses.

## Directory and setup

| Method and path | Access |
| --- | --- |
| `GET /health`, `GET /api/{prefix}/health` | Public, using auth, employees, projects, attendance or leaves as prefix |
| `POST /api/auth/login` | Public |
| `GET`, `POST /api/auth/users` and `GET`, `PUT`, `DELETE /api/auth/users/{id}` | Admin |
| `GET /api/employees`, `GET /api/employees/{id}` | Signed in |
| `GET /api/employees/me` | Linked, otherwise 404 |
| `GET /api/employees/{id}/reports` | Self, Admin or System |
| `POST /api/employees`, `PUT`, `DELETE /api/employees/{id}` | Admin |
| `GET /api/projects`, `GET /api/projects/{id}` | Signed in |
| `POST /api/projects`, `PUT`, `DELETE /api/projects/{id}` | Admin |
| `GET /api/projects/assignments?employeeId=…`, `GET /api/projects/{id}/assignments` | Signed in |
| `POST /api/projects/{id}/assignments`, `DELETE /api/projects/{id}/assignments/{employeeId}` | Admin |

[Identity](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/api/identity.md) · [Employees](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/api/employees.md) · [Projects](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/api/projects.md)

## Attendance and leave

Replace `{base}` with `/api/attendance` or `/api/leaves`. Both expose the following operations.

| Method and path | Access |
| --- | --- |
| `GET {base}/mine`, `POST {base}` | Linked caller's own records |
| `GET {base}/{id}` | Owner, direct manager or Admin |
| `PUT`, `DELETE {base}/{id}` | Owner. Attendance allows any status. Leave must be pending and delete cancels it |
| `GET {base}/pending` | Signed in. Admin sees all, others see direct reports only |
| `POST {base}/{id}/approve`, `POST {base}/{id}/reject` | Direct manager or Admin, pending only, never self. Rejection needs a comment |

| Additional operation | Access |
| --- | --- |
| `GET /api/attendance/projects/{projectCode}?period=week&date=…` | Admin or manager of direct reports. Period accepts day, week or month |
| `GET /api/leaves/balance` | Linked caller |
| `GET /api/leaves/summary?employeeId=…&year=…&month=…` | Self, direct manager or Admin. Can use `from` and `to` instead of year and month |
| `GET /api/leaves/check?employeeId=…&date=…` | Signed in, including System |
| `POST /api/leaves/credits/run?year=…&month=…` | Admin or System. Defaults to current UTC year and month |

[Attendance](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/api/attendance.md) · [Leaves](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/api/leaves.md) · [Error responses](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/api/errors.md)
