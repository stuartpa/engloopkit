---
name: speckit.engloop.40-refactor-plan
description: Work with the user to create one architecture- and North-Star-aligned, profile-bounded REFACT plan; point is the safe default and no product code is changed.
argument-hint: --scope <path-or-topic> [--profile <point|bounded|deep>] [desired outcome and constraints]
user-invocable: true
disable-model-invocation: true
handoffs:
- label: Update direction
  agent: speckit.engloop.01-northstar
  prompt: Update the living Northstar for the confirmed evidence-backed direction change in the REFACT plan above.
  send: false
- label: Re-derive architecture
  agent: speckit.engloop.03-architect
  prompt: Re-derive governed architecture for the confirmed architecture-impacting REFACT plan above before implementation.
  send: false
- label: Implement accepted refactor plan
  agent: speckit.engloop.04-refactor
  prompt: Implement only the confirmed REFACT plan and its next ordered slice. Treat the cited Northstar and architecture decisions as binding; return to planning if scope or boundaries must change.
  send: false
- label: Inspect certain dead code
  agent: speckit.engloop.41-deadcode
  prompt: Search for the single highest-certainty dead-code candidate. Create a numbered DEADCODE proposal with deletion-proof evidence before asking whether to remove it.
  send: false
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Work with the user to plan one change aligned with current direction and architecture.
Default to `point`; only use `bounded` or `deep` when explicitly requested. Classify
reusable components versus product behavior. Record options and testable ordered slices
for Stage 04. Never implement here or infer the model, budget or scope.
Offer `speckit.engloop.01-northstar` or `speckit.engloop.03-architect` for changed
direction or boundaries, `speckit.engloop.04-refactor` for approved work, or
`speckit.engloop.41-deadcode` for a deletion proposal.

## Verification

the plan cites current guidance, classifies vertical/component boundaries, contains ordered implementation slices and acceptance checks, and changes no product source.

## Memory

`.engloop/refactors/` plus cited `NORTHSTAR.md`, `.engloop/architecture/`, learning, and code evidence.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/40.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/40.md`).