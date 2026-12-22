---
name: speckit.engloop.50-handoff-create
description: Capture a concise evidence-backed handoff from the just-completed chat work so another chat window or engineering team can continue without reconstructing context.
argument-hint: --recipient <team|next-chat> [--title <brief-description>]
user-invocable: true
disable-model-invocation: true
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Hand off the recent event to a named recipient with context, exact state, evidence,
open decisions and a safe first action. Separate observations from hypotheses. Redact
sensitive or private material. No implementation, provider write or deployment.

## Verification

the registry was incremented before creation, the filename is unique, paths/commands/results are factual, unresolved work and recipient are explicit, and no secret or unsupported reconstruction is included.

## Memory

`.engloop/numbering-registry.md` plus one `.engloop/handoffs/HANDOFF<NNN>-<description>.md`.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/50.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/50.md`).