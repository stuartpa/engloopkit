[CmdletBinding()]
param(
    [switch]$SkipCanary,
    [switch]$Release
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Set-Location $repositoryRoot

if ((& specify --version | Out-String).Trim() -ne 'specify 1.5.1') {
    throw 'Builds require specify-cli==1.5.1.'
}
if (!(Test-Path .specify/integration.json)) {
    throw 'Initialize the development host with specify init --here --force --integration copilot --integration-options="--commands --events false" first.'
}
& "$repositoryRoot\scripts\ensure-sek-v0.1.4.ps1" -Root $repositoryRoot -InstallExtension
if ($LASTEXITCODE) { throw 'Pinned SEK setup failed.' }

function Invoke-Step {
    param(
        [string]$Name,
        [scriptblock]$Action
    )

    Write-Host "==> $Name" -ForegroundColor Cyan
    & $Action
}

Invoke-Step -Name 'dotnet build (.slnx graph)' -Action {
    dotnet build 'EngLoopKit.slnx' -c Debug
    if ($LASTEXITCODE -ne 0) { throw 'EngLoopKit.slnx build failed.' }
}

if (!$Release) {
    Invoke-Step -Name 'dotnet test (.slnx graph)' -Action {
        dotnet test 'EngLoopKit.slnx' -c Debug --no-build --no-restore
        if ($LASTEXITCODE -ne 0) { throw 'EngLoopKit.slnx test failed.' }
    }
}

Invoke-Step -Name 'tool validate root/config/commands/agent-surfaces' -Action {
    dotnet run --project 'src/EngLoopKit.Tool/EngLoopKit.Tool.csproj' -- validate root --root .
    if ($LASTEXITCODE -ne 0) { throw 'validate root failed.' }

    dotnet run --project 'src/EngLoopKit.Tool/EngLoopKit.Tool.csproj' -- validate config --root .
    if ($LASTEXITCODE -ne 0) { throw 'validate config failed.' }

    dotnet run --project 'src/EngLoopKit.Tool/EngLoopKit.Tool.csproj' -- validate commands --root .
    if ($LASTEXITCODE -ne 0) { throw 'validate commands failed.' }

    dotnet run --project 'src/EngLoopKit.Tool/EngLoopKit.Tool.csproj' -- validate agent-surfaces --root .
    if ($LASTEXITCODE -ne 0) { throw 'validate agent-surfaces failed.' }
}

if (-not $SkipCanary) {
    Invoke-Step -Name 'Spec Kit preservation canary' -Action {
        & "$repositoryRoot\scripts\test-spec-kit-agent-preservation.ps1" -SpecKitVersion '1.5.1'
        if ($LASTEXITCODE -ne 0) { throw 'Spec Kit preservation canary failed.' }
    }
}

if ($Release) {
    # Readiness runs the generated suite and both halves of the direct suite under coverage.
    Invoke-Step -Name 'generate from the current binding' -Action {
        & "$repositoryRoot\scripts\generate-loop-tests.ps1"
        if ($LASTEXITCODE) { throw 'Generation failed.' }
    }
    Invoke-Step -Name 'whole-product readiness' -Action {
        & "$repositoryRoot\scripts\validate-readiness.ps1"
        if ($LASTEXITCODE -ne 0) { throw 'Readiness gate failed.' }
    }

    Invoke-Step -Name 'immutable release packaging' -Action {
        & "$repositoryRoot\scripts\validate-package.ps1" -Version '1.21.0'
        if ($LASTEXITCODE -ne 0) { throw 'Package gate failed.' }
    }
}

Write-Host 'VALIDATE_V2_PASS' -ForegroundColor Green
