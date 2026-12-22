[CmdletBinding()]
param(
    [string]$Root = (Join-Path $PSScriptRoot '..'),
    [string]$Version = '1.21.0',
    [string]$SpecKitVersion = '1.5.1',
    [string]$ExtensionArchive,
    [string]$Tool,
    [string]$OutputPath,
    [switch]$Refresh,
    [switch]$SkipDisposableFixture,
    [switch]$WithProcesses
)

# No UI validation: compare a real Spec Kit rendering, including its body, with the tracked projection.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $Root).Path
if (!$OutputPath) { $OutputPath = Join-Path $root '.engloop/out/agent-surface-evidence.json' }
if ($Refresh -and ($SkipDisposableFixture -or $ExtensionArchive)) { throw 'Refresh requires a render from source.' }
$fixture = Join-Path ([IO.Path]::GetTempPath()) ('elk-render-' + [guid]::NewGuid().ToString('N'))
$commands = Join-Path $root 'extensions/engloopkit/commands'
$report = [ordered]@{ version=$Version; specKitVersion=$SpecKitVersion; verdict='FAIL'; installed=$false; processes=$false }

function Invoke-Specify {
    $output = & specify @args 2>&1
    if ($LASTEXITCODE) { throw "specify $args failed: $($output -join ' ')" }
    $output
}

function Test-Surface([string]$Directory) {
    foreach ($check in 'commands','agent-surfaces') {
        & $Tool validate $check --root $Directory
        if ($LASTEXITCODE) { throw "$check validation failed in $Directory" }
    }
}

function Read-Text([string]$Path) {
    [IO.File]::ReadAllText((Resolve-Path -LiteralPath $Path).Path).Replace("`r`n", "`n").TrimEnd()
}

Push-Location $root
try {
    if (!$Tool) {
        dotnet build src/EngLoopKit.Tool/EngLoopKit.Tool.csproj --nologo -v:q
        if ($LASTEXITCODE) { throw 'Could not build the validator.' }
        $Tool = Join-Path $root ('src/EngLoopKit.Tool/bin/Debug/net10.0/engloopkit' + $(if ($IsWindows) { '.exe' }))
    }
    $Tool = (Resolve-Path -LiteralPath $Tool).Path
    if (!$SkipDisposableFixture) {
        if ((Invoke-Specify --version) -ne "specify $SpecKitVersion") { throw "Expected Spec Kit $SpecKitVersion." }
        $source = Join-Path $root 'extensions/engloopkit'
        New-Item -ItemType Directory -Path $fixture | Out-Null
        if ($ExtensionArchive) {
            $source = Join-Path $fixture 'archive'
            Expand-Archive -LiteralPath $ExtensionArchive -DestinationPath $source
        }
        Set-Location $fixture
        git init -q
        if ($LASTEXITCODE) { throw 'Could not initialize the disposable host.' }
        Invoke-Specify init --here --force --integration copilot --script ps --ignore-agent-tools --integration-options '--commands --events false' | Out-Null
        Invoke-Specify extension add $source --dev | Out-Null
        Test-Surface $fixture
        $report.installed = $true
        foreach ($file in Get-ChildItem -LiteralPath $commands -Filter 'speckit.engloop.*.md') {
            $id = $file.BaseName
            $body = ((Read-Text $file.FullName) -split "(?m)^---[ `t]*$",3)[2].Trim()
            $agent = Read-Text ".github/agents/$id.agent.md"
            if (!$agent.EndsWith($body,[StringComparison]::Ordinal)) { throw "Rendered body changed: $id" }
            foreach ($relative in ".github/agents/$id.agent.md",".github/prompts/$id.prompt.md") {
                $checkedIn = Join-Path $root $relative
                if ($Refresh) { Copy-Item -LiteralPath $relative -Destination $checkedIn }
                if ((Read-Text $relative) -cne (Read-Text $checkedIn)) { throw "Stale projection: $relative. Run with -Refresh." }
            }
        }
        if ($WithProcesses) {
            foreach ($extension in 'bug','assess') { Invoke-Specify extension add $extension | Out-Null }
            $names = @('bug.assess','bug.fix','bug.test','assess.intake','assess.research','assess.define','assess.shape',
                'assess.decide','constitution','specify','clarify','plan','checklist','tasks','analyze','implement','converge')
            $inventory = Invoke-Specify artifact list --json | ConvertFrom-Json
            foreach ($name in $names) {
                if (!(Test-Path -LiteralPath ".github/agents/speckit.$name.agent.md" -PathType Leaf) -or
                    "speckit.$name" -notin $inventory.name) { throw "Missing upstream command: speckit.$name" }
            }
            foreach ($name in 'bug.test','assess.decide','engloop.21-postmortem') {
                $info = Invoke-Specify artifact info "speckit.$name" --json | ConvertFrom-Json
                $active = @($info.stack | Where-Object active)
                if ($active.Count -ne 1) { throw "Ambiguous command: $name" }
                $lookup = Invoke-Specify artifact lookup $active[0].lookupId --json | ConvertFrom-Json
                if ($lookup.sourceId -ne $name.Split('.')[0] -or $lookup.name -ne "speckit.$name") { throw "Shadowed command: $name" }
            }
            Invoke-Specify integration upgrade copilot | Out-Null
            Test-Surface $fixture
            $report.processes = $true
        }
        Invoke-Specify extension remove engloop --force | Out-Null
        if ((Test-Path '.specify/extensions/engloop') -or (Get-ChildItem .github/agents -Filter 'speckit.engloop.*')) {
            throw 'Spec Kit did not remove the ELK extension cleanly.'
        }
    }
    Test-Surface $root
    $report.verdict = 'PASS'
}
finally {
    Pop-Location
    New-Item -ItemType Directory -Force (Split-Path $OutputPath -Parent) | Out-Null
    $report | ConvertTo-Json | Set-Content -LiteralPath $OutputPath -Encoding utf8NoBOM
    if (Test-Path -LiteralPath $fixture) { Remove-Item -LiteralPath $fixture -Recurse -Force }
}
Write-Output "AGENT_SURFACES_PASS report=$OutputPath"
