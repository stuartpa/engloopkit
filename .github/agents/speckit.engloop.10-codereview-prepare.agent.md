---
name: speckit.engloop.10-codereview-prepare
description: Minimize the current PR diff, validate it, and prepare evidence-backed reviewer-specific technical checks.
argument-hint: --provider <github|azure-devops> --pr <url-or-id>
user-invocable: true
disable-model-invocation: true
handoffs:
- label: Recompute readiness after review preparation
  agent: speckit.engloop.08-unittest
  prompt: Re-run direct evidence and the sole readiness gate after the code-review preparation changes above; a new Stage 09 debugger walkthrough is recommended but not required.
  send: false
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Review the specified GitHub or Azure DevOps PR against its actual base and head.
Report `dotnet tool run engloopkit -- readiness status --root .` separately. Missing/stale
readiness or an unfinished debugger walkthrough never prevents preparation. With approval,
remove unnecessary changes and validate; a source edit invalidates earlier readiness.
Use only source-linked technical review evidence, never persistent personal profiles.
Offer `speckit.engloop.08-unittest` to recompute readiness after changes.

## Verification

PR revision, tests, scope and evidence gaps are explicit; report readiness without assuming it.

## Memory

product edits plus `.engloop/out/codereview/current-pr.md`; no durable personal profile.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/10.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/10.md`).