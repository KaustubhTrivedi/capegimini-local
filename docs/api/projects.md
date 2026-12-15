# Projects API

[Projects and assignments](../../src/Services/Projects/Alms.Projects.Api/Controllers/) associate employees with projects by GUID. Assignment responses include the current project code because [Attendance](attendance.md) compares that code when deciding whether to approve an entry.

| Method | Path | Access | Result | Other errors |
|---|---|---|---|---|
| GET | `/api/projects` | Signed in | 200 Project[] listing projects | — |
| GET | `/api/projects/{id}` | Signed in | 200 Project by ID | 404 absent |
| POST | `/api/projects` | Admin | 201 Project with generated ID | 400 invalid fields or duplicate code |
| PUT | `/api/projects/{id}` | Admin | 200 Project after replacement | 400 invalid fields or duplicate code, 404 absent |
| DELETE | `/api/projects/{id}` | Admin | 204 removes project and assignments | 404 absent |
| GET | `/api/projects/assignments?employeeId={employeeId}` | Signed in | 200 Assignment[] for employee | 400 malformed GUID |
| GET | `/api/projects/{id}/assignments` | Signed in | 200 Assignment[] for project | 404 project absent |
| POST | `/api/projects/{id}/assignments` | Admin | 201 Assignment linking one employee | 400 empty employee ID or duplicate pair, 404 project absent |
| DELETE | `/api/projects/{id}/assignments/{employeeId}` | Admin | 204 removes assignment | 404 pair absent |

Signed in includes System. [Shared errors](errors.md) include 401 without a valid token and 403 for non-Admin writes. All IDs are GUIDs. GET and DELETE take no body. Only the employee filter uses a query.

## Project

Live Project response, also the item shape for lists.

```json
{"id":"01a27ab7-b69a-7cfc-a398-16e428a7626f","code":"P1797355189","name":"Project 1797355189","startDate":"2026-12-01"}
```

For POST and PUT omit `id`. Send nonblank strings `code` (unique, up to 20 characters) and `name` (up to 200), both trimmed. Send `startDate` as `yyyy-MM-dd`. [Project](../../src/Services/Projects/Alms.Projects.Domain/Entities/Project.cs) imposes no date range and omission leaves the .NET default `0001-01-01`.

## Assignment

POST `{"employeeId":"019b0000-0000-7000-8000-000000000001"}`. The pair is the key. [AssignmentService](../../src/Services/Projects/Alms.Projects.Application/Services/AssignmentService.cs) checks for a nonzero employee ID and an existing project. It does not consult Employees, so verify the employee first. The employee filter returns an empty array for no matches. Omitting the filter binds the zero GUID.

```json
{"projectId":"01a27ab7-b69a-7cfc-a398-16e428a7626f","projectCode":"P1797355189","projectName":"Project 1797355189","employeeId":"019b0000-0000-7000-8000-000000000001"}
```

Both list operations return arrays of this object. Removing a project also removes its assignments in Projects. Historical attendance stores a code separately.
