---
name: speckit.engloop.01-northstar
description: Define or evolve the singleton root NORTHSTAR.md from evidence-backed direction.
argument-hint: '[direction evidence or REFACT input]'
user-invocable: true
disable-model-invocation: true
handoffs:
- label: Create working scaffold
  agent: speckit.engloop.02-scaffold
  prompt: Use the accepted Northstar above to create the thin working slice and prove the test runway.
  send: false
- label: Re-derive architecture
  agent: speckit.engloop.03-architect
  prompt: Use the revised Northstar and current working evidence above to re-derive the governed architecture.
  send: false
- label: Refactor under existing architecture
  agent: speckit.engloop.04-refactor
  prompt: Use the accepted Northstar and existing governed architecture above to begin the SPEC-driven refactor.
  send: false
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Derive a timeless North Star from the user's brief and evidence. Distinguish observed,
documented, proposed and unknown capabilities. State the user's problem, outcomes, invariants,
scope, non-goals and open decisions. Ask about real trade-offs; do not invent consensus.
Keep schedules in separate planning artifacts. Preserve prior direction in Git, not numbered copies.

Offer `speckit.engloop.02-scaffold` for a new project, `speckit.engloop.03-architect`
for changed boundaries, or `speckit.engloop.04-refactor` for an approved slice.

## Verification

singleton direction file and all required sections present.

## Memory

root `NORTHSTAR.md` and durable `.engloop/` records.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/01.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/01.md`).