[CmdletBinding()]
param(
    [string]$Root = (Join-Path $PSScriptRoot '..'),
    [string]$Version = '1.21.0',
    [string]$EmitReleaseManifest = '',
    [string]$OutDir = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Invoke-Checked {
    param(
        [string]$FilePath,
        [string[]]$Arguments,
        [string]$WorkingDirectory
    )

    Push-Location $WorkingDirectory
    try {
        & $FilePath @Arguments
        if ($LASTEXITCODE -ne 0) {
            throw "Command failed (exit $LASTEXITCODE): $FilePath $($Arguments -join ' ')"
        }
    }
    finally {
        Pop-Location
    }
}


$repoRoot = (Resolve-Path $Root).Path
Set-Location $repoRoot
Invoke-Checked 'dotnet' @('run', '--project', 'src/EngLoopKit.Tool/EngLoopKit.Tool.csproj', '--', 'readiness', 'status', '--root', '.') $repoRoot

if ([string]::IsNullOrWhiteSpace($OutDir)) {
    $OutDir = Join-Path $repoRoot '.engloop/out/release'
}
New-Item -ItemType Directory -Path $OutDir -Force | Out-Null

if ([string]::IsNullOrWhiteSpace($EmitReleaseManifest)) {
    $EmitReleaseManifest = Join-Path $repoRoot '.engloop/out/release-manifest.json'
}
New-Item -ItemType Directory -Path (Split-Path $EmitReleaseManifest -Parent) -Force | Out-Null

$catalogPath = Join-Path $repoRoot 'catalog.json'
$bundlePath = Join-Path $repoRoot 'bundle.yml'
$extensionManifestPath = Join-Path $repoRoot 'extensions/engloopkit/extension.yml'
$bundleText = Get-Content $bundlePath -Raw -Encoding UTF8
$extensionText = Get-Content $extensionManifestPath -Raw -Encoding UTF8
$catalog = Get-Content $catalogPath -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable

$escapedVersion = [regex]::Escape($Version)
$versionPattern = 'version:\s*"' + $escapedVersion + '"'
if ($bundleText -notmatch $versionPattern) { throw "bundle.yml is not pinned to $Version" }
if ($extensionText -notmatch $versionPattern) { throw "extension.yml is not pinned to $Version" }
if ($catalog.extensions[0].version -ne $Version) { throw "catalog.json is not pinned to $Version" }

$toolPackDir = Join-Path $OutDir 'tool'
$nupkgDir = Join-Path $OutDir 'nupkg'
$bundleBuildDir = Join-Path $OutDir 'bundle-build'
$bundleStageDir = Join-Path $OutDir 'bundle-stage'
$extensionZipPath = Join-Path $OutDir ('engloopkit-extension-' + $Version + '.zip')
$bundleZipPath = Join-Path $OutDir ('engloopkit-' + $Version + '.zip')
$releaseManifestAssetPath = Join-Path $OutDir ('engloopkit-release-manifest-' + $Version + '.json')

foreach ($dir in @($toolPackDir, $nupkgDir, $bundleBuildDir, $bundleStageDir)) {
    if (Test-Path $dir) { Remove-Item $dir -Recurse -Force }
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
}

# Tool artifact and isolated local-tool smoke validation.
Invoke-Checked 'dotnet' @('pack', 'src/EngLoopKit.Tool/EngLoopKit.Tool.csproj', '-m:1', '-c', 'Release', '-o', $nupkgDir, '--nologo') $repoRoot
$toolNupkg = Get-ChildItem $nupkgDir -Filter ("engloopkit.$Version*.nupkg") | Select-Object -First 1
if ($null -eq $toolNupkg) { throw "Failed to produce engloopkit.$Version tool nupkg." }

$isolatedToolPath = Join-Path $toolPackDir 'isolated-tool'
New-Item -ItemType Directory -Path $isolatedToolPath -Force | Out-Null
Invoke-Checked 'dotnet' @('tool', 'install', 'engloopkit', '--version', $Version, '--source', $nupkgDir, '--tool-path', $isolatedToolPath, '--no-cache') $repoRoot
$toolExecutableName = if ($IsWindows) { 'engloopkit.exe' } else { 'engloopkit' }
$toolExecutable = Join-Path $isolatedToolPath $toolExecutableName
if (-not (Test-Path -LiteralPath $toolExecutable -PathType Leaf)) { throw "Isolated tool executable was not created: $toolExecutable" }
Invoke-Checked $toolExecutable @('validate', 'installation', '--root', $repoRoot) $repoRoot
Copy-Item -LiteralPath $toolNupkg.FullName -Destination $OutDir -Force

# Extension artifact: exact extension folder payload.
if (Test-Path $extensionZipPath) { Remove-Item $extensionZipPath -Force }
Compress-Archive -Path (Join-Path $repoRoot 'extensions/engloopkit/*') -DestinationPath $extensionZipPath -CompressionLevel Optimal

# Bundle artifact: first-party extension is independently validated above.
Copy-Item $bundlePath (Join-Path $bundleStageDir 'bundle.yml') -Force
Copy-Item (Join-Path $repoRoot 'README.md') (Join-Path $bundleStageDir 'README.md') -Force
Invoke-Checked 'specify' @('bundle', 'validate', '--offline', '--path', $bundleStageDir) $repoRoot
Invoke-Checked 'specify' @('bundle', 'build', '--path', $bundleStageDir, '--output', $bundleBuildDir) $repoRoot
$builtBundle = Get-ChildItem $bundleBuildDir -Filter '*.zip' | Where-Object { $_.Name -eq ("engloopkit-$Version.zip") } | Select-Object -First 1
if ($null -eq $builtBundle) { throw "Spec Kit bundle build did not produce engloopkit-$Version.zip" }
Copy-Item $builtBundle.FullName $bundleZipPath -Force

# Agent surfaces: deterministic source/archive/disposable-install semantic gate.
# UI validation is intentionally outside the product contract.
$agentSurfaceEvidence = Join-Path $OutDir 'agent-surface-evidence.json'
Invoke-Checked 'pwsh' @(
    '-NoProfile', '-File', (Join-Path $repoRoot 'scripts/validate-agent-surfaces.ps1'),
    '-Root', $repoRoot, '-Version', $Version, '-OutputPath', $agentSurfaceEvidence,
    '-ExtensionArchive', $extensionZipPath, '-Tool', $toolExecutable, '-WithProcesses'
) $repoRoot
$agentEvidence = Get-Content $agentSurfaceEvidence -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
if ($agentEvidence.verdict -ne 'PASS') { throw 'Agent surface evidence is not PASS.' }

# Private overlay transactions: clean host, existing agent host, and chained hook coexistence.
Invoke-Checked 'pwsh' @(
    '-NoProfile', '-File', (Join-Path $repoRoot 'scripts/test-overlay.ps1'),
    '-Root', $repoRoot, '-ToolNupkg', $toolNupkg.FullName,
    '-ExtensionArchive', $extensionZipPath, '-Version', $Version
) $repoRoot

$toolHash = (Get-FileHash $toolNupkg.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
$extensionHash = (Get-FileHash $extensionZipPath -Algorithm SHA256).Hash.ToLowerInvariant()
$bundleHash = (Get-FileHash $bundleZipPath -Algorithm SHA256).Hash.ToLowerInvariant()
$commandIds = @([regex]::Matches($extensionText, '(?m)^\s*-\s+name:\s+"(?<id>speckit\.engloop\.[^"]+)"\s*$') | ForEach-Object { $_.Groups['id'].Value })

$catalog.extensions[0].sha256 = $extensionHash
$catalog | ConvertTo-Json -Depth 32 | Set-Content (Join-Path $OutDir 'catalog.json') -Encoding utf8NoBOM
Invoke-Checked $toolExecutable @('readiness', 'status', '--root', $repoRoot) $repoRoot

$summary = [ordered]@{
    schemaVersion = '1.0'
    capturedAtUtc = (Get-Date).ToUniversalTime().ToString('o')
    version = $Version
    sourceCommit = (git rev-parse HEAD)
    platform = [ordered]@{
        dotnetSdk = [ordered]@{ minimum = '10.0.0'; pinned = '10.0.405' }
        targetFramework = 'net10.0'
        solution = 'EngLoopKit.slnx'
    }
    artifacts = [ordered]@{
        tool = [ordered]@{ name = $toolNupkg.Name; sha256 = $toolHash }
        extension = [ordered]@{ name = [IO.Path]::GetFileName($extensionZipPath); sha256 = $extensionHash }
        bundle = [ordered]@{ name = [IO.Path]::GetFileName($bundleZipPath); sha256 = $bundleHash }
    }
    commands = [ordered]@{ count = $commandIds.Count; ids = $commandIds }
    dependencies = [ordered]@{
        sek = Get-Content 'extensions/engloopkit/sek-release.json' -Raw | ConvertFrom-Json -AsHashtable
    }
    gates = [ordered]@{
        bundleValidate = 'PASS'
        bundleBuild = 'PASS'
        toolInstallValidate = 'PASS'
        agentSurfaceEvidence = 'agent-surface-evidence.json'
        overlayCleanAndCoexistTransactions = 'PASS'
    }
    policy = 'Deterministic source/archive/disposable-install validation only. No UI validation or editor automation.'
    catalogChecksumSet = $true
}
$summary | ConvertTo-Json -Depth 32 | Set-Content $EmitReleaseManifest -Encoding utf8NoBOM
$summary | ConvertTo-Json -Depth 32 | Set-Content $releaseManifestAssetPath -Encoding utf8NoBOM
Write-Output "VALIDATE_PACKAGE_PASS manifest=$EmitReleaseManifest"
