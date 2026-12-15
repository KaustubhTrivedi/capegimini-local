# Service communication

Attendance and Leaves use typed HTTP clients to read data owned by other services. These calls
bypass YARP. Each receiving API still authenticates the request. Synchronous reads keep the
rules close to the owning service, but add latency and provide no transaction across databases.

```mermaid
flowchart LR
    A[Attendance] -->|Assignments| P[Projects]
    A -->|Leave check| L[Leaves]
    A -->|Direct reports| E[Employees]
    L -->|Employee, reports or directory| E
    J[Monthly job inside Leaves] -->|System token| E
```

## Which lookup runs?

| Caller | GET path | Use |
| --- | --- | --- |
| Attendance | `/api/projects/assignments?employeeId={id}` | Compare project codes ignoring case on create and update. Stop if none matches. |
| Attendance | `/api/leaves/check?employeeId={id}&date=yyyy-MM-dd` | A Pending or Approved request covering the date prevents auto-approval. |
| Attendance | `/api/employees/{id}/reports` | Scope non-admin reviews, other employees' entries, pending lists and project reports. |
| Leaves | `/api/employees/{id}` | Check a request owner's manager or look up a summary target. The client maps 404 to null. |
| Leaves | `/api/employees/{id}/reports` | Find a reviewer's team and names for the pending list. |
| Leaves | `/api/employees` | Populate names for a nonempty admin queue or enumerate employees for monthly credits. |

See the [Attendance clients](../../src/Services/Attendance/Alms.Attendance.Infrastructure/Clients)
and [Leaves client](../../src/Services/Leaves/Alms.Leaves.Infrastructure/Clients/EmployeesClient.cs).
Attendance also implements a single-employee lookup but its application service uses the reports list.

## Credentials and destinations

[AddServiceClient](../../src/BuildingBlocks/Alms.ServiceDefaults/Http/ServiceClientExtensions.cs)
reads an absolute `Services:<Name>` URL and ensures a trailing slash. Clients use relative paths.
For instance, Attendance resolves `Services:Projects` to `http://localhost:5103` in the workspace
or `http://projects-api:8080` via `Services__Projects` in Compose. Changing a YARP cluster
alone leaves these calls untouched. Use only trusted destinations because they receive credentials.

The [authorization handler](../../src/BuildingBlocks/Alms.ServiceDefaults/Http/ServiceAuthorizationHandler.cs)
uses the first applicable rule.

1. Preserve an explicit outgoing Authorization header.
2. With an HTTP context, copy the incoming header if it parses. A missing or malformed header
   leaves the call unauthenticated.
3. Without an HTTP context, obtain a bearer token from [SystemTokenProvider](../../src/BuildingBlocks/Alms.ServiceDefaults/Http/SystemTokenProvider.cs).
   The singleton caches it under a lock for up to five minutes and renews on use with less than
   one minute left. Its subject is `system:<application name>`, its role is `System` and it has
   no employee ID.

For example, the scheduled credit run calls Employees as System. A manual run through the
credits controller forwards the administrator's token. Moving work outside the request context
can change its identity, so check the intended permissions before queuing it.

## Failure handling

The standard HTTP resilience handler supplies timeouts, retries and a circuit breaker.
Retries are disabled for unsafe methods. The outcome after those controls depends on the caller.

- [AutoApprovalPolicy](../../src/Services/Attendance/Alms.Attendance.Application/Services/AutoApprovalPolicy.cs)
  catches lookup exceptions unless cancellation was requested. Clients log failures. The save
  can proceed as Pending, and recovery alone does not reprocess the entry.
- Team and review lookups have no such fallback. An unhandled HTTP failure, including a downstream
  non-success converted to `HttpRequestException`, or a Polly rejection becomes
  [503](request-flow.md#error-mapping). An empty reports list is a valid result.
- [MonthlyCreditJob](../../src/Services/Leaves/Alms.Leaves.Infrastructure/Jobs/MonthlyCreditJob.cs)
  runs at startup, then targets 00:01 UTC daily. After a failed run it waits one minute.
  Each run targets the current UTC month. The [ledger](data-model.md) prevents double credit.

If saves succeed but unexpectedly stay Pending, check `docker compose logs attendance-api`.
Compare the two lookup responses with the same employee token through port 5050. If those
succeed, check the direct service URLs and Attendance container logs before changing the rule.

## Monthly leave credit

The [worker](../../src/Services/Leaves/Alms.Leaves.Infrastructure/Jobs/MonthlyCreditJob.cs) runs at startup and schedules its next successful cycle for about 00:01 UTC each day. The ledger makes these daily checks produce at most one credit per employee per month.

```mermaid
sequenceDiagram
    participant J as MonthlyCreditJob
    participant S as LeaveCreditService
    participant E as Employees
    participant D as alms_leaves
    J->>S: Run for current UTC year and month
    S->>E: GET /api/employees with System token
    alt Directory unavailable after HTTP retries
        E-->>S: Lookup failed
        S-->>J: Run failed
        Note over J: Log and retry after one minute
    else Directory available
        E-->>S: Employee IDs and grades
        loop Each employee with a configured rate
            S->>D: Check employee, year and month
            alt Already credited
                D-->>S: Existing credit
            else New credit
                S->>D: Save balance and ledger entry together
            end
        end
        S-->>J: Counts and skipped employees
    end
```

The [credit service](../../src/Services/Leaves/Alms.Leaves.Application/Services/LeaveCreditService.cs) allows up to three attempts when a balance changes concurrently. A skipped employee appears in the run result. A failed run triggers the worker’s one-minute retry. After an outage spanning a full month, use the [credit API](../api/leaves.md) with the missed year and month. Check the current grade first because the service has no historical grade snapshot.
