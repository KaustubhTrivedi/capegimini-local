# 0016. Shared building blocks

Three shared libraries keep domain primitives, authentication and service hosting separate.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-17
- Deciders: project owner; lead agent (Claude Opus 5.5)

## Context

Five APIs need consistent IDs, authentication and failure handling. The gateway also validates tokens but has no database.

## Options considered

### Option A: Copy helpers into each host

Maintain local implementations.

- Pros: Hosts can diverge independently.
- Cons: A token validation fix must reach every copy.

### Option B: One common package

Bundle all infrastructure together.

- Pros: One reference supplies every helper.
- Cons: Gateway consumers inherit EF Core and SQL client dependencies.

### Option C: Three focused libraries

Group code by its consumers.

- Pros: Domain code stays independent of hosting packages.
- Cons: Shared changes still require compatibility checks across services.

## Decision

Keep the dependency-free kernel small. Put JWT code in Alms.Auth so YARP can validate tokens without importing the database stack. Reserve Alms.ServiceDefaults for service infrastructure.

## Consequences

- Positive: The same exception has the same meaning across modules.
- Negative / trade-offs: Changing a kernel interface can affect all five builds.

## Implementation

[SharedKernel](../../src/BuildingBlocks/Alms.SharedKernel/) defines `IRepository<T>`, domain exceptions and `Entity`, which assigns a `Guid.CreateVersion7()` ID before insertion. [Auth](../../src/BuildingBlocks/Alms.Auth/) supplies claims, roles, validation and token creation. [ServiceDefaults](../../src/BuildingBlocks/Alms.ServiceDefaults/) provides `EfRepository<T>`, migrations, health checks, OpenAPI, HTTP clients and exception handling.

Compare the [gateway project](../../src/Gateway/Alms.Gateway/Alms.Gateway.csproj) with [Attendance Infrastructure](../../src/Services/Attendance/Alms.Attendance.Infrastructure/Alms.Attendance.Infrastructure.csproj) to see the dependency boundary.

## Related

[ADR 0019 — JWT role-based access control with defence in depth](0019-jwt-role-based-access-control-with-defence-in-depth.md) · [ADR 0022 — ProblemDetails and the common error page](0022-problemdetails-and-the-common-error-page.md) · [overview](../architecture/overview.md)
