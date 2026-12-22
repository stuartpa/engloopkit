# EngLoopKit ordered workflow extension

This directory is the first-party **ordered command extension** for the EngLoopKit
product. Its installed extension ID is **`engloop`**, producing the ordered
`/speckit.engloop.*` picker surface; the product, bundle, repository, .NET tool, and
release identity remain **`engloopkit`**.

Tested with **Spec Kit CLI 1.5.1** and the **.NET 10 SDK/runtime**. Use the Copilot
commands layout, not the default skills layout. ELK uses `EngLoopKit.slnx`
as its authoritative solution graph; SEK v0.1.4 is a native .NET 10 external
dependency.

> **Versioning clarification:** “Ordered EngLoop v2” is the *workflow generation /
> specification name*, not a SemVer major release. The product remains on the **1.x**
> maturity runway: this package is **v1.21.0**; “v2” remains workflow terminology only,
> not v2.0.

## Ordered command lanes

| Lane | Commands | Purpose |
|---|---|---|
| Delivery/readiness | `01-northstar` → `08-unittest` | Direction, runway, architecture, accepted-plan implementation, behavior model, exploration, functional validation, final readiness. |
| Review advisory | `09-debugger-walk-thru` | Prepare and track a recommended engineer-led walkthrough without blocking Stage 10. |
| Review | `10-codereview-prepare` | Minimize and validate the current PR and report readiness separately. |
| Review response | `11-codereview-campaign` → `12-codereview-address` → `13-codereview-reply-resolve` | Retrieve every current PR conversation into a persistent queue, require human triage, address one exact item, then inspect/approve/apply one provider response and record its receipt. |
| Operations | `20-incident` → `22-repair` | Record user-raised incidents, learn, and verify repairs against the original symptom. |
| Positive history | `23-happy-minute` | Record gratitude for a wonderful outcome plus readily available live/runtime/repository context; never turn the moment into a gate. |
| Token efficiency | `30-token-efficiency-analyze` → `31-token-efficiency-implement` | Diagnose VS Code Copilot chat speed/context waste, then implement only approved repairs. |
| Stewardship | `40-refactor-plan`, `41-deadcode`, `42-learnings-pyramid` | Work with the user to plan one North-Star-/architecture-aligned component refactor (`point` is the safe default), propose proven dead code, or condense accepted learnings. |
| Continuation | `50-handoff-create` | Capture a numbered evidence-backed handoff for another chat window or engineering team. |
| Local utility | `60-overlay-pack`, `61-overlay-remove` | Pack or completely remove manifest-owned local overlay state. |
| Publication | `70-six-pager-create` | Create a six-page narrative Markdown memo and validated Word document. |
| Presentation | `71-powerpnt-create` | Create an evidence-backed Markdown-first PPTX with collision-checked architecture/model/test-path graphics. |
| Publication | `72-academic-paper-create` | Create an evidence-backed systems research paper in Markdown/BibTeX and validated PDF. |
| Local utility | `80-upgrade-elk` | Upgrade ELK and its pinned SEK dependency to the latest verified release, or report already current. |

All 29 agents can be selected directly. Stage 21 is also model-invocable for
plain-language requests. The host owns permissions and navigation. There are no
ELK agent hooks, session bindings or prompt grammars. A handoff conveys context,
not authority to edit, deploy or publish. Stages 11-13 use a private queue and the
provider's CLI or MCP tools with approval and read-back for each provider change.

## Install

Install the released extension archive through Spec Kit after installing the matching
root-local `engloopkit` .NET tool manifest:

```powershell
specify init my-project --integration copilot --integration-options="--commands --events false"
cd my-project
specify extension add --dev <extracted-extension-directory>
```

Use a single `.engloop/` root, `NORTHSTAR.md`, `LEARNINGS.md` and `.engloop/config.json`.
For an existing repository use the private overlay installer instead of forcing an init.
Read procedures and templates in `.specify/extensions/engloop/`. Search `.engloop/`
explicitly; an ordinary repository search can skip ignored overlay files.

## Readiness

Stage 08 alone produces READY / NOT READY. A PASS requires every configured module to
meet its artifact-appropriate verification method, current architecture/regression
evidence, and measured **95% line + branch coverage**. The domain vertical additionally
needs independent model-derived legal and rejection conformance.

See the root [README](../../README.md) and
[`SPEC001 Ordered EngLoop v2`](../../specs/SPEC001-ordered-engloop-v2/spec.md) for the
complete contract.

## License

MIT.
