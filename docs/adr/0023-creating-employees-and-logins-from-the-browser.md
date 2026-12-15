# 0023. Creating employees and logins from the browser

The admin form saves an employee first and then links a login using the returned employee ID.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-28, D-29
- Deciders: project owner; lead agent (Claude Opus 5.5)

## Context

Employees owns staff details and reporting lines. Identity owns credentials. A single form must write to two databases, and a username conflict can occur after the employee has already been saved.

## Options considered

### Option A: Sequence two browser calls

Wait for Employees before calling Identity.

- Pros: No broker or new coordinator is required.
- Cons: Closing the page or losing the second response can leave the result unclear.

### Option B: Publish EmployeeCreated

Let Identity provision an account asynchronously.

- Pros: Provisioning can resume after the browser closes.
- Cons: Requires reliable event delivery, deduplication and a separate credential setup flow.

## Decision

Use the browser sequence for the first implementation. An admin can create, edit and delete employees. A manager must be a different existing employee. Identity permits one linked login per employee and keeps the username fixed on update.

## Consequences

- Positive: Each service keeps its own validation and storage.
- Negative / trade-offs: There is no atomic rollback. An employee can exist without a login and an unconfirmed response may hide a successful write.

## Implementation

In [employees.ts](../../frontend/src/app/features/admin/employees.ts), follow `save()` from `POST /api/employees` to `POST /api/auth/users`. The employee carries a code, names, email, grade and optional manager. G1–G5 are standard choices. The [entity](../../src/Services/Employees/Alms.Employees.Domain/Entities/Employee.cs) accepts other nonblank grades up to ten characters.

Try an existing username with a new employee. After the warning, reopen the saved employee and check for a linked account. Correct the login and save again. The form updates the existing employee by ID. [Account configuration](../../src/Services/Identity/Alms.Identity.Infrastructure/Data/Configurations/UserAccountConfiguration.cs) enforces uniqueness and [UserAccountService](../../src/Services/Identity/Alms.Identity.Application/Services/UserAccountService.cs) omits username changes.

## Related

[ADR 0014 — Five microservices aligned to the case-study modules](0014-five-microservices-aligned-to-the-case-study-modules.md) · [ADR 0019 — JWT role-based access control with defence in depth](0019-jwt-role-based-access-control-with-defence-in-depth.md) · [ADR 0022 — ProblemDetails and the common error page](0022-problemdetails-and-the-common-error-page.md) · [admin](../user-guide/admin.md)
