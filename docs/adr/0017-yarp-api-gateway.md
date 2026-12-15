# 0017. YARP API gateway

YARP routes external API requests by prefix and preserves the full path.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-19
- Deciders: project owner; lead agent (Claude Opus 5.5)

## Context

The frontend needs one API address. Services listen on five localhost ports in the devcontainer and use container DNS names in Compose.

## Options considered

### Option A: Call each host from Angular

Configure five browser destinations.

- Pros: Removes a proxy hop.
- Cons: Exposes deployment details and complicates cross-origin access.

### Option B: Configure YARP

Map each prefix to a named destination cluster.

- Pros: Addresses can change without rebuilding Angular.
- Cons: A gateway outage affects all external API calls.

## Decision

Load `ReverseProxy` from configuration. Match `/api/<prefix>/{**catch-all}` without stripping the prefix. Each controller therefore handles the same URL path for direct and proxied calls.

## Consequences

- Positive: Only deployment configuration needs to know service addresses.
- Negative / trade-offs: New prefixes need matching routes and explicit decisions about anonymous access.

## Implementation

[Program.cs](../../src/Gateway/Alms.Gateway/Program.cs) loads [routes and clusters](../../src/Gateway/Alms.Gateway/appsettings.json). Local destinations use ports 5101–5105. [Compose](../../docker-compose.yml) overrides them with addresses such as `http://projects-api:8080/`.

Run `curl -i http://localhost:5050/api/projects/health` and then request `/api/projects` without credentials. The health path is anonymous. The collection should return 401.

## Related

[ADR 0018 — Synchronous REST between services](0018-synchronous-rest-between-services.md) · [ADR 0019 — JWT role-based access control with defence in depth](0019-jwt-role-based-access-control-with-defence-in-depth.md) · [request flow](../architecture/request-flow.md)
