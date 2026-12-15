# 0013. Building with parallel AI agents

- Status: Accepted
- Date: 2026-12-15
- Decision log: [D-40 and D-41](../decision-log.md)

## Context

Attendance needs a leave lookup to decide whether to approve an entry. Both modules also depend on shared authentication, employee identity, reporting lines and Angular navigation. Changing those foundations while developing both features would force every contributor to reconcile the same file moves.

## Decision

Merge the common MVC structure and client support first. Give each module a separate branch, worktree, service directory, test project and Angular feature folder. Isolate Docker project names and ports for concurrent runs. Agree on the [leave check](../api/leaves.md) before either side implements it.

The caller supplies employeeId and date and reads hasLeave. A positive result or an unavailable check leaves attendance pending. A negative result permits approval only if Projects also confirms the assignment. This allowed the Attendance branch to test with a stand-in while the Leaves branch built the real endpoint.

```mermaid
flowchart LR
  skel["Skeleton<br/>lead agent"] --> login["feat/login-admin<br/>GPT-6.3 Astra"]
  login --> found["refactor/mvc-foundation<br/>Claude Opus 5.5"]
  found --> att["feat/attendance<br/>worktree, Claude Opus 5.5"]
  found --> lv["feat/leaves<br/>worktree, Claude Opus 5.5"]
  att --> merge["merge into main<br/>lead agent: fix, re-test"]
  lv --> merge
  merge --> e2e["26-step end-to-end check"]
```

## Alternatives

Sequential implementation would eliminate overlap but leave one independent module waiting. A shared checkout would let one build silently depend on another agent's uncommitted edits. Separate worktrees isolate files, though Docker ports and memory still belong to the same host.

## Consequences

The combined gateway run verified the real leave lookup after the two branches merged. The separate suites could only verify each side of the contract.

## Integration issues

| Symptom | Cause and resolution |
| --- | --- |
| Missing NuGet packages during parallel image builds | Six builds wrote to one cache. [ADR 0008](0008-one-dockerfile-for-all-net-services.md) explains why the cache mount uses `sharing=locked`. |
| Assignment listing returned HTTP 500 | EF Core could not translate ordering after projection. Commit `694c7d9` moved the ordering before the DTO projection. |
| Leave timestamps lost the UTC suffix | SQL Server datetime2 does not preserve DateTimeKind. Commit `a741a19` restores UTC when reading timestamps. |
| Both modules added 403 handling | Commit `e2056f0` consolidated the two exceptions and filters into one shared exception and the common handler. |
| Navigation tests expected placeholder pages | The modules replaced the placeholder routes. Commit `e2056f0` removed the obsolete assertion. |
| Both branches edited the solution file | The merge retained both test projects in [Alms.slnx](../../Alms.slnx). |

For future slices, record the contract, identify shared files and reserve a combined test before release. See [verification](0027-testing-and-end-to-end-verification.md) and the [development workflow](../guides/development-workflow.md).
