# Roadmap

ALMS is a local training implementation. The following gaps affect policy, security, operations and verification. The list records outstanding work without promising a delivery date.

| Area | Current limit and remaining work |
| --- | --- |
| Holidays | Working days count Monday through Friday. Add a public holiday calendar and test ranges that cross holidays |
| Credit recovery | The job runs at startup and around 00:01 UTC for the current month. Automate back-fill for missed months. Admin or System can already run an explicit year and month manually |
| Sessions | Add refresh and revocation, move from shared HS256 to RS256 and design HttpOnly cookie handling with CSRF protection |
| Integration | Calls are synchronous. If services adopt events, define delivery, retry and duplicate handling |
| CI | Automate build, tests and integration checks currently run by developers |
| Azure | Plan deployment, secret storage, networking and migration operations. Compose covers local use |
| Attendance browser checks | Exercise create, edit, delete, approvals and project reports with employee, manager and Admin logins |

See [How It Was Built](How-It-Was-Built.md) for the checks already recorded.
