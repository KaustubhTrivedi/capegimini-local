# Data model

One SQL Server 2022 instance hosts five databases. Each service owns its schema and migrations. An employee ID in another database refers to an Employees record through an application contract.

| Database | Main tables | Integrity rule |
| --- | --- | --- |
| `alms_identity` | `UserAccounts` | Unique username and at most one account per linked employee |
| `alms_employees` | `Employees` | Unique employee code and email. `ManagerId` identifies another employee |
| `alms_projects` | `Projects`, `Assignments` | Unique project code and one assignment per project and employee pair |
| `alms_attendance` | `AttendanceEntries` | Unique employee, project code and date combination |
| `alms_leaves` | `LeaveRequests`, `LeaveBalances`, `LeaveCredits` | One balance per employee and one credit per employee, year and month |

## Why balances and credits are separate

The balance answers how many days are available. The ledger records which monthly grants have already been applied. Saving both together lets the job retry without crediting the same month twice. Pending requests reduce requestable days. Approval deducts from the balance. Cancellation keeps the request history.

See the [full data model](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/architecture/data-model.md) and [migration guide](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/guides/database-and-migrations.md).
