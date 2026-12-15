# Leaves API

[Leaves controllers](../../src/Services/Leaves/Alms.Leaves.Api/Controllers/) manage requests, balances, reports and monthly credits. Pending days limit new requests, while approval spends the balance. [ADR 0025](../adr/0025-leave-rules-and-monthly-credit.md) explains why.

| Method | Path | Access | Result | Other errors |
|---|---|---|---|---|
| GET | `/api/leaves/mine` | Linked caller | 200 Leave[] for self, latest start first | 400 no link |
| GET | `/api/leaves/balance` | Linked caller | 200 Balance for self | 400 no link |
| GET | `/api/leaves/{id}` | Owner, manager or Admin | 200 Leave by ID | 403 outside scope, 404 absent |
| POST | `/api/leaves` | Linked caller | 201 Pending Leave | 400 no link, invalid, overlap or insufficient days |
| PUT | `/api/leaves/{id}` | Owner | 200 replaces Pending Leave | 400 as POST or wrong state, 403 another owner, 404 absent |
| DELETE | `/api/leaves/{id}` | Owner | 204 marks Pending Leave Cancelled | 400 no link or wrong state, 403 another owner, 404 absent |
| GET | `/api/leaves/pending` | Signed in | 200 Leave[] for reports or all for Admin | 503 Employees unavailable |
| POST | `/api/leaves/{id}/approve` | Manager or Admin, never owner | 200 Approved Leave and deduction | 400 state, balance or comment, 403 outside scope, 404 absent |
| POST | `/api/leaves/{id}/reject` | Manager or Admin, never owner | 200 Rejected Leave without deduction | 400 state or comment, 403 outside scope, 404 absent |
| GET | `/api/leaves/summary` | Self, manager or Admin | 200 Summary of approved days | 400 range or missing target, 403 outside scope |
| GET | `/api/leaves/check?employeeId=&date=` | Signed in | 200 active leave flag for any employee | 400 missing or malformed parameter |
| POST | `/api/leaves/credits/run?year=&month=` | Admin or System | 200 CreditRun for all employees | 400 invalid period, 403 other roles |

All operations require a token (401). [LeaveRequestService](../../src/Services/Leaves/Alms.Leaves.Application/Services/LeaveRequestService.cs) uses the `employeeId` claim for personal operations and ignores body IDs. A manager must be the employee's direct manager in [Employees](employees.md). A failed Employees call during a relationship check, pending list, summary or credit run can produce [503](errors.md). System has no employee or Admin rights. It can check dates and run credits, and receives an empty pending list. All IDs are GUIDs. GET and DELETE have no body.

## Requests and review

POST and PUT accept the following fields.

```json
{"leaveType":"Casual","startDate":"2026-12-15","endDate":"2026-12-15","reason":"Appointment"}
```

`leaveType` accepts Casual, Sick or Earned as case-insensitive strings. All use one balance. Both ISO dates are required, inclusive and ordered. Count Monday through Friday with at least one weekday and no holiday adjustment. Optional `reason` is trimmed to remove surrounding whitespace, defaults to an empty string and must fit 500 characters.

A request cannot overlap another Pending or Approved interval. Days must fit `available − other pending days`. Editing excludes the current request from both checks. A 400 explains how many days fit. Only Pending requests can change. Cancellation retains the row. Neither cancellation nor rejection deducts days.

Approval accepts `{}` or a string `comment`. Rejection requires a nonblank comment such as `{"comment":"Please choose another day."}`. Both have a 500-character limit after trimming. The reviewer is recorded by username, up to 100 characters. Approval requires an existing balance with sufficient days. There is no API to reverse it. SQL `rowversion` protects requests and balances. A conflicting request save returns 400 with instructions to reload.

### Leave

```json
{
  "id":"019b0000-0000-7000-8000-000000000003",
  "employeeId":"019b0000-0000-7000-8000-000000000001","employeeName":null,
  "leaveType":"Casual","startDate":"2026-12-15","endDate":"2026-12-15",
  "days":1,"reason":"Appointment","status":"Pending",
  "reviewedBy":null,"reviewedAt":null,"reviewComment":null,
  "createdAt":"2026-12-14T09:00:00Z","updatedAt":"2026-12-14T09:00:00Z"
}
```

Lists contain Leave objects. Only `pending` fills `employeeName` when known. It orders by start date then creation time, oldest first. Non-Admins without reports get `[]`. `mine` includes Approved, Rejected and Cancelled history.

### Balance

```json
{"employeeId":"019b0000-0000-7000-8000-000000000001","year":2026,"available":1.25,"pendingDays":1,"requestable":0.25,"creditedThisYear":1.25,"takenThisYear":0}
```

Available starts at zero. Requestable subtracts all pending days. Only the credited and taken counters are scoped to the current UTC year. Taken counts approved weekdays within that year.

## Summary and date check

`GET /api/leaves/summary?year=2026&month=12` uses the caller unless `employeeId` is supplied. An unlinked Admin must supply a target. Admins may choose anyone, managers may choose reports and everyone linked may choose themselves. A missing employee can yield a null name for an authorized caller.

| Optional query | Meaning |
|---|---|
| No period | Current UTC month |
| `year` and/or `month` | Integer year 2000–2100 alone selects a year. Month 1–12 alone uses the current year. Together they select one month. |
| `from` and `to` | Both ISO dates, ordered, at most 3,660 days inclusive. Do not mix with year or month. |

```json
{
  "employeeId":"019b0000-0000-7000-8000-000000000001","employeeName":"Sam Lee",
  "from":"2026-12-01","to":"2026-12-31","totalDays":1,"daysByType":{"Casual":1},
  "leaves":[{"id":"019b0000-0000-7000-8000-000000000003","leaveType":"Casual",
    "startDate":"2026-12-15","endDate":"2026-12-15","days":1,"daysInRange":1,
    "reason":"Appointment","reviewedBy":"admin","reviewedAt":"2026-12-14T10:00:00Z"}]
}
```

Approved requests appear by start date. `days` covers the whole request. Only `daysInRange` contributes to totals, so a request spanning months splits correctly.

`check` requires a GUID `employeeId` and ISO `date`. [Attendance](attendance.md) receives `{"hasLeave":true}` if any Pending or Approved interval includes that date, even on a weekend. Otherwise the flag is false.

## CreditRun

Send no body. Optional integer `year` (2000–2100) and `month` (1–12) each default to the current UTC value. The [credit service](../../src/Services/Leaves/Alms.Leaves.Application/Services/LeaveCreditService.cs) uses each employee's current grade, ignoring case. [Defaults](../reference/configuration.md) grant G1 to G5 respectively 1, 1.25, 1.5, 1.75 and 2 days.

```json
{"year":2026,"month":12,"credited":1,"alreadyCredited":2,"skipped":[{"employeeId":"019b0000-0000-7000-8000-000000000004","employeeCode":"E04","grade":null,"reason":"No monthly credit is configured for this grade."}]}
```

A unique employee/year/month ledger row and the balance update commit together. Repeat runs cannot double credit. A conflict gets up to three attempts, then the employee is skipped for this run. Missing or unknown grades and nonpositive rates can also cause skips. Correct the grade or rate and rerun.

[MonthlyCreditJob](../../src/Services/Leaves/Alms.Leaves.Infrastructure/Jobs/MonthlyCreditJob.cs) lists employees as System at startup and around 00:01 UTC daily. It logs skipped employees and retries failed runs after one minute. It only credits the current month. Trigger missed months manually. `Leaves:CreditJob:Enabled=false` disables scheduling.

## Screens and code

The [Leaves feature](../../frontend/src/app/features/leaves/) defines routes and tabs in `leaves.routes.ts` and `leaves.nav.ts`. An unlinked Admin opens `/leaves/pending` by default. Others start on `/leaves/mine`.

| Tab under `/leaves` | What the user can do |
|---|---|
| `mine` | Linked users see balances, live weekday counts, warnings, statuses and Pending edits or cancellation with confirmation. |
| `approvals` and `pending` | Managers and Admins respectively use the same review page with a comment field per row. |
| `report` | Admins choose anyone and managers choose reports, then filter by month or range. |

The [service](../../src/Services/Leaves/) keeps `LeaveRequest`, `LeaveBalance`, `LeaveCredit` and `WorkingDays` in Domain, DTOs, interfaces, options and services in Application, and EF data, repositories, Employees client and job in Infrastructure. See [backend tests](../../tests/Alms.Leaves.Tests/) and feature `*.spec.ts` files for examples.
