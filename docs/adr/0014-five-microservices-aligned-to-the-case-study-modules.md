# 0014. Five microservices aligned to the case-study modules

Five APIs own the case-study modules. Admin is a role that works across them.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-14
- Deciders: project owner; lead agent (Claude Opus 5.5)

## Context

Login, staffing, project assignments, hours and leave each have different rules. An administrator can change records in several of these areas. A separate Admin database would leave two places responsible for the same employee.

## Options considered

### Option A: One modular API

Host all modules in one process.

- Pros: One deployment and straightforward local transactions.
- Cons: The exercise would omit service boundaries and network failures.

### Option B: Five business APIs

Give each module its own process and database.

- Pros: Each team can change its schema independently.
- Cons: Even a single attendance decision can require two network calls.

## Decision

Split by the records each module controls. Keep permissions with the API that owns the write so admin and employee actions follow the same rules.

## Consequences

- Positive: An assignment has one source of truth in Projects.
- Negative / trade-offs: A workflow that spans databases needs an explicit response to partial failure.

## Implementation

Follow the [service projects](../../src/Services/) from the [gateway routes](../../src/Gateway/Alms.Gateway/appsettings.json).

| Service | Prefix | Owns |
| --- | --- | --- |
| Identity | `/api/auth` | Accounts and login |
| Employees | `/api/employees` | Staff and reporting lines |
| Projects | `/api/projects` | Projects and assignments |
| Attendance | `/api/attendance` | Time entries and reviews |
| Leaves | `/api/leaves` | Requests, balances and credits |

Append `/health` to each prefix on port 5050 to check each destination separately.

## Related

[ADR 0017 — YARP API gateway](0017-yarp-api-gateway.md) · [ADR 0023 — Creating employees and logins from the browser](0023-creating-employees-and-logins-from-the-browser.md) · [services](../architecture/services.md)
