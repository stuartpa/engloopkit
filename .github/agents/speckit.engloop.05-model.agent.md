---
name: speckit.engloop.05-model
description: Author and validate the independent behavior model including rejection semantics.
argument-hint: '[model scope or behavior delta]'
user-invocable: true
disable-model-invocation: true
handoffs:
- label: Explore the model
  agent: speckit.engloop.06-explore
  prompt: Explore the accepted model above and generate the functional suite into the proven test runway.
  send: false
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Model the stateful vertical's observable behavior independently of the implementation.
Use the installed SEK skills, not a guessed Cord dialect. Include interacting state, legal
branches and model-derived rejections. Register private overlay output paths before writes.
Use direct tests for generic components, never a tautological model.

Offer `speckit.engloop.06-explore` to explore and generate conformance tests.

## Verification

The model builds; `dotnet tool run sek -- validate --project <project>` passes with the intended actions.

## Memory

`.engloop/models/` plus the project's model and scenario sources.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/05.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/05.md`).