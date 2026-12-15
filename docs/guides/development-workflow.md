# Development workflow

Keep one behavior change on a branch. The [decision log](../decision-log.md)
records feature branches reviewed before merging into main (D-40 and D-41).
Check the current branch first. An assigned worktree may already be on the
correct branch.

```bash
git status --short --branch
git log -1 --oneline
# Only when starting a new slice from the agreed local base
git switch -c feat/attendance-note main
```

## Daily loop

1. Write down the caller, expected response and failure case. Check the
   [API index](../api/README.md) and [project structure](../reference/project-structure.md).
   Agree on a shared contract before changing both ends of a service call.
2. Work in the [devcontainer](devcontainer.md). After dependency changes run
   the restores below. NuGet versions belong in `Directory.Packages.props`.
   Keep the npm lockfile consistent with the manifest.
3. Add a focused test, implement the behavior in the owning service and connect
   the Angular feature. See the [worked example](adding-a-feature.md).
4. Inspect any [migration](database-and-migrations.md) before launching the API.
   Exercise the change through the gateway and the visible screen. Record the
   checks you actually ran and any remaining gaps.

```bash
dotnet tool restore
dotnet restore Alms.slnx
(cd frontend && npm ci)
dotnet build Alms.slnx
./scripts/dev.sh
```

## Review and commit

- Can another employee read or modify the record by changing an ID? Check
  ownership, direct reports, Admin scope and self-review at the API boundary.
- Does a dependency failure give the intended result? Check both the stored
  state and the message the user sees.
- Can existing data upgrade? Include migration, designer and snapshot together.
- Run the [relevant suites](testing.md). Update examples, role instructions
  and decision records when behavior changes.

```bash
git status --short
git diff --check
git add -p
git diff --cached --check
git diff --cached
git commit -m "feat(attendance): retain an optional work note"
```

Use the example subject only for that feature. Stage new files explicitly by
path because `git add -p` skips untracked files. Keep secrets, generated builds
and unrelated edits out of the commit. Include contributor trailers where
applicable. Hand over the branch, SHA and verification notes for review before
merging or publishing.
