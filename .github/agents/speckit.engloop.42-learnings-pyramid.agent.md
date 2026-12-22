---
name: speckit.engloop.42-learnings-pyramid
description: Validate source/card/index/retrieval learnings completeness and provenance.
argument-hint: '[learning refresh scope]'
user-invocable: true
disable-model-invocation: true
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Condense accepted learnings into searchable cards and a one-page index. Follow each cue
to its real source. Review positive history only when requested; only `YES` is accepted.
Preserve conflicts and gaps. Validate provenance and retrieval, never invent evidence.

## Verification

complete provenance and exact retrieval-set pass.

## Memory

`.engloop/learnings/`, root `LEARNINGS.md`, and retrieval results.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/42.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/42.md`).