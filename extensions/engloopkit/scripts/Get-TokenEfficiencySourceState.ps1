[CmdletBinding()]
param(
    [string]$RepositoryRoot = '.',
    [string]$ExcludePath = ''
)

$ErrorActionPreference = 'Stop'
function ConvertTo-NormalizedPolicyPath {
    param([Parameter(Mandatory = $true)][string]$Path)
    $normalized = $Path.Replace('\', '/').Trim()
    if ([string]::IsNullOrWhiteSpace($normalized) -or
        [IO.Path]::IsPathRooted($normalized) -or
        $normalized -match '(^|/)\.\.(/|$)' -or
        $normalized.StartsWith('/', [StringComparison]::Ordinal) -or
        $normalized.StartsWith('.git/', [StringComparison]::OrdinalIgnoreCase) -or
        [string]::Equals($normalized, '.git', [StringComparison]::OrdinalIgnoreCase)) {
        throw "invalid-policy-path:$Path"
    }
    while ($normalized.StartsWith('./', [StringComparison]::Ordinal)) {
        $normalized = $normalized.Substring(2)
    }
    return $normalized
}

function Get-GitHead {
    param([string]$Root)
    $head = (& git -C $Root rev-parse HEAD 2>$null | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or $head -notmatch '^[0-9a-fA-F]{40,64}$') { throw 'git-head-unavailable' }
    return $head.ToLowerInvariant()
}

function Get-GitStatusDigest {
    param([string]$Root, [string[]]$ExcludedPaths = @())
    $exclusions = @($ExcludedPaths | ForEach-Object { (ConvertTo-NormalizedPolicyPath $_).ToLowerInvariant() })
    $lines = @(& git -C $Root status --porcelain=v1 --untracked-files=all 2>$null)
    if ($LASTEXITCODE -ne 0) { throw 'git-status-unavailable' }
    $kept = foreach ($line in $lines) {
        if ($line.Length -lt 4) { continue }
        $path = $line.Substring(3).Trim('"').Replace('\', '/').ToLowerInvariant()
        if ($exclusions -contains $path) { continue }
        $line.Replace('\', '/')
    }
    $canonical = (@($kept | Sort-Object) -join "`n")
    $bytes = [Text.Encoding]::UTF8.GetBytes($canonical)
    return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant()
}

try {
    $root = (& git -C $RepositoryRoot rev-parse --show-toplevel 2>$null | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($root)) { throw 'git-root-unavailable' }
    $resolved = (Resolve-Path -LiteralPath $root).Path.TrimEnd([IO.Path]::DirectorySeparatorChar)
    $candidateResolved = (Resolve-Path -LiteralPath $RepositoryRoot).Path.TrimEnd([IO.Path]::DirectorySeparatorChar)
    if (-not [string]::Equals($resolved, $candidateResolved, [StringComparison]::OrdinalIgnoreCase)) {
        throw 'source-directory-must-be-selected-git-root'
    }
    $excluded = if ([string]::IsNullOrWhiteSpace($ExcludePath)) { @() } else { @((ConvertTo-NormalizedPolicyPath $ExcludePath)) }
    [ordered]@{
        schemaVersion = '1.0'
        head = Get-GitHead $root
        gitStatusDigest = Get-GitStatusDigest $root $excluded
        excludedPaths = $excluded
    } | ConvertTo-Json -Compress
    exit 0
}
catch {
    [Console]::Error.WriteLine($_.Exception.Message)
    exit 2
}
