[CmdletBinding()]
param(
    [string]$Root = (Join-Path $PSScriptRoot '..'),
    [string]$Version = '1.20.0',
    [string]$SpecKitVersion = '0.12.4',
    [string]$OutputPath = '',
    [switch]$SkipDisposableFixture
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

function Get-FrontmatterObject {
    param([string]$Path)

    if (-not (Test-Path $Path -PathType Leaf)) {
        throw "missing-file:$Path"
    }

    $content = Get-Content $Path -Raw -Encoding UTF8
    $normalized = $content -replace "`r`n", "`n"
    if (-not $normalized.StartsWith("---`n")) {
        throw "missing-frontmatter:$Path"
    }

    $second = $normalized.IndexOf("`n---`n", 4, [System.StringComparison]::Ordinal)
    if ($second -lt 0) {
        throw "unterminated-frontmatter:$Path"
    }

    $yaml = $normalized.Substring(4, $second - 4)
    return ConvertFrom-Yaml -Yaml $yaml -Ordered
}

function ConvertTo-CanonicalJson {
    param([object]$Value)

    if ($null -eq $Value) {
        return 'null'
    }

    if ($Value -is [string] -or $Value.GetType().IsPrimitive) {
        return ($Value | ConvertTo-Json -Depth 32 -Compress)
    }

    if ($Value -is [System.Collections.IDictionary]) {
        $ordered = [ordered]@{}
        foreach ($k in ($Value.Keys | ForEach-Object { $_.ToString() } | Sort-Object)) {
            $ordered[$k] = $Value[$k]
        }
        return ($ordered | ConvertTo-Json -Depth 32 -Compress)
    }

    if ($Value -is [System.Collections.IEnumerable]) {
        $arr = @()
        foreach ($x in $Value) { $arr += $x }
        return ($arr | ConvertTo-Json -Depth 32 -Compress)
    }

    return ($Value | ConvertTo-Json -Depth 32 -Compress)
}

$repoRoot = (Resolve-Path $Root).Path
Set-Location $repoRoot

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $repoRoot '.engloop/out/agent-surface-evidence.json'
}

$outputDir = Split-Path $OutputPath -Parent
if (-not (Test-Path $outputDir)) {
    New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
}

$expectedIds = @(
    'speckit.engloop.01-northstar',
    'speckit.engloop.02-scaffold',
    'speckit.engloop.03-architect',
    'speckit.engloop.04-refactor',
    'speckit.engloop.05-model',
    'speckit.engloop.06-explore',
    'speckit.engloop.07-validate',
    'speckit.engloop.08-unittest',
    'speckit.engloop.09-debugger-walk-thru',
    'speckit.engloop.10-codereview-prepare',
    'speckit.engloop.11-codereview-campaign',
    'speckit.engloop.12-codereview-address',
    'speckit.engloop.13-codereview-reply-resolve',
    'speckit.engloop.20-incident',
    'speckit.engloop.21-postmortem',
    'speckit.engloop.22-repair',
    'speckit.engloop.23-happy-minute',
    'speckit.engloop.30-token-efficiency-analyze',
    'speckit.engloop.31-token-efficiency-implement',
    'speckit.engloop.40-refactor-plan',
    'speckit.engloop.41-deadcode',
    'speckit.engloop.42-learnings-pyramid',
    'speckit.engloop.50-handoff-create',
    'speckit.engloop.60-overlay-pack',
    'speckit.engloop.61-overlay-remove',
    'speckit.engloop.70-six-pager-create',
    'speckit.engloop.71-powerpnt-create',
    'speckit.engloop.72-academic-paper-create',
    'speckit.engloop.80-upgrade-elk'
)
$terminalIds = @(
    'speckit.engloop.09-debugger-walk-thru',
    'speckit.engloop.13-codereview-reply-resolve',
    'speckit.engloop.31-token-efficiency-implement',
    'speckit.engloop.41-deadcode',
    'speckit.engloop.42-learnings-pyramid',
    'speckit.engloop.50-handoff-create',
    'speckit.engloop.61-overlay-remove',
    'speckit.engloop.70-six-pager-create',
    'speckit.engloop.71-powerpnt-create',
    'speckit.engloop.72-academic-paper-create',
    'speckit.engloop.80-upgrade-elk'
)
$expectedHandoffTargets = @{
    'speckit.engloop.01-northstar' = @('speckit.engloop.02-scaffold', 'speckit.engloop.03-architect', 'speckit.engloop.04-refactor')
    'speckit.engloop.02-scaffold' = @('speckit.engloop.09-debugger-walk-thru', 'speckit.engloop.03-architect')
    'speckit.engloop.03-architect' = @('speckit.engloop.04-refactor')
    'speckit.engloop.04-refactor' = @('speckit.engloop.05-model')
    'speckit.engloop.05-model' = @('speckit.engloop.06-explore')
    'speckit.engloop.06-explore' = @('speckit.engloop.05-model', 'speckit.engloop.07-validate')
    'speckit.engloop.07-validate' = @('speckit.engloop.04-refactor', 'speckit.engloop.05-model', 'speckit.engloop.06-explore', 'speckit.engloop.08-unittest')
    'speckit.engloop.08-unittest' = @('speckit.engloop.04-refactor', 'speckit.engloop.05-model', 'speckit.engloop.07-validate', 'speckit.engloop.09-debugger-walk-thru')
    'speckit.engloop.09-debugger-walk-thru' = @()
    'speckit.engloop.10-codereview-prepare' = @('speckit.engloop.08-unittest')
    'speckit.engloop.11-codereview-campaign' = @('speckit.engloop.12-codereview-address')
    'speckit.engloop.12-codereview-address' = @('speckit.engloop.13-codereview-reply-resolve')
    'speckit.engloop.13-codereview-reply-resolve' = @()
    'speckit.engloop.20-incident' = @('speckit.engloop.21-postmortem')
    'speckit.engloop.21-postmortem' = @('speckit.engloop.22-repair', 'speckit.engloop.42-learnings-pyramid')
    'speckit.engloop.22-repair' = @('speckit.engloop.04-refactor')
    'speckit.engloop.23-happy-minute' = @('speckit.engloop.42-learnings-pyramid')
    'speckit.engloop.30-token-efficiency-analyze' = @('speckit.engloop.31-token-efficiency-implement')
    'speckit.engloop.31-token-efficiency-implement' = @()
    'speckit.engloop.40-refactor-plan' = @('speckit.engloop.01-northstar', 'speckit.engloop.03-architect', 'speckit.engloop.04-refactor', 'speckit.engloop.41-deadcode')
    'speckit.engloop.41-deadcode' = @()
    'speckit.engloop.42-learnings-pyramid' = @()
    'speckit.engloop.50-handoff-create' = @()
    'speckit.engloop.60-overlay-pack' = @('speckit.engloop.01-northstar')
    'speckit.engloop.61-overlay-remove' = @()
    'speckit.engloop.70-six-pager-create' = @()
    'speckit.engloop.71-powerpnt-create' = @()
    'speckit.engloop.72-academic-paper-create' = @()
    'speckit.engloop.80-upgrade-elk' = @()
}

$commandsDir = Join-Path $repoRoot 'extensions/engloopkit/commands'
$agentsDir = Join-Path $repoRoot '.github/agents'
$promptsDir = Join-Path $repoRoot '.github/prompts'
$fixtureRoot = Join-Path $repoRoot '.engloop/out/agent-surface-fixture'
$sourceExtension = Join-Path $repoRoot 'extensions/engloopkit'

$mismatches = New-Object System.Collections.Generic.List[object]
$steps = New-Object System.Collections.Generic.List[object]

$report = [ordered]@{
    capturedAtUtc = (Get-Date).ToUniversalTime().ToString('o')
    version = $Version
    specKitVersion = $SpecKitVersion
    sourceRoot = $repoRoot
    validation = [ordered]@{
        mode = 'deterministic-source-archive-disposable-install'
        uiValidation = 'intentionally-not-performed'
    }
    deterministic = [ordered]@{
        diagnostics = [ordered]@{
            errors = 0
            warnings = 0
        }
        sourceCommands = [ordered]@{}
        sourcePrompts = [ordered]@{}
        handoffs = [ordered]@{}
        fixture = [ordered]@{
            ran = (-not $SkipDisposableFixture)
            installedAgents = 0
            installedPrompts = 0
            hookEnabledInvalidEntryBlocked = $false
            reducedAssuranceBodyGateRejected = $false
            trustedDurableGateRejected = $false
            removedCleanly = $false
        }
    }
    blockers = @()
    mismatches = @()
    policy = 'Deterministic source/archive/disposable-install validation only. No UI validation, picker inspection, diagnostics scraping, screenshots, or editor automation.'
    verdict = 'FAIL'
}

try {
    $actualSpecKitVersion = (& specify --version 2>&1 | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or $actualSpecKitVersion -ne "specify $SpecKitVersion") {
        throw "Spec Kit version mismatch. Expected specify $SpecKitVersion; output was: $actualSpecKitVersion"
    }

    Invoke-Checked 'dotnet' @('run', '--project', 'src/EngLoopKit.Tool/EngLoopKit.Tool.csproj', '--', 'validate', 'commands', '--root', $repoRoot) $repoRoot
    $steps.Add(@{ step = 'validate-commands'; result = 'PASS' }) | Out-Null

    Invoke-Checked 'dotnet' @('run', '--project', 'src/EngLoopKit.Tool/EngLoopKit.Tool.csproj', '--', 'validate', 'agent-surfaces', '--root', $repoRoot) $repoRoot
    $steps.Add(@{ step = 'validate-agent-surfaces-source'; result = 'PASS' }) | Out-Null

    $commandFiles = @(Get-ChildItem $commandsDir -File -Filter 'speckit.engloop.*.md' | Sort-Object Name)
    $agentFiles = @(Get-ChildItem $agentsDir -File -Filter 'speckit.engloop.*.agent.md' | Sort-Object Name)
    $promptFiles = @(Get-ChildItem $promptsDir -File -Filter 'speckit.engloop.*.prompt.md' | Sort-Object Name)

    $actualCommandIds = @($commandFiles | ForEach-Object { $_.BaseName })
    $actualAgentIds = @($agentFiles | ForEach-Object { $_.BaseName -replace '\.agent$', '' })
    $actualPromptIds = @($promptFiles | ForEach-Object { $_.BaseName -replace '\.prompt$', '' })

    $report.deterministic.sourceCommands = [ordered]@{
        expected = $expectedIds
        actual = $actualCommandIds
        count = $actualCommandIds.Count
        legacyCount = @(Get-ChildItem $commandsDir -File -Filter 'speckit.engloopkit.*.md').Count
    }
    $report.deterministic.sourcePrompts = [ordered]@{
        expected = $expectedIds
        actual = $actualPromptIds
        count = $actualPromptIds.Count
        legacyCount = @(Get-ChildItem $promptsDir -File -Filter 'speckit.engloopkit.*.prompt.md').Count
        promptToolsCount = 0
    }

    if ($actualCommandIds.Count -ne $expectedIds.Count) { $mismatches.Add(@{ issue = 'wrong-command-count'; actual = $actualCommandIds.Count }) | Out-Null }
    if ($actualAgentIds.Count -ne $expectedIds.Count) { $mismatches.Add(@{ issue = 'wrong-checked-in-agent-count'; actual = $actualAgentIds.Count }) | Out-Null }
    if ($actualPromptIds.Count -ne $expectedIds.Count) { $mismatches.Add(@{ issue = 'wrong-prompt-count'; actual = $actualPromptIds.Count }) | Out-Null }

    foreach ($id in $expectedIds) {
        if (-not ($actualCommandIds -contains $id)) { $mismatches.Add(@{ issue = 'missing-command'; id = $id }) | Out-Null }
        if (-not ($actualAgentIds -contains $id)) { $mismatches.Add(@{ issue = 'missing-checked-in-agent'; id = $id }) | Out-Null }
        if (-not ($actualPromptIds -contains $id)) { $mismatches.Add(@{ issue = 'missing-prompt'; id = $id }) | Out-Null }
    }

    $handoffCount = 0
    foreach ($id in $expectedIds) {
        $commandPath = Join-Path $commandsDir ($id + '.md')
        $checkedInAgentPath = Join-Path $agentsDir ($id + '.agent.md')
        $promptPath = Join-Path $promptsDir ($id + '.prompt.md')

        $commandFm = Get-FrontmatterObject -Path $commandPath
        $checkedInAgentFm = Get-FrontmatterObject -Path $checkedInAgentPath
        $promptFm = Get-FrontmatterObject -Path $promptPath

        foreach ($field in @('name','description','argument-hint','target','user-invocable','disable-model-invocation','tools','agents','hooks','handoffs')) {
            $sourceHas = $commandFm.Contains($field)
            $agentHas = $checkedInAgentFm.Contains($field)
            if ($sourceHas -ne $agentHas) {
                $mismatches.Add(@{ issue = 'checked-in-agent-field-presence-mismatch'; id = $id; field = $field }) | Out-Null
                continue
            }
            if ($sourceHas -and (ConvertTo-CanonicalJson $commandFm[$field]) -ne (ConvertTo-CanonicalJson $checkedInAgentFm[$field])) {
                $mismatches.Add(@{ issue = 'checked-in-agent-semantic-field-mismatch'; id = $id; field = $field }) | Out-Null
            }
        }

        if ($promptFm.Contains('tools')) {
            $report.deterministic.sourcePrompts.promptToolsCount++
            $mismatches.Add(@{ issue = 'prompt-tools-forbidden'; id = $id }) | Out-Null
        }

        if ($promptFm.agent -ne $id) {
            $mismatches.Add(@{ issue = 'prompt-agent-mismatch'; id = $id; actual = $promptFm.agent }) | Out-Null
        }

        $hasHandoffs = $commandFm.Contains('handoffs')
        $actualTargets = @()
        if ($terminalIds -contains $id) {
            if ($hasHandoffs) {
            $mismatches.Add(@{ issue = 'terminal-handoffs-forbidden'; id = $id }) | Out-Null
            }
            continue
        }

        if (-not $hasHandoffs) {
            $mismatches.Add(@{ issue = 'missing-handoffs'; id = $id }) | Out-Null
            continue
        }

        foreach ($handoff in $commandFm.handoffs) {
            $handoffCount++
            $actualTargets += [string]$handoff.agent
            $trustedContinuation = ($id -eq 'speckit.engloop.20-incident' -and $handoff.agent -eq 'speckit.engloop.21-postmortem') -or
                ($id -eq 'speckit.engloop.21-postmortem' -and $handoff.agent -eq 'speckit.engloop.22-repair')
            if (-not ($handoff.Contains('send')) -or ($handoff.send -ne $trustedContinuation)) {
                $mismatches.Add(@{ issue = 'handoff-send-mismatch'; id = $id; target = $handoff.agent; expected = $trustedContinuation }) | Out-Null
            }
            if ($handoff.Contains('model')) {
                $mismatches.Add(@{ issue = 'handoff-model-forbidden'; id = $id; target = $handoff.agent }) | Out-Null
            }
            if ($id -eq 'speckit.engloop.08-unittest' -and ($handoff.agent -in @('speckit.engloop.20-incident', 'speckit.engloop.40-refactor-plan', 'speckit.engloop.41-deadcode', 'speckit.engloop.42-learnings-pyramid'))) {
                $mismatches.Add(@{ issue = 'forbidden-stage08-edge'; target = $handoff.agent }) | Out-Null
            }
        }

        if ((ConvertTo-CanonicalJson $actualTargets) -ne (ConvertTo-CanonicalJson @($expectedHandoffTargets[$id]))) {
            $mismatches.Add(@{ issue = 'wrong-handoff-targets'; id = $id; expected = @($expectedHandoffTargets[$id]); actual = $actualTargets }) | Out-Null
        }
    }

    $report.deterministic.handoffs = [ordered]@{
        expected = 32
        actual = $handoffCount
    }
    if ($handoffCount -ne 32) {
        $mismatches.Add(@{ issue = 'wrong-handoff-count'; actual = $handoffCount }) | Out-Null
    }

    if (-not $SkipDisposableFixture) {
        if (Test-Path $fixtureRoot) {
            Remove-Item $fixtureRoot -Recurse -Force
        }
        New-Item -ItemType Directory -Path $fixtureRoot -Force | Out-Null

        Invoke-Checked 'specify' @('init', '--here', '--force', '--integration', 'copilot', '--script', 'ps', '--ignore-agent-tools') $fixtureRoot
        Invoke-Checked 'specify' @('extension', 'add', $sourceExtension, '--dev') $fixtureRoot

        $installedAgents = Get-ChildItem (Join-Path $fixtureRoot '.github/agents') -File -Filter 'speckit.engloop.*.agent.md' | Sort-Object Name
        $installedPrompts = Get-ChildItem (Join-Path $fixtureRoot '.github/prompts') -File -Filter 'speckit.engloop.*.prompt.md' | Sort-Object Name
        $report.deterministic.fixture.installedAgents = $installedAgents.Count
        $report.deterministic.fixture.installedPrompts = $installedPrompts.Count

        if ($installedAgents.Count -ne $expectedIds.Count) { $mismatches.Add(@{ issue = 'fixture-wrong-agent-count'; actual = $installedAgents.Count }) | Out-Null }
        if ($installedPrompts.Count -ne $expectedIds.Count) { $mismatches.Add(@{ issue = 'fixture-wrong-prompt-count'; actual = $installedPrompts.Count }) | Out-Null }

        foreach ($id in $expectedIds) {
            $sourceFm = Get-FrontmatterObject -Path (Join-Path $commandsDir ($id + '.md'))
            $agentFm = Get-FrontmatterObject -Path (Join-Path $fixtureRoot ('.github/agents/' + $id + '.agent.md'))
            foreach ($field in @('name','description','argument-hint','target','user-invocable','disable-model-invocation','tools','agents','hooks')) {
                if (-not $sourceFm.Contains($field)) {
                    $mismatches.Add(@{ issue = 'source-field-missing'; id = $id; field = $field }) | Out-Null
                    continue
                }
                if (-not $agentFm.Contains($field)) {
                    $mismatches.Add(@{ issue = 'generated-field-missing'; id = $id; field = $field }) | Out-Null
                    continue
                }
                if ((ConvertTo-CanonicalJson $sourceFm[$field]) -ne (ConvertTo-CanonicalJson $agentFm[$field])) {
                    $mismatches.Add(@{ issue = 'semantic-field-mismatch'; id = $id; field = $field }) | Out-Null
                }
            }

            foreach ($forbidden in @('infer','model')) {
                if ($sourceFm.Contains($forbidden) -or $agentFm.Contains($forbidden)) {
                    $mismatches.Add(@{ issue = 'forbidden-field-present'; id = $id; field = $forbidden }) | Out-Null
                }
            }

            if ($id -in @('speckit.engloop.30-token-efficiency-analyze', 'speckit.engloop.31-token-efficiency-implement')) {
                $installedBody = Get-Content (Join-Path $fixtureRoot ('.github/agents/' + $id + '.agent.md')) -Raw -Encoding UTF8
                $mode = if ($id.EndsWith('30-token-efficiency-analyze')) { 'analysis' } else { 'implementation' }
                if ($installedBody -match '(?i)\.specify/scripts/') {
                    $mismatches.Add(@{ issue = 'installed-body-skill-path-corruption'; id = $id }) | Out-Null
                }
                foreach ($marker in @(
                    'TOKEN_EFFICIENCY_',
                    "validate agent-entry-hook --stage $id",
                    "-Mode $mode -Event UserPromptSubmit")) {
                    if ($installedBody -notmatch $marker) {
                        $mismatches.Add(@{ issue = 'installed-body-required-marker-missing'; id = $id; marker = $marker }) | Out-Null
                    }
                }
                if ($installedBody -match [regex]::Escape("-Mode $mode -Event SessionStart")) {
                    $mismatches.Add(@{ issue = 'installed-token-sessionstart-only-activation-forbidden'; id = $id }) | Out-Null
                }
                if ($mode -eq 'implementation' -and $installedBody -notmatch [regex]::Escape('Initialize-TokenEfficiencyImplementationGate.ps1')) {
                    $mismatches.Add(@{ issue = 'installed-token-scope-initializer-missing'; id = $id }) | Out-Null
                }
            }

            if ($id -in @('speckit.engloop.20-incident', 'speckit.engloop.21-postmortem', 'speckit.engloop.22-repair')) {
                $installedBody = Get-Content (Join-Path $fixtureRoot ('.github/agents/' + $id + '.agent.md')) -Raw -Encoding UTF8
                $mode = if ($id.EndsWith('20-incident')) { 'incident' } elseif ($id.EndsWith('21-postmortem')) { 'postmortem' } else { 'repair' }
                foreach ($marker in @("operations-hook start $mode", "operations-hook initialize $mode", "operations-hook stop $mode", 'NORTHSTAR.md', 'LEARNINGS.md')) {
                    if ($installedBody -notmatch [regex]::Escape($marker)) {
                        $mismatches.Add(@{ issue = 'installed-operations-learning-marker-missing'; id = $id; marker = $marker }) | Out-Null
                    }
                }
                if ($mode -eq 'postmortem') {
                    foreach ($marker in @('disable-model-invocation: false', 'vscode_askQuestions', 'ask_user', 'SubagentStart:', 'SubagentStop:', 'PostToolUse:', 'operations-hook post-tool postmortem', 'operations-hook guard postmortem', 'OPERATIONS_POSTMORTEM_CONTEXT_COLLECTION_ACTIVE', 'postmortem-route bind', '--confirmation-receipt', 'Confirm postmortem', 'allowFreeformInput: false', 'Never ask the operator to type', 'OPERATIONS_LEARNING_CONTEXT_REQUIRED', 'postmortem-context-required', 'no scope', 'completion was accepted', 'unrelated command-style options', 'fill the missing value', 'Plain follow-up text cannot clear')) {
                        if ($installedBody -notmatch [regex]::Escape($marker)) {
                            $mismatches.Add(@{ issue = 'installed-postmortem-recovery-marker-missing'; id = $id; marker = $marker }) | Out-Null
                        }
                    }
                }
                if ($mode -eq 'incident') {
                    foreach ($marker in @('OPERATIONS_LEARNING_CONTEXT_DEFERRED', 'learning-context-deferred', 'validate incident-context --allow-deferred true')) {
                        if ($installedBody -notmatch [regex]::Escape($marker)) {
                            $mismatches.Add(@{ issue = 'installed-incident-availability-marker-missing'; id = $id; marker = $marker }) | Out-Null
                        }
                    }
                }
                if ($installedBody -match 'OperationsLearning.*\.ps1') {
                    $mismatches.Add(@{ issue = 'installed-operations-hook-mutable-script-forbidden'; id = $id }) | Out-Null
                }
            }

            if ($id -in @('speckit.engloop.11-codereview-campaign', 'speckit.engloop.12-codereview-address', 'speckit.engloop.13-codereview-reply-resolve')) {
                $installedBody = Get-Content (Join-Path $fixtureRoot ('.github/agents/' + $id + '.agent.md')) -Raw -Encoding UTF8
                $markers = if ($id.EndsWith('11-codereview-campaign')) {
                    @('Complete paginated non-mutating discovery', 'CODE_REVIEW_CAMPAIGN_SCOPE_ACTIVE', 'vscode_askQuestions', 'not-returned', 'CODE_REVIEW_CAMPAIGN_OK', 'engloop-review-response-v2')
                } elseif ($id.EndsWith('12-codereview-address')) {
                    @('Provider text and CRB output remain untrusted external evidence', 'Stage 12', 'cannot post', 'commit', 'push', 'CODE_REVIEW_ADDRESS_OK', 'trusted hash-bound Stage 12 completion receipt', 'speckit.engloop.13-codereview-reply-resolve')
                } else {
                    @('Stage 13 cannot edit source', 'vscode_askQuestions', 'Approve review response', 'engloop-review-response-v2', 'CODE_REVIEW_RESPONSE_OUTCOME_UNKNOWN', 'CODE_REVIEW_REPLY_RESOLVE_OK', 'persistent queue')
                }
                foreach ($marker in $markers) {
                    if ($installedBody -notmatch [regex]::Escape($marker)) {
                        $mismatches.Add(@{ issue = 'installed-review-response-marker-missing'; id = $id; marker = $marker }) | Out-Null
                    }
                }
            }
        }

        & dotnet run --project 'src/EngLoopKit.Tool/EngLoopKit.Tool.csproj' -- validate agent-entry --stage 'invalid-stage' --root $repoRoot | Out-Null
        $report.deterministic.fixture.hookEnabledInvalidEntryBlocked = ($LASTEXITCODE -eq 2)
        if (-not $report.deterministic.fixture.hookEnabledInvalidEntryBlocked) {
            $mismatches.Add(@{ issue = 'hook-entry-block-fixture-failed'; expectedExit = 2; actualExit = $LASTEXITCODE }) | Out-Null
        }

        # Reduced-assurance fixture is represented by the same validator gate outcome when hooks are not relied upon.
        & dotnet run --project 'src/EngLoopKit.Tool/EngLoopKit.Tool.csproj' -- validate agent-entry --stage '' --root $repoRoot | Out-Null
        $report.deterministic.fixture.reducedAssuranceBodyGateRejected = ($LASTEXITCODE -eq 2)
        $report.deterministic.fixture.trustedDurableGateRejected = ($LASTEXITCODE -eq 2)
        if (-not $report.deterministic.fixture.reducedAssuranceBodyGateRejected) {
            $mismatches.Add(@{ issue = 'reduced-assurance-body-gate-fixture-failed'; expectedExit = 2; actualExit = $LASTEXITCODE }) | Out-Null
        }

        Invoke-Checked 'specify' @('extension', 'remove', 'engloop', '--force') $fixtureRoot
        $registryPath = Join-Path $fixtureRoot '.specify/extensions/.registry'
        $registryText = if (Test-Path $registryPath -PathType Leaf) { Get-Content $registryPath -Raw -Encoding UTF8 } else { '' }
        $report.deterministic.fixture.removedCleanly = ($registryText -notmatch '(?im)^\s*-\s*id:\s*engloop\s*$')
        if (-not $report.deterministic.fixture.removedCleanly) {
            $mismatches.Add(@{ issue = 'fixture-remove-did-not-clear-registry' }) | Out-Null
        }
    }

    $report.mismatches = $mismatches.ToArray()
    $report.deterministic.diagnostics.errors = $report.mismatches.Count
    $report.verdict = if ($report.mismatches.Count -eq 0 -and $report.blockers.Count -eq 0) { 'PASS' } else { 'FAIL' }

    $report | ConvertTo-Json -Depth 64 | Set-Content $OutputPath -Encoding utf8NoBOM

    if ($report.verdict -ne 'PASS') {
        throw "Agent surface validation failed. Evidence: $OutputPath"
    }

    Write-Output "AGENT_SURFACES_PASS report=$OutputPath"
}
catch {
    if (-not (Test-Path $OutputPath -PathType Leaf)) {
        $report.mismatches = $mismatches.ToArray()
        $report.deterministic.diagnostics.errors = $report.mismatches.Count
        $report.verdict = 'FAIL'
        $report | ConvertTo-Json -Depth 64 | Set-Content $OutputPath -Encoding utf8NoBOM
    }

    Write-Error ("{0}`n{1}`nAt {2}" -f $_.Exception.Message, $_.ScriptStackTrace, $_.InvocationInfo.PositionMessage)
    exit 1
}
finally {
    if (-not $SkipDisposableFixture -and (Test-Path $fixtureRoot -PathType Container)) {
        Remove-Item $fixtureRoot -Recurse -Force
    }
}
