# 0019. JWT role-based access control with defence in depth

Identity issues signed access tokens. Both YARP and each API validate them before the API checks permissions.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-21, D-22, D-24
- Deciders: project owner; lead agent (Claude Opus 5.5)

## Context

A fresh installation has no administrator. Once accounts exist, calls can arrive from the gateway or directly from other services. A browser guard cannot protect either path.

## Options considered

### Option A: Trust only the gateway

Check credentials once at the edge.

- Pros: Less validation per request.
- Cons: Direct service calls bypass the check.

### Option B: Validate JWTs at both boundaries

Verify the same signed claims in each host.

- Pros: The API can authorise direct callers locally.
- Cons: Key rotation involves every validator and claims can become stale.

## Decision

Identity verifies passwords with ASP.NET Core `PasswordHasher<UserAccount>` and issues eight-hour HS256 JWTs with `sub`, `name`, `role` and optional `employeeId`. Admin, Manager and Employee are user roles. System covers jobs. YARP permits anonymous POST login and health probes. APIs enforce their own policies, including Admin for project changes.

## Consequences

- Positive: Services can reject unauthorised writes without querying Identity.
- Negative / trade-offs: Every holder of the symmetric key can sign tokens. Changing a role leaves existing claims valid until expiry.

## Implementation

[AdminSeeder](../../src/Services/Identity/Alms.Identity.Infrastructure/Data/AdminSeeder.cs) reads `Identity:SeedAdmin:UserName` and `Identity:SeedAdmin:Password` only when the account table is empty. Changing those settings later will not reset a password.

Compare [LoginController](../../src/Services/Identity/Alms.Identity.Api/Controllers/LoginController.cs) with [JWT validation](../../src/BuildingBlocks/Alms.Auth/JwtAuthentication.cs), including issuer, audience and zero clock skew. Request `GET /api/auth/users` without a token (401), then with an Employee token (403).

## Related

[ADR 0020 — Managers as a relationship and a System role](0020-managers-as-a-relationship-and-a-system-role.md) · [ADR 0021 — Deferred security work and development secrets](0021-deferred-security-work-and-development-secrets.md) · [security](../architecture/security.md)
