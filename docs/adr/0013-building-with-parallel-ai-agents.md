# 0013. Building with parallel AI agents

- Status: Accepted
- Date: 2026-12-15
- Decision log: [D-40 and D-41](../decision-log.md)

## Context

Attendance needs a leave lookup to decide whether to approve an entry. Both modules also depend on shared authentication, employee identity, reporting lines and Angular navigation. Changing those foundations while developing both features would force every contributor to reconcile the same file moves.

## Decision

Merge the common MVC structure and client support first. Give each module a separate branch, worktree, service directory, test project and Angular feature folder. Isolate Docker project names and ports for concurrent runs. Agree on the [leave check](../api/leaves.md) before either side implements it.

The caller supplies employeeId and date and reads hasLeave. A positive result or an unavailable check leaves attendance pending. A negative result permits approval only if Projects also confirms the assignment. This allowed the Attendance branch to test with a stand-in while the Leaves branch built the real endpoint.

## Alternatives

Sequential implementation would eliminate overlap but leave one independent module waiting. A shared checkout would let one build silently depend on another agent's uncommitted edits. Separate worktrees isolate files, though Docker ports and memory still belong to the same host.

## Consequences

The solution file required both test entries at merge time. Integration also exposed duplicate forbidden exceptions and an obsolete navigation test. The shared handler now maps a single exception type. A passing isolated suite could not establish that the real leave lookup worked, so the merged stack was exercised through YARP.

For future slices, record the contract, identify shared files and reserve a combined test before release. See [verification](0027-testing-and-end-to-end-verification.md) and the [development workflow](../guides/development-workflow.md).
