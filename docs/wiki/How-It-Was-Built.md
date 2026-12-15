# How it was built

The Capgemini Sprint-1 brief asked for employees, administration, projects, attendance, leave and login with a common error page. The owner added microservices, clean architecture, YARP, code-first EF Core and a Docker workflow that needed no host .NET SDK.

## From brief to working slices

1. **Platform (D-01 to D-13).** The team put Angular and .NET builds in containers, shared a SQL Server instance and gave each service its own database. Health checks and migrations made a fresh checkout runnable.
2. **Boundaries (D-14 to D-27).** Login became Identity. Administration became protected operations across services. The team chose typed HTTP calls, JWT checks at both layers and ProblemDetails for consistent errors.
3. **Login and administration (D-28 to D-30).** The browser created employees and logins in separate calls. That kept the services independent but left a partial success to handle. Projects supplied assignments by employee.
4. **Shared foundation and workflows (D-31 to D-37).** The MVC restructure standardized controllers, DTOs and shared infrastructure. Before parallel work began, the team agreed that `/api/leaves/check` would return `hasLeave`. Attendance could implement approval while Leaves implemented requests and monthly credit.

## Who did what

The [decision log](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/decision-log.md) records the process in D-38 through D-41. Claude Opus 5.5 led setup, review, merges and integration testing. GPT-6.3 Astra handled login and admin screens on `feat/login-admin`. Claude Opus 5.5 handled `refactor/mvc-foundation`. Two Claude Opus 5.5 agents then worked in separate worktrees on `feat/attendance` and `feat/leaves`, each owning its folders. The lead reviewed and rechecked each slice before merging to `main`. Pushes waited for the owner to see the result.

## Evidence and limits

The log reports gateway checks and a 26-step integrated scenario covering permissions, reports, automatic approval, repeat credit runs and leave deductions. It records browser checks for Leaves only. Attendance still needs a browser pass. See [Design Decisions](Design-Decisions.md) for the rationale and [Roadmap](Roadmap.md) for the gaps.
