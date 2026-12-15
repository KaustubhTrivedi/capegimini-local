# Security

Identity verifies passwords with ASP.NET Core PasswordHasher and issues an eight-hour HS256 JWT. YARP checks protected routes and each API validates the token again because internal calls bypass YARP. Login and health checks allow anonymous access.

| Action | Employee | Direct manager | Admin | System job |
| --- | --- | --- | --- | --- |
| Read directory, projects and assignments | Yes | Yes | Yes | Yes |
| Manage accounts, employees and projects | No | No | Yes | No |
| Submit hours or leave | Self | Self | Self if linked | No |
| Review pending items | No | Direct reports | Any other employee | No |
| Project attendance report | No | Direct reports | All | No |
| Leave summary | Self | Self and reports | All | No |
| Run monthly credit | No | No | Yes | Yes |

Personal actions require an `employeeId` claim. A `Manager` role label alone grants no team access. Employees checks `ManagerId`, so an Employee with reports can review them. Nobody can review their own submission. Any authenticated caller can query the leave check for an employee and date.

Background jobs use five-minute System tokens. The browser keeps the user token in `localStorage`. A stolen token can remain usable until expiry and role edits do not revoke issued tokens. The shared signing key also lets every holder mint tokens. Keep the published development defaults off exposed systems.

See [security details](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/architecture/security.md) and the [roadmap](Roadmap.md) for revocation, refresh, asymmetric signing and cookie storage.
