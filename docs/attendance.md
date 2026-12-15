# Attendance

Employees record the hours they work on a project code each day. Entries on a project the employee is
assigned to are approved automatically unless they have a leave that day; everything else waits for
their manager or an administrator.

## Where the code goes

| Layer | Location |
| --- | --- |
| Entities | `src/Services/Attendance/Alms.Attendance.Domain/Entities/` (`AttendanceEntry`, `AttendanceStatus`) |
| DTOs, interfaces, services | `src/Services/Attendance/Alms.Attendance.Application/{DTOs,Interfaces,Services}/` |
| Auto-approval rule | `Application/Services/AutoApprovalPolicy.cs` |
| Ownership and reviewer checks | `Application/Services/AttendanceService.cs` (`ForbiddenException` → 403 via `Api/ForbiddenExceptionFilter.cs`) |
| DbContext, configurations, migrations | `src/Services/Attendance/Alms.Attendance.Infrastructure/Data/` |
| Clients for other services | `Infrastructure/Clients/` (`ProjectsClient`, `EmployeesClient`, `LeavesClient`) |
| Controllers | `src/Services/Attendance/Alms.Attendance.Api/Controllers/AttendanceController.cs` |
| Tests | `tests/Alms.Attendance.Tests/` (domain rules, auto-approval, authorization, periods) |
| Angular pages | `frontend/src/app/features/attendance/` |

## Business rules

- **Who records.** The employee always comes from the token's `employeeId` claim, never from the body.
  A login without an employee gets 400 "Your login is not linked to an employee…".
- **Entry.** Project code (1-20 characters), date, hours (more than 0, at most 24, two decimals).
  One entry per employee, project code and date (unique index; codes compare case-insensitively).
  An employee's entries on one date total at most 24 hours.
- **Auto-approval.** On create and on every update the entry is **Approved** when both hold:
  1. the employee is assigned to a project with that code (`GET /api/projects/assignments?employeeId=`), and
  2. the Leaves service reports no Pending or Approved leave on that date
     (`GET /api/leaves/check?employeeId=&date=` → `{ "hasLeave": false }`).

  Otherwise it is **Pending**. If either call fails (404, 503, timeout, circuit open) the entry is saved
  as Pending and the failure is logged; the user's request never fails because of it.
  Auto-approved entries have `autoApproved: true` and no `reviewedBy`.
- **Editing.** Only the owner may update or delete an entry, in any status. An update re-runs the rule
  and clears any earlier approval or rejection.
- **Reviewing.** Only Pending entries can be approved or rejected, by the employee's manager (the
  employee's `managerId` is the caller's employee id, checked through `GET /api/employees/{id}/reports`)
  or by an Admin. Nobody reviews their own entry, admins included. Rejection needs a comment
  (at most 500 characters); approval takes an optional one. `reviewedBy` is the reviewer's employee id,
  or the login id for an admin without an employee.
- **Manager** means "has at least one direct report", not the `Manager` role.
- **Periods.** `day` is the date; `week` is the ISO week (Monday to Sunday) containing it; `month` is
  the calendar month. Project totals count Pending and Approved hours (`totalHours`) and Approved hours
  alone (`approvedHours`); Rejected entries are listed but not counted.

## Endpoints

All need a bearer token (any role). Errors are ProblemDetails with a user-facing `detail`:
400 broken rule, 403 not allowed, 404 unknown id, 503 Employees unavailable.

| Endpoint | Who | Returns |
| --- | --- | --- |
| `GET /api/attendance/mine?from=&to=` | Signed-in employee | Own entries in the range (default: current month; at most 366 days) |
| `GET /api/attendance/{id}` | Owner, their manager, Admin | Entry |
| `POST /api/attendance` `{ projectCode, date, hours }` | Signed-in employee | 201 Entry (Approved or Pending) |
| `PUT /api/attendance/{id}` `{ projectCode, date, hours }` | Owner | Entry, re-evaluated |
| `DELETE /api/attendance/{id}` | Owner | 204 |
| `GET /api/attendance/pending` | Admin: all; others: their direct reports (empty if none) | Pending entries, oldest date first |
| `POST /api/attendance/{id}/approve` `{ comment? }` | Employee's manager, Admin; not the owner | Entry |
| `POST /api/attendance/{id}/reject` `{ comment }` | Employee's manager, Admin; not the owner | Entry |
| `GET /api/attendance/projects/{projectCode}?period=day\|week\|month&date=yyyy-MM-dd` | Admin: all; managers: their reports; others 403 | Project report |

Entry:

```json
{
  "id": "…", "employeeId": "…", "projectCode": "ALPHA", "date": "2026-12-15", "hours": 8,
  "status": "Pending | Approved | Rejected", "autoApproved": false,
  "reviewedBy": null, "reviewedAt": null, "reviewComment": null,
  "createdAt": "2026-12-15T09:00:00+00:00", "updatedAt": null
}
```

Project report:

```json
{
  "projectCode": "ALPHA", "period": "week", "from": "2026-12-14", "to": "2026-12-20",
  "entries": [ /* Entry */ ],
  "totals": [ { "employeeId": "…", "totalHours": 14, "approvedHours": 8 } ],
  "totalHours": 21, "approvedHours": 14
}
```

## Screens

One "Attendance" link in the top bar opens `/attendance`, which shows the tabs the user may use:

| Tab | Path | Shown to |
| --- | --- | --- |
| My attendance | `/attendance/mine` | Users with an employee (and non-admins) |
| Approvals | `/attendance/approvals` | Managers (`managerOnly` guard) |
| Pending requests | `/attendance/pending` | Admin (`adminOnly` guard) |
| Project attendance | `/attendance/projects` | Admin and managers |

- **My attendance:** week or month view with previous/next/today, total hours, status badges
  (with "auto" for auto-approved entries and the reviewer's comment). The form's project list groups
  "My projects (auto-approved unless on leave)" and "Other projects (needs approval)". Delete asks
  for confirmation.
- **Approvals / Pending requests:** pending entries with employee names, a comment box per row,
  Approve and Reject (reject requires a comment).
- **Project attendance:** project, period (day/week/month) and date, previous/next; totals by employee
  with a grand total, then the entries.

API errors appear inline from the ProblemDetails `detail`; 5xx responses go to the common error page.

## Data and migrations

`AttendanceWorkflow` adds `ReviewedBy`, `ReviewedAt`, `ReviewComment`, `CreatedAt` (existing rows get
`SYSUTCDATETIME()`), `UpdatedAt`, the unique `(EmployeeId, ProjectCode, Date)` index and indexes on
`(ProjectCode, Date)` and `Status`. `Status` stays a text column (enum stored as string); any old value
other than Pending/Approved/Rejected is reset to Pending. Rows from the old create-only API keep their
Pending status. If an old database holds duplicate (employee, code, date) rows, remove them before
migrating or the unique index cannot be created.
