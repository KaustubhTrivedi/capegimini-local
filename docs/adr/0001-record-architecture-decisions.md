# 0001. Record architecture decisions

This ADR explains why ALMS keeps two records of its design choices: a short decision log
([`docs/decision-log.md`](../decision-log.md)) written while the system was being built, and the
Architecture Decision Records (ADRs) in this folder, which expand each log entry into context,
options, consequences and pointers to the code.

- Status: Accepted
- Date: 2026-12-15
- Decision log: none (this ADR sets up the record itself)
- Deciders: project owner; lead agent (Claude Opus 5.5)

## Context

ALMS was built in one day (2026-12-15) by the project owner and several AI coding agents working
in parallel (see [ADR 0013](0013-building-with-parallel-ai-agents.md)). Many choices were made in
conversation: which SQL Server version runs under Rosetta, why the gateway is on port 5050, why
there is one Dockerfile for six images. The code shows *what* was done. It does not show *why*,
or which alternatives were rejected.

Two groups of readers need the "why":

- A junior developer joining the project, who will otherwise undo a decision without knowing the
  problem it solved (for example, removing `sharing=locked` from the Dockerfile cache mount).
- A trainer reviewing the design against the Capgemini ".NET Core Azure Sprint-1" case study,
  who needs to see that the trade-offs were considered.

Agents also lose context between sessions. A written record is the only memory that every agent
and every human can read.

## Options considered

### Option A: no written record, rely on code comments and commit messages

- Pros: nothing extra to maintain.
- Cons: comments explain a line, not a system-wide choice. Commit messages are hard to find later
  and say nothing about rejected alternatives.

### Option B: a single decision log only

One Markdown file, one short numbered entry per decision (D-01 to D-41), written as decisions are
made.

- Pros: cheap to write during the work; one place to scan; numbering gives stable IDs.
- Cons: entries are a paragraph each. There is no room for the options, the downsides of the
  chosen option, or where to find the implementation.

### Option C: ADRs only

- Pros: the standard format (Michael Nygard, 2011) that reviewers recognise.
- Cons: too slow to write in the middle of building. Writing a full ADR for every small choice
  while agents are waiting would have stalled the work, so ADRs would have been skipped.

### Option D: decision log as the source, ADRs written from it

- Pros: the log captures decisions as they happen; the ADRs add depth afterwards without
  inventing history, because every ADR cites the log entries it expands.
- Cons: two places to keep in step. A change of decision must update both.

## Decision

Option D. [`docs/decision-log.md`](../decision-log.md) is the source record and is not rewritten.
Each ADR in this folder covers one or more log entries and names them in its `Decision log`
line. Where the log and the code disagree, the code is the truth and the ADR says so.

ADRs follow the template in [README.md](README.md). They are numbered in sequence and never
renumbered. A decision that changes gets a new ADR; the old one is marked
`Superseded by NNNN` and kept.

## Consequences

- Positive: every architectural choice has a stable ID (D-xx) and a longer explanation (ADR NNNN)
  that links to the code. New readers can follow the chain log → ADR → code.
- Positive: rejected alternatives are written down, so the same discussion does not have to be
  repeated.
- Negative / trade-offs: two documents to update. A new decision must be added to the log and,
  if it is architecturally significant, to a new ADR.
- Follow-ups: when a deferred item from the log's "Not built yet" section is built (refresh
  tokens, events between services, CI), it needs a log entry and an ADR.

## Implementation

- Decision log: [`docs/decision-log.md`](../decision-log.md).
- ADR index, template and process: [`docs/adr/README.md`](README.md).
- ADRs 0001 to 0013 cover the platform, tooling and process; 0014 to 0027 cover the application
  architecture, security and features.

## Related

- [ADR index](README.md)
- [Decision log](../decision-log.md)
- [ADR 0013: Building with parallel AI agents](0013-building-with-parallel-ai-agents.md)
- [Documentation index](../README.md)
