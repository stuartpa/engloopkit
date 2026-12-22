---
name: speckit.engloop.60-overlay-pack
description: Verify and pack an explicitly installed private ELK overlay into one portable local ZIP archive.
argument-hint: --output <archive.zip>
user-invocable: true
disable-model-invocation: true
handoffs:
- label: Define local direction
  agent: speckit.engloop.01-northstar
  prompt: Define the overlay-local North Star after the private overlay verifies cleanly.
  send: false
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Verify and pack only manifest-owned private state. Confirm any extra paths were
registered before use. Reject tracked or leaked paths, secrets and repository-internal
archive destinations. The ZIP is unencrypted. Do not edit tracked ignores or product files.
Offer `speckit.engloop.01-northstar` to establish local direction.

## Verification

Use `dotnet tool run engloopkit -- overlay pack --root . --output <outside.zip>` and verify the archived hashes.

## Memory

`.engloop-overlay/manifest.json` locally only; the user-selected ZIP.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/60.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/60.md`).