---
name: speckit.engloop.13-codereview-reply-resolve
description: Show one drafted review reply or resolution, post it only after the author approves it in chat, read it back, and update the campaign queue.
argument-hint: 'Optional: the queue item to publish; defaults to the item addressed in Stage 12.'
user-invocable: true
disable-model-invocation: true
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Recheck one current thread, the PR head and exact draft. Show the author the proposed
operation, text and evidence. Only after explicit approval, post once and read the thread back.
If uncertain record outcome-unknown and reconcile; never retry blindly. Do not edit source,
commit, push, merge, vote or change reviewers.

## Verification

the read-back shows exactly one matching reply or status change.

## Memory

Operation and provider ID or uncertainty in `.engloop/out/codereview/<campaign>/queue.md`.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/13.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/13.md`).