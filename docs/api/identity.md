# Identity API

[Identity controllers](../../src/Services/Identity/Alms.Identity.Api/Controllers/) issue bearer tokens and manage logins under `/api/auth`. A login can exist without an employee, so use the login ID for account operations and the employee ID for work records.

| Method | Path | Access | Result | Other errors |
|---|---|---|---|---|
| POST | `/api/auth/login` | Public | 200 Session for valid credentials | 400 malformed body, 401 unknown name, missing hash or wrong password |
| GET | `/api/auth/users` | Admin | 200 User[] listing logins | — |
| GET | `/api/auth/users/{id}` | Admin | 200 User by login ID | 404 absent |
| POST | `/api/auth/users` | Admin | 201 User with a new login ID | 400 invalid or duplicate fields |
| PUT | `/api/auth/users/{id}` | Admin | 200 User after replacement | 400 invalid or duplicate fields, 404 absent |
| DELETE | `/api/auth/users/{id}` | Admin | 204 removes login only | 404 absent |

[Shared statuses](errors.md) include 401 for a missing or invalid bearer token and 403 for non-Admins, including System, on all user operations. GET and DELETE need no body or query parameters.

## Session

Send `{"userName":"admin","password":"Admin_Pa55word"}` on a fresh development database. Both fields are strings. Identity trims the username and verifies the password against its stored hash. The live response below has the token redacted and expiry illustrated.

```json
{
  "accessToken": "[redacted]",
  "expiresAt": "2026-12-15T17:00:00Z",
  "user": {
    "id": "01a27aab-67fb-7e7e-b3f8-15b9fa6d78ad",
    "userName": "admin", "email": "admin@alms.local",
    "role": "Admin", "employeeId": null
  }
}
```

The nested object is also the User response for account operations. Lists wrap these objects in an array. The HS256 JWT lasts eight hours and carries `sub` (login ID), `name`, `role` and, if linked, `employeeId`. Token validation allows zero clock skew. Changes and deletion do not revoke issued tokens. Sign in again for new claims.

## Account writes

```json
{"userName":"sam","email":"sam@example.org","role":"Employee","password":"local-example-only","employeeId":"019b0000-0000-7000-8000-000000000001"}
```

[UserAccount](../../src/Services/Identity/Alms.Identity.Domain/Entities/UserAccount.cs) requires nonblank, trimmed, unique strings for `userName` (up to 100 characters, POST only) and `email` (256, no format check). `role` must be exactly `Admin`, `Manager` or `Employee`. POST requires a nonblank password string. PUT omits the immutable username and keeps the password if absent or null. A supplied password resets it. Responses never include the hash.

`employeeId` is an optional GUID, unique when set. Omitting it on PUT clears the link. Identity does not check Employees. The browser creates the [employee](employees.md) first, then the login. If the second call fails, retry it with the existing employee ID to avoid duplicate records.
