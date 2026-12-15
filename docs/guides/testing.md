# Testing ALMS

Run these commands from the repository root in the [devcontainer](devcontainer.md)
after restore. The unit suites can run without starting the application stack.

```bash
dotnet test Alms.slnx
(cd frontend && npm test -- --watch=false)
(cd frontend && npm run build)
```

For a smaller change, narrow the run while developing.

```bash
dotnet test tests/Alms.Attendance.Tests --filter 'FullyQualifiedName~AutoApprovalPolicyTests'
dotnet test tests/Alms.Leaves.Tests
dotnet test tests/Alms.ServiceDefaults.Tests
(cd frontend && npm test -- --watch=false --include='src/app/features/leaves/*.spec.ts')
```

## What each suite proves

| Suite | Coverage and limits |
| --- | --- |
| [Attendance](../../tests/Alms.Attendance.Tests/) | Entity validation, review transitions, service rules and automatic approval with fake dependencies. Real REST calls and SQL constraints need a separate check. |
| [Leaves](../../tests/Alms.Leaves.Tests/) | Working days, request state, balance, credit and service logic. LeavesApiTests exercises controllers, authorization and errors on TestServer with in-memory repositories. |
| [ServiceDefaults](../../tests/Alms.ServiceDefaults.Tests/) | Client addresses, forwarding caller tokens, background System tokens and downstream failure mapping to 503. |
| [Angular](../../frontend/src/app/) | Vitest specs for auth, navigation, employee management, attendance and leave forms and clients. The production build also checks template compilation. |

There are no dedicated Identity, Employees or Projects test projects. Include
those services in gateway checks when changing shared contracts.

## Check the running stack

Use a disposable local stack and the accounts from the [tour](getting-started.md).
Start with these read-only probes. The first should return 200 and the second 401.

```bash
base=http://localhost:5050
curl -i "$base/api/attendance/health"
curl -i "$base/api/attendance/mine"
```

For the following checks, use a linked Employee login with no reports. The
example reads credentials interactively in Bash and requires jq.

```bash
read -r -p 'Username: ' login
read -r -s -p 'Password: ' password
echo
token=$(printf '%s' "$password" | jq -Rs --arg u "$login" '{userName:$u,password:.}' |
  curl -fsS -H 'Content-Type: application/json' --data-binary @- "$base/api/auth/login" |
  jq -er .accessToken)
unset password
curl -i -H "Authorization: Bearer $token" "$base/api/attendance/mine"
curl -i -H "Authorization: Bearer $token" "$base/api/auth/users"
curl -i -H "Authorization: Bearer $token" "$base/api/attendance/mine?from=2026-03-02&to=2026-03-01"
unset token
```

Expect 200 with only the caller's rows, 403 for account administration and
400 for the reversed range. Inspect [ProblemDetails](../api/errors.md) and
avoid sharing tokens or employee data in logs.

## Cross-service regression scenario

1. Complete the tour. Run the [Admin credit operation](../user-guide/admin.md)
   twice in the same month. Check E01 receives a single G1 day and the second
   run counts that employee as already credited.
2. As E01 request a single unused weekday. Available stays at 1 and requestable
   falls to 0. Log DEMO hours on that date. Expect Pending despite the assignment.
3. As M01 approve the leave. Check E01's available days fall to 0 and the
   leave report shows one day. The attendance still needs review. Reject it
   with a reason and check the employee can see the comment.
4. Sign in as an unrelated employee and verify the team screens are unavailable.
   Check the same restriction through the API. A pending list can return an
   empty array, while reviewing someone else's entry should return 403.
5. For schema changes, [verify the upgrade](database-and-migrations.md) with
   pre-existing rows and confirm the same results after restarting.

Record the revision, data setup, commands, observed statuses and any skipped
checks. Distinguish automated tests, live gateway requests and screen checks.
