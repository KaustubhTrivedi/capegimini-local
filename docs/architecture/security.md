# Security

The gateway authenticates protected routes. Each service validates the bearer token again
and decides what the caller can do. Direct [service calls](service-communication.md) and
devcontainer API ports skip the gateway, so those service checks are essential.

## From password to principal

[AdminSeeder](../../src/Services/Identity/Alms.Identity.Infrastructure/Data/AdminSeeder.cs)
creates an unlinked Admin only when `UserAccounts` is empty. Changing seed settings later
does not reset a password. [UserAccountService](../../src/Services/Identity/Alms.Identity.Application/Services/UserAccountService.cs)
trims the username, verifies the stored ASP.NET Core password hash and upgrades it when the
hasher requests a rehash. A missing account, absent hash or wrong password gives the same 401.

Identity issues an eight-hour HS256 JWT. `sub` identifies the login, `name` is the username,
`role` is Admin, Manager or Employee, and optional `employeeId` identifies the employee.
[JWT validation](../../src/BuildingBlocks/Alms.Auth/JwtAuthentication.cs) requires matching
issuer, audience and signature, restricts the algorithm to HS256 and allows zero clock skew.
Keep clocks synchronized. All validators need the same signing key (at least 32 UTF-8 bytes).

[Angular](../../frontend/src/app/core/auth.ts) stores the session under `alms.session` in
localStorage and discards malformed or expired sessions on restore. Its guards and cached
reports check control navigation. The API derives ownership from claims, so editing the
stored user object cannot grant access. Role and employee-link changes require a fresh
token to take effect. Reporting relationships are checked against Employees during requests.

## Who may review a pending item?

```mermaid
flowchart TD
    A[Authenticated reviewer] --> B{Own item?}
    B -->|Yes| F[403 Forbidden]
    B -->|No| C{Admin?}
    C -->|Yes| R[Apply review rules]
    C -->|No| D{Owner reports directly to caller?}
    D -->|Yes| R
    D -->|No| F
```

[Attendance](../../src/Services/Attendance/Alms.Attendance.Application/Services/AttendanceService.cs)
checks membership in the caller's reports. [Leaves](../../src/Services/Leaves/Alms.Leaves.Application/Services/LeaveRequestService.cs)
compares the owner's `ManagerId` with the caller's employee ID. Neither walks the hierarchy.
An Employee with reports can review them. A Manager without reports gets empty pending lists
and 403 on the project attendance report. An unavailable directory can instead cause a 503.

| Operation | Access |
| --- | --- |
| Login management, employee/project maintenance and assignment changes | Admin |
| Read employee directory, projects, assignments or leave check for a date | Any authenticated caller |
| Read `/api/employees/{id}/reports` | That employee, Admin or System |
| Own attendance or leave writes | Linked owner, subject to workflow rules |
| Read one attendance entry, leave request or leave summary | Owner, direct manager or Admin |
| Run monthly credits | Admin or System |

System is a [background identity](service-communication.md), unavailable as a login role.
An unlinked Admin can still manage records. Personal attendance and leave operations needing
an employee return 400 without the claim, while `/api/employees/me` returns 404.

For a read-only check, use a linked non-admin token and set `MY_ID` and `OTHER_ID` to
different employee GUIDs. Even a manager asks for **their own** reports list.

```sh
for id in "$MY_ID" "$OTHER_ID"; do
  curl -sS -o /dev/null -w '%{http_code}\n' -H "Authorization: Bearer $TOKEN" \
    "http://localhost:5050/api/employees/$id/reports"
done
```

Expect 200 then 403. A 401 points to [authentication](request-flow.md#error-mapping).

## Before shared deployment

The development defaults are public. Replace SQL, seed and JWT secrets, rotate existing
credentials, use TLS and restrict database and API exposure. Review directory and leave-check
visibility before loading personal data. [ADR 0021](../adr/0021-deferred-security-work-and-development-secrets.md)
records the remaining tradeoffs.

- Any HS256 validator can sign tokens. Asymmetric signing would limit signing to issuers,
  with a separate issuance plan for jobs.
- Logout clears the local session. A copied JWT survives logout or account deletion until
  expiry. Shorter lifetimes, rotating refresh tokens and server-side revocation are deferred.
- Injected JavaScript can read localStorage. Moving sessions to Secure, HttpOnly cookies
  requires a SameSite policy and CSRF protection.

### Controls to add before using real employee data

- Identity rejects blank passwords. It has no application-level login throttling, lockout or password strength policy. Add those controls and test recovery before exposing login publicly.
- Any authenticated caller can read the employee directory, project assignments and the leave flag for an employee and date. Decide which fields each caller needs and enforce that scope in the APIs.
- The five Compose connection strings use `sa`. Give each service a principal scoped to its database and restrict migration permissions separately.
- Reassign direct reports before deleting a manager. The Employees API does not cascade deletion or clear their `ManagerId`. A stale value prevents the intended replacement manager from reviewing those requests.
