# EngLoopKit v1.8 document standards

**Workflow generation:** Ordered EngLoop v2.
**Product SemVer:** EngLoopKit remains on the **1.x** line; this workflow ships as
v1.19.0. “v2” describes the workflow generation, not a v2.0 release.

Durable workflow memory lives in exactly one tracked hidden root:

```text
.engloop/
```

A governed root also has exactly one root `NORTHSTAR.md` and one root `LEARNINGS.md`.
Current `engloop/` and `.engloopkit/` roots are forbidden; the validator fails closed
rather than choosing or merging an alternate root.

## Private overlay mode

An explicit `engloopkit overlay install --mode overlay` creates this same process root
as **local-only** state. It writes local `.git/info/exclude` rules and ELK-owned local
Git hooks before creating managed files; it never edits tracked `.gitignore` or product
files. Overlay state is recorded in `.engloop-overlay/manifest.json` and can be packed
to a plain, hash-verified ZIP outside the repository. No secrets belong in an overlay
archive.

## Naming and counters

Numbered artifacts are monotonic, never reused, and incremented before creation. Most
use `<PREFIX><NNN>_<short-title>.md`; handoffs and Happy Minutes use
`HANDOFF<NNN>-<brief-kebab-description>.md` and
`HAPPY<NNN>-<brief-kebab-description>.md`. Increment the tracked
`.engloop/numbering-registry.md` counter **before** creating the artifact.

## Global prefixes

| Prefix | Produced by | Durable location | Meaning |
|---|---|---|---|
| `SPEC` | 04 Refactor | `specs/SPECxxx-*/` | Governed feature/refactor specification, plan, tasks, and implementation evidence. |
| `SCAF` | 02 Scaffold | `.engloop/scaffolds/` | Test-runway proof: same command pass → controlled failure → restored pass. |
| `ARCH` | 03 Architect | `.engloop/architecture/` | Long-lived architecture and component/vertical boundary decision. |
| `MODEL` | 05 Model | `.engloop/models/` | Independent stateful vertical behavior model. |
| `CORD` | 06 Explore | `.engloop/cord/` | Bounded exploration/generation evidence. |
| `COV` | 07 / 08 | `.engloop/coverage/` | Stage 07 functional evidence or Stage 08 whole-product readiness inventory. |
| `IN` | 20 Incident | `.engloop/incidents/` | Actual operating disruption, timeline, and local mitigations. |
| `PM` | 21 Postmortem | `.engloop/postmortems/` | Analysis of deliberately selected incident sets. |
| `HAPPY` | 23 Happy Minute | `.engloop/happy-minutes/` | A gratitude-first record of a wonderful outcome and readily available live/repository context. |
| `REFACT` | 40 Refactor Plan | `.engloop/refactors/` | One user-confirmed, North-Star-/architecture-aligned plan or `none-this-cycle`; Stage 04 implements its slices. |
| `DEADCODE` | 41 Dead code | `.engloop/deadcode/` | One high-certainty deletion proposal, its isolated proof, and explicit user decision. |
| `DBG` | 09 Debugger walk-through | `.engloop/debugger-walkthroughs/` | Per-chunk breakpoint/trigger evidence plus explicit engineer attestation at an exact HEAD. |
| `SIX` | 70 Six-pager create | `.engloop/six-pagers/` | Six-page narrative Markdown, generated DOCX, appendices, feedback, and rendered-page validation. |
| `PPT` | 71 PowerPoint create | `.engloop/presentations/` | Markdown-first visual deck, generated PPTX, evidence-derived graph assets, and rendered-slide validation. |
| `PAP` | 72 Academic paper create | `.engloop/academic-papers/` | Research-paper Markdown/BibTeX, generated PDF, figures/data, claim evidence, and rendered-page validation. |
| `HANDOFF` | 50 Handoff create | `.engloop/handoffs/` | Evidence-backed continuation packet for another chat window or engineering team. |

Compound utility command names use subject/action order (for example
`handoff-create`, `six-pager-create`, `powerpnt-create`, `academic-paper-create`, `overlay-pack`, `overlay-remove`, and `upgrade-elk`). Stable
single-word lifecycle command identities are not renamed merely to force a compound form.

## Local prefixes

| Prefix | Parent | Meaning |
|---|---|---|
| `MIT` | `IN` | Temporary stabilization action; never a permanent repair. |
| `LEARN` | `PM` | Accepted source learning retained with postmortem provenance. |
| `RPI` | `PM` | Concrete permanent repair item; must traverse 04 and applicable 05–08 gates. |

## Root direction and learning memory

- `NORTHSTAR.md` is one living, root-visible direction document. Git keeps its history;
  there is no numbered direction prefix.
- `LEARNINGS.md` is the one-page root recall map. It links to source-traceable cards under
  `.engloop/learnings/cards/`; Stage 42 clears a refresh obligation only after static and
  retrieval evidence pass.

## The readiness gate

> **READY is the output of Stage 08, never an agent claim.**

Stage 08 emits `PASS` only when every configured module has current architecture and
regression evidence, artifact-appropriate verification, and measured **95.00% line and
branch coverage**. A stateful domain vertical additionally requires an independent,
materially branching SEK model with model-derived legal and negative conformance. Any
missing, stale, or failing row produces **NOT READY**, never a navigation veto.

## Operations rule

The user raises an incident and decides mitigation. Preserve the decision as
`MITIGATED` with user attribution and the statement. Only technical stabilization
claims need independent health checks. A live patch is a `MIT`, not a repair.
Start postmortem analysis before mitigation if requested. Missing or stale evidence
limits claims; a handoff grants no new authority.

Stage 21 must consult current `NORTHSTAR.md` and the progressive
`LEARNINGS.md → RULE:<card-slug> → PMxxx/LEARNxxx` path, classify reinforced,
contradicted, and missing rules, and deterministically validate pyramid provenance and
applicable retrieval before completion. `NO-CHANGE` means no new accepted source learning;
any new `PMxxx/LEARNxxx` requires immediate living provenance coverage.
Stage 22 preserves the PM's recorded consultation. A later change of direction is
not a reason to rewrite historical approvals. Keep route and close records immutable.
Close only with the repair's exact passing executable check, a fresh process receipt
and a verified retest of the original complaint. Readiness, deployment and release
are separate decisions.

## Code-review response rule

Stage 11 retrieves the complete review and records the author's selection. Stage 12
addresses the selected item locally, without committing or pushing. Only Stage 13 may
post the exact reply or resolution the author approves. Verify current provider state
before and after. A timeout requires reconciliation, not a second submission.
