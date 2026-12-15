# 0020. Managers as a relationship and a System role

A reporting line grants review authority over specific employees. A background job uses its own short-lived System identity.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-23
- Deciders: project owner; lead agent (Claude Opus 5.5)

## Context

The case study limits team access to employees who manage others. A Manager claim cannot identify whose leave a person may approve. Monthly credit also needs employee data when nobody is signed in.

## Options considered

### Option A: Use static roles alone

Grant every Manager the same queue and give the job an admin account.

- Pros: No reporting lookup is necessary.
- Cons: Managers could see unrelated teams and the job would hold human credentials.

### Option B: Resolve reports and identify jobs separately

Check direct reports at request time and issue System tokens outside requests.

- Pros: Team access follows staffing changes and jobs have a distinct identity.
- Cons: Team operations depend on Employees and jobs need signing capability.

## Decision

Attendance checks the caller’s direct reports through `GET /api/employees/{id}/reports`. Leaves uses that list for its pending queue. For individual reviews and employee summaries, Leaves fetches `GET /api/employees/{employeeId}` and compares the employee’s `ManagerId` with the caller’s employee ID. Admins can review across teams. Nobody can review their own request, including an admin. For monthly credit the worker calls Employees as System.

## Consequences

- Positive: A person with reports can review them even without the Manager label.
- Negative / trade-offs: A reports outage can delay reviews. The UI can retain an earlier manager result until refresh.

## Implementation

Compare review checks in [AttendanceService](../../src/Services/Attendance/Alms.Attendance.Application/Services/AttendanceService.cs) and [LeaveRequestService](../../src/Services/Leaves/Alms.Leaves.Application/Services/LeaveRequestService.cs). Try reviewing the same pending request first as an unrelated employee (403), then as its manager.

[SystemTokenProvider](../../src/BuildingBlocks/Alms.ServiceDefaults/Http/SystemTokenProvider.cs) caches a five-minute token and renews it when less than one minute remains. The [credit endpoint](../../src/Services/Leaves/Alms.Leaves.Api/Controllers/LeaveCreditsController.cs) accepts Admin or System.

## Related

[ADR 0018 — Synchronous REST between services](0018-synchronous-rest-between-services.md) · [ADR 0019 — JWT role-based access control with defence in depth](0019-jwt-role-based-access-control-with-defence-in-depth.md) · [ADR 0025 — Leave rules and monthly credit](0025-leave-rules-and-monthly-credit.md) · [security](../architecture/security.md)
