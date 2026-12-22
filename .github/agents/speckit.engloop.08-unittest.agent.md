---
name: speckit.engloop.08-unittest
description: Classify unreached paths, enforce delete/revalidate ordering, then compute final readiness.
argument-hint: '[reachability disposition scope]'
user-invocable: true
disable-model-invocation: true
handoffs:
- label: Correct design defect
  agent: speckit.engloop.04-refactor
  prompt: Route the design or architecture defect identified above through the governed SPEC implementation loop.
  send: false
- label: Model intended gap
  agent: speckit.engloop.05-model
  prompt: Model the authoritative but functionally unreached behavior identified above before regenerating tests.
  send: false
- label: Revalidate deletion
  agent: speckit.engloop.07-validate
  prompt: Rerun the complete generated functional validation after the coherent residue deletion set above.
  send: false
- label: Walk through review code in debugger
  agent: speckit.engloop.09-debugger-walk-thru
  prompt: Use the current readiness PASS and exact base-to-HEAD diff to prepare an engineer-led debugger walkthrough ledger for every changed executable code chunk.
  send: false
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Classify every path not exercised by 07. Model intended behavior; get approval for
residue deletion and revalidate before adding direct unit/property tests. Resolve ambiguity.
Compute whole-product readiness from current evidence for every configured module.
Report NOT READY for gaps. Never trade coverage against correctness. This is not an entry gate.
Offer `speckit.engloop.04-refactor` for defects, `speckit.engloop.05-model` for gaps,
`speckit.engloop.07-validate` for replay or `speckit.engloop.09-debugger-walk-thru` for inspection.

## Verification

Current architecture and regression checks pass; measured line and branch coverage each reach 95% per module, with adequate vertical conformance.

## Memory

paired `.engloop/coverage/COVxxx-readiness.md` narrative and structured `.json` evidence.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/08.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/08.md`).