---
name: speckit.engloop.23-happy-minute
description: Record a moment when a live system, repository workflow, or engineering experience worked wonderfully, preserving gratitude and the readily available conditions worth repeating.
argument-hint: '[what worked perfectly] [--title <brief-description>] [--repos <path,...>]'
user-invocable: true
disable-model-invocation: true
handoffs:
- label: Preserve reusable positive learnings
  agent: speckit.engloop.42-learnings-pyramid
  prompt: Review the HAPPY record above only when stewardship capacity exists. Condense genuinely reusable positive practices into the Learnings Pyramid with provenance; do not turn gratitude into a mandatory process or infer causation beyond the record.
  send: false
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Celebrate what worked and thank those involved. The user's description is enough.
Record only readily available evidence and explicitly supplied context. Mark unknowns
NOT-PROVIDED and redact sensitive data. Do not change the product or infer causation.
Only Stage 42 can accept reusable positive provenance.

Offer `speckit.engloop.42-learnings-pyramid` for optional stewardship.

## Verification

the counter advanced before creation, the filename is unique, gratitude remains prominent, available facts are labeled by source, missing details say `NOT-PROVIDED`, and sensitive data is redacted.

## Memory

`.engloop/numbering-registry.md` plus one `.engloop/happy-minutes/HAPPY<NNN>-<description>.md`.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/23.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/23.md`).