# 0024. Attendance auto-approval

Attendance approves a valid entry automatically only when Projects confirms the assignment and Leaves confirms the employee is clear that day.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-30, D-31, D-34
- Deciders: project owner; lead agent (Claude Opus 5.5)

## Context

Employees enter project codes and hours. A missing assignment may need a manager’s judgment. Even an assigned employee may have requested leave. Neither a missing response nor a timeout establishes that work was authorised.

## Options considered

### Option A: Review every entry

Queue every save for a person.

- Pros: No dependency checks during entry.
- Cons: Managers must review routine work even when both services agree.

### Option B: Require both services to be reachable

Reject the save if either lookup fails.

- Pros: Every stored entry has completed checks.
- Cons: An outage prevents staff recording hours.

### Option C: Approve on positive evidence

Keep uncertain entries Pending for review.

- Pros: Employees can record work during an outage.
- Cons: Managers may receive extra entries and the checks add latency.

## Decision

Use the third option on creation and edit. Clear the previous review on edit. Check the assignment first so an unmatched code needs no leave lookup. A failed check gives no authority to approve but does not invalidate recorded hours.

## Consequences

- Positive: Only a confirmed match and a negative leave check skip review.
- Negative / trade-offs: A later change in leave or assignments does not by itself rerun the save policy.

## Implementation

Admins manage projects and assignments. [ProjectsDbContext](../../src/Services/Projects/Alms.Projects.Infrastructure/Data/ProjectsDbContext.cs) keys assignments by project and employee. [AssignmentService](../../src/Services/Projects/Alms.Projects.Application/Services/AssignmentService.cs) returns project code and name alongside IDs. [AutoApprovalPolicy](../../src/Services/Attendance/Alms.Attendance.Application/Services/AutoApprovalPolicy.cs) matches codes case-insensitively.

```mermaid
flowchart TD
    A[Valid entry on create or edit] --> B{Assigned to project code?}
    B -->|No or lookup failed| P[Pending review]
    B -->|Yes| C{Pending or approved leave on date?}
    C -->|Yes or lookup failed| P
    C -->|No| D[Approved automatically]
```

`GET /api/projects/assignments?employeeId={id}` supplies assignments. The agreed [Leaves contract](../../src/Services/Leaves/Alms.Leaves.Api/Controllers/LeaveRequestsController.cs) let both modules develop independently. Any authenticated caller, including System, can request `GET /api/leaves/check?employeeId={id}&date=2026-12-15` and receive a boolean such as `{"hasLeave":false}`. A 404, 503 or timeout leaves the entry Pending. Caller cancellation still propagates.

[AttendanceService](../../src/Services/Attendance/Alms.Attendance.Application/Services/AttendanceService.cs) checks one entry per employee, code and date and a daily total of at most 24 hours. Reviewers must explain rejection. Approval comments are optional. Compare the same assigned code on a clear day and a leave day in [policy tests](../../tests/Alms.Attendance.Tests/AutoApprovalPolicyTests.cs). Project reports cover a day, Monday–Sunday ISO week or calendar month for direct reports, or all employees for admins.

## Related

[ADR 0018 — Synchronous REST between services](0018-synchronous-rest-between-services.md) · [ADR 0020 — Managers as a relationship and a System role](0020-managers-as-a-relationship-and-a-system-role.md) · [ADR 0025 — Leave rules and monthly credit](0025-leave-rules-and-monthly-credit.md) · [attendance](../api/attendance.md)
