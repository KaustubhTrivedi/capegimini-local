# Architecture decision records

The [decision log](../decision-log.md) follows the build in chronological order. Each record below explains a choice, its alternatives and the cost of keeping it. The last column refers to D-numbers in the log. Record 0001 describes the documentation process itself.

| Record | Decision | Log IDs |
| --- | --- | --- |
| [0001](0001-record-architecture-decisions.md) | Record architecture decisions | — |
| [0002](0002-docker-only-development.md) | Docker-only development | 01 |
| [0003](0003-net-10-lts-and-angular-22.md) | .NET 10 LTS and Angular 22 | 02–03 |
| [0004](0004-sql-server-2022-in-a-container.md) | SQL Server 2022 in a container | 04 |
| [0005](0005-database-per-service-on-one-sql-server-instance.md) | Database per service on one SQL Server instance | 05 |
| [0006](0006-ef-core-code-first-with-migrations-at-startup.md) | EF Core code-first with migrations at startup | 06 |
| [0007](0007-central-package-management-and-version-pinning.md) | Central package management and version pinning | 07 |
| [0008](0008-one-dockerfile-for-all-net-services.md) | One Dockerfile for all .NET services | 08 |
| [0009](0009-host-ports-and-the-macos-airplay-conflict.md) | Host ports and the macOS AirPlay conflict | 09 |
| [0010](0010-nginx-serves-the-spa-and-proxies-the-api.md) | nginx serves the SPA and proxies the API | 10 |
| [0011](0011-devcontainer-layered-on-docker-compose.md) | Devcontainer layered on Docker Compose | 11 |
| [0012](0012-openapi-scalar-and-health-endpoints.md) | OpenAPI, Scalar and health endpoints | 12–13 |
| [0013](0013-building-with-parallel-ai-agents.md) | Building with parallel AI agents | 40–41 |
| [0014](0014-five-microservices-aligned-to-the-case-study-modules.md) | Five microservices aligned to the case-study modules | 14 |
| [0015](0015-clean-architecture-with-mvc-folder-names.md) | Clean architecture with MVC folder names | 15–16, 18 |
| [0016](0016-shared-building-blocks.md) | Shared building blocks | 17 |
| [0017](0017-yarp-api-gateway.md) | YARP API gateway | 19 |
| [0018](0018-synchronous-rest-between-services.md) | Synchronous REST between services | 20 |
| [0019](0019-jwt-role-based-access-control-with-defence-in-depth.md) | JWT role-based access control with defence in depth | 21–22, 24 |
| [0020](0020-managers-as-a-relationship-and-a-system-role.md) | Managers as a relationship and a System role | 23 |
| [0021](0021-deferred-security-work-and-development-secrets.md) | Deferred security work and development secrets | 25–26 |
| [0022](0022-problemdetails-and-the-common-error-page.md) | ProblemDetails and the common error page | 27 |
| [0023](0023-creating-employees-and-logins-from-the-browser.md) | Creating employees and logins from the browser | 28–29 |
| [0024](0024-attendance-auto-approval.md) | Attendance auto-approval | 30–31, 34 |
| [0025](0025-leave-rules-and-monthly-credit.md) | Leave rules and monthly credit | 32–33 |
| [0026](0026-angular-frontend-structure.md) | Angular frontend structure | 35–37 |
| [0027](0027-testing-and-end-to-end-verification.md) | Testing and end-to-end verification | 38–39 |

## Adding a record

Use the next unused number and a short lowercase filename. Link the evidence and explain any uncertainty about the original rationale. If a choice changes, add a new record and mark the previous one superseded with a link to its replacement. Keep the existing numbers stable.

## Record status

| Status | Meaning |
| --- | --- |
| Proposed | Under discussion. |
| Accepted | The project adopted the decision. Check the consequences for deferred work. |
| Superseded by NNNN | A newer record replaces this decision. Follow the link to its replacement. |
| Deprecated | The decision no longer applies and has no replacement. |

## Template

```markdown
# NNNN. Decision title

- Status: Proposed
- Date: YYYY-MM-DD
- Decision log: relevant D-numbers or issue

## Context
What constraint or observed failure prompted the choice?

## Decision
What changed, where is it implemented and who is affected?

## Alternatives
Which options were considered and why were they set aside?

## Consequences
What becomes easier, what costs remain and when should we revisit this?

## Related
Link the implementation, tests, guides and related records.
```
