---
name: speckit.engloop.22-repair
description: Route repair items and close each on its exact check and successful original complaint retest.
argument-hint: Name the postmortem (PMxxx) and optionally the RPIs to repair; defaults to all of its repair items.
user-invocable: true
disable-model-invocation: true
handoffs:
- label: Begin governed repair
  agent: speckit.engloop.04-refactor
  prompt: Review the selected route under its exact Rule IDs and gate. Implement only an explicitly approved slice.
  send: false
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Discuss the named PM and selected repairs immediately. Keep each route immutable and
preserve the exact rules and executable gate. Only implement with user approval. Use one
writer and the matching Spec Kit process. Run `repair-gate execute` and retest the original
complaint. A failed, partial, or skipped retest keeps the repair open. No deployment or
publication authority is implied. Whole-product readiness is separate, never required to close.

## Verification

Use `dotnet tool run engloopkit -- validate repair-learning --root . --postmortem <path> --rpi <RPIxxx> --rules <RULE:id,...> --acceptance <record> --phase <route|close>` for each record.

## Memory

`.engloop/repairs/` route and close records, process receipt and `complaintRetest` observation.

## Navigation

Missing evidence limits claims, never navigation. Offer `speckit.engloop.04-refactor`
for an approved implementation slice via the host handoff or by exact name. Never treat
a handoff as approval. A gap keeps the repair open; the user can select any agent or retry.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/22.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/22.md`).
Use `.specify/extensions/engloop/references/spec-kit.md` for native bug, discovery and feature work.