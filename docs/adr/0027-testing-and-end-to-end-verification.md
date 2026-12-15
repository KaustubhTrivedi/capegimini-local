# 0027. Testing and end-to-end verification

Fast tests check rules in isolation. Gateway scenarios check the running services together. Browser evidence is separate.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-38, D-39
- Deciders: project owner; lead agent (Claude Opus 5.5)

## Context

A fake Leaves client can prove how Attendance handles a boolean but cannot catch a wrong URL, token or JSON field. A successful API response cannot establish that a user can submit the form.

## Options considered

### Option A: Use only isolated tests

Run domain and component tests with substitutes.

- Pros: Fast, deterministic failure diagnosis.
- Cons: Misses migration, routing and service configuration errors.

### Option B: Use only the running stack

Exercise every rule against Docker and SQL Server.

- Pros: Covers real wiring.
- Cons: Slow setup and shared state make failures harder to isolate.

### Option C: Combine tests at several levels

Keep rule tests small and replay critical journeys across services.

- Pros: Balances diagnosis with integration evidence.
- Cons: Manual runs require explicit records and can drift.

## Decision

Use xUnit v3 and Vitest for repeatable checks. Exercise the composed stack through the gateway after integration. D-39 records curl and Python checks, migrations against an existing database and a 26-step run after Attendance and Leaves merged.

## Consequences

- Positive: The layers distinguish a policy defect from a broken service connection.
- Negative / trade-offs: The recorded real-browser checks covered Leaves only. Attendance screens remain unverified in a real browser.

## Implementation

| Suite | Coverage |
| --- | --- |
| [ServiceDefaults](../../tests/Alms.ServiceDefaults.Tests/) | Typed clients, credentials and error responses on TestServer |
| [Attendance](../../tests/Alms.Attendance.Tests/) | Entry rules, approval policy, ownership, reviewer scope and reporting periods with fakes |
| [Leaves](../../tests/Alms.Leaves.Tests/) | Working days, request and credit services, controllers and authentication on TestServer with in-memory repositories |
| [Angular](../../frontend/src/app/) | Vitest specs for auth, navigation, API clients and components including My Attendance and leave review |

In the devcontainer run `dotnet test Alms.slnx` from the root and `npx ng test --watch=false` from `frontend`.

**26-step gateway replay.** The [decision log](../decision-log.md) records outcomes without the original script. This reconstruction covers those outcomes. Use an isolated test stack, unique names and two distinct weekdays in the same month. Save returned IDs and use the indicated caller’s token.

1. Request `GET /api/employees` anonymously and expect 401.
2. Sign in as Admin through `POST /api/auth/login`.
3. Create a manager employee and linked account.
4. Create a G5 employee reporting to that manager and link an Employee login.
5. Create an unrelated employee and login.
6. Sign in as each of the three users.
7. Try creating a project as the report and expect 403.
8. As Admin, create projects A and B with unique codes.
9. Assign the report to A only.
10. Read the report’s assignments and verify A’s code.
11. Run the current month’s leave credit as Admin.
12. Repeat the run and verify the report receives no second credit.
13. Read the report’s `/api/leaves/balance` and verify two available days for the new G5 employee.
14. Check the first weekday through `/api/leaves/check` and expect false.
15. As the report, record four hours on A that day and expect automatic approval.
16. Repeat the same project and date and expect 400.
17. Record two hours on B that day and expect Pending.
18. Attempt self-approval of B and expect 403.
19. Try reviewing B as the unrelated employee and expect 403.
20. As manager, find B in `/api/attendance/pending` and approve it.
21. As the report, request one day of Casual leave on the second weekday.
22. Verify two available days, one pending day and one requestable day.
23. Check that date for leave and expect true. Record hours on A and expect Pending.
24. As manager, approve the leave. Verify the employee now has one available day and none pending.
25. Edit the second day’s hours as the report. Approved leave must still prevent automatic approval.
26. As manager, verify the report’s approved day in `/api/leaves/summary?employeeId={reportId}&year={year}&month={month}` and inspect `/api/attendance/projects/{projectCode}?period=day&date={firstDate}` for the first day’s hours.

A separate browser pass should cover entry, edit, review and project reporting with employee and manager sessions.

## Related

[ADR 0024 — Attendance auto-approval](0024-attendance-auto-approval.md) · [ADR 0025 — Leave rules and monthly credit](0025-leave-rules-and-monthly-credit.md) · [testing](../guides/testing.md)
