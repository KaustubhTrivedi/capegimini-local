# API errors

Check the HTTP status first. Services normally return `application/problem+json`. Authentication challenges, authorization middleware, gateway failures and health checks can return empty or plain-text bodies, so clients need a fallback.

## ProblemDetails

A live `GET /api/employees/me` with the unlinked seed account returned this object. `type` identifies the HTTP problem category, `title` summarizes it, `status` repeats the HTTP code and `detail` explains this occurrence. Keep `traceId` for log correlation.

```json
{
  "type":"https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title":"Not found",
  "status":404,
  "detail":"Your login is not linked to an employee.",
  "traceId":"00-a70b3b3aaa9989a9fcc3620be32ea1c0-7680c480afc11694-00"
}
```

[GlobalExceptionHandler](../../src/BuildingBlocks/Alms.ServiceDefaults/GlobalExceptionHandler.cs) maps exceptions as follows. MVC binding, explicit controller responses and bearer middleware can produce statuses independently.

| Exception | HTTP | Title and detail source |
|---|---:|---|
| `DomainException` | 400 | Invalid request, exception message |
| EF `DbUpdateException` wrapping `Microsoft.Data.SqlClient.SqlException` 2601 or 2627 | 400 | Duplicate entry, generic uniqueness message |
| `ForbiddenException` | 403 | Forbidden, exception message |
| `NotFoundException` | 404 | Not found, exception message |
| `HttpRequestException` or `Polly.ExecutionRejectedException` | 503 | Service unavailable, fixed retry message |
| Any other unhandled exception | 500 | Something went wrong, generic message |

The handler logs exceptions for 5xx. A failed automatic attendance check is caught earlier and saves a Pending entry. A failed permission lookup can still produce 503.

## Examples

These gateway captures omit `type` and `traceId` for brevity. The 503 example below is derived separately.

**400 validation.** `GET /api/leaves/check` without either query value produced field errors instead of `detail`.

```json
{"title":"One or more validation errors occurred.","status":400,"errors":{
  "date":["A value for the 'date' parameter or property was not provided."],
  "employeeId":["A value for the 'employeeId' parameter or property was not provided."]
}}
```

**400 domain.** POST to `/api/projects` with a whitespace-only code.

```json
{"title":"Invalid request","status":400,"detail":"Code is required."}
```

**400 duplicate.** POST to the same route with an existing project code.

```json
{"title":"Duplicate entry","status":400,"detail":"That code, email, username or assignment is already in use."}
```

**401.** Incorrect credentials on `POST /api/auth/login` returned the object below. Without a token, `GET /api/projects` returned an empty 401 instead.

```json
{"title":"Unauthorized","status":401,"detail":"The username or password is incorrect."}
```

**403.** An Employee without reports requested `GET /api/attendance/projects/ALPHA`. The same account received an empty 403 from the Admin-only `GET /api/auth/users`.

```json
{"title":"Forbidden","status":403,"detail":"Only managers and administrators can view project attendance."}
```

**500.** `GET /api/attendance/projects/ALPHA?period=month&date=9999-12-01` exceeded the date range when calculating the next month. The service withheld internal exception details.

```json
{"title":"Something went wrong","status":500,"detail":"An unexpected error occurred. Please try again later."}
```

**503.** This example comes from the handler and its [TestServer cases](../../tests/Alms.ServiceDefaults.Tests/GlobalExceptionHandlerTests.cs) for connection failure and an open circuit. The live dependencies were healthy.

```json
{"title":"Service unavailable","status":503,"detail":"A dependent service is unavailable. Please try again later."}
```

## Angular behavior

| Status | What the user sees |
|---|---|
| 400, 403, 404 | The calling component handles the error inline. The shared helper prefers `detail`, then `title`, then a generic failure. It does not expand the validation dictionary. |
| 401 | [Auth interceptor](../../frontend/src/app/core/auth.ts) removes `alms.session` from local storage, clears the in-memory session and navigates to `/login` if the request token still matches the session. Login itself bypasses this interceptor so bad credentials stay on the form. |
| 500, 503, other 5xx or network status 0 | [Error interceptor](../../frontend/src/app/core/error.interceptor.ts) navigates to `/error` with `detail` or “We could not reach the server. Please try again in a moment.” |

Both interceptors rethrow errors. The status screen and manager lookup use `X-Skip-Error-Page`. The error interceptor removes this header before sending and skips navigation so those callers can handle outages locally.
