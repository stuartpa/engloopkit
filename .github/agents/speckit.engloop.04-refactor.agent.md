---
name: speckit.engloop.04-refactor
description: Implement an accepted SPEC, REFACT plan, or repair scope under accepted architecture; do not select or redesign the refactor plan.
argument-hint: '[accepted SPEC task slice, REFACT plan, or repair scope]'
user-invocable: true
disable-model-invocation: true
handoffs:
- label: Model current behavior
  agent: speckit.engloop.05-model
  prompt: Model the accepted architecture-conformant product behavior and its rejection semantics.
  send: false
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Deliver one authorized SPEC task, REFACT slice or routed repair under the current North Star
and architecture. Do not choose a new plan or widen scope. Use Spec Kit `implement` or `bug.fix`
as the single writer where selected, not a second implementation. Check the diff and evidence.
For changed intent use `assess` before planning. Apply the relevant 05-08 checks.
Offer `speckit.engloop.05-model` for stateful behavior.

## Verification

the accepted slice is implemented without unapproved scope growth; build/tests and required evidence are green.

## Memory

`.engloop/refactors/` plus impacted durable artifacts.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/04.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/04.md`).
Use `.specify/extensions/engloop/references/spec-kit.md` for native bug, discovery and feature work.