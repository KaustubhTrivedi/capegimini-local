# 0012. OpenAPI, Scalar and health endpoints

- Status: Accepted
- Date: 2026-12-15
- Decision log: [D-12 and D-13](../decision-log.md#platform-and-tooling)

## Context

Developers need a way to inspect each API contract. Operators need to distinguish a running gateway from a service that can reach its own database. These questions require different endpoints and different access.

## Decision

[Service defaults](../../src/BuildingBlocks/Alms.ServiceDefaults/ServiceDefaultsExtensions.cs) register OpenAPI and map both the JSON document and Scalar UI in Development. For example, open /scalar/v1 or /openapi/v1.json on the Employees API at port 5102 inside the workspace. YARP forwards business prefixes and does not aggregate these documents.

Every API maps /health for direct probes and /api/{prefix}/health for callers using YARP. Each Infrastructure project registers a database check against its own DbContext. The [gateway](../../src/Gateway/Alms.Gateway/Program.cs) maps its own /health separately. Probes can run before login.

## Alternatives

A gateway-only probe would stay green during a database outage. Requiring a login for probes would make troubleshooting Identity depend on a working Identity service. Publishing all five API ports merely to expose the schema would expand the local stack's external interface.

## Consequences

A successful gateway probe confirms only the gateway. Compare it with the relevant service probe before investigating business logic. A healthy service can still fail a downstream request, and the database check cannot prove the schema is current. Keep anonymous results terse because they are public.

See the [API index](../api/README.md) for all five paths and [troubleshooting](../guides/troubleshooting.md) for diagnostics.
