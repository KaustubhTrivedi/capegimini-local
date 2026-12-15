# 0015. Clean architecture with MVC folder names

Each service uses four .NET projects with familiar MVC folder names. Angular supplies the views.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-15, D-16, D-18
- Deciders: project owner; lead agent (Claude Opus 5.5)

## Context

The owner wanted clean MVC organisation and easy-to-find DTOs. A file containing many contracts made individual request and response types hard to locate. Business rules also need to work outside a controller.

## Options considered

### Option A: Four projects with MVC folders

Use project references to separate the layers.

- Pros: Domain tests can run without EF or an HTTP host.
- Cons: Following one request means opening several projects.

### Option B: One Web API project per service

Use Controllers, Models, DTOs, Services, Repositories and Data folders.

- Pros: Fewer project files and registrations.
- Cons: Folders alone cannot stop a model from importing persistence code.

## Decision

The owner chose the four-project layout. Api references Application and Infrastructure for wiring. Infrastructure references Application, which references Domain. Application services map entities to DTO records, generally one per file, so controllers can return a stable contract.

## Consequences

- Positive: Private setters and domain methods protect state changes across callers.
- Negative / trade-offs: Developers must maintain mappings and separate contracts.

## Implementation

The [Leaves service](../../src/Services/Leaves/) shows the layout. Folder names vary with the adapters a service needs.

```text
Alms.Leaves.Domain/
  Entities/
Alms.Leaves.Application/
  DTOs/
  Interfaces/
  Services/
Alms.Leaves.Infrastructure/
  Data/
    Configurations/
    Migrations/
  Repositories/
  Clients/
  Jobs/
Alms.Leaves.Api/
  Controllers/
  Program.cs
```

Trace [LeaveRequestService](../../src/Services/Leaves/Alms.Leaves.Application/Services/LeaveRequestService.cs) into [LeaveRequest](../../src/Services/Leaves/Alms.Leaves.Domain/Entities/LeaveRequest.cs). EF uses a private constructor. Application code calls `Create` and review methods. Rejecting without a reason raises `DomainException`.

## Related

[ADR 0016 — Shared building blocks](0016-shared-building-blocks.md) · [project structure](../reference/project-structure.md)
