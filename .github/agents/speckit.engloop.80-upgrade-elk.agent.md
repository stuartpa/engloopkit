---
name: speckit.engloop.80-upgrade-elk
description: Upgrade the selected repository's root-local ELK tool and installed ELK extension to the latest verified non-prerelease release, or report that both are already current.
argument-hint: '[--check-only]'
user-invocable: true
disable-model-invocation: true
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Check the exact target repository and installed versions. With explicit upgrade authority,
use the shipped updater against verified release assets, preserve local work and verify rollback.
Never install globally, bypass a digest, switch repositories or publish anything here.

## Verification

release manifest and artifact SHA-256 values are verified; local tool and installed extension versions agree; exact generated command surface validates; rollback restores the prior verified release on failed mutation.

## Memory

ignored `.engloop/out/upgrade-elk/` result and diagnostics only.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/80.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/80.md`).