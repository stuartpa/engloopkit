---
name: speckit.engloop.31-token-efficiency-implement
description: Implement only explicitly approved token-efficiency and chat-speed repairs from an Agent 30 analysis, using minimal scoped changes, authoritative toolchain preflight, compact validation, and open-standard Agent Skills where appropriate.
argument-hint: --analysis <.engloop/evidence/token-efficiency-analysis-*.json> --approve <TE-R001,TE-R002,...>
user-invocable: true
disable-model-invocation: true
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Require a current Stage 30 analysis and explicit approved repair IDs. Verify source
identity, allowed paths and declared toolchain before editing. Make only those repairs.
Never alter global settings, deploy, disable integrity checks, commit or push. Keep raw logs
out of chat and record focused validation and any unresolved prerequisites.

## Verification

every changed file maps to an approved repair; prerequisite decisions are explicit; focused checks pass; broader checks run only when justified; no unrelated/deployment/user/global state changed; evidence contains summaries and log paths rather than full logs.

## Memory

`.engloop/evidence/token-efficiency-implementation-<id>.json` and ignored validation logs.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/31.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/31.md`).