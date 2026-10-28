[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$TargetRoot,
    [string]$Configuration = 'Debug',
    [switch]$UseInstalledTool
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$target = (Resolve-Path -LiteralPath $TargetRoot).Path
$project = Join-Path $repoRoot 'src/EngLoopKit.Tool/EngLoopKit.Tool.csproj'
$manifestPath = Join-Path $target '.config/dotnet-tools.json'
$assemblyPath = Join-Path $repoRoot "src/EngLoopKit.Tool/bin/$Configuration/net10.0/engloopkit.dll"

$gitRoot = (& git -C $target rev-parse --show-toplevel 2>$null | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($gitRoot)) {
    throw 'TargetRoot must be an existing Git repository root.'
}
$gitRoot = (Resolve-Path -LiteralPath $gitRoot).Path
if (-not [string]::Equals($gitRoot, $target, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'TargetRoot must be the exact Git repository root.'
}
if (-not (Test-Path -LiteralPath (Join-Path $target '.engloop/config.json') -PathType Leaf)) {
    throw 'Target repository does not have an ELK .engloop/config.json.'
}
if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) {
    throw 'Target repository has no root-local ELK dotnet tool manifest.'
}

$toolManifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$targetVersion = [string]$toolManifest.tools.engloopkit.version
if ([string]::IsNullOrWhiteSpace($targetVersion)) {
    throw 'Target tool manifest does not pin an engloopkit version.'
}

if (-not $UseInstalledTool) {
    Push-Location $repoRoot
    try {
        & dotnet build $project --configuration $Configuration --nologo "-p:Version=$targetVersion"
        if ($LASTEXITCODE -ne 0) { throw 'Could not build the HANDOFF019 hook probe.' }
    }
    finally {
        Pop-Location
    }
    if (-not (Test-Path -LiteralPath $assemblyPath -PathType Leaf)) {
        throw 'Built engloopkit assembly was not found.'
    }
}

$sessionId = 'HANDOFF017-probe-' + [Guid]::NewGuid().ToString('N')
$sha256 = [Security.Cryptography.SHA256]::Create()
try { $sessionHashBytes = $sha256.ComputeHash([Text.Encoding]::UTF8.GetBytes($sessionId)) }
finally { $sha256.Dispose() }
$sessionHash = [BitConverter]::ToString($sessionHashBytes).Replace('-', '').ToLowerInvariant()
$stateDirectory = Join-Path $target '.engloop/out/postmortem-context'
$ownedPaths = @(
    (Join-Path $stateDirectory "$sessionHash.json"),
    (Join-Path $stateDirectory "$sessionHash.json.cancelled"),
    (Join-Path $stateDirectory "$sessionHash.confirmation.json"),
    (Join-Path $stateDirectory "$sessionHash.binding.json"),
    (Join-Path $stateDirectory "$sessionHash.binding-failure.json")
)
if ($ownedPaths | Where-Object { Test-Path -LiteralPath $_ }) {
    throw 'Generated probe session unexpectedly collides with existing state.'
}

function Invoke-Hook {
    param([string]$Action, [hashtable]$Payload)

    $json = $Payload | ConvertTo-Json -Depth 12 -Compress
    if ($UseInstalledTool) {
        Push-Location $target
        try { $output = $json | & dotnet tool run engloopkit -- operations-hook $Action postmortem }
        finally { Pop-Location }
    }
    else {
        $output = $json | & dotnet $assemblyPath operations-hook $Action postmortem
    }
    if ($LASTEXITCODE -ne 0) { throw "Hook probe command failed: $Action" }
    $text = $output | Out-String
    try { return $text | ConvertFrom-Json }
    catch { throw "Hook probe returned non-JSON output during $Action." }
}

try {
    $start = Invoke-Hook 'start' @{
        cwd = $target
        session_id = $sessionId
    }
    if ($start.hookSpecificOutput.hookEventName -ne 'SessionStart' -or
        $start.hookSpecificOutput.additionalContext -notmatch 'OPERATIONS_LEARNING_GUARD_ACTIVE' -or
        $start.PSObject.Properties.Name -contains 'systemMessage') {
        throw 'SessionStart did not return guard guidance as event-specific additionalContext.'
    }

    $initialize = Invoke-Hook 'initialize' @{
        cwd = $target
        session_id = $sessionId
        prompt = 'Please start a postmortem for a known incident.'
    }
    $initializeMessage = if ($initialize.PSObject.Properties['systemMessage']) { [string]$initialize.PSObject.Properties['systemMessage'].Value } else { '' }
    if (-not [string]::IsNullOrWhiteSpace($initializeMessage) -or
        -not (Test-Path -LiteralPath (Join-Path $stateDirectory "$sessionHash.json") -PathType Leaf)) {
        throw 'Normal collection activation emitted a warning or failed to retain collection state.'
    }

    $stopped = Invoke-Hook 'stop' @{
        cwd = $target
        session_id = $sessionId
    }
    $stoppedJson = $stopped | ConvertTo-Json -Depth 12 -Compress
    $stopMessage = if ($stopped.PSObject.Properties['systemMessage']) { [string]$stopped.PSObject.Properties['systemMessage'].Value } else { '' }
    if (-not [string]::IsNullOrWhiteSpace($stopMessage) -or
        $stopped.continue -ne $true -or
        $stoppedJson -match 'POSTMORTEM_LEARNING_OK' -or
        -not (Test-Path -LiteralPath (Join-Path $stateDirectory "$sessionHash.json") -PathType Leaf)) {
        throw 'Stop emitted a warning, accepted completion, or discarded active collection state.'
    }

    foreach ($toolName in @('read_file', 'vscode_askQuestions')) {
        $result = Invoke-Hook 'guard' @{
            cwd = $target
            session_id = $sessionId
            tool_name = $toolName
            tool_input = @{}
        }
        if ($result.hookSpecificOutput.permissionDecision -ne 'allow') {
            throw "Expected collection-mode allow decision for $toolName."
        }
        if ($result.PSObject.Properties.Name -contains 'systemMessage') {
            throw "PreToolUse returned a visible systemMessage for allowed $toolName."
        }
    }

    $denied = Invoke-Hook 'guard' @{
        cwd = $target
        session_id = $sessionId
        tool_name = 'apply_patch'
        tool_input = @{ input = 'probe-only' }
    }
    if ($denied.hookSpecificOutput.permissionDecision -ne 'deny') {
        throw 'Collection mode did not deny a protected write.'
    }
    if ($denied.PSObject.Properties.Name -contains 'systemMessage') {
        throw 'PreToolUse returned a visible systemMessage for the protected-write decision.'
    }

    $terminalDenied = Invoke-Hook 'guard' @{
        cwd = $target
        session_id = $sessionId
        tool_name = 'run_in_terminal'
        tool_input = @{ command = 'git status --short' }
    }
    if ($terminalDenied.hookSpecificOutput.permissionDecision -ne 'deny') {
        throw 'Stage 21 collection unexpectedly allowed run_in_terminal.'
    }
    $terminalReason = [string]$terminalDenied.hookSpecificOutput.permissionDecisionReason
    if ($terminalReason -notmatch 'no action ran' -or
        $terminalReason -notmatch 'Continue with read, search, or vscode_askQuestions' -or
        $terminalReason -match 'binder|Stage 22|provide one confirmation') {
        throw 'The run_in_terminal denial did not provide the expected recoverable policy result.'
    }
    if ($terminalDenied.PSObject.Properties.Name -contains 'systemMessage') {
        throw 'PreToolUse returned a visible systemMessage for the run_in_terminal denial.'
    }

    Write-Output 'HANDOFF019_PROBE_PASS startAdditionalContext=1 lifecycleWarnings=0 allowed=2 denied=2'
    $mode = if ($UseInstalledTool) { 'installedTool' } else { 'sourceBuild' }
    Write-Output "ELK_HOOK_PROBE_MODE=$mode"
    Write-Output 'This verifies ELK hook output against the selected workspace; use VS Code Chat there to verify the real prompt UI and selected-answer delivery.'
}
finally {
    foreach ($path in $ownedPaths) {
        if (Test-Path -LiteralPath $path -PathType Leaf) { Remove-Item -LiteralPath $path -Force }
    }
}