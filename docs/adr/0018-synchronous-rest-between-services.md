# 0018. Synchronous REST between services

Services use typed HTTP clients for decisions that need an immediate answer from another module.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-20
- Deciders: project owner; lead agent (Claude Opus 5.5)

## Context

Attendance needs current assignments and leave status during a save. The services already expose HTTP endpoints. Sending these reads through the external gateway would add a hop and make internal work depend on gateway availability.

## Options considered

### Option A: REST with typed clients

Read JSON directly from the owning API.

- Pros: Reuses routes, authentication and HTTP diagnostics.
- Cons: The caller waits for each dependency.

### Option B: gRPC

Generate clients from protobuf contracts.

- Pros: Strong contracts and compact messages.
- Cons: Requires another contract and tooling for existing reads.

### Option C: Broker events

Use RabbitMQ and MassTransit to maintain local copies.

- Pros: Reads can continue during an outage.
- Cons: Delayed events can leave approval decisions based on stale data.

## Decision

The owner chose REST for the existing scale and HTTP stack. Application defines interfaces and Infrastructure supplies clients. Direct Docker network calls bypass YARP. The receiving API validates the forwarded bearer token.

## Consequences

- Positive: The receiver can enforce the original user’s permissions.
- Negative / trade-offs: Timeouts and open circuits can interrupt a workflow. Retries add latency.

## Implementation

[AddServiceClient](../../src/BuildingBlocks/Alms.ServiceDefaults/Http/ServiceClientExtensions.cs) reads `Services:<Name>`, for example `Services:Projects`. The standard handler adds timeouts and a circuit breaker. `DisableForUnsafeHttpMethods()` limits automatic retries to safe reads such as GET, HEAD and OPTIONS. Even idempotent PUT and DELETE are excluded to avoid replaying writes.

[ServiceAuthorizationHandler](../../src/BuildingBlocks/Alms.ServiceDefaults/Http/ServiceAuthorizationHandler.cs) preserves explicit credentials, forwards the incoming header when present and uses System only outside a request. Unhandled `HttpRequestException` and Polly `ExecutionRejectedException` become 503 ProblemDetails. Attendance can instead save Pending.

Inspect [ProjectsClient](../../src/Services/Attendance/Alms.Attendance.Infrastructure/Clients/ProjectsClient.cs) and run [ServiceClientTests](../../tests/Alms.ServiceDefaults.Tests/ServiceClientTests.cs) to check outgoing requests.

## Related

[ADR 0020 — Managers as a relationship and a System role](0020-managers-as-a-relationship-and-a-system-role.md) · [ADR 0022 — ProblemDetails and the common error page](0022-problemdetails-and-the-common-error-page.md) · [ADR 0024 — Attendance auto-approval](0024-attendance-auto-approval.md) · [service communication](../architecture/service-communication.md)
