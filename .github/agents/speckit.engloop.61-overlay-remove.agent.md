---
name: speckit.engloop.61-overlay-remove
description: Remove an installed private ELK overlay and restore prior local hooks so the checkout appears never overlaid.
argument-hint: --confirm REMOVE-OVERLAY:<repository-id>@<base-revision>
user-invocable: true
disable-model-invocation: true
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Show the exact manifest-owned deletion plan and prior hook state first. Require the
user's exact `REMOVE-OVERLAY:<repository-id>@<base-revision>` token. No inferred consent,
force or broad cleanup. Keep unrelated files and restore the original Git protection.

## Verification

Run `overlay status`, `overlay verify`, then `overlay remove` only with the confirmation; verify preservation and absence.

## Memory

none in the checkout; removal deletes its own ELK agent and local process memory after the current invocation has loaded.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/61.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/61.md`).