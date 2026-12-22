# ARCH012: No agent hooks; evidence gates are explicit validators

- **Created:** 2026-12-22
- **Status:** ACCEPTED
- **Supersedes:** the hook and session-gate parts of
  [ARCH008](ARCH008_token-efficiency-utility-lane.md),
  [ARCH009](ARCH009_operations-learning-gate.md), and
  [ARCH011](ARCH011_complete-code-review-campaign-authority.md). Their evidence rules
  (artifact identities, hashes, rule-bound repairs, review triage) remain in force.
- **Governs:** every ELK command and agent surface, the Stage 20 → 21 → 22 loop, the
  Stage 11–13 review-response loop, and the Stage 30–31 token-efficiency lane
- **Direction:** [REFACT002](../refactors/REFACT002_modernize-speckit-multiharness-advisory-hooks.md);
  `NORTHSTAR.md` invariant "the user can always select any ELK agent"
- **Consulted learning:** [Readiness is a gate](../learnings/cards/readiness-is-a-gate.md)
  (`PM001/LEARN001` and `PM001/LEARN003`)

## Context

ELK shipped 65 agent-scoped hook entries, backed by session-bound state machines that
bound gates to the host session ID, Git HEAD, tool identity, and argument hashes, and
parsed prompts with regular-expression grammars. In practice this was ELK's largest
failure mode:

- In a fresh repository the Stage 20 `SessionStart` entry check exited 2, which hosts
  treat as a blocking hook error.
- In Stage 21, a plain request such as "write a postmortem for the CI outage" produced
  `permissionDecision: deny` for creating the PM file and even for `git status`.
- Each harness (VS Code Local, Copilot CLI, Agent Host) delivers different hook payloads,
  so the gates drifted with every host release, producing a long run of patch commits.

Hooks were enforcing *navigation and tool use*, which the owner never wanted gated, in
order to protect *claims*, which a validator can protect on its own.

## Decision

1. **No ELK command or agent declares `hooks`.** `validate agent-surfaces` rejects any
   source or agent file with a `hooks` field (`forbidden-agent-hooks`).
2. **No ELK surface sets `target: vscode`.** Agents load in every harness that reads
   `.github/agents`.
3. **Evidence gates are explicit validators** that the agent runs as its Verification step:
   `validate incident-context` (Stage 20), `validate postmortem-learning` (Stage 21), and
   `validate repair-learning` plus `repair-gate execute` (Stage 22). These validators read
   only the IN, PM, RPI, and repair records and current direction and learnings; they need
   no session state. A failing validator blocks a claim ("stabilized", "COMPLETE",
   "closed"), never navigation, analysis, or drafting.
4. **Review response (11–13) uses the provider's own CLI or MCP server.** A private queue
   file is the memory. Every provider write needs the author's approval in chat, followed
   by a read-back. No adapter protocol, session gate, or receipt chain is required.
5. **Token efficiency (30–31)** keeps its read-only and approved-scope boundaries as
   contract text, with scope recorded in the implementation evidence JSON.
6. Handoffs stay plain. Stage 20 → 21 and 21 → 22 auto-send (`send: true`) without
   internal markers; every other handoff is review-first.
7. The owner distinguishes an incident, a mitigation decision and a verified repair.
   A report needs no outage. The user's statement establishes mitigation, not technical
   stabilization. A repair needs its exact gate plus a verified original-symptom retest,
   not a release or Stage 08 PASS. Preserve consultation hashes on the PM and route;
   later edits to living guidance are notes, not changes to the repair contract.
   This narrows the scope of the readiness gate, not its proof standard. See
   [verification by class](../learnings/cards/verification-follows-artifact-class.md)
   ([PM002/LEARN001-003](../postmortems/PM002_gate-verification-method-by-class.md#learnings)).

## Consequences

- No ELK hook can refuse a stage switch. Handoff UI and tool availability are host capabilities.
- Enforcement moves from the host to the model and to CI. Contracts must state their
  boundaries plainly, and validators must stay fast and self-contained.
- The hook state machines and their tests (`OperationsHookCommands`, the hook paths of
  the code-review commands, `refactor-profile`, `agent-entry-hook`, `postmortem-route`,
  and the token-efficiency guard scripts) become dead code, removed in R2c.
- A team that wants host enforcement can add its own repository hooks. ELK does not
  ship them.
