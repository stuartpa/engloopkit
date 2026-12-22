---
name: speckit.engloop.03-architect
description: Derive and govern architecture from current direction and scaffold evidence.
argument-hint: '[architecture scope or change request]'
user-invocable: true
disable-model-invocation: true
handoffs:
- label: Start governed refactor
  agent: speckit.engloop.04-refactor
  prompt: Use the accepted architecture above to run the governed specify → plan → tasks → implement loop.
  send: false
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Use the working scaffold, current direction and accepted project rules to decide a boundary.
Record the alternatives, trade-off, dependency direction and executable check in an ARCH record.
Extract genuinely reusable components; keep product decisions in the vertical. Reuse the
Spec Kit constitution and project checks. Do not invent a working check or install a new gate.

Offer `speckit.engloop.04-refactor` for the next approved implementation slice.

## Verification

architecture evidence passes and references current direction.

## Memory

`.engloop/architecture/`.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Use `.specify/extensions/engloop/references/spec-kit.md` for native bug, discovery and feature work.