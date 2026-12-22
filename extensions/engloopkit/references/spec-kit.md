# Choose one process

The three processes below can start independently. Preserve a reported problem as
an incident even when the remedy turns out to be a change to intended behavior.
Use the installed agent names in the Copilot commands layout, not shell commands
or hand-written copies of Spec Kit. Invoke one step at a time; review the result.
An unavailable extension is not a navigation block.

## Existing behavior is broken

Enable `bug` with `specify extension add bug` in an approved Spec Kit host.
Reuse one `slug=<name>` and link `.specify/bugs/<slug>/` from the relevant repair.

1. `speckit.bug.assess`: supply the original symptom, expectation and reproduction.
   Inspect `assessment.md`. No product edits. Stop if the diagnosis is unsupported.
2. `speckit.bug.fix`: after approval, apply only the assessed remedy and record
   `fix.md`. Stage 04 checks scope and architecture; it does not write a second fix.
3. `speckit.bug.test`: rerun the original reproduction and regression checks.
   Record `test.md`. A skipped reproduction is `partial`, not `verified`. A
   failure goes back to diagnosis. Do not change source while testing.

Do not require a feature specification for an ordinary defect. In a routed
repair, carry the observed result into `complaintRetest`; still run the exact
RPI gate. A green suite alone does not answer the complaint.

## Explore an idea

Enable `assess` with `specify extension add assess`. Reuse one slug with
`speckit.assess.intake`, `research`, `define`, `shape` and `decide`. Inspect
the five reports in `.specify/assessments/<slug>/`. None authorize a code edit.
For `needs-clarification`, return to the named step with the missing evidence.
For `kill`, retain the reason and stop. For `go`, ask whether to act. Transfer
only an approved software concept from `decision.md` to specification.

## Deliver approved intent

Use the project's constitution or establish one if needed. Create or update
the bounded specification with `speckit.specify`; clarify uncertain requirements,
plan, use a checklist where appropriate, derive tasks and run `speckit.analyze`.
Resolve contradictions explicitly. Use `speckit.implement` for the approved slice,
then `speckit.converge` against the intended spec, plan and tasks. New gaps
become appended tasks, not rewritten acceptance criteria. Review them before
the next pass. Apply artifact-appropriate ELK checks and return routed evidence
to Stage 22. Do not add an incident for an unrelated new feature.

## Private work

For an overlay, check `overlay status` first. Register only the new private
subdirectory **before** creating artifacts outside owned roots, for example:

```powershell
dotnet tool run engloopkit -- overlay register --root . --directory specs/001-example
```

Never register a whole shared tree, an existing feature or product changes.
Use a separate disposable host for optional processes if installing them would
modify shared files. Use `specify artifact list`, `info` and `lookup` to
diagnose command ownership; workflow overlays are not private Git overlays.
