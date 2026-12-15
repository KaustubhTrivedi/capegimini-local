# Glossary

These terms describe who can act, how leave and attendance change, and how the application runs.

| Term | Meaning |
| --- | --- |
| Admin | Login role that maintains records and reviews across teams, subject to the self-review rule |
| Manager | Employee with direct reports. The reporting line grants review access |
| Report | A direct report is an employee whose `ManagerId` points to the manager. A project or leave report is a summary of records |
| Grade | Employee band used for monthly leave credit. G1 through G5 default to 1, 1.25, 1.5, 1.75 and 2 days respectively |
| Credit | Monthly addition to leave balance, recorded once per employee and month |
| Requestable days | Available balance less days reserved by pending requests |
| Auto-approval | Attendance approval on save when assignment matches and the leave check is clear |
| Gateway | YARP reverse proxy that checks access and routes API calls |
| JWT | Signed token carrying the login identity, role and optional employee ID |
| System token | Five-minute JWT used for service calls outside a user request |
| ProblemDetails | Structured HTTP error body with fields such as status, title and detail |
| DTO | Data transfer object that defines what crosses an API boundary |
| Migration | Versioned EF Core change to one service's database |
| Devcontainer | Containerized VS Code workspace with the SDK, Node and development tools |
| ADR | Architecture decision record explaining a choice and its consequences |
