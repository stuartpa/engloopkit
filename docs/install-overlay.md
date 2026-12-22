# Private Copilot overlay

Use ELK inside an existing Git checkout without adding its process memory or tool
files to the project. The target must be a normal Git repository with a commit and
repository-local hooks, not a linked worktree. Use PowerShell 7, Git, the .NET 10
runtime and a compatible SDK, and `specify --version` reporting `specify 1.5.1`.
Run from a trusted ELK 1.21.0 checkout, not from inside the target.

## Install and verify

Review `git status --short` and record the initial state, including untracked
files. Do not create a local tool manifest in the target first. A clean host has
no `.specify`, `.github/agents`, `.github/prompts`, `.vscode/settings.json`,
ELK root files or active Git hooks. Other instructions, skills, and untracked
design inputs can stay. Spec Kit creates **workspace settings that auto-approve
its PowerShell and Bash helpers**. Review the release and scripts before use.

```powershell
$target = (Resolve-Path '<existing repository>').Path
$installer = (Resolve-Path '.\extensions\engloopkit\scripts\Update-EngLoopKit.ps1').Path
git -C $target status --short
pwsh -NoProfile -File $installer -Root $target -InstallOverlay -WithProcesses
if ($LASTEXITCODE) { throw 'Overlay install failed; check the diagnostic before retrying.' }
Push-Location $target
try {
    dotnet tool run engloopkit -- overlay verify --root . --mode all
    if ($LASTEXITCODE) { throw 'Overlay verification failed.' }
    dotnet tool run sek -- version
    git status --short
} finally { Pop-Location }
```

Expect `OVERLAY_INSTALL_PASS`, `OVERLAY_VERIFY_PASS`, `sek 0.1.4` and the same Git
status as before. The script obtains the latest stable GitHub release, verifies
the ELK and SEK artifacts, runs the bootstrap tool outside the checkout, and
installs both tools locally. `-WithProcesses` adds the bundled `bug` and `assess`
extensions. Omit it for a smaller setup. Core spec-driven development is included.

For a pinned offline install, use `-ReleaseDirectory <folder>` containing the exact
release manifest, tool `.nupkg` and extension `.zip` from the same release. Verify
the manifest digest against GitHub before use. `-SekAssets <folder>` accepts the
three pinned SEK release files (`SpecExplorerKit.Tool.0.1.4.nupkg`,
`SpecExplorerKit.Modeling.0.1.4.nupkg`, `spec-kit-sek.zip`); otherwise the installer
fetches them from the published URLs. Keep these folders outside the target.

### Existing host

Use `-InstallOverlay -HostMode coexist` **without** `-WithProcesses` for an existing
Spec Kit Copilot **commands** host. ELK does not switch a skills host or replace its
settings. Existing hooks are chained and restored. Conflicting ELK, SEK, agent,
root document or local manifest paths are errors; do not delete those files to get
past preflight. Install optional processes separately only with the host owner's
approval. Do not change integrations or options on someone else's behalf.

## Work and recovery

Select `speckit.engloop.01-northstar` in a fresh Agent Host chat. For an incident,
select `speckit.engloop.20-incident`, `speckit.engloop.21-postmortem` or
`speckit.engloop.22-repair` at any time. In Copilot CLI use `--agent <exact-name>`
if the host ignores handoff metadata. An incomplete record never traps you in a stage.
An ELK handoff carries evidence, not permission to implement. The user decides
mitigation. See [process choices](../extensions/engloopkit/references/spec-kit.md).

The manifest records private roots. Never put secrets in the overlay. It is
**not encrypted**. Use explicit paths to search ignored `.engloop/` files.
Register new private paths outside owned roots **before creating them**, never
an entire shared directory, a tracked file or an existing handoff. For example:

```powershell
# Run in the target.
dotnet tool run engloopkit -- overlay register --root . --directory specs/001-example
dotnet tool run engloopkit -- overlay status --root .
dotnet tool run engloopkit -- overlay pack --root . --output <new-private-zip-outside-repo>
dotnet tool run engloopkit -- overlay verify --root . --mode all
```

`pack` checks Git protection and refreshes hashes after intentional edits. For an
unexpected `overlay-manifest-file-mismatch`, inspect before packing; never hand-edit
hashes. Git guards check staged paths and the actual refs being pushed without
running .NET. They are not server policy and do not undo a leak.

To move an archive, use the **matching released tool installed outside the new
checkout**: `engloopkit overlay unpack --root <checkout> --input <zip>`. Origin
and base revision must match. Never overlay an active installation. Check status,
verify and resume from the restored records. Restore the prior checkout or
archive if validation fails; do not discard the original.

For an existing 1.19.0 or 1.20.0 overlay, first pack it using its original tool,
then run the **new** installer from outside without `-InstallOverlay`. `-CheckOnly`
reports availability. Upgrade keeps the registered paths, records and prior hooks.
Only the ELK-owned clean host uses native `specify integration upgrade copilot`.
Local archives use `specify extension add --dev` after verification because
`extension update` resolves catalog entries rather than pinned local bytes.
On failure, verify the previous version and retain the backup.

## Remove

Pack first. Inspect `overlay status` for every owned root including registered
work, and review the local hook chain. Removal deletes those private files,
including the incident history and the local tool manifest. Only after the owner
has explicitly confirmed the exact repository and revision, run from the target:

```powershell
dotnet tool run engloopkit -- overlay remove --root . --confirm 'REMOVE-OVERLAY:<RepositoryId>@<BaseRevision>'
git status --short
```

Require `OVERLAY_REMOVE_PASS`. Check that pre-existing files, excludes and hooks
are unchanged. Neither pack nor removal rewrites repository history.
