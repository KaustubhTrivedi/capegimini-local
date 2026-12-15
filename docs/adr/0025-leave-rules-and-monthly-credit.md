# 0025. Leave rules and monthly credit

Leave requests reserve working days against a shared balance. Approval spends them. A monthly ledger prevents duplicate credits.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-32, D-33
- Deciders: project owner; lead agent (Claude Opus 5.5)

## Context

Casual, Sick and Earned leave draw from one balance. Two pending requests could promise the same days of credit. Multiple workers can also wake up for the same month.

## Options considered

### Option A: Debit on submission

Refund on cancellation or rejection.

- Pros: The displayed balance immediately reflects every request.
- Cons: Every unsuccessful request requires a compensating credit.

### Option B: Reserve pending days and debit on approval

Compute requestable days separately from available days.

- Pros: Only approved absences consume the balance.
- Cons: Approval must recheck the balance and handle competing writes.

### Option C: Credit on a single scheduled tick

Increment balances on the first day without a ledger.

- Pros: Fewer records to maintain.
- Cons: Downtime can lose a month and retries can double credit.

### Option D: Record each monthly credit

Save the balance and an employee-month ledger entry together.

- Pros: Repeating the run is safe.
- Cons: The ledger grows and missed months need explicit recovery.

## Decision

Combine pending reservations with a unique monthly ledger. Count Monday through Friday inclusively without a holiday calendar. Reject weekend-only ranges and overlaps with Pending or Approved requests. Require `days ≤ available − other pending days`, excluding the request being edited.

## Consequences

- Positive: With five days available and two pending, three more can be requested. Approval of the two leaves three available.
- Negative / trade-offs: Weekday public holidays count. The job never automatically backfills a whole missed month.

## Implementation

[WorkingDays](../../src/Services/Leaves/Alms.Leaves.Domain/Entities/WorkingDays.cs) counts Friday through Monday as two days. Summaries count only approved working days inside the requested month, year or date range. [LeaveRequestService](../../src/Services/Leaves/Alms.Leaves.Application/Services/LeaveRequestService.cs) permits editing or cancelling only Pending requests. Cancellation retains a Cancelled row. Approval deducts days and cannot make the balance negative.

EF maps SQL Server `rowversion` on [requests and balances](../../src/Services/Leaves/Alms.Leaves.Infrastructure/Data/Configurations/). When reviewers save from the same version, one commits. The [request repository](../../src/Services/Leaves/Alms.Leaves.Infrastructure/Repositories/LeaveRequestRepository.cs) converts a stale write into a reload message and HTTP 400.

[Leaves:MonthlyCredit](../../src/Services/Leaves/Alms.Leaves.Api/appsettings.json) sets the following defaults.

| Grade | G1 | G2 | G3 | G4 | G5 |
| --- | --- | --- | --- | --- | --- |
| Days | 1.00 | 1.25 | 1.50 | 1.75 | 2.00 |

[MonthlyCreditJob](../../src/Services/Leaves/Alms.Leaves.Infrastructure/Jobs/MonthlyCreditJob.cs) runs at startup and targets 00:01 UTC daily. A failed run retries after one minute. Unknown or zero-credit grades produce a warning and no ledger row, allowing correction within the month.

[LeaveCreditService](../../src/Services/Leaves/Alms.Leaves.Application/Services/LeaveCreditService.cs) checks the unique `(EmployeeId, Year, Month)` key. The [balance repository](../../src/Services/Leaves/Alms.Leaves.Infrastructure/Repositories/LeaveBalanceRepository.cs) commits the ledger and balance together. On conflicts the service retries with fresh data up to three total attempts.

As Admin or System, repeat `POST /api/leaves/credits/run?year=2026&month=12` in a test database. Previously credited employees count toward `alreadyCredited`. For a missed month, explicitly select that month and check the current roster and grades first.

## Related

[ADR 0020 — Managers as a relationship and a System role](0020-managers-as-a-relationship-and-a-system-role.md) · [ADR 0024 — Attendance auto-approval](0024-attendance-auto-approval.md) · [leaves](../api/leaves.md)
