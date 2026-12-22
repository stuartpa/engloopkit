# The ordered EngLoop workflow

**Workflow generation:** Ordered EngLoop v2.
**Product versioning:** EngLoopKit remains on the **1.x** line; the ordered workflow
ships in v1.7.0 and the current complete review-campaign, command-root/navigation repair, upgrade-contract repair, active-chat postmortem, and distinct refactor-plan/refactor workflow in v1.19.0. “v2” is not a v2.0 product release.

EngLoopKit has independently invoked lifecycle, positive-history, and local utility lanes.
Command ordinals give the picker a
predictable order; they do **not** schedule work automatically. Every accepted stage is
an evidence-gated transition, not a narrated claim.

## Delivery, readiness, and review: 01–13

| Stage | Command | Gate and durable output |
|---:|---|---|
| 01 | `speckit.engloop.01-northstar` | One living root `NORTHSTAR.md`; do not create numbered direction snapshots. |
| 02 | `speckit.engloop.02-scaffold` | Thin real-boundary slice plus a proven test runway (`SCAFxxx`): same command pass → controlled named failure → restoration pass. |
| 03 | `speckit.engloop.03-architect` | Architecture and component/vertical boundary evidence (`ARCHxxx`). |
| 04 | `speckit.engloop.04-refactor` | Implement one accepted SPEC/REFACT/repair slice under binding North Star and architecture guidance; do not re-plan. |
| 05 | `speckit.engloop.05-model` | Independent behavior model with legal and rejection semantics (`MODELxxx`). |
| 06 | `speckit.engloop.06-explore` | Bounded CORD exploration and deterministic generated suite (`CORDxxx`). |
| 07 | `speckit.engloop.07-validate` | Fresh generated-suite-only functional validation and reachability (`COVxxx`); no readiness claim. |
| 08 | `speckit.engloop.08-unittest` | Disposition before direct tests, whole-product coverage, and the sole READY / NOT READY inventory verdict. |
| 09 | `speckit.engloop.09-debugger-walk-thru` | Recommend and track an engineer-led line-by-line walkthrough without gating Stage 10. |
| 10 | `speckit.engloop.10-codereview-prepare` | Minimize and validate the current PR, reporting current or missing readiness separately. |
| 11 | `speckit.engloop.11-codereview-campaign` | Prove complete paginated PR review discovery, persist refresh history, and require explicit human item selection/classification/priority without source/provider mutation. |
| 12 | `speckit.engloop.12-codereview-address` | Consume one exact campaign item, address accepted feedback, validate it, and prepare a campaign-bound private packet without provider/commit/push mutation. |
| 13 | `speckit.engloop.13-codereview-reply-resolve` | Revalidate campaign/packet state, inspect without mutation, collect exact approval, apply/reconcile one provider operation, and advance the durable queue. |

The Stage 08 PASS requires current evidence for every configured module: architecture,
regressions, artifact-appropriate verification, and measured **95% line + branch**
coverage. The stateful vertical additionally needs behavior-level SEK evidence with
model-derived negative conformance and materially branching paths.

Use the provider's existing CLI or MCP tools. Stage 11 reads all pages of review threads
into a private queue and asks the author to select and triage one. Stage 12 prepares and
validates a change privately. Stage 13 rechecks the thread and revision, obtains approval
for the exact reply or resolution, submits once and reads the result back. Reconcile
uncertain outcomes before retrying. A handoff is not permission to publish.

## Token efficiency: 30–31

| Stage | Command | Gate and durable output |
|---:|---|---|
| 30 | `speckit.engloop.30-token-efficiency-analyze` | Read-only VS Code Copilot session-speed/context analysis plus one compact `.engloop/evidence/token-efficiency-analysis-*.json`; no repairs or closure claim. |
| 31 | `speckit.engloop.31-token-efficiency-implement` | Only explicitly approved Agent 30 repair IDs; minimal customization/script changes, declared-tool preflight, focused validation, and one implementation JSON. |

Use this lane whenever a chat shows repeated polling, oversized output, tool guessing,
missing checkpoints, repeated context discovery, or slow serial work. Agent 30 hands off
with `send: false`; Agent 31 works only on user-approved repair IDs. Record the
approved scope with the implementation evidence rather than in session state.

## Refactor compute profiles: 40

`/speckit.engloop.40-refactor-plan --scope <path-or-topic>` defaults to `--profile point`.
This intentionally supports frequent small component extractions with inexpensive/fast
models. Explicit `bounded` permits one subsystem; explicit `deep` permits repository-wide
analysis and one phased campaign for deliberate frontier/high-thinking runs. VS Code does
not provide authoritative selected-model, pricing, token-budget, or thinking-level metadata
to the agent, so Stage 40 never guesses or silently promotes the profile.
Stage 40 works with the user to read/cite the current North Star and applicable architecture,
classify vertical versus component responsibilities, and record one confirmed REFACT plan.
Stage 04 performs only the accepted implementation slice.

Typical mapping: MAI-Flash-1.1/Luna or low thinking → explicit/default `point`; Tera or
medium thinking → explicit `bounded`; deliberately selected SOL/frontier max thinking →
explicit `deep`. This is operator guidance, not runtime detection or session state.

## Continuation, local utilities, and publications: 50, 60–61, 70–72, 80

| Stage | Command | Gate and durable output |
|---:|---|---|
| 50 | `speckit.engloop.50-handoff-create` | One `HANDOFF<NNN>-<description>.md` continuation packet for another chat or engineering team. |
| 60 | `speckit.engloop.60-overlay-pack` | Pack the verified registered private overlay into one portable archive. |
| 61 | `speckit.engloop.61-overlay-remove` | Confirm and remove every manifest-owned local path, restore prior hooks, and preserve unrelated host files. |
| 70 | `speckit.engloop.70-six-pager-create` | Create a self-contained six-page narrative decision memo and validated Word document. |
| 71 | `speckit.engloop.71-powerpnt-create` | Create a Markdown-first presentation with layered architecture, focused model graphs, collision-free labels, and rendered-PPTX validation. |
| 72 | `speckit.engloop.72-academic-paper-create` | Create a rigorous systems research paper with citations, figures, reproducible evaluation, and validated PDF. |
| 80 | `speckit.engloop.80-upgrade-elk` | Upgrade root-local ELK plus its pinned SEK dependency to the latest verified release, or report already current. |

## Operations and positive history: 20–23

Operations is not created merely because a delivery lane completed.

1. **20 Incident** records any user-raised situation without waiting for a diagnosis,
   an outage or a readiness verdict. A user's mitigation decision is recorded as
   `MITIGATED` with `Mitigation authority: USER` and the statement. A technical
   `STABILIZED`/`RESOLVED` claim still needs the three recorded observations.
2. **21 Postmortem** can analyze active incidents. Link each IN and digest; record
   direction, learning dispositions, SEK applicability and exact executable checks
   per repair item. Only a validated candidate can be reported as `COMPLETE`.
3. **22 Repair** links the rule-bound route, a fresh process receipt and the verified
   original complaint retest. A later edit to living direction or learning files
   produces a note; the PM and route still bind the original consultation and may
   not substitute new rules or commands. A changed incident or PM requires refreshed
   references and evidence. A repair does not claim release readiness. See the
   [repair procedure](../extensions/engloopkit/references/22.md) and
   [native Spec Kit processes](../extensions/engloopkit/references/spec-kit.md).
4. **23 Happy Minute** needs only the user's description of what worked wonderfully.
   It creates one gratitude-first `HAPPY<NNN>-<description>.md`, captures readily
   available live/runtime and explicitly supplied repository context, labels unknowns
   `NOT-PROVIDED`, and never blocks on provenance, cleanliness, readiness, or causal proof.
   Its optional review-first Stage 42 handoff may preserve reusable positive learnings.

### Structured repair proof supplements

See the [installed proof contract](../extensions/engloopkit/references/repair-proof.md).

## Stewardship: 40–42

- **40 Refactor Plan** requires explicit spare capacity. It works with the user to record
   exactly one architecture-aligned REFACT plan or `none-this-cycle`, emphasizing
   extraction of generic/non-vertical code into components. A selected direction or
   architecture change returns to 01 and/or 03 before 04 implementation.
- **41 Dead code** records the single highest-certainty DEADCODE proposal only after
   symbol, dynamic-use, public-contract, history, and isolated-deletion proof. It changes
   no current source before explicit candidate-specific approval. Rejection is recorded
   and starts a newly numbered candidate search.
- **42 Learnings Pyramid** requires capacity and an accepted-learning refresh demand. It
  validates source/card/index/retrieval evidence, then returns to its invoking context.

## Handoffs

Handoffs are suggestions. Only 20 to 21 and 21 to 22 use `send: true`; neither
authorizes a mutation. Direct selection works without session markers or a handoff UI.
The host owns permissions. Restart from named artifacts, including private files
found by explicitly searching `.engloop/`, not the session that created them.

## Private overlay utility: install / pack / unpack

Overlay is selected at installation time, not inferred from a repository:

```text
engloopkit overlay install --mode overlay --root <git-root> ...
```

It owns a closed local path set and proves every managed file is untracked and ignored
before normal work begins. `overlay pack` produces one plain hash-verified ZIP outside
the repository. `overlay unpack` accepts only a matching repository identity/base
revision and rejects collisions, tracked paths, archive path escapes, hash failures, and
secret-like files. It is deterministic tool validation; ELK performs no UI validation.

## Why this is Loop Engineering

Every stage has a concrete **Trigger**, **Goal**, **Actions**, **Verification**, and
**Memory**. The feedback loop is not an agent improvisation: failed functional validation
routes to implementation/model/exploration according to evidence; failed readiness lists
module blockers; operations separates mitigation from permanent repair; stewardship work
requires explicit capacity.
