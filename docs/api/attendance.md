# Attendance API

[AttendanceController](../../src/Services/Attendance/Alms.Attendance.Api/Controllers/AttendanceController.cs) records hours against a project code and date. Each save checks assignments and leave so routine entries can be approved immediately. See [ADR 0024](../adr/0024-attendance-auto-approval.md) for the reasoning.

| Method | Path | Access | Result | Other errors |
|---|---|---|---|---|
| GET | `/api/attendance/mine?from=&to=` | Linked caller | 200 Entry[] for own dates | 400 invalid range or no link |
| GET | `/api/attendance/{id}` | Owner, manager or Admin | 200 Entry by ID | 403 outside scope, 404 absent |
| POST | `/api/attendance` | Linked caller | 201 Entry after automatic checks | 400 no link, invalid or duplicate entry |
| PUT | `/api/attendance/{id}` | Owner | 200 Entry rechecked after edit | 400 as POST, 403 another owner, 404 absent |
| DELETE | `/api/attendance/{id}` | Owner | 204 removes entry in any state | 400 no link, 403 another owner, 404 absent |
| GET | `/api/attendance/pending` | Signed in | 200 Entry[] for reports or all for Admin | 503 reports unavailable |
| POST | `/api/attendance/{id}/approve` | Manager or Admin, never owner | 200 Approved Entry | 400 state or comment, 403 outside scope, 404 absent |
| POST | `/api/attendance/{id}/reject` | Manager or Admin, never owner | 200 Rejected Entry | 400 state or comment, 403 outside scope, 404 absent |
| GET | `/api/attendance/projects/{projectCode}?period=&date=` | Manager or Admin | 200 Report for reports or all for Admin | 400 code, date or period, 403 no reports unless Admin |

All routes require a token (401). [AttendanceService](../../src/Services/Attendance/Alms.Attendance.Application/Services/AttendanceService.cs) takes the owner from the `employeeId` claim. A manager's direct reports come from [Employees](employees.md) via `GET /api/employees/{id}/reports`. This lookup can return [503](errors.md) on team reads, single reads or reviews. A Manager role alone is insufficient. System has no employee link or Admin privilege, so its pending list is empty. GET and DELETE have no body. Entry IDs are GUIDs.

## Save and review

POST and PUT take `{"projectCode":"ALPHA","date":"2026-12-15","hours":8}`. Use a trimmed nonblank string of up to 20 characters, a non-default ISO date and a decimal greater than zero and at most 24 with at most two decimal places. One employee can log a code once per day, ignoring case. The 24-hour daily limit includes rejected entries. An edit excludes the old row from both checks.

[AutoApprovalPolicy](../../src/Services/Attendance/Alms.Attendance.Application/Services/AutoApprovalPolicy.cs) looks for a case-insensitive code match in `GET /api/projects/assignments?employeeId=…`. Only a match triggers [the leave check](leaves.md). A false `hasLeave` then means Approved, with `autoApproved: true` and no reviewer. Unassigned codes, Pending or Approved leave, and failed checks (including 404, timeout and open circuit) yield Pending. Clients log lookup failures. Request cancellation still propagates. Owners may edit any status, clearing the previous review and rerunning both rules.

For approval send `{}` or an optional string `comment`. Rejection needs a nonblank comment, for example `{"comment":"Check the project code."}`. Both allow up to 500 trimmed characters. Only Pending entries can be reviewed. Manual review stores the reviewer's employee GUID or the login GUID for an unlinked Admin.

## Entry and lists

```json
{
  "id":"019b0000-0000-7000-8000-000000000002",
  "employeeId":"019b0000-0000-7000-8000-000000000001",
  "projectCode":"ALPHA","date":"2026-12-15","hours":8,
  "status":"Pending","autoApproved":false,
  "reviewedBy":null,"reviewedAt":null,"reviewComment":null,
  "createdAt":"2026-12-15T09:00:00+00:00","updatedAt":null
}
```

Lists contain Entry objects. `mine` sorts by date then code. Optional inclusive ISO dates default `from` to the first of the current UTC month and `to` to one month after the start minus one day. Choose 1–366 days. `pending` sorts by date then creation time, oldest first, and returns `[]` for callers without reports unless Admin.

## Project report

Use the same code limits as a save. Optional `date` defaults to today in UTC. Optional `period` is case-insensitive and defaults to `day`. Choose `week` for Monday through Sunday or `month` for the containing calendar month. The service queries stored codes, so no matches give an empty report. This live response used `GET /api/attendance/projects/ALPHA`.

```json
{"projectCode":"ALPHA","period":"day","from":"2026-12-15","to":"2026-12-15","entries":[],"totals":[],"totalHours":0,"approvedHours":0}
```

`entries` contains Entry objects in date and code order. `totals` contains rows like `{"employeeId":"019b0000-0000-7000-8000-000000000001","totalHours":8,"approvedHours":0}` sorted by decreasing total. Both employee and overall totals count Pending and Approved hours in `totalHours` and only Approved in `approvedHours`. Rejected rows remain visible.

## Screens and storage

The [Attendance tabs](../../frontend/src/app/features/attendance/) open under `/attendance`. Unlinked Admins start on `pending`, others on `mine`.

| Tab | What the user can do |
|---|---|
| `mine` | Linked users and non-Admins see week/month navigation, today, hours, automatic status and comments. The form groups assigned and other projects and confirms deletes. |
| `approvals` and `pending` | Managers and Admins respectively see names, row comments and review buttons. |
| `projects` | Managers and Admins step through periods and compare employee totals, grand totals and individual entries. |

See the [service layers](../../src/Services/Attendance/) for `AttendanceEntry` and `AttendanceStatus` in Domain, DTOs and policies in Application, and Employees, Projects and Leaves clients in Infrastructure. [Tests](../../tests/Alms.Attendance.Tests/) cover rules, permissions and periods.

The [AttendanceWorkflow migration](../../src/Services/Attendance/Alms.Attendance.Infrastructure/Data/Migrations/) adds review and timestamp fields, backfills creation time with `SYSUTCDATETIME()` and normalizes unknown text statuses to Pending. Legacy Pending rows stay Pending. Resolve duplicate employee/code/date rows before applying the unique index. Additional indexes cover project/date and status.
