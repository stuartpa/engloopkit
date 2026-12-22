---
name: speckit.engloop.06-explore
description: Explore model scenarios, regenerate deterministic suites, and capture CORD evidence.
argument-hint: '[exploration scenario set]'
user-invocable: true
disable-model-invocation: true
handoffs:
- label: Repair model deficiency
  agent: speckit.engloop.05-model
  prompt: Revise the behavioral model to address the exploration deficiency identified above before regenerating.
  send: false
- label: Validate generated suite
  agent: speckit.engloop.07-validate
  prompt: Run the freshly generated suite above against the real SUT and publish functional reachability.
  send: false
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Explore the agreed scope with the installed SEK tool and skills. Build fresh binaries,
validate, explore, check acceptance and generate against the actual binding. Keep direct
rejection machines distinct from scenario slices. Register private outputs before creation.
Reject incomplete, empty, stale or unexpectedly bounded results; never edit generated tests.

Offer `speckit.engloop.05-model` for modeling gaps or `speckit.engloop.07-validate` for replay.

## Verification

generated suites are fresh, exploration is bounded, and ELK's required legal and model-derived rejection evidence is present.

## Memory

`.engloop/cord/` and generated test destination.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/06.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/06.md`).