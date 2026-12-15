# Attendance and Leave Management System

ALMS implements the Capgemini “.NET Core Azure Sprint-1” training case study. Employees record project hours and request leave. Managers review their team's work. Administrators maintain records and can review across teams.

```mermaid
flowchart LR
  A[Angular 22] --> N[nginx]
  N --> G[YARP gateway]
  G --> S[Five ASP.NET Core 10 APIs]
  S --> D[Five databases on SQL Server 2022]
```

Docker Compose runs the stack. EF Core creates each schema from migrations. JWTs identify the caller, and the reporting line determines whose requests they can review.

## Where to start

- **Developer** — [Run the stack](Getting-Started.md), follow an [API request](Architecture.md), then [make a change](Development.md).
- **Trainer or reviewer** — Read [how the team built ALMS](How-It-Was-Built.md), compare the [design decisions](Design-Decisions.md) with the [security rules](Security.md) and check the [remaining work](Roadmap.md).
- **End user** — Follow the [role guide](User-Guide.md). If a request stays pending, check [Troubleshooting](Troubleshooting.md).

See the [repository documentation index](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/README.md) for detailed guides and reference material.

## All pages

- [Getting Started](Getting-Started.md)
- [User Guide](User-Guide.md)
- [Troubleshooting](Troubleshooting.md)
- [Glossary](Glossary.md)

**System**

- [Architecture](Architecture.md)
- [Services](Services.md)
- [API](API.md)
- [Data Model](Data-Model.md)
- [Security](Security.md)

**Engineering**

- [Development](Development.md)
- [Verification](Verification.md)
- [Design Decisions](Design-Decisions.md)
- [How It Was Built](How-It-Was-Built.md)
- [Roadmap](Roadmap.md)
