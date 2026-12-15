# Services

Each API has four projects. Api controllers handle HTTP, Application coordinates operations and maps DTOs, Domain entities enforce rules, and Infrastructure supplies EF Core and HTTP clients. The ports below are for devcontainer development.

## Identity · 5101

`/api/auth/login` verifies a password and issues a token. `/api/auth/users` manages accounts with an optional employee ID. Identity stores password hashes. The admin screen calls Employees separately to create the person.

## Employees · 5102

`/api/employees` stores codes, names, email, grades and manager IDs. `/me` uses the token's employee ID. `/{id}/reports` lists direct reports. Both lookups use the local directory.

## Projects · 5103

`/api/projects` stores projects and employee assignments. `/assignments?employeeId=…` returns the project codes Attendance needs. The assignment table holds the external employee ID locally.

## Attendance · 5104

`/api/attendance` stores hours and review outcomes. It calls Projects and Leaves on save and Employees for team scope. `/projects/{projectCode}` groups entries for day, week or month reports.

## Leaves · 5105

`/api/leaves` stores leave requests, balances and a monthly credit ledger. It calls Employees for reporting lines and grades. `/check` answers Attendance with a boolean so the caller needs no leave reason.

See the [service inventory](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/architecture/services.md), [Attendance rules](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/attendance.md), [Leaves rules](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/leaves.md) and [API index](API.md).
