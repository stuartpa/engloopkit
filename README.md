# EngLoopKit (ELK)

> Ordered, evidence-gated engineering loops for long-lived software.

EngLoopKit is a [Spec Kit](https://github.com/github/spec-kit) product and bundle for
building, validating, operating, and evolving software without narrating progress as
proof. It is **Loop Engineering** applied to the full lifecycle: every stage has an
explicit trigger, goal, actions, verification, and durable memory.

> **SemVer policy:** The phrase **“Ordered EngLoop v2”** refers to the second
> *workflow/specification generation*, not a product major version. EngLoopKit remains
> on the **1.x** maturity runway for the foreseeable future: **v1.7.0** established
> the ordered baseline; review, handoff memory, and complete
> reusable debugger walkthroughs, generic readiness handoff, presentation generation, and
> no-ID overlay installation, complete PR review campaigns, resilient active-chat token-efficiency and postmortem hooks, direction/pyramid-bound operations learning, positive history, and distinct refactor planning/implementation agents ship as **v1.19.0**. No v2.0 release is implied.

The v1.8 workflow separates delivery/readiness, operations, stewardship, and local
overlay utility work into
ordered command lanes. A command number is a picker identity—not an automatic scheduler.
Ordinary handoffs are review-first (`send: false`). Incident → Postmortem → Repair
handoffs auto-send (`send: true`) to preserve the requested operations continuation.
Auto-send is not an editor scheduler or evidence acceptance: native binding must still
resolve the incident, and Stage 22 requires captured same-session repair intent and a
validated PM contract. Missing evidence remains a resumable blocker, never PASS.

Stage 20 captures the exact successfully written incident through its native
`PostToolUse` hook when current same-session repair intent exists. Outside a native
Stage 21 host, `operations-hook authorize postmortem --root . --request "Create the
postmortem for INnnn."` provides separate audited operator-command authority,
validates the incident analysis context, and derives the next create-new PM scope.
It does not impersonate a native session or accept stabilization or completion.

## Core principles

- **One process root:** tracked `.engloop/`, root `NORTHSTAR.md`, and root `LEARNINGS.md`.
  Legacy `engloop/` and `.engloopkit/` roots are rejected rather than merged.
- **Evidence, not narration:** only Stage 08 emits a readiness verdict. A product enters
  operations only after a current whole-product PASS inventory.
- **Verification follows artifact class:** generic components earn unit/property evidence;
  the stateful domain vertical earns independent SEK model/exploration/functional evidence.
- **Model-derived rejection:** a useful model proves both legal behavior and what the SUT
  refuses. Hand-written error assertions are not a substitute for model-derived negatives.
- **Components are generic:** non-domain runtime/BCL helpers live under language-appropriate
  component boundaries; the vertical composes them.

## The 29 commands

The released extension ID is **`engloop`**; product, bundle, and tool identity remain
**`engloopkit`**. Lexical picker order is the normal workflow order.

| Lane | Command | Responsibility |
|---|---|---|
| Delivery | `/speckit.engloop.01-northstar` | Create/evolve the one root living direction. |
| Delivery | `/speckit.engloop.02-scaffold` | Create a thin working slice and prove the test runway. |
| Delivery | `/speckit.engloop.03-architect` | Derive/govern long-lived architecture and component boundary. |
| Delivery | `/speckit.engloop.04-refactor` | Implement one accepted SPEC, REFACT plan slice, or repair scope without re-planning it. |
| Delivery | `/speckit.engloop.05-model` | Define independent stateful vertical behavior and rejection semantics. |
| Delivery | `/speckit.engloop.06-explore` | Explore bounded behavior and regenerate functional tests. |
| Delivery | `/speckit.engloop.07-validate` | Run generated-only functional validation and reachability. |
| Delivery | `/speckit.engloop.08-unittest` | Classify residue, add direct tests after disposition, compute sole readiness verdict. |
| Review advisory | `/speckit.engloop.09-debugger-walk-thru` | Prepare and track the engineer's recommended line-by-line debugger walkthrough; never block review preparation. |
| Review | `/speckit.engloop.10-codereview-prepare` | Minimize and validate the current PR after the current Stage 08 readiness PASS. |
| Review response | `/speckit.engloop.11-codereview-campaign` | Retrieve every current review conversation for one explicit PR, persist refresh history, and require human selection, classification, and priority without source/provider mutation. |
| Review response | `/speckit.engloop.12-codereview-address` | Address one exact current campaign item in the author checkout, validate it, and prepare a campaign-bound private candidate without provider mutation, commit, or push. |
| Review response | `/speckit.engloop.13-codereview-reply-resolve` | Inspect exact campaign/provider state, collect one informed approval, apply/reconcile one reply or resolution, and record provider evidence back into the persistent queue. |
| Operations | `/speckit.engloop.20-incident` | Stabilize a real disruption using mitigations under current North Star boundaries and immediately relevant learning cues. |
| Operations | `/speckit.engloop.21-postmortem` | Analyze incidents against current direction/pyramid rules; update provenance/retrieval or record explicit no-change; emit rule-bound RPIs. |
| Operations | `/speckit.engloop.22-repair` | Route/close permanent repair with exact Rule IDs, executable-gate evidence, Stage 04/applicable 05–08 gates, and current readiness. |
| Positive history | `/speckit.engloop.23-happy-minute` | Celebrate one wonderful outcome and preserve readily available live/runtime/repository context in a `HAPPY<NNN>-<description>.md` record. |
| Token efficiency | `/speckit.engloop.30-token-efficiency-analyze` | Read-only analysis of VS Code Copilot chat speed/context waste with compact Chronicle evidence and ranked repairs. |
| Token efficiency | `/speckit.engloop.31-token-efficiency-implement` | Implement only explicitly approved efficiency repairs with toolchain preflight and focused validation. |
| Stewardship | `/speckit.engloop.40-refactor-plan` | Work with the user to plan one North-Star- and architecture-aligned refactor; emphasize extracting generic/non-vertical code into components and make no product changes. |
| Stewardship | `/speckit.engloop.41-deadcode` | Propose one proven high-certainty DEADCODE candidate; remove it only after explicit user approval. |
| Stewardship | `/speckit.engloop.42-learnings-pyramid` | Condense source learnings into validated cards and retrieval evidence. |
| Continuation | `/speckit.engloop.50-handoff-create` | Create a numbered evidence-backed handoff for another chat window or engineering team. |
| Local utility | `/speckit.engloop.60-overlay-pack` | Pack a verified private local ELK overlay. |
| Local utility | `/speckit.engloop.61-overlay-remove` | Remove manifest-owned overlay state and restore prior hooks. |
| Publication | `/speckit.engloop.70-six-pager-create` | Build a six-page narrative Markdown memo and validated Word document. |
| Presentation | `/speckit.engloop.71-powerpnt-create` | Build a Markdown-first PPTX with collision-checked architecture/model graphs and rendered-slide validation. |
| Publication | `/speckit.engloop.72-academic-paper-create` | Build an evidence-backed systems paper in Markdown/BibTeX and a validated PDF. |
| Local utility | `/speckit.engloop.80-upgrade-elk` | Upgrade root-local ELK and its SEK dependency to the latest verified release, or report already current. |

Agents 30–31 require VS Code custom-agent hooks; the tracked workspace setting enables
them. Their ordered `UserPromptSubmit` activation works after selecting either agent in an
existing chat and short-circuits invalid entry before scope state is created. Agent 30 uses
the local Chronicle index when available; its absence is reported as a measurement
limitation. Organization policy that disables hooks makes both token agents fail closed
before analysis/implementation mutation; `PreToolUse` and Agent 31 `Stop` enforcement are
unchanged.

Stages 21–22 also require agent-scoped hooks. Their completion validators bind the named
PM/repair acceptance to current `NORTHSTAR.md`, `LEARNINGS.md`, living rule cards,
historical `PMxxx/LEARNxxx` provenance, and the selected RPI's executable gate. Stage 42
still handles broader backlog condensation; it is not a fallback for skipping pyramid
consideration during the dominant incident/postmortem/repair loop.

An affirmative `complete the PM and RPIs for the last incident` request binds the
highest recorded incident identity through the native Stage 21 hook without a question.
A stale unbound host/repair-intent pair can recover after a local tool upgrade from a
fresh affirmative request at the same HEAD, preserving historical bytes. Bound contracts,
recurrence gates, and readiness still require verification; autopilot is not permission
to fabricate PASS or physical completion.

CRB owns reviewer-side findings/comment publication; ELK Stages 11–13 own the author
response. Stage 11 uses one explicit tracked v2 adapter to prove complete paginated
discovery, persists immutable snapshots plus a refreshable queue, and requires explicit
human item selection/classification/priority. Write-ahead state recovers interrupted
snapshot/tracker/gate or human-decision updates without rediscovery. Complete discovery is
an inventory, never batch-mutation authority. Stage 12 consumes one exact non-stale campaign item, may edit
source only for `accepted-actionable`, runs declared validation, and emits a private
campaign-bound packet without provider/commit/push mutation. An external workflow owns
commit/push and any code-changing response needs a clean packet at the exact local/provider
head. Stage 13 cannot edit source; it requires the campaign and Stage 12 receipts, exact
non-mutating inspection, one fixed informed approval, exact read-back, and durable provider
receipt before advancing the queue. One per-item provider claim plus the campaign lease
prevents competing approved operations from both reaching the provider. A hash-bound Stage 13 completion receipt makes verified
success replayable after campaign advancement or transient-gate cleanup without another
provider call. Missing or ambiguous capability fails closed; ELK never guesses provider
semantics, uses stale/partial discovery, or calls CRB as a hidden runtime dependency.

Stage 20's operations-learning hook binds an explicit incident artifact when available,
but it is not allowed to disable the recovery conversation. Missing/malformed metadata,
unavailable hook state, or failed hook validation emits a structured
`learning-context-deferred` warning with `continue: true`; no failed gate is accepted or
deleted. The standalone `validate incident-context` command remains the fail-closed
authority for stabilization evidence.

Stage 21 keeps correctable invocation errors recoverable without weakening retrospective
acceptance. A plain-language request to start, continue, complete, or analyze an incident
postmortem can route to Stage 21 from the default agent or an explicitly requested Stage 20
delegation. Missing internal bindings enter read/search/question-only collection: Stage 21
presents plausible incident records, proposes the next registry-backed PM path, and asks
one concise confirmation. The operator never types internal flags. A trusted binder still
requires a stabilized incident, exact registry number, create-new path, confirmation,
HEAD, and tool identity before enabling edits. The original `postmortem-learning` Stop
validator remains the completion authority; collection/proposal/confirmation alone accept
no scope, analysis, repair, or closure.

## Readiness gate

Stage 08 is the only source of **READY / NOT READY**. Its PASS requires every explicit
module-inventory row to have current architecture and regression evidence plus at least
**95.00% measured line and branch coverage**. The stateful vertical additionally requires
an adequate independent model, material exploration, and model-derived negative
conformance. A green pilot, a test percentage from one suite, or an installed picker
never authorizes operations.

## Install a release

ELK v1.20.0 requires the **.NET 10 SDK/runtime**. The repository pins SDK `10.0.303`
and uses `EngLoopKit.slnx` as its only solution graph.

A released v1.20.0 artifact set contains four immutable assets:

1. `engloopkit.<version>.nupkg` — the root-local .NET tool (`engloopkit`);
2. `engloopkit-extension-<version>.zip` — the ordered Spec Kit extension (`engloop`);
3. `engloopkit-<version>.zip` — the composition-only bundle; and
4. `engloopkit-release-manifest-<version>.json` — exact platform, dependency, surface,
   artifact-name, and SHA-256 contract for the other three assets.

Install the tool into the **selected repository root** using its local tool manifest; do
not point agent hooks at a sibling build output:

```powershell
# From the consumer root, after downloading the released nupkg to <release-dir>.
dotnet new tool-manifest --force
dotnet tool install engloopkit --version 1.20.0 --add-source <release-dir>

# Install the exact released ordered extension archive.
specify extension add engloop --from <release-dir>/engloopkit-extension-1.20.0.zip
```

The extension’s `SessionStart` hook and command body both run:

```powershell
dotnet tool run engloopkit validate agent-entry --stage <exact-command-id> --root .
```

A consumer installs companion extensions explicitly when its accepted architecture uses
them; no tool, provider, framework, or fallback is guessed by EngLoopKit.

### SEK dependency for model-based stages

Stages 05–07 and relevant Stage 21–22 escape/repair work require the exact independent
SEK **v0.1.3** release: native .NET 10 `SpecExplorerKit.Tool`, matching `SpecExplorerKit.Modeling`, and
the Spec Kit extension with ID `sek`. Those stages load SEK's installed
`sek-cord-authoring` and `using-sek-to-generate-tests` skills and fail closed when they
are absent. Cord, binding, and generation documentation belongs to SEK, not ELK.

```powershell
pwsh scripts/ensure-sek-v0.1.3.ps1 -Root . -InstallExtension
```

ELK verifies the published v0.1.3 SHA-256 values before restore/install and fails closed
on a missing or mismatched asset. See the
[SEK installation documentation](https://stuartpa.github.io/sek/install/) for the
authoritative release contract.

## Development and release gates

For self-host development:

```powershell
dotnet build EngLoopKit.slnx -c Debug
dotnet test EngLoopKit.slnx -c Debug --no-build
pwsh scripts/prove-test-runway.ps1
pwsh scripts/generate-loop-tests.ps1
pwsh scripts/validate-functional.ps1
pwsh scripts/validate-readiness.ps1
pwsh scripts/validate-v2.ps1
pwsh scripts/validate-package.ps1
```

`validate-package.ps1` emits immutable artifact hashes only after the product readiness,
command/agent surface, package, and disposable install gates pass. See
[`specs/SPEC001-ordered-engloop-v2/`](specs/SPEC001-ordered-engloop-v2/) for the v2
contract and [`LEARNINGS.md`](LEARNINGS.md) for traceable operational lessons.
Functional validation and readiness collect generated-only coverage against the
hash-matched binding snapshot. Regenerate the suite if its source or binding no longer
matches the current evidence and Debug build. Functional validation records the report
paths and digests; its instrumented coverage is not a complete path disposition.
`validate reachability` writes `.engloop/out/unreached-paths.json` from the generated-only
report. Each reviewed direct-only group in `.engloop/coverage/reachability-disposition.json`
must match the current group `id` and `pathSetSha256`, name its reviewer, and state its
rationale with an authority path. Missing or stale reviews block readiness; intended
gaps must return through modeling and functional validation instead of receiving a waiver.

## Private overlay mode

Use overlay mode when ELK must remain local to an existing Git checkout. Overlay mode is
explicit at install time and does **not** modify tracked `.gitignore` or product files:

```powershell
# Do this in a private bootstrap directory OUTSIDE <git-root>.
$bootstrap = Join-Path $env:LOCALAPPDATA 'EngLoopKit\bootstrap\1.20.0'
New-Item -ItemType Directory -Force $bootstrap | Out-Null
Push-Location $bootstrap
dotnet new tool-manifest --force
dotnet tool install engloopkit --version 1.20.0 --add-source <release-dir>

# <release-dir> contains the downloaded .nupkg and extension .zip.
dotnet tool run engloopkit -- overlay install --mode overlay --root <git-root> `
  --tool-version 1.20.0 --tool-nupkg <release-dir>\engloopkit.1.20.0.nupkg `
  --extension-archive <release-dir>\engloopkit-extension-1.20.0.zip
Pop-Location
```

Do **not** first install the tool into `<git-root>` with `dotnet new tool-manifest`:
that would create `.config/dotnet-tools.json` before overlay mode can protect it. The
overlay transaction creates that root-local manifest itself, adds it to local Git excludes,
and installs the matching tool there. ELK derives the local archive identity from
authoritative Git metadata, so installation requires no operator-supplied IDs.

The transaction preflights collisions, writes `.git/info/exclude` before ELK files exist,
installs ELK-owned local `pre-commit`/`pre-push` hooks, and records every managed file in
`.engloop-overlay/manifest.json`. A normal commit/push then contains no overlay file.

Move local state between matching checkouts with:

```powershell
# After install, run these from <git-root>; its local tool is overlay-managed/ignored.
dotnet tool run engloopkit -- overlay verify --root .
dotnet tool run engloopkit -- overlay pack --root . --output <zip-outside-repository>

# Before another checkout has an overlay tool, run unpack from $bootstrap.
Push-Location $bootstrap
dotnet tool run engloopkit -- overlay unpack --root <other-checkout> `
  --input <zip-outside-repository>
Pop-Location
```

Download the published extension archive explicitly before installation; overlay install
does not fetch remote URLs. Archives are plain ZIPs by design and must not contain secrets. Pack/unpack reject
secret-like paths, tracked/colliding files, ZIP-slip entries, hash mismatches, base-revision
mismatches, and repository-origin mismatches. ELK manages ordinary Git-hook protection;
deliberately bypassing Git hooks is outside a repository-local tool’s protection.

For a repository that already owns local agent directories, prompts, or hooks, use the
explicit `--host-mode coexist` contract described in
[`docs/install-overlay.md`](docs/install-overlay.md). It preserves existing host files
byte-for-byte, adds only `speckit.engloop.*` entries, and chains existing local hooks.

## License

MIT — see [LICENSE](LICENSE).
