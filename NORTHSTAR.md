# EngLoopKit Northstar

- **Created:** 2026-07-06
- **Last revised:** 2026-12-22
- **Owner:** EngLoopKit maintainers
- **Status:** LIVING
- **Audience:** small and medium-sized engineering teams without a centralized software
  factory, building and operating software that must improve for years

> One living authority evolved from EngLoopKit's original gathered build brief. Git
> retains every prior revision.

## Purpose and audience

Build **EngLoopKit**: a small Spec Kit **bundle** that encodes a repeatable way to build
software that lives for years and improves through incidents/post-mortems/repairs — while
being **deliberately efficient with tokens**. Use it to develop SEK, then dogfood it on itself.

For real engineers who **pay for tokens** and have no platform team, golden path, or
central CI policy to lean on. For them, ELK *is* the software factory, kept entirely in
their own repository: plain-text process memory, deterministic local gates, and the coding
agent they already use (VS Code, Copilot CLI/Agent Host, cloud agents, and other
skills-capable agents). The bet: drive quality with deterministic engines (SEK/Z3
exploration, tests, architecture checks) instead of LLM loops. Use Spec Kit's native
bug, idea and feature processes rather than pushing every change through a full specification.

ELK stays **harness-light** for frontier models while still serving the mainstream:
*engineer at the frontier, deliver to the mainstream*. It adds only what a capable model
cannot reliably supply on its own: durable text-file memory, deterministic verification, and
explicit owner decisions. Each stage contract keeps a thin core (Goal, Verification, Memory).
Detailed procedure moves into references that are loaded on demand, so teams on cheaper or
smaller models still get guidance (the *Scaffolding Paradox*). That guidance is kept or deleted
by measurement across model tiers, not by assumption. Whatever Spec Kit, the agent harness, or
the model now does well, ELK composes or deletes rather than re-implements.

## Enduring outcomes and non-negotiable invariants

- Explicit loops retain traceable direction, architecture, evidence, learning, and repair.
- Deterministic engines decide every mechanically verifiable gate; missing or ambiguous
  evidence fails closed **for the claim** (readiness, completion, acceptance), never for
  navigation.
- **The user can always select any ELK agent, in particular Incident → Postmortem →
  Repair.** ELK ships no agent hooks. Evidence gates live in explicit validators that
  record PASS or FAIL. The user decides when an incident is mitigated. Repair closure
  needs the specific gate and a successful retest, not whole-product readiness.
- Systems behavior comes from explicit generic contracts, never workload-shape heuristics.
- Final-vocabulary records are monotonic; root Northstar/Learnings stay living; numbered
  process memory lives under `.engloop/` (private in overlay mode), as plain Markdown found by search.
- Components remain domain-free and dependencies point from the vertical to components.
- EngLoopKit remains on the 1.x maturity runway until a maintainer explicitly
  authorizes 2.x; internal workflow-generation labels never imply a package major.

## Current direction

Deliver [REFACT002](.engloop/refactors/REFACT002_modernize-speckit-multiharness-advisory-hooks.md):
no agent hooks, explicit evidence gates, the current Spec Kit baseline,
stage contracts reduced to Goal/Verification/Memory, delivery to every supported harness
from one source, and a fast private overlay install. Prove it by installing ELK into a real
repository and running every stage there. [REFACT001](.engloop/refactors/REFACT001_ordered-engloop-v2.md)
and [SPEC001](specs/SPEC001-ordered-engloop-v2/spec.md) remain the ordered-loop foundation:
a proven scaffold runway, architecture-governed code, SEK behavioral proof,
delete-before-unit-test disposition, computed readiness, and strict operations.

## More of

- Deterministic validators, SEK/Z3 positive-and-negative conformance, and reproducible commands.
- Thin executable learning slices followed by governance and residue removal.
- Progressive learning retrieval and standalone roots with explicit local configuration.
- Stage contracts that state Goal, Verification, and Memory and trust the model with the steps.
- Deleting scaffolding whenever Spec Kit, the harness, or the model makes it unnecessary.
- One source rendered to every supported harness; installs that take minutes, not a platform team.

## Less of / stop

- Stop narrated readiness, unit tests that preserve residue, hidden fallbacks, numbered
  direction snapshots, and routine direction churn.
- Spend fewer tokens where a compiler, runner, solver, or architecture check can decide.
- Stop hooks that deny, block, or veto; session-bound gate state machines; parsing the
  user's wording to decide authority; and restrictive tool lists that only get in the way.
- Stop re-implementing what Spec Kit or the harness provides (install, upgrade, rendering).

## Boundaries

- EngLoopKit owns its bundle, extension, contracts, reusable components, and verified core.
- Spec Kit owns its host/workflow, extension lifecycle, and per-harness rendering; the agent
  harness owns sessions, permissions, and navigation. SEK owns model-based testing.
  Project-specific architecture checks belong to the project, not the bundle.
- Consumer application semantics stay in each consumer's model, configuration, and tests.

## Unresolved direction questions

- Which portable SEK release and measured gate budgets should v2 ratify first?
- Should Stage 04 yield to Spec Kit core `implement`, and Stages 11–13 to platform review
  automation, once the AgentSkills acceptance run has been evaluated? (Owner: keep for now.)
- Which ELK lanes stay as manual one-shots, and which become standing goals in the user's
  harness (for example "keep the code base healthy")?
- Which on-demand stage guidance measurably helps mainstream model tiers, and which can be
  deleted? Measure it with an evaluator (for example AgentSkills' full-eval harness) rather
  than assuming.

## Evidence for this revision

- 2026-12-22 revision: owner reports the biggest ELK failure is hooks refusing agent
  navigation. Deterministic replay showed Stage 20 `SessionStart` exits 2 in a fresh repo
  and Stage 21 denies writing the PM and `git status` for a plain-language request
  ([REFACT002](.engloop/refactors/REFACT002_modernize-speckit-multiharness-advisory-hooks.md)).
- Spec Kit 1.5.1: Copilot defaults to skills, whose renderer drops agent hooks and handoffs;
  runtime `events`, `specify bundle`, `extension update`, and `integration upgrade` are
  first-class. Copilot CLI/Agent Host loads custom agents and agent-scoped hooks but not
  prompt files.
- Lex Fridman Podcast #507 (Boris Cherny, Katelyn Lesse): good harness features let the model
  do what it wants the way the human wants; scaffolding is deleted as models improve; the
  simple thing (text files and grep) wins; formal methods verify invariants today.
- Audience: SMEs without a centralized software factory need the whole loop in their own
  repository with a short install.
- Owner strategy (2026-12-21): *Engineer at the frontier, deliver to the mainstream.* The
  *Scaffolding Paradox*: scaffolding that frontier engineers can drop may still help teams on
  constrained model budgets, so test whether scaffolding helps and remove it only when it no
  longer contributes.
- TTHP/workshop dogfooding exposed lexical-order, living-direction, and focused-root needs.
- PM001–PM004 bind computed readiness, method by class, behavior-level modelling, and
  model-derived rejection.
- **Spec Kit** (github/spec-kit): bundles compose existing components via `bundle.yml`;
  new commands come from **extensions** (`extension.yml` + `commands/*.md`, namespaced
  `speckit.<id>.*`). `specify bundle validate|build`.
- **Loop Engineering** (Addy Osmani, June 2026; Boris Cherny; Peter Steinberger): design
  the *system* that prompts the agent. Five components — **Trigger · Goal · Actions ·
  Verification · Memory**. Cycle Observe→Reason→Act→Evaluate. Andrew Ng's nested loops
  (minutes/hours/days). Captured in [docs/loop-engineering.md](docs/loop-engineering.md).
- **architecture-guard** (DyanGalih): architecture constitutions, drift → refactor tasks;
  used for the post-scaffold architecture stage.
- **tinyspec** (Quratulain-bilal): single-file flow for small repair items.
- **SEK** (stuartpa/sek): Z3 model explorer + xUnit test generator; powers the
  Verification stage (model → explore → generate) without spending tokens per test.
- Follow Spec Kit bundle/extension folder norms; package/release per Spec Kit.
- Every numbered artifact has a **prefix + monotonic number + brief title**.
- **Token efficiency** is woven throughout.
- When dogfooded on itself: **.NET 10 / C# / xUnit**, with SEK consumed as an
  independently versioned compatible product and no application-specific dependencies.
- Process memory uses `.engloop/`; bundle verification includes conformance/artifact
  evidence; model and exploration remain separate responsibilities in one feedback loop.
