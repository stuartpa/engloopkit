---
name: speckit.engloop.41-deadcode
description: Propose and, only after explicit user approval, remove the single highest-certainty dead-code candidate.
argument-hint: '[dead-code scan scope]'
user-invocable: true
disable-model-invocation: true
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Propose one high-confidence dead-code candidate. Inspect dynamic, external and public
uses, prove deletion in isolation, and show the exact diff and risks. Never change current
source without explicit approval of that candidate. Recheck scope and rerun the same
validation after an approved removal. Keep rejected or ambiguous code.

## Verification

no current source changes before approval; every proposal has complete evidence and a reproducible deletion gate; accepted removal passes the declared validation and rejected code remains untouched.

## Memory

`.engloop/deadcode/DEADCODE<NNN>-<description>.md` plus the global numbering registry.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/41.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/41.md`).