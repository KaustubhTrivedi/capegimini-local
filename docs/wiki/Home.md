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

- **Developer** — [Run the stack](Getting-Started), follow an [API request](Architecture), then [make a change](Development).
- **Trainer or reviewer** — Read [how the team built ALMS](How-It-Was-Built), compare the [design decisions](Design-Decisions) with the [security rules](Security) and check the [remaining work](Roadmap).
- **End user** — Follow the [role guide](User-Guide). If a request stays pending, check [Troubleshooting](Troubleshooting).

See the [repository documentation index](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/README.md) for detailed guides and reference material.
