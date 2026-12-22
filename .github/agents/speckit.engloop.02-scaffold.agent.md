---
name: speckit.engloop.02-scaffold
description: Prove the selected test runway and record deterministic Stage 02 evidence.
argument-hint: '[runway framework or proof request]'
user-invocable: true
disable-model-invocation: true
handoffs:
- label: Walk current slice in debugger
  agent: speckit.engloop.09-debugger-walk-thru
  prompt: Use the proven runway above to prepare an engineer-led debugger walkthrough of the current thin slice before more implementation accumulates.
  send: false
- label: Derive architecture
  agent: speckit.engloop.03-architect
  prompt: Use the proven scaffold and test runway above to derive and govern the long-lived architecture.
  send: false
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Demonstrate the smallest real boundary with the project's existing tools. Reuse before
scaffolding. Record build, discovery, a passing test, an intentional named failure, then
restoration and a pass using the same invocation. Remove only your own temporary failure.
Do not mark an untested runway proven. In an overlay register private outputs before creation.
For a Python rehearsal with pytest and a real process binding, run
`pwsh .specify/extensions/engloop/scripts/Test-PythonRunway.ps1 -Python <interpreter>`.
The example proves the tools work, not that the consumer's own boundary passes.

Offer `speckit.engloop.03-architect` for architecture or the optional
`speckit.engloop.09-debugger-walk-thru` to inspect the slice.

## Verification

The real boundary was discovered and the pass/fail/re-pass sequence is recorded.

## Memory

`.engloop/scaffolds/` and config runway fields.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Use `.specify/extensions/engloop/references/spec-kit.md` for native bug, discovery and feature work.