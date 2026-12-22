# Changelog

All notable changes to EngLoopKit are documented here. This project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.21.0] - 2026-12-22

### Changed

- **ELK ships no agent hooks** ([ARCH012](.engloop/architecture/ARCH012_no-agent-hooks-explicit-validators.md)).
  Removed all 65 agent-scoped hook entries, `target: vscode` and fixed tool lists.
  Direct stage selection does not depend on the host supporting handoff buttons.
  Evidence gates are now explicit validators that each agent runs as its Verification
  step; they block claims, never navigation. `validate agent-surfaces` rejects any `hooks`
  field (`forbidden-agent-hooks`).
- Stages 20–22 were rewritten as short Goal/Verification/Memory contracts that name their
  validators (`incident-context`, `postmortem-learning`, `repair-learning`).
- Stages 11–13 use the provider's own CLI or MCP server, a private queue file, and
  in-chat author approval before any provider write, instead of hook-driven gates.
- Stages 30–31 keep their read-only and approved-scope boundaries as contract text.
- The .NET SDK pin moved to 10.0.405.
- Spec Kit 1.5.1 renders the 29 agents from their command sources. Use the
  commands layout for Copilot, plus optional native bug and assessment processes.
- Record user-declared mitigation separately from technical stability. Close a repair
  with its own passing gate and verified original complaint retest, independently
  of a release. Preserve the direction and learnings consulted when work overlaps.
- Private overlays include the numbering registry and pinned SEK 0.1.4 assets.
  Lightweight Git guards no longer require a .NET process on each commit or push.
  A Python example proves the pytest runway and real-process model-derived replay.

## [1.20.0] - 2026-12-22

### Fixed

- Updated YamlDotNet to 18.1.2 to address GHSA-r5w3-c3gf-w53h.
- Collect non-empty generated-only coverage from the matching Core binding and record
  functional report digests; reject stale generated bindings and symbols.
- Reject unverified reachability disposition instead of reporting a false success.
- Incident and postmortem workflows preserve explicit operator intent and recover
  interrupted routing while keeping stabilization and authorization gates distinct.
- Repair routing preserves immutable history and supports bounded, fresh structured
  proof supplements without treating routing as closure.
- Stage 21 exposes and describes the SDK/CLI `ask_user` confirmation form as well as
  the VS Code question tool; explicit requests to analyze one named incident bind
  directly without an unnecessary confirmation.
- Stage 21 postmortem collection no longer deadlocks on Copilot CLI/SDK hosts. PascalCase
  hooks on those hosts receive Claude-compatible tool names (`Read`, `Grep`, `Glob`, `Bash`,
  `Write`, `Edit`, `AskUserQuestion`) and `tool_result.text_result_for_llm` without a
  `tool_use_id`, so reads and the `ask_user` confirmation were denied and the route could
  never bind. The guard now canonicalizes host tool names, permits `view`/`grep`/`glob`/
  `tool_search_tool`/`ask_user` during read-only collection, and binds the exact
  `ask_user` confirmation form (`title: Confirm postmortem`, fixed `enum` options, exact
  question `message`) from the host's `User responded: <option>` result. Declines,
  free-form, reordered, or altered forms still never authorize.

## [1.19.0] - 2026-09-07

### Fixed

- Resolved broad command/agent-surface validation from the installed ELK command
  root when the source-extension root is absent; missing roots now emit actionable
  diagnostics instead of `DirectoryNotFoundException`.
- Preserved an unquoted postmortem path ending in sentence punctuation as the exact
  `.md` route, while rejecting malformed paths rather than binding a nonexistent `.md.` file.
- Separated operations evidence acceptance from user conversation/navigation: incomplete
  Incident, Postmortem, and Repair context retains safe read/search/question and Stage 50
  escalation paths, reports correlation/remediation, and never claims completion.

## [1.18.0] - 2026-09-06

### Fixed

- Restored the ordered 29-command `commands.ids` contract in the canonical release
  manifest and made the updater reject missing, duplicate, malformed, or count-mismatched
  command catalogs before any local tool, extension, registry, agent, or prompt mutation.
- Added complete pre-mutation validation for ELK/SEK artifact identities and SHA-256
  fields used by the upgrade transaction.
- Added a release requirement that the final immutable tool, extension, and manifest pass
  a disposable prior-stable v1.16.0 → v1.18.0 upgrade with `ELK_UPGRADE_PASS` and exact
  installed command/agent/prompt surfaces.

## [1.17.0] - 2026-09-05

### Added

- Added `speckit.engloop.11-codereview-campaign`: one explicit tracked provider adapter
  retrieves every current PR review conversation with complete-pagination proof, stores
  immutable refresh snapshots, and maintains a persistent private queue that preserves
  unchanged decisions, marks changed decisions stale, retains missing items, and never
  mutates source or provider state.
- Added exact human selection, classification, and priority receipts before any item can
  enter remediation. Model proposals are advisory; no first-item, batch, provider,
  identity, or fallback inference is allowed.
- Added public schemas/templates for complete provider discovery, campaign trackers, and
  campaign receipts. The tracked adapter protocol is now
  `engloop-review-response-v2`, requiring `discover`, `inspect`, explicit mutation
  capabilities, and provider-specific declarative discovery metadata.

### Changed

- Renumbered author remediation to `speckit.engloop.12-codereview-address` and provider
  publication to `speckit.engloop.13-codereview-reply-resolve`. Both stages require the
  exact current campaign tracker/item, non-stale human decision, and hash-bound campaign
  receipt; old Stage 11/12 aliases are not retained.
- Stage 13 inspection, approval display, mutation request, provider read-back, and final
  tracker transition now bind the exact campaign tracker hash and item ID. Verified
  provider success records packet/fix/provider receipts in the persistent queue; unknown
  outcomes still reconcile with one marker and never blindly retry.
- Expanded the deterministic source/archive/disposable-install surface to 29 commands and
  32 review-first handoffs while remaining on the 1.x product maturity line.

### Fixed

- Serialized refresh, triage, downstream binding, and provider-success queue advancement
  through one campaign-scoped lock. Stage 13 now revalidates the exact currently selected
  item under that lock, so contention leaves tracker bytes unchanged and a stale second
  completion cannot overwrite an accepted transition.
- Added validated write-ahead recovery for Stage 11 snapshot/tracker/gate installation and
  human selection/triage updates, preserving exact decisions across process interruption.
- Added a session-indexed Stage 11 completion receipt so success remains exactly reportable
  after its transient gate is deleted, without repeating provider discovery.
- Moved Stage 13 queue advancement into the guarded apply while it owns a durable per-item
  provider claim and campaign lease; competing approved operations can no longer both
  reach the provider, and durable rejection cleanup never permits a mutation retry.
- Serialized Stage 13 apply and Stop with the same session-operation lock, preventing gate
  cleanup from racing completion-receipt persistence after provider success.
- Added a hash-bound Stage 13 completion receipt so a crash after campaign advancement or
  transient-gate cleanup can replay verified success without repeating provider mutation.
- Bound a host-confirmed Stage 21 postmortem in the same tool turn as confirmation,
  including correlated failure recovery, so collection no longer requires an unrelated
  follow-up prompt before analysis can begin.

## [1.16.0] - 2026-09-03

### Added

- Added `speckit.engloop.11-codereview-address` as the author-side response entry point
  for one explicitly selected current review thread. It may make the smallest source/test
  repair and run repository-declared validation, then emits one ignored immutable response
  packet; it cannot post, resolve, vote, commit, push, rearrange the checkout, or edit
  Git/tool/config/adapter/response-authority control state. After external commit/push, a
  new clean Stage 11 refresh packet is required before publication.
- Added `speckit.engloop.12-codereview-reply-resolve` as a separate provider-authority
  stage. It has no source-edit tools, requires the validated fix on authoritative provider
  head for resolution, rejects dirty/pre-commit packets, displays the exact
  trusted Stage 11 completion receipt and
  packet/reply/operation/principal/evidence in a canonical message, and collects one
  non-replaceable fixed-option approval only after a hash-bound non-mutating provider
  inspection succeeds.
- Added the generic `engloop-review-response-v1` tracked provider-adapter contract with
  hash-bound artifact, mandatory read-only inspection, bounded timeout, pre-attempt identity, exact read-back, durable
  receipts, operation-specific reply/resolution proof, tamper-checked idempotency,
  outcome-unknown reconciliation, and no blind retry. CRB remains the
  reviewer-side product and is external evidence, not an ELK runtime dependency.

### Fixed

- Completed natural-language Stage 21 routing: ordinary postmortem requests enter a
  read/search/question-only collector, propose the next registry-backed PM path, and bind
  only from a host-issued confirmation receipt. Direct and delegated lifecycle hooks are
  equivalent, and checked-in agents are now semantically compared with command sources.

## [1.15.4] - 2026-09-03

### Fixed

- Fixed the remaining Stage 21 continuation path from `v1.15.3`: when a valid
  postmortem gate already exists, unrelated command-style options no longer trigger
  postmortem scope parsing, and supplying only `--incidents` or only `--postmortem`
  no longer terminates the active chat.
- A partial relevant scope update now preserves the valid identity-bound gate but writes
  an ignored denial-only marker. `PreToolUse` denies all tools and Stop accepts no
  completion until the complete original incident/PM pair passes the existing argument,
  HEAD, assembly, manifest, and package checks. Plain text cannot clear the marker, and
  missing values are never inferred from the previous gate.
- Added regression coverage for existing incident/postmortem/repair continuations,
  corrupt suspension state, exact reactivation, invalid/null tool identity, and both
  in-process and compiled hook dispatch.

## [1.15.3] - 2026-08-31

### Fixed

- Made user-invocable Agents 30 and 31 usable after selection in an existing chat and
  after compaction by moving activation to an ordered `UserPromptSubmit` chain. A
  root-local JSON entry hook emits the current `AGENT_ENTRY_OK` marker before Agent 30
  activates its analysis guard or Agent 31 loads and initializes its approved scope.
- Bound prompt activation to a transient, ignored, single-use receipt containing the
  exact stage, safe session identity, same-event UTC ticks, and Git HEAD. Rejected,
  stale, mismatched, corrupt, or replayed activation cannot create scope or evidence.
- Preserved Agent 30's one-artifact read-only boundary and Agent 31's valid-analysis,
  explicit unique `TE-Rxxx` approval, source-state, prerequisite, path, command, and
  finalized-evidence gates. Wildcards, ranges, duplicates, machine repair IDs, unknown
  repairs, stale analysis, unresolved prerequisites, and commit/deployment/global
  mutation remain blocked.
- Prevented missing or malformed Stage 21 `--incidents` / `--postmortem` context from
  terminating the active chat. The hook now reports exact remediation, accepts no scope
  or completion, and a new PreToolUse guard denies all tools until both valid options are
  resubmitted; strict postmortem-learning completion validation is unchanged.

## [1.15.2] - 2026-08-30

### Fixed

- Kept Stage 20 incident chats available when an operations-learning hook cannot resolve
  `--incident` or encounters malformed input, unavailable state/storage, identity drift,
  or failed incident-context validation. Incident hook failures now return a structured
  `learning-context-deferred` warning with `continue: true` instead of terminating chat.
- Preserved the evidence boundary: failed incident gates are neither accepted nor deleted,
  the authoritative `incident-context` validator still rejects unsupported stabilization
  claims, and Stage 21/22 learning and repair completion gates remain fail closed.
- Migrated CI to the current Node 24-based `checkout`, `setup-dotnet`, and `setup-python`
  action majors before GitHub removes the Node 20 compatibility runtime.

## [1.15.1] - 2026-08-20

### Fixed

- Clarified the `/speckit.engloop.04-refactor` picker description so installed users see
  the same implementation-only boundary enforced by its agent: accepted SPEC/REFACT/repair
  slice, binding North Star/architecture guidance, and no re-planning.

## [1.15.0] - 2026-08-20

### Changed

- Stage 40 now requires an explicit refactor scope and uses profile-bounded strategy:
  `point` is the fail-closed default for one small local/component extraction,
  `bounded` permits one subsystem, and explicit `deep` permits repository-wide analysis
  into one phased campaign. A versioned hook binds profile/scope to the session; selected
  model family, pricing, token budget, and thinking level are unavailable and never inferred.
- Renamed Stage 40 from `/speckit.engloop.40-refactor` to
  `/speckit.engloop.40-refactor-plan`. It now works with the user to read and cite the
  configured North Star, applicable architecture decisions, Component Pattern, and
  relevant learnings; classify vertical/component responsibilities; and record one
  confirmed, ordered REFACT plan without changing product code.
- Clarified `/speckit.engloop.04-refactor` as implementation-only. It rereads the current
  North Star and governing architecture, requires an accepted SPEC/REFACT/repair slice,
  implements only that slice, and routes changed direction, architecture, or scope back
  to Stages 01, 03, or 40 instead of silently re-planning.

### Added

- `/speckit.engloop.23-happy-minute` creates a gratitude-first
  `HAPPY<NNN>-<brief-description>.md`. The user's description is sufficient; the agent
  captures readily available live/runtime and explicitly supplied repository context,
  labels missing details `NOT-PROVIDED`, redacts sensitive data, and optionally hands
  reusable positive learnings to Stage 42 without turning the moment into a gate.

## [1.14.0] - 2026-08-17

### Added

- Stage 21 direction/Learnings-Pyramid completion gate: current root hashes, stable
  `RULE:<card-slug>` dispositions, explicit pyramid update/no-change, historical
  source-card coverage, applicable retrieval PASS, and RPI executable-gate contracts.
- Stage 22 route/close repair acceptance records binding PM hash, Rule IDs, current
  direction/pyramid hashes, exact executable gate, durable gate PASS evidence, and
  current Stage 08 readiness.
- Versioned `postmortem-learning` and `repair-learning` validators plus agent-scoped
  prompt/Stop hooks and synthetic contradiction acceptance tests.
- Mandatory Stage 21 SEK test-escape analysis and Stage 22 model/CORD scenario repair
  acceptance when the incident cause belongs to the stateful vertical.
- `/speckit.engloop.50-handoff-create` with `HANDOFF<NNN>-<description>.md` continuation
  packets for another chat window or engineering team.
- `/speckit.engloop.80-upgrade-elk`, which reports already-current or upgrades root-local
  ELK plus its exact SEK dependency from hash-verified release manifests with rollback.
- `/speckit.engloop.41-deadcode`, which records one high-certainty `DEADCODExxx`
  deletion proposal, asks for candidate-specific approval, records rejection before
  searching again, and never changes current source before approval.
- Exact native .NET 10 SEK v0.1.3 tool, Modeling package, and Spec Kit extension pins.

### Changed

- Stage 20 now consults current North Star boundaries and immediately relevant learning
  cues when safe, or records an explicit emergency deferral for Stage 21.
- Updated PM source identity from legacy `LRNxxx` template wording to the deterministic
  `PMxxx/LEARNxxx` contract.
- Migrated every executable/model/test project to `net10.0`, pinned SDK `10.0.303`,
  and made `EngLoopKit.slnx` the authoritative local/CI build and test graph.
- Replaced the former Stage 50 session-note utility with the handoff creation workflow.
- Renamed stewardship Stage 40 to `40-refactor`, moved Learnings Pyramid to Stage 42,
  and expanded the exact surface from 23 to 25 commands / 29 handoff edges.

## [1.13.1] - 2026-08-06

### Fixed

- Renamed internal PowerShell helpers to approved `ConvertTo-*` verbs so the shipped
  token-efficiency scripts load without VS Code/PowerShell analyzer diagnostics.
- Made overlay removal retry only transient Windows sharing violations and record each
  child move immediately, so a mid-directory lock remains fully rollback-safe.

## [1.13.0] - 2026-08-05
### Added

- `/speckit.engloop.30-token-efficiency-analyze`: read-only VS Code Copilot chat-speed
  and token/context analysis using Chronicle/session-store evidence when available,
  labeled proxies otherwise, stable repair IDs, and one compact analysis JSON.
- `/speckit.engloop.31-token-efficiency-implement`: implements only explicitly approved
  Agent 30 repairs, favors open-standard Agent Skills, preflights one declared toolchain
  path, stores full logs outside chat, validates the touched slice first, and never
  commits/pushes without a separate user request.
- Shipped compact JSON evidence templates, an open-standard `SKILL.md` template, and a
  deterministic declared JavaScript package-manager preflight that selects
  `corepack pnpm` only when direct pnpm is absent and Corepack verification succeeds.
- Exact ordered handoff-target validation in both the trusted tool and release script.

### Changed

- Renumbered stewardship to `40-refactor-scan` / `41-learnings-pyramid`, overlay utilities to `60-overlay-pack` /
  `61-overlay-remove`, and publication agents to `70-six-pager-create`,
  `71-powerpnt-create`, and `72-academic-paper-create`.
- Expanded the current exact surface from 21 to 23 commands and the review-first
  handoff graph from 27 to 28 edges.

## [1.12.0] - 2026-07-24

### Added

- `/speckit.engloop.60-six-pager-create`: authors an evidence-backed Amazon-style
  six-page narrative in Markdown, converts it to DOCX with Pandoc, and validates the
  actual rendered six-page body plus appendices.
- `/speckit.engloop.62-academic-paper-create`: authors an original systems research paper
  in Markdown/BibTeX with architecture/mechanism/evaluation rigor, converts it to PDF,
  and validates claims, citations, figures, experiments, and rendered pages.
- `SIXxxx` and `PAPxxx` numbering/artifact roots.

### Changed

- Renumbered PowerPoint creation to `/speckit.engloop.61-powerpnt-create`.
- PowerPoint graph contracts now treat connector labels as first-class geometry, require
  collision preflight, and require visual inspection of PNGs rendered from the actual PPTX.
- Expanded the exact agent surface from 19 to 21 commands; the handoff graph remains 27
  edges because all Stage 60–62 publication agents are natural terminals.

## [1.11.3] - 2026-07-24

### Changed

- Stage 09 debugger walkthrough is advisory and never blocks Stage 10.
- Stage 10 entry requires only the current, HEAD-bound Stage 08 readiness PASS.
- Missing, stale, blocked, pending, or incomplete DBG evidence may be recorded as advisory
  context but cannot prevent code-review preparation.

## [1.11.2] - 2026-07-23

### Fixed

- Coexist overlay installation now supports repositories whose SpecKit `.registry` and
  `extensions.yml` are tracked. ELK uses SpecKit's supported extension materialization,
  then restores repository-owned host metadata byte-for-byte before success.
- Removal from tracked-registry hosts deletes only manifest-owned ELK paths and does not
  invoke SpecKit registry mutation.
- Direct and immutable integration tests prove tracked registry, extensions metadata,
  repository-owned agents/prompts, Git status, and prior hooks remain unchanged.

## [1.11.1] - 2026-07-23

### Fixed

- Overlay install no longer requires operators to understand or supply product/repository
  IDs. It uses the generic local product identity `engloop-overlay` and derives the stable
  archive identity from Git `origin`, or the root commit when no origin exists.
- Overlay unpack also derives the same identity when an explicit legacy ID is not supplied.

## [1.11.0] - 2026-07-23

### Added

- Generic `engloopkit readiness emit`: Stage 08 emits a checked, hashed readiness record
  bound to the exact Git HEAD and evidence path for Stage 10 consumption.
- `/speckit.engloop.60-powerpnt-create`: creates a Markdown-first Marp deck and PPTX that
  starts with the North Star, drills through boxes-and-lines architecture, explains
  focused 5–9-node model behavior graphs, and appends straight-line generated test paths.
- `PPTxxx` numbering and `.engloop/presentations/` artifact storage.

### Changed

- Stage 09 debugger walkthrough is available as soon as Stage 02 proves the runway and
  may be repeated at any later HEAD. Earlier ledgers remain historical and become stale
  when code changes.
- Stage 10 alone requires both the final current-HEAD walkthrough ledger and the generic
  current readiness record emitted by Stage 08.
- Expanded the exact surface from 18 to 19 commands and from 27 to 28 handoffs.

## [1.10.0] - 2026-07-22

### Added

- `/speckit.engloop.09-debugger-walk-thru`: requires an engineer-led, line-by-line
  debugger walkthrough for every executable changed-code chunk before review preparation.
- Numbered `DBGxxx` walkthrough ledgers with exact base/HEAD, chunk boundaries,
  debugger/breakpoint/trigger evidence, and non-delegable per-chunk engineer attestation.
- Debugger-neutral setup: use explicit repository/user authority; after one bounded setup
  failure, offer a reusable repo-local debugger `SKILL.md` and create it only with approval.

### Changed

- Moved code-review preparation from Stage 09 to Stage 10.
- Required workflow is Stage 08 readiness → Stage 09 debugger walkthrough → Stage 10
  review preparation. Product edits at Stage 10 invalidate evidence and return through
  Stages 08 and 09.
- Expanded the exact agent surface from 17 to 18 commands and from 25 to 27 handoffs.

## [1.9.1] - 2026-07-21

### Fixed

- Overlay removal now quarantines non-empty registered directories child-first before
  deleting their empty roots, with path/operation/exception diagnostics on access failure.
- Install/unpack now persist exact pre-install hook bytes or an explicit absence marker
  under overlay-owned state. Removal restores non-ELK hooks and pre-existing ELK wrappers
  byte-for-byte before reporting success.
- Legacy overlays without authoritative hook-baseline metadata preserve an ambiguous ELK
  wrapper rather than silently weakening repository protection.

## [1.9.0] - 2026-07-21

### Added

- `/speckit.engloop.09-codereview-prepare`: minimizes and validates an explicitly
  selected GitHub/Azure DevOps PR, identifies current reviewers, and records only
  current-PR, source-linked recurring technical review concerns.
- `/speckit.engloop.51-overlay-remove` and `engloopkit overlay remove`: require an exact
  target-bound confirmation token, remove manifest-owned installation and dynamically
  registered paths, remove the ELK exclude block/wrappers, restore prior hooks, and
  preserve unrelated coexist-host files.

### Changed

- Renumbered overlay pack from Stage 09 to `/speckit.engloop.50-overlay-pack`.
- Expanded the exact custom-agent surface from 14 to 17 commands and from 24 to 25
  review-first handoffs; Stages 31, 40, and 51 are terminal agents.

## [1.8.2] - 2026-07-19

### Fixed

- Added `engloopkit overlay register` as the single explicit runtime ownership registry
  for model directories and generated destinations selected after overlay installation.
- Registration atomically reconciles `.engloop-overlay/manifest.json` and the ELK block
  in `.git/info/exclude`, rejecting paths already tracked, staged, or present in history
  since the overlay baseline.
- Staged/push verification now applies registered ownership with case-insensitive,
  slash-normalized matching, while unregistered product source remains trackable.
- Stage 05 and Stage 06 now require explicit registration before creating overlay-local
  model or generated outputs outside `.engloop/`.

## [1.8.1] - 2026-07-15

### Fixed

- Added explicit `--host-mode coexist` for repositories that already own local agent
  directories, prompts, or hooks. Existing host agent/prompt files are preserved
  byte-for-byte; ELK owns only exact `speckit.engloop.*` entries.
- Existing local hooks are preserved as `*.elk-prior`; the ELK wrapper invokes the
  preserved hook before overlay verification.
- Coexist mode requires an existing local Spec Kit host and rejects tracked shared
  registration files or exact ELK-owned name collisions.

## [1.8.0] - 2026-07-13

### Added

- **Private overlay mode** for an existing Git repository. Explicit
  `engloopkit overlay install --mode overlay` uses local `.git/info/exclude` and
  ELK-owned local hooks so managed ELK files stay out of ordinary commits and pushes.
- `engloopkit overlay verify`, `pack`, and `unpack`: path-safe, hash-verified,
  repository-identity-bound transfer of registered overlay state in one plain ZIP.
  Overlay archives are deliberately unencrypted and reject secret-like paths.
- `/speckit.engloop.09-overlay-pack`, an explicit pack agent. Install and unpack remain
  tool features because their target root may not yet have agents.

### Security / isolation

- Overlay mode never edits tracked `.gitignore` or workload files, never merges with an
  existing ELK/Spec Kit surface, and fails closed on tracked-path, hook, origin, base
  revision, archive path, hash, or collision ambiguity.
- Normal Git hooks protect commits/pushes; deliberate hook bypass is documented as outside
  repository-local protection rather than claimed impossible.

## [1.7.0] - 2026-07-13

### Added

- Ordered EngLoop workflow generation: thirteen exact `speckit.engloop.*` commands
  spanning delivery/readiness (01–08), operations (20–22), and stewardship (30–31).
  The product remains on the **1.x** SemVer maturity line; “v2” names the workflow
  generation, not a v2.0 release.
- One canonical tracked `.engloop/` process root, root `NORTHSTAR.md`, root
  `LEARNINGS.md`, explicit v2 configuration, deterministic test-runway evidence, and
  evidence-gated ordered transition state.
- Independent stateful SEK model, bounded exploration, portable generated conformance
  suite with legal and model-derived rejection paths, and whole-product measured 95/95
  readiness inventory.
- Deterministic, non-UI agent-surface validation: source/archive/disposable-install
  semantic comparison, exact 13 command/agent/prompt identities, tool/subagent policy,
  review-first handoffs, and local-tool entry rejection. ELK never launches, reads, or
  automates an editor UI for validation.

### Changed

- Product/bundle/tool identity remains `engloopkit`; the installed ordered command
  extension is `engloop`, yielding the `speckit.engloop.*` namespace.

## [1.5.0] - 2026-07-06

### Changed

- **Readiness Gate: the vertical self-model criterion is now stated at behavior granularity**
  (PM003/IN003). A vertical is usually a pipeline whose assemblies are *stages*; the self-model
  criterion is satisfied by **one representative end-to-end self-model** (MDL + CRD) that exercises
  the vertical's observable behavior against a real SUT, plus the tool's sample conformance loops —
  internal stages are validated transitively. A bespoke model *per assembly* is **not** required and
  is discouraged as theatre (per PM002). Pure value-type vertical modules are verified like
  components. **The ≥95% line & branch coverage requirement stays per module** — this only fixes
  *where the "modelled + explored" evidence lives*, never the coverage bar.

### Why

- Post-mortem **PM003** (incident **IN003**): applying v1.4.0 to a pipeline vertical (a compiler +
  engine) read as "model each internal assembly," which would be tautological theatre. The fix states
  the granularity so neither theatre nor under-verification is expressible.

## [1.4.0] - 2026-07-06

### Changed

- **Readiness Gate now sets the verification method by module class** (refines v1.3.0). Every module
  still requires **≥95% line & branch**, architecture conformance, and green suites, but *how* it is
  verified follows the ARC002 litmus test:
  - **Component** (`components/*`, domain-free) → **unit / property tests**; **no `MDL`/`CRD`** (a
    model of pure code is tautological and inviting one is the PM001 failure in disguise).
  - **Vertical** (`src/*`, domain behavior) → a SEK **`MDL`** + **`CRD`** that **generates**
    conformance tests (SEK self-modelling).
  - **Precondition:** generic/domain-free code still in the vertical is an **ARC002 violation & a
    gate FAIL** — extract it to a component first. This is how a self-hosting tool becomes honestly
    self-validating: factor the generics out, and the residual vertical is the real domain surface
    to model.
- The Readiness Inventory (`coverage` command + `COV` template) gains a **Class** column; PASS rules
  branch on class. `model`/`explore` commands and the `using-sek-to-generate-tests` skill now say:
  **don't model pure components — extract and unit-test them; model only the domain vertical.**

### Why

- Post-mortem **PM002** (incident **IN002**): the v1.3.0 gate demanded `MDL`+`CRD` for *every* module
  including pure components, which is meaningless for domain-free code and invites fake models. The
  fix keys the verification *method* to the module *class* without lowering the bar.

## [1.3.0] - 2026-07-06

### Added

- **The Readiness Gate — a Definition of Ready-for-Incidents** (`docs/standards.md` + the
  `coverage` command). "Ready for incidents" / "ready to operate" is now the **output of a gate,
  never a claim an agent narrates.** A project is ready **iff** every module (each `components/*`
  component **and** the vertical) is modelled (`MDL`), explored (`CRD`), covered **≥95% line &
  branch** (measured with real tooling), architecture-conformant, and green. Until the gate PASSes,
  the required status is **NOT READY**.
- `/speckit.engloopkit.coverage` reworked to be **whole-product**: it builds a per-module
  **Readiness Inventory** table (no module omitted; an untested module is `0% / FAIL`), runs real
  coverage tooling, computes an explicit **PASS/FAIL gate verdict** (new Step 3.5), and emits a
  gated report — the PASS/"ready" template is unreachable unless every inventory row passes. The
  `COV` template carries the inventory + verdict.
- **Anti-narration rule** added to the `coverage`, `incident`, and `postmortem` commands, the
  extension README, and the `using-sek-to-generate-tests` skill: readiness may be stated only by
  reporting a PASSing gate.

### Why

- Post-mortem **PM001** (incident **IN001**): a consumer project was declared "ready for incidents"
  after only the architecture stages + one pilot component, with nothing else modelled/explored and
  coverage never measured. Root cause: the Stage 5 → Stage 6 transition was narrated, not gated.
  This release makes that class of failure mechanically impossible.

## [1.2.0] - 2026-07-06

### Added

- **The component pattern** as an enforced architectural principle
  (`docs/component-pattern.md`): non-vertical code (generic building blocks that wrap the
  language runtime/BCL) lives in a language-appropriate folder (C# `components/`, Go
  `internal/`, …) as components; the vertical composes them. EngLoopKit applies it to itself
  and *causes every governed repo to adopt it*.
- `/speckit.engloopkit.architect` now **establishes and enforces** the vertical/component
  boundary (mandatory step + governed rule); `/speckit.engloopkit.refactor-scan` gains a
  decision-tree branch that **converges** toward it (extract one leaked component per cycle).
- EngLoopKit's own core split into components: `EngLoopKit.Components.Numbering`
  (monotonic counters) and `EngLoopKit.Components.StateMachine` (generic guarded machine);
  `EngLoopKit.Core` (the vertical) composes them.
- Conformance tests couple the principle to reality (commands must enforce it; the repo must
  follow it). Suite now 42 tests.

## [1.1.0] - 2026-07-06

### Added

- **Configurable artifact root.** Artifact paths are now written `<ARTIFACT_ROOT>/`
  (default `docs/`). A project whose `docs/` is a published documentation site can
  override the root to a dedicated folder (recommended: `engloop/`) so process
  artifacts never leak into the published site. Documented in `docs/standards.md`;
  each command carries an artifact-root note.
- **`BRG` prefix** for bridging-stage records (implementation-state / parity / audit
  notes produced during Stage 1, before the architecture stage).

### Changed

- `docs/standards.md` and `docs/numbering-registry.md` parametrized to the artifact root
  and extended with `BRG`.

## [1.0.0] - 2026-07-06

### Added

- Initial EngLoopKit bundle (`bundle.yml`) composing the `engloopkit` extension with
  `architecture-guard` and `tinyspec`.
- `engloopkit` extension with nine loop-stage commands: `seed`, `architect`, `model`,
  `explore`, `coverage`, `incident`, `postmortem`, `repair`, `refactor-scan`.
- Document standards and numbering registry (SEED, SP, ARC, MDL, CRD, COV, IN, MIT,
  PM, LRN, RPI, REF).
- Templates for every produced artifact.
- Docs: the engineering loop, Loop Engineering alignment, token efficiency.
- SEK dogfood walkthrough.
