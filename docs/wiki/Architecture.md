# Architecture

The browser uses one API origin. YARP routes each request by path. Five services own their own data, so a change to a leave rule stays in Leaves even when Attendance needs the result.

```mermaid
flowchart TD
  Web[Angular via nginx] --> Gateway[YARP]
  Gateway --> Identity
  Gateway --> Employees
  Gateway --> Projects
  Gateway --> Attendance
  Gateway --> Leaves
  Attendance --> Projects
  Attendance --> Leaves
  Attendance --> Employees
  Leaves --> Employees
```

| Service | API prefix | Owns |
| --- | --- | --- |
| Identity | `/api/auth` | Accounts and login |
| Employees | `/api/employees` | Employee directory and reporting lines |
| Projects | `/api/projects` | Projects and assignments |
| Attendance | `/api/attendance` | Time entries and reviews |
| Leaves | `/api/leaves` | Requests, balances and credits |

## Follow a time entry

1. Angular posts hours to `/api/attendance`. nginx proxies the API path to YARP. The gateway and service each validate the bearer token.
2. Attendance takes the employee ID from the token. It checks assignments directly with Projects. If the code matches, it asks Leaves whether the date has pending or approved leave.
3. A matching assignment and a clear date yield approval. A failed check yields a pending entry so the employee can still record hours.
4. Attendance saves to its own database and returns the entry. A later review checks the manager relationship with Employees unless the reviewer is an Admin.

Typed HTTP clients call services directly using `Services:<Name>` addresses. They forward the user's authorization header. Background calls use a short-lived System token. Each service runs its own EF migrations on the shared SQL Server instance. Cross-service IDs connect records without cross-database queries.

Read the [overview](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/architecture/overview.md), [request flow](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/architecture/request-flow.md), [service communication](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/architecture/service-communication.md) and [deployment layout](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/architecture/deployment.md).
