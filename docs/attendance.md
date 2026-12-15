# Attendance

Placeholder for the attendance module. Document its rules, endpoints and screens here, not in the
README.

## Where the code goes

| Layer | Location |
| --- | --- |
| Entities | `src/Services/Attendance/Alms.Attendance.Domain/Entities/` |
| DTOs, interfaces, services | `src/Services/Attendance/Alms.Attendance.Application/{DTOs,Interfaces,Services}/` |
| DbContext, configurations, migrations | `src/Services/Attendance/Alms.Attendance.Infrastructure/Data/` |
| Clients for other services | `src/Services/Attendance/Alms.Attendance.Infrastructure/Clients/` |
| Controllers | `src/Services/Attendance/Alms.Attendance.Api/Controllers/` |
| Angular pages | `frontend/src/app/features/attendance/` (`attendance.routes.ts`, `attendance.nav.ts`) |

See the README sections "Service-to-service calls" and "Frontend features" for the shared contracts.

## Business rules

_To be written._

## Endpoints

_To be written._
