[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Set-Location $root

New-Item -ItemType Directory '.engloop/out' -Force | Out-Null
New-Item -ItemType Directory '.engloop/coverage' -Force | Out-Null

$freshnessPath = '.engloop/out/generated-suite-freshness.json'
if (-not (Test-Path -LiteralPath $freshnessPath -PathType Leaf)) {
    throw 'Generated suite freshness evidence is missing; regenerate the suite.'
}
$freshness = Get-Content -LiteralPath $freshnessPath -Raw | ConvertFrom-Json
$suiteSource = 'tests/EngLoopKit.Loop.Generated/ModelProgramTests.cs'
$sourceHash = (Get-FileHash -LiteralPath $suiteSource -Algorithm SHA256).Hash.ToLowerInvariant()
if ($freshness.status -ne 'fresh' -or $freshness.sourceSha256 -ne $sourceHash) {
    throw 'Generated suite source does not match freshness evidence; regenerate the suite.'
}
foreach ($asset in $freshness.bindingAssets) {
    $assetPath = Join-Path 'tests/EngLoopKit.Loop.Generated/BindingAssets' $asset.file
    if (-not (Test-Path -LiteralPath $assetPath -PathType Leaf) -or
        (Get-FileHash -LiteralPath $assetPath -Algorithm SHA256).Hash -ne $asset.sha256) {
        throw "Generated binding asset does not match freshness evidence: $($asset.file)"
    }
}

$output = Join-Path $root ('.engloop/out/functional-coverage-' + [Guid]::NewGuid().ToString('N'))
& (Join-Path $PSScriptRoot 'validate-generated-coverage.ps1') -OutputPath $output
$json = @(Get-ChildItem -LiteralPath $output -Recurse -Filter coverage.json -File)
$cobertura = @(Get-ChildItem -LiteralPath $output -Recurse -Filter coverage.cobertura.xml -File)
if ($json.Count -ne 1 -or $cobertura.Count -ne 1) {
    throw 'Expected one generated-only JSON and Cobertura coverage report.'
}
$jsonPath = [IO.Path]::GetRelativePath($root, $json[0].FullName)
$coberturaPath = [IO.Path]::GetRelativePath($root, $cobertura[0].FullName)
$jsonHash = (Get-FileHash -LiteralPath $json[0].FullName -Algorithm SHA256).Hash.ToLowerInvariant()
$coberturaHash = (Get-FileHash -LiteralPath $cobertura[0].FullName -Algorithm SHA256).Hash.ToLowerInvariant()
$coverage = Get-Content -LiteralPath $json[0].FullName -Raw | ConvertFrom-Json -AsHashtable
$sourceDigests = [ordered]@{}
foreach ($module in $coverage.Values) {
    foreach ($source in $module.Keys) {
        $relative = [IO.Path]::GetRelativePath($root, $source).Replace('\', '/')
        if ($relative.StartsWith('../', [StringComparison]::Ordinal) -or [IO.Path]::IsPathRooted($relative)) {
            throw "Generated coverage source is outside the product root: $source"
        }
        $sourceDigests[$relative] = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash.ToLowerInvariant()
    }
}
$captured = (Get-Date).ToUniversalTime().ToString('o')

$coverageMd = @(
    '# COV002 Ordered EngLoop v2 Functional'
    ''
    "- Captured: $captured"
    '- Scope: generated-suite-only functional validation'
    '- Verdict: functional-pass'
    "- Generated source SHA-256: $sourceHash"
    "- Positive / negative generated tests: $($freshness.positiveTests) / $($freshness.negativeTests)"
    "- Generated-only JSON report: $jsonPath (SHA-256: $jsonHash)"
    "- Generated-only Cobertura report: $coberturaPath (SHA-256: $coberturaHash)"
    '- Coverage describes instrumented generated-suite execution; it is not a complete production-path disposition.'
)
[string]::Join("`n", $coverageMd) | Set-Content '.engloop/coverage/COV002_ordered-engloop-v2-functional.md' -Encoding utf8NoBOM

$report = [pscustomobject]@{
    schemaVersion = '1.0'
    capturedAtUtc = $captured
    verdict = 'functional-pass'
    suite = 'tests/EngLoopKit.Loop.Generated/ModelProgramTests.csproj'
    generatedSourceSha256 = $sourceHash
    positiveTests = $freshness.positiveTests
    negativeTests = $freshness.negativeTests
    coverageJson = $jsonPath
    coverageJsonSha256 = $jsonHash
    coberturaReport = $coberturaPath
    coberturaSha256 = $coberturaHash
    coverageScope = 'generated-suite-only'
    productionSourceSha256 = $sourceDigests
}
$report | ConvertTo-Json -Depth 5 | Set-Content '.engloop/out/cov002-functional.json' -Encoding utf8NoBOM
Write-Output 'FUNCTIONAL_PASS'
