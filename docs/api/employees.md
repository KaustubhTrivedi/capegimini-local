# Employees API

[EmployeesController](../../src/Services/Employees/Alms.Employees.Api/Controllers/EmployeesController.cs) exposes the directory and direct reporting relationships. The employee ID links a person to assignments, attendance, leave and an optional [login](identity.md).

| Method | Path | Access | Result | Other errors |
|---|---|---|---|---|
| GET | `/api/employees` | Signed in | 200 Employee[] for the directory | — |
| GET | `/api/employees/me` | Signed in | 200 Employee from the token | 404 missing link or employee |
| GET | `/api/employees/{id}` | Signed in | 200 Employee by ID | 404 absent |
| GET | `/api/employees/{id}/reports` | Self, Admin or System | 200 Employee[] whose managerId equals id | 403 another person's ID without privilege |
| POST | `/api/employees` | Admin | 201 Employee with generated ID | 400 invalid fields, unknown manager or duplicate |
| PUT | `/api/employees/{id}` | Admin | 200 Employee after replacement | 400 invalid fields, self, unknown manager or duplicate, 404 absent |
| DELETE | `/api/employees/{id}` | Admin | 204 removes one directory row | 404 absent |

Signed in includes System. [Common errors](errors.md) include 401 without a valid token and 403 for non-Admin writes. IDs are GUIDs. GET and DELETE take no body or query. Reports are a filter, so an unmatched ID returns `[]` without checking whether the manager exists. The Manager role alone grants no extra access.

## Employee

```json
{
  "id":"019b0000-0000-7000-8000-000000000001",
  "employeeCode":"E01","firstName":"Sam","lastName":"Lee",
  "email":"sam@example.org","grade":"G2","managerId":null
}
```

Lists contain objects like this. For POST and PUT send the same object without `id`. [Employee](../../src/Services/Employees/Alms.Employees.Domain/Entities/Employee.cs) trims all five required strings and rejects blanks.

| Field | Maximum characters | Rule |
|---|---:|---|
| employeeCode | 20 | Unique |
| firstName, lastName | 100 each | Both required |
| email | 256 | Unique, no format check |
| grade | 10 | Free text. Choose G1–G5 for default [leave credit](leaves.md). |

`managerId` is an optional GUID. It must identify another existing employee. Omit it or use null to clear the manager. The check does not walk the reporting chain. Deletion does not coordinate other services. Remove assignments and the linked login separately and check reports for stale links.
