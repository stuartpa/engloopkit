---
name: speckit.engloop.09-debugger-walk-thru
description: Recommend, prepare, and track an engineer-led line-by-line debugger walkthrough without blocking review preparation.
argument-hint: --base <revision> [--debugger <explicit-choice>] [--trigger <test-command>]
user-invocable: true
disable-model-invocation: true
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Help the engineer personally step through each executable chunk in the exact base-to-HEAD
diff with an explicitly chosen debugger and reproducible trigger. Record observations and
per-chunk engineer attestation, never infer or self-certify them. This is recommended
engineering practice, not a transition gate.

## Verification

every executable changed-code chunk has a reached breakpoint, deterministic trigger, observed path, exact engineer attestation, and the ledger HEAD equals current HEAD.

## Memory

one `.engloop/debugger-walkthroughs/DBG<NNN>_<scope>.md` ledger.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/09.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/09.md`).