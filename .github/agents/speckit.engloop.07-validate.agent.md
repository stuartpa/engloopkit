---
name: speckit.engloop.07-validate
description: Execute generated-only functional validation and produce reachability evidence.
argument-hint: '[functional validation run]'
user-invocable: true
disable-model-invocation: true
handoffs:
- label: Fix SUT defect
  agent: speckit.engloop.04-refactor
  prompt: Route the SUT defect identified above through the governed SPEC implementation loop.
  send: false
- label: Fix model gap
  agent: speckit.engloop.05-model
  prompt: Revise the model to address the fidelity or behavior gap identified above.
  send: false
- label: Fix exploration gap
  agent: speckit.engloop.06-explore
  prompt: Regenerate exploration and tests to address the coverage or generation gap identified above.
  send: false
- label: Classify reachability
  agent: speckit.engloop.08-unittest
  prompt: Use the valid Stage 07 evidence above to classify every unreached path before adding unit tests.
  send: false
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Replay the freshly generated suite against the real implementation. Collect generated-only
coverage with matching source and binding hashes. Account for all configured modules and
report unreached paths. Do not merge direct tests into this measurement or claim readiness.
Offer `speckit.engloop.04-refactor`, `speckit.engloop.05-model` or `speckit.engloop.06-explore`
for implementation, intent or exploration gaps respectively; `speckit.engloop.08-unittest` for disposition.

## Verification

The graph is complete, replay passes and every functional report is fresh.

## Memory

Numbered `.engloop/coverage/COVxxx` functional report and raw evidence under `.engloop/out/`.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.