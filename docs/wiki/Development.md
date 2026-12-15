# Development

Start a branch for one feature and work inside the [devcontainer](Getting-Started.md). Keep the API contract, domain rule and UI change together so a reviewer can trace a request from the form to storage.

## Add a feature

1. Identify the owning service. Agree on the request, response, allowed callers and failure behavior before changing another service.
2. Add the rule in Domain, the DTO and operation in Application, and persistence or HTTP adapters in Infrastructure. Expose the operation in Api. Check authorization at the service even when Angular hides the control.
3. Add the Angular screen, navigation and route under `frontend/src/app/features/`. Update the [API](API.md) and role guide when the contract changes.

## Change a schema

Add a migration to the owning Infrastructure project. For example, after changing the Attendance model, run this from the repository root in the devcontainer.

```bash
dotnet ef migrations add AddAttendanceNote \
  --project src/Services/Attendance/Alms.Attendance.Infrastructure \
  --startup-project src/Services/Attendance/Alms.Attendance.Api \
  --output-dir Data/Migrations
```

Choose a name describing the actual change. Inspect the generated operations and snapshot before startup applies them. Preserve applied migrations and check an upgrade with existing rows.

## Verify the change

```bash
dotnet test Alms.slnx
(cd frontend && npm test -- --watch=false)
```

Run `./scripts/dev.sh`. Exercise a successful request, invalid input, a missing token and an unauthorized caller through port 5050. Check the visible result in Angular. Record what you tested before review.

[Workflow](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/guides/development-workflow.md) · [Migrations](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/guides/database-and-migrations.md) · [Testing](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/guides/testing.md) · [Feature guide](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/guides/adding-a-feature.md) · [Project structure](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/reference/project-structure.md)
