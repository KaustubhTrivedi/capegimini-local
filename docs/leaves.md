# Leaves

Employees request leave and track their balance. Managers approve or reject their reports'
requests. Admins see every pending request. Each grade gets a monthly credit of leave days.

## Where the code goes

| Layer | Location |
| --- | --- |
| Entities | `src/Services/Leaves/Alms.Leaves.Domain/Entities/` (`LeaveRequest`, `LeaveBalance`, `LeaveCredit`, `WorkingDays`) |
| DTOs, interfaces, services | `src/Services/Leaves/Alms.Leaves.Application/{DTOs,Interfaces,Services}/`, options in `Options/` |
| DbContext, configurations, migrations | `src/Services/Leaves/Alms.Leaves.Infrastructure/Data/` |
| Repositories | `src/Services/Leaves/Alms.Leaves.Infrastructure/Repositories/` |
| Clients for other services | `src/Services/Leaves/Alms.Leaves.Infrastructure/Clients/EmployeesClient.cs` |
| Monthly credit job | `src/Services/Leaves/Alms.Leaves.Infrastructure/Jobs/MonthlyCreditJob.cs` |
| Controllers | `src/Services/Leaves/Alms.Leaves.Api/Controllers/` |
| Angular pages | `frontend/src/app/features/leaves/` (`leaves.routes.ts`, `leaves.nav.ts`) |
| Tests | `tests/Alms.Leaves.Tests/`, `frontend/src/app/features/leaves/*.spec.ts` |

## Business rules

### Requests

- The employee is always the caller's `employeeId` claim. An `employeeId` in a request body is
  ignored. A login with no linked employee gets a 400 with a message, not an empty list.
- The leave types are `Casual`, `Sick` and `Earned` (stored as text). All three use the same balance.
- `StartDate` and `EndDate` are both included, and `EndDate` cannot be before `StartDate`.
  `Days` counts the working days in the range, Monday to Friday. Public holidays are not modelled.
  A range with no working days is rejected.
- A request cannot overlap another Pending or Approved request of the same employee. Rejected and
  cancelled requests do not count.
- **Balance check:** on create and update, `Days` must be at most `Available` minus the days of the
  employee's *other* Pending requests. If not, the 400 message says how many days can be requested.
- The status flow is `Pending` → `Approved` | `Rejected` | `Cancelled`. Only a Pending request can
  be changed. An employee can edit (PUT) or cancel (DELETE) only their own Pending requests. A
  DELETE sets the status to `Cancelled`; the row is kept for history.
- **Approved requests are final.** The employee cannot edit or cancel them. Nothing in the API
  returns days to the balance after approval.

### Review

- The employee's manager (the `managerId` from Employees) or an Admin can approve or reject. Any
  other caller gets 403. Nobody can review their own request, Admins included.
- Approval deducts `Days` from the balance. The balance cannot go negative, so approval fails with
  a 400 if the days are no longer available. Rejecting needs a comment. Rejecting or cancelling a
  Pending request leaves the balance unchanged, because nothing was deducted.
- The record keeps the reviewer's user name, the time, and an optional comment.
- Requests and balances have a SQL `rowversion`. If two reviewers act on the same request at once,
  only one wins. The other gets a 400 that tells them to reload.

### Monthly credit

- `Leaves:MonthlyCredit` in `appsettings.json` sets the days credited per grade (case-insensitive).
  The defaults are G1 1.0, G2 1.25, G3 1.5, G4 1.75, G5 2.0. An employee whose grade is missing
  from the list, or has 0 credit, gets nothing. The run reports these employees and the job logs a
  warning, so a corrected grade is credited on the next run that month.
- A `LeaveCredit` ledger row with a unique index on (EmployeeId, Year, Month) records each credit.
  The ledger row and the balance change are saved in one transaction. A second run for the same
  month, or a parallel run on another instance (it loses on the unique index), adds nothing. A
  write conflict is retried up to 3 times. After that the employee is reported as skipped and the
  next run retries.
- `MonthlyCreditJob` (a BackgroundService) credits the current UTC month on startup and then just
  after every UTC midnight. The credit therefore lands on the 1st, and if the service was down that
  day it is applied when the service comes back. If a run fails, for example because Employees is
  not up yet, it is retried after one minute. The job lists employees with the System token
  (`GET /api/employees`). Set `Leaves:CreditJob:Enabled` to `false` to turn the job off.
- Months the service missed entirely are not back-filled.

## Endpoints

All endpoints are under `/api/leaves` and need a bearer token. Errors are ProblemDetails with a
user-friendly `detail`: 400 for broken rules, 403 for forbidden actions, 404 for a request that
does not exist.

| Endpoint | Who | Returns |
| --- | --- | --- |
| `GET /mine` | Signed-in employee | `LeaveRequest[]`, newest first |
| `GET /balance` | Signed-in employee | `{ employeeId, year, available, pendingDays, requestable, creditedThisYear, takenThisYear }` |
| `POST /` body `{ leaveType, startDate, endDate, reason? }` | Signed-in employee | 201 `LeaveRequest` (Pending) |
| `PUT /{id}` same body | Owner, while Pending | `LeaveRequest` |
| `DELETE /{id}` | Owner, while Pending | 204 (status Cancelled) |
| `GET /{id}` | Owner, their manager, Admin | `LeaveRequest` |
| `GET /pending` | Admin: all. Others: their direct reports (empty if none) | `LeaveRequest[]` with `employeeName` |
| `POST /{id}/approve` body `{ comment? }` | Employee's manager or Admin, not own | `LeaveRequest` |
| `POST /{id}/reject` body `{ comment }` | Employee's manager or Admin, not own | `LeaveRequest` |
| `GET /summary?employeeId=&year=&month=` or `?employeeId=&from=&to=` | Admin: anyone. Manager: direct reports. Everyone: self | `LeaveSummary` |
| `GET /check?employeeId=&date=yyyy-MM-dd` | Any signed-in caller, including System | `{ "hasLeave": bool }` |
| `POST /credits/run?year=&month=` | Admin, System | `{ year, month, credited, alreadyCredited, skipped: [{ employeeId, employeeCode, grade, reason }] }` |

`LeaveRequest` is `{ id, employeeId, employeeName, leaveType, startDate, endDate, days, reason,
status, reviewedBy, reviewedAt, reviewComment, createdAt, updatedAt }`. Dates are `yyyy-MM-dd` and
timestamps are UTC. `employeeName` is filled in only on `/pending`.

`/summary` returns `{ employeeId, employeeName, from, to, totalDays, daysByType, leaves: [{ id,
leaveType, startDate, endDate, days, daysInRange, reason, reviewedBy, reviewedAt }] }`. It lists
the **approved** requests that overlap the range. `totalDays` counts only the working days that
fall inside the range, so a request spanning two months is split between them. To choose the
range, pass `from` and `to` together, or `year` (and optionally `month`). With no range parameters
it uses the current month. `employeeId` defaults to the caller.

**`/check` is a contract used by Attendance:** `hasLeave` is true when a Pending or Approved
request of that employee covers the date.

## Screens

The top navigation has one **Leaves** link. Inside `/leaves`, tabs show only the pages the user
may open (`leavesTabs` in `leaves.nav.ts`):

| Tab | Path | Shown to |
| --- | --- | --- |
| My leaves | `/leaves/mine` | Logins linked to an employee |
| Approvals | `/leaves/approvals` | Users with direct reports (`managerOnly` guard) |
| All pending | `/leaves/pending` | Admins |
| Leave report | `/leaves/report` | Admins and users with direct reports |

- **My leaves:** a balance card (available, pending, can request, credited and taken this year);
  a form with type, dates and reason that shows a live working-day count and warns when the count
  exceeds what can be requested; the request list with status badges; edit and cancel (with
  confirmation) for Pending rows.
- **Approvals** and **All pending:** the same page. Each row has a comment field (needed to
  reject), Approve and Reject.
- **Leave report:** choose an employee (Admins see everyone, managers see their reports), then a
  month and year or a date range. The page shows the approved leave and the total working days.

Server errors (`detail`) appear inline above the form or table. `/leaves` opens My leaves, or
All pending for an Admin with no employee record.
