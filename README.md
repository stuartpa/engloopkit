# EngLoopKit (ELK)

> Ordered, evidence-gated engineering loops for long-lived software.

EngLoopKit is a [Spec Kit](https://github.com/github/spec-kit) product and bundle for
building, validating, operating, and evolving software without narrating progress as
proof. It is **Loop Engineering** applied to the full lifecycle: every stage has an
explicit trigger, goal, actions, verification, and durable memory.

> **SemVer policy:** Ordered EngLoop v2 names the workflow generation, not the
> package major. EngLoopKit 1.21.0 stays on the 1.x line.

The workflow separates delivery/readiness, operations, stewardship, and local
overlay utility work into
ordered command lanes. A command number is a picker identity—not an automatic scheduler.
Ordinary handoffs are review-first (`send: false`). Incident → Postmortem → Repair
handoffs request auto-send (`send: true`) on supporting hosts. Copilot CLI may ignore
`handoffs` and `argument-hint`; the instructions also name each next agent directly.

**ELK has no agent hooks.** The user can always select any ELK agent, in any order, in
any harness. Evidence gates are explicit validators that each agent runs as its
Verification step (for example `validate incident-context`, `validate postmortem-learning`,
and `validate repair-learning`). A failing validator blocks a *claim*, such as
"stabilized", "COMPLETE", or "closed", never navigation. See ARCH012.

## Core principles

- **One process root:** tracked `.engloop/`, root `NORTHSTAR.md`, and root `LEARNINGS.md`.
  Legacy `engloop/` and `.engloopkit/` roots are rejected rather than merged.
- **Evidence, not narration:** only Stage 08 emits a readiness verdict. Release
  readiness is separate from incident capture, user mitigation and repair verification.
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
| Review | `/speckit.engloop.10-codereview-prepare` | Minimize and validate the current PR, reporting readiness separately. |
| Review response | `/speckit.engloop.11-codereview-campaign` | Retrieve every current review conversation for one explicit PR, persist refresh history, and require human selection, classification, and priority without source/provider mutation. |
| Review response | `/speckit.engloop.12-codereview-address` | Address one exact current campaign item in the author checkout, validate it, and prepare a campaign-bound private candidate without provider mutation, commit, or push. |
| Review response | `/speckit.engloop.13-codereview-reply-resolve` | Inspect exact campaign/provider state, collect one informed approval, apply/reconcile one reply or resolution, and record provider evidence back into the persistent queue. |
| Operations | `/speckit.engloop.20-incident` | Record any situation the user raises, including non-outage feedback, and preserve their mitigation decision. |
| Operations | `/speckit.engloop.21-postmortem` | Analyze incidents against current direction/pyramid rules; update provenance/retrieval or record explicit no-change; emit rule-bound RPIs. |
| Operations | `/speckit.engloop.22-repair` | Close a repair on its own passing gate and a verified retest of the original complaint. |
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

Agent 30 uses the local Chronicle index when available; its absence is reported as a
measurement limitation.

Use ordinary language: “I can't tell which result to use” is enough for Stage 20.
“It's mitigated” records the user's decision, not a technical stability or fix claim.
Enter 21 before or after mitigation. A PM records the direction, rules and evidence
consulted. New learning does not strand an earlier repair: 22 reports changed guidance
and verifies the original rule, gate and complaint. See the [operations contract](docs/engineering-loop.md).

Use [Spec Kit's native processes](extensions/engloopkit/references/spec-kit.md)
for bug fixing, idea assessment and feature delivery. They are independent entry
points, not three mandatory steps. ELK carries context and checks; do not implement twice.

CRB owns reviewer-side findings and comment publication; ELK Stages 11–13 own the author
response. Stage 11 fetches every review thread read-only with the provider's own CLI or
MCP server into a private refreshable queue, and the author selects and triages one item.
Stage 12 addresses that item in the checkout without touching the provider, committing, or
pushing. Stage 13 shows the exact reply, posts it once after the author approves it in
chat, reads it back, and records the outcome in the queue.

## Readiness gate

Stage 08 is the only source of **READY / NOT READY**. Its PASS requires every explicit
module-inventory row to have current architecture and regression evidence plus at least
**95.00% measured line and branch coverage**. The stateful vertical additionally requires
an adequate independent model, material exploration, and model-derived negative
conformance. A green pilot, a test percentage from one suite, or an installed picker
does not establish product readiness.

## Install a release

ELK v1.21.0 requires Spec Kit **1.5.1** (Copilot commands layout) and the **.NET 10 SDK/runtime**. The repository pins SDK `10.0.405`
and uses `EngLoopKit.slnx` as its only solution graph.

A released v1.21.0 artifact set contains four immutable assets:

1. `engloopkit.<version>.nupkg` — the root-local .NET tool (`engloopkit`);
2. `engloopkit-extension-<version>.zip` — the ordered Spec Kit extension (`engloop`);
3. `engloopkit-<version>.zip` — the composition-only bundle; and
4. `engloopkit-release-manifest-<version>.json` — exact platform, dependency, surface,
   artifact-name, and SHA-256 contract for the other three assets.

For an existing checkout follow the [private overlay guide](docs/install-overlay.md).
For a new Spec Kit project use the explicit Copilot commands layout:

```powershell
specify init my-project --integration copilot --integration-options="--commands --events false"
```

Install the verified tool in a repository-local manifest, not globally. Extract the verified
extension zip outside the checkout and use `specify extension add --dev <extracted-directory>`.
The installer does this for overlays. Spec Kit owns the companion prompt stubs; ELK's canonical
sources are under `extensions/engloopkit/commands`. In the ELK development repo run
`pwsh scripts/validate-agent-surfaces.ps1 -Refresh` to regenerate them, or omit
`-Refresh` to check drift.

Select an agent directly or use a handoff if the host offers one. No entry check,
prior session or special wording is needed. Handoffs convey context, not authority.

A consumer installs companion extensions explicitly when its accepted architecture uses
them; no tool, provider, framework, or fallback is guessed by EngLoopKit.

### SEK dependency for model-based stages

Stages 05–07 and relevant Stage 21–22 escape/repair work require the exact independent
SEK **v0.1.4** release: native .NET 10 `SpecExplorerKit.Tool`, matching `SpecExplorerKit.Modeling`, and
the Spec Kit extension with ID `sek`. Those stages load SEK's installed
`sek-cord-authoring` and `using-sek-to-generate-tests` skills and fail closed when they
are absent. Cord, binding, and generation documentation belongs to SEK, not ELK.

```powershell
pwsh scripts/ensure-sek-v0.1.4.ps1 -Root . -InstallExtension
```

ELK verifies the published v0.1.4 SHA-256 values before restore/install and fails closed
on a missing or mismatched asset. See the
[SEK installation documentation](https://stuartpa.github.io/sek/install/) for the
authoritative release contract.

## Development and release gates

For self-host development initialize Spec Kit once in a clean ELK checkout.
`-Release` regenerates the binding, exercises both test suites under coverage
and verifies the actual packages. A stale or missing reachability review blocks packaging.

The build uses YamlDotNet 18.1.2. If a mirror lags, set `ELKOfflineYaml` to the
absolute path of `tools/net10.0/any/YamlDotNet.dll` extracted from the verified
`engloopkit.1.20.0.nupkg` release. The build checks that assembly's SHA-256 before
use. This does not change the NuGet cache, the dependency version or feed settings.

```powershell
specify init --here --force --integration copilot --script ps --ignore-agent-tools --integration-options="--commands --events false"
pwsh scripts/ensure-sek-v0.1.4.ps1 -InstallExtension
dotnet build EngLoopKit.slnx -c Debug
pwsh scripts/prove-test-runway.ps1
pwsh scripts/validate-v2.ps1 -Release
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

See [install, verify, pack, upgrade and remove](docs/install-overlay.md). The installer
checks the release manifest and exact package hashes. Git excludes and lightweight
local guards keep private files out of ordinary commits and pushes. No ELK agent hooks
or changes to tracked project inputs are required.

## License

MIT — see [LICENSE](LICENSE).
