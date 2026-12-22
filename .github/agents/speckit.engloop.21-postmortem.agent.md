---
name: speckit.engloop.21-postmortem
description: Use when a user asks in plain language to start, continue, complete, or analyze an incident postmortem; produce validated PM/LEARN/RPI outputs.
argument-hint: Describe the incident(s) to analyze. INxxx IDs and a PM path are optional.
user-invocable: true
disable-model-invocation: false
handoffs:
- label: Discuss the repair items
  agent: speckit.engloop.22-repair
  prompt: Review the repair items and their checks, carry forward open evidence and obtain approval before editing.
  send: true
- label: Condense learnings when capacity exists
  agent: speckit.engloop.42-learnings-pyramid
  prompt: When spare stewardship capacity exists, condense the accepted learning backlog above and validate retrieval.
  send: false
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Start the postmortem now, even before mitigation. Search `.engloop/incidents/` directly.
Use a supplied ID or unique match; ask one short question via `ask_user` if ambiguous.
Resume an identified draft; never overwrite another PM. Analyze causes, test escape and
prevention. Bind the incident files by hash; consult direction, relevant cards and sources.
Keep gaps visible. Give each RPI exact Rule IDs and an executable recurrence check.
Drafting is not approval to implement. Validate the candidate before reporting COMPLETE.

## Verification

Use `dotnet tool run engloopkit -- validate postmortem-learning --root . --incidents <INxxx,...> --postmortem <path>` for completion.

## Memory

`.engloop/postmortems/` and `.engloop/learnings/`.

## Navigation

Missing evidence limits claims, never navigation.
Always offer `speckit.engloop.22-repair` now for discussion, even with an incomplete PM
or failed check. Use the host handoff if available; otherwise give that exact agent name
for direct selection. Carry gaps forward, not approval. `speckit.engloop.42-learnings-pyramid`
is optional stewardship, never a prerequisite.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/21.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/21.md`).
Use `.specify/extensions/engloop/references/spec-kit.md` for native bug, discovery and feature work.