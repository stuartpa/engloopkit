# REFACT002: Modernize ELK for Spec Kit 1.5.x and hook-free agent navigation

- **Date:** 2026-12-22
- **Trigger:** Owner request to bring ELK up to date with Spec Kit and agent-harness developments, keep
  ELK small, and stop hooks from refusing agent navigation
- **Cadence:** Maintainer-directed evolution review
- **Status:** CHOSEN
- **Delivery route:** One complete 1.21 candidate before the owner's overlay trial, through Stage 04
  and applicable Stage 05–08 gates. The owner exempted this candidate from the small-release time
  target, not the evidence gates.
- **Breaking release:** No package major. Stays on the 1.x runway (North Star invariant).

## Why this is a refactor, not an incident

The hook failures below are long-standing design behaviour, not a single outage. Twelve consecutive
commits (e873bda…6f768af) patched the operations hook state machine without removing the class of
failure. The remedy is a structural change to the hook contract, so it is recorded as a refactor.

## Signals gathered

| Signal | Finding |
|---|---|
| Owner report | "By far the biggest issue … refusal to move from one agent to the other because of errors in hooks." The user must always be able to go from 20 to 21 to 22. |
| Hook replay, fresh repo | Stage 20 `SessionStart` → `validate agent-entry` exits **2** (`missing-process-root`). Exit 2 is a blocking hook error. |
| Hook replay, Stage 21 | For the prompt "Write a postmortem for the CI outage we just had", `PreToolUse` returns `permissionDecision: deny` for creating the PM file and for `git status`. |
| Hook design | Gates bound to session-ID hash, git `HEAD`, tool identity and an arguments hash. Regex grammars over natural-language prompts. Exact SDK pin (`rollForward: disable`) under every hook. |
| Spec Kit 0.12.4 → 1.5.1 | Copilot defaults to skills (v0.16.0), and the skills renderer drops agent frontmatter (hooks, handoffs, tools, agents). `--commands` remains supported. New: runtime `events`, `specify bundle`, `extension update`, `integration upgrade`, command `resources`/aliases. Core `taskstoissues` removed (v1.3.0). |
| Copilot CLI / Agent Host | Loads `.github/agents`, supports agent-scoped hooks (Pascal or camel case), repository `.github/hooks/*.json`, and plugins. Prompt files are not loaded. |
| Audience | ELK's users are SMEs without a centralized software factory. ELK must be the repository-local factory and install quickly. |
| Lex Fridman Podcast #507, Boris Cherny & Katelyn Lesse (2026-12-20, public transcript) | "The best kinds of things we build in the harness are things that let the model do the thing that it wants in the way that the human wants it. The bad kinds … get in the way." "Any time that we add a little bit of scaffolding … as the model improves, we tend to delete the scaffolding." They deleted most of the system prompt, stopped using plan mode, and dropped fixed role agents ("bitter-lessoned"). Memory is "just text files … and grep", not RAG ("we do the simple thing that works"). Prompts moved from "fix this test" to "keep the code base healthy". Formal methods prove invariants deterministically today. |

## Chosen direction

1. **No agent hooks.** [ARCH012](../architecture/ARCH012_no-agent-hooks-explicit-validators.md)
   replaces the original advisory-hook proposal. Remove the session state machine, host allowlists
   and prompt grammars. Explicit validators govern claims, never navigation. See
   [Readiness is a gate](../learnings/cards/readiness-is-a-gate.md) and
   [PM001/LEARN003](../postmortems/PM001_no-readiness-gate.md#learnings).
2. **Spec Kit 1.5.1 baseline** in commands layout. Spec Kit generates the prompt shims; ELK does
   not maintain a second copy of their logic. Hosts that ignore `handoffs` use the agent names
   in the body. A portable skills tier follows later.
3. **Compose, don't re-implement.** Use Spec Kit lifecycle commands (`extension update`, `integration
   upgrade`, bundles) where they are equivalent. Keep private installation, Git protection
   and recovery local. Use native bug, assessment and feature processes with one approved writer.
4. **Keep every command** (owner decision). Optional later decision: retire 04 in favour of core
   `implement`, and 11–13 in favour of platform review automation.
5. **Acceptance:** first verify disposable hosts. The owner then installs the private overlay in
   AgentSkills and requests the separate handoff trial. A complaint is sufficient for 20;
   the user declares mitigation. Stage 22 needs its own passing check and a verified retest
   of the complaint. Whole-product readiness remains a separate release decision.
6. **Harness-light by design, mainstream-aware.** ELK adds only what a capable model can't reliably supply
   itself: durable text-file memory, deterministic verification (tests, SEK/Z3), and explicit owner
   decisions. Stage contracts keep a thin core (**Goal, Verification, Memory**). Detailed procedure moves
   to on-demand references in the installed extension, so mainstream models still get guidance (the
   owner's *Scaffolding Paradox*: "engineer at the frontier, deliver to the mainstream"). That guidance is
   kept or deleted by measurement across model tiers. Restrictive `tools`/`agents` lists are dropped unless
   they protect a real safety boundary. Blocking hooks help no model tier and are removed regardless.
7. **Simple memory.** `.engloop/` records and `LEARNINGS.md` cards stay plain Markdown, found by search.
   Policy engines that re-derive what a model can read are cut back to the validator checks they enforce.

## Not chosen

- Patching the existing hook state machine again. The class of failure would remain.
- Switching to Spec Kit's skills layout now. It would silently drop every hook and handoff.
- Removing commands without owner approval.
