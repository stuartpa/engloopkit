---
name: speckit.engloop.20-incident
description: Record any user-raised situation, including usability issues, and preserve the user's mitigation decision.
argument-hint: 'Describe the incident: symptoms, impact, what has been tried. An existing INxxx is optional.'
user-invocable: true
disable-model-invocation: true
handoffs:
- label: Write the postmortem
  agent: speckit.engloop.21-postmortem
  prompt: Write the postmortem for the incident recorded above. Carry any open stabilization checks forward as explicit limitations.
  send: true
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Record any situation the user raises, even friction or unmet expectations without an outage.
Capture the original symptom, expected result, impact, actions and unknowns now. Never wait
for readiness, a diagnosis or an ID. If storage is unavailable, draft in chat.
When the user says it is mitigated, record `MITIGATED`, authority `USER` and their statement.
No second confirmation, customer sign-off or watch window. Do not mark unobserved checks.
Technical stabilization requires its own evidence. Mitigation is not a fix.

## Verification

Check the record with `dotnet tool run engloopkit -- validate incident-context --root . --incident <path> --allow-deferred true`. Never rescind the user's decision on a failed check.

## Memory

`.engloop/incidents/IN<NNN>-<brief-kebab-title>.md`.

## Navigation

Missing evidence limits claims, never navigation.
Always offer `speckit.engloop.21-postmortem` now, even on an open draft, missing ID,
unavailable tool or failed check. Use the host handoff if available; otherwise give
that exact agent name for direct selection. Pass the report and gaps, not approval.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/20.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/20.md`).
Use `.specify/extensions/engloop/references/spec-kit.md` for native bug, discovery and feature work.