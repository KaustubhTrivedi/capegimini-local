# 0022. ProblemDetails and the common error page

APIs translate exceptions into ProblemDetails. Angular keeps correctable errors near the form and routes outages to a common page.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-27
- Deciders: project owner; lead agent (Claude Opus 5.5)

## Context

The case study calls for a shared error screen. Sending every validation failure there would discard the context needed to fix a field. Attendance and Leaves also initially had separate forbidden-error filters.

## Options considered

### Option A: Handle failures in each module

Give each controller and component its own error logic.

- Pros: Easy to tailor individual messages.
- Cons: Status codes and disclosure rules drift between features.

### Option B: Share exception and navigation policies

Map exceptions once and use an Angular interceptor.

- Pros: Consistent error shapes and a single outage page.
- Cons: Background requests need an explicit way to avoid navigation.

## Decision

Move `ForbiddenException` into SharedKernel and use the global exception handler. Log server errors and keep unexpected exception details out of responses. Let forms read `detail` for ordinary 4xx responses. Authentication handles stale sessions separately.

## Consequences

- Positive: Duplicate keys and broken rules can be explained without exposing SQL text.
- Negative / trade-offs: A gateway response or network failure may have no ProblemDetails body, so the client needs a fallback.

## Implementation

[GlobalExceptionHandler](../../src/BuildingBlocks/Alms.ServiceDefaults/GlobalExceptionHandler.cs) maps unhandled exceptions as follows.

| Cause | HTTP result |
| --- | --- |
| DomainException | 400 with the rule message |
| DbUpdateException wrapping SQL 2601 or 2627 | 400 with an already-in-use message |
| ForbiddenException | 403 |
| NotFoundException | 404 |
| HttpRequestException or Polly ExecutionRejectedException | 503 |
| Other exceptions | 500 with a generic message |

The [error interceptor](../../frontend/src/app/core/error.interceptor.ts) navigates to `/error` for status 0 or 5xx unless the request sets `X-Skip-Error-Page`. It removes that header before sending. Inspect [handler tests](../../tests/Alms.ServiceDefaults.Tests/GlobalExceptionHandlerTests.cs) or submit a duplicate project code to see a 400.

## Related

[ADR 0018 — Synchronous REST between services](0018-synchronous-rest-between-services.md) · [ADR 0026 — Angular frontend structure](0026-angular-frontend-structure.md) · [errors](../api/errors.md)
