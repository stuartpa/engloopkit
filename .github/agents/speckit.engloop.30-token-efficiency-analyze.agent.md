---
name: speckit.engloop.30-token-efficiency-analyze
description: Analyze an active or completed VS Code Copilot chat for speed and token waste, using Chronicle/session-store evidence and repository customization/toolchain facts, without changing source or configuration.
argument-hint: --session <id|current|recent> [--window-days <n>] [--focus <symptom>]
user-invocable: true
disable-model-invocation: true
handoffs:
- label: Implement approved efficiency repairs
  agent: speckit.engloop.31-token-efficiency-implement
  prompt: Review the token-efficiency analysis above, require an explicit approved repair-ID list, and implement only those approved repairs with focused validation.
  send: false
---


<!-- Extension: engloop -->
<!-- Config: .specify/extensions/engloop/ -->
User input: $ARGUMENTS

## Goal

Diagnose the requested session or bounded window read-only. Use approved session
aggregates where available; label proxies and unavailable measures. Rank repair candidates
with evidence. No source/config changes, raw chat exports, package installs or polling.
Write only the single compact analysis JSON, excluding it from the source-state digest.
Offer `speckit.engloop.31-token-efficiency-implement` for explicitly approved items.

## Verification

source/configuration/Git state is unchanged except the owned evidence JSON; every finding cites an observed metric or file; token estimates are labeled measured/proxy/unavailable; recommendations are scoped and individually reviewable.

## Memory

`.engloop/evidence/token-efficiency-analysis-<id>.json` plus a short review summary.

Search `.engloop/` explicitly, including ignored files. Use its numbering registry for new records.
Read `.specify/extensions/engloop/references/30.md` for procedure and examples
(in ELK source: `extensions/engloopkit/references/30.md`).