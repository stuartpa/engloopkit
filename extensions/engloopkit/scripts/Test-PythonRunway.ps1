[CmdletBinding()]
param([Parameter(Mandatory)][string]$Python)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = (Get-Location).Path
$work = Join-Path $root ('.engloop/out/python-' + [guid]::NewGuid().ToString('N'))
$source = Join-Path $PSScriptRoot '../templates/python-runway'
$packages = Join-Path $root '.engloop-overlay/packages'
if (!(Test-Path $packages)) { $packages = Join-Path $root '.engloop/out/sek-v0.1.4-assets' }
if (!(Test-Path "$packages/SpecExplorerKit.Modeling.0.1.4.nupkg")) { throw 'Restore the verified SEK 0.1.4 packages first.' }
if ((& dotnet tool run sek -- version) -ne 'sek 0.1.4' -or $LASTEXITCODE) { throw 'Expected the local SEK 0.1.4 tool.' }

function Invoke-Checked {
    & dotnet @args
    if ($LASTEXITCODE) { throw "dotnet $args failed; evidence retained under $work" }
}

function Test-Boundary([int]$Expected) {
    $result = & $env:ELK_RUNWAY_PYTHON -B -m pytest --disable-warnings -p no:cacheprovider -v "$work/test_slots.py" 2>&1
    $verdict = if ($Expected) { 'FAILED' } else { 'PASSED' }
    if ($LASTEXITCODE -ne $Expected -or !($result -match "test_freed_slot_can_be_reused $verdict")) {
        throw "Expected the named boundary test to be $verdict. $result"
    }
    Write-Output "pytest: test_freed_slot_can_be_reused $verdict"
}

$saved = $env:ELK_RUNWAY_PYTHON, $env:ELK_RUNWAY_SUT, $env:ELK_RUNWAY_PACKAGES
try {
    $env:ELK_RUNWAY_PYTHON = (Get-Command $Python -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
    $env:ELK_RUNWAY_PACKAGES = $packages
    $env:ELK_RUNWAY_SUT = Join-Path $work 'slots.py'
    New-Item -ItemType Directory -Path $work | Out-Null
    Copy-Item -Path "$source/*" -Destination $work -Recurse
    foreach ($name in 'Model','Binding') { Rename-Item "$work/$name/$name.csproj.in" "$name.csproj" }
    New-Item -ItemType Directory -Path "$work/.specexplorerkit" | Out-Null
    Move-Item "$work/config.json" "$work/.specexplorerkit/config.json"

    Test-Boundary 0
    try {
        $text = [IO.File]::ReadAllText($env:ELK_RUNWAY_SUT)
        [IO.File]::WriteAllText($env:ELK_RUNWAY_SUT, $text.Replace('count == 2', 'count == 3'))
        Test-Boundary 1
    }
    finally { Copy-Item "$source/slots.py" $env:ELK_RUNWAY_SUT -Force }
    Test-Boundary 0

    Invoke-Checked tool run sek -- build --project $work
    Invoke-Checked tool run sek -- validate --project $work
    Invoke-Checked tool run sek -- explore Reservations --project $work
    Invoke-Checked tool run sek -- test Reservations --project $work --report "$work/test.json"
    $report = Get-Content "$work/test.json" -Raw | ConvertFrom-Json
    if ($report.verdict -ne 'PASS' -or $report.completeness -ne 'COMPLETE' -or
        $report.coveredPositiveIds.Count -ne 2 -or $report.coveredRejectionIds.Count -ne 2 -or
        $report.replayResults.negativeRejected -ne 2) { throw "Incomplete Python replay: $work" }
    Invoke-Checked tool run sek -- generate Reservations --project $work --out "$work/generated" --report "$work/generate.json"
    Invoke-Checked test "$work/generated/ReservationsTests.csproj" -c Debug --nologo
    Write-Output "PYTHON_RUNWAY_PASS evidence=$work"
}
finally { $env:ELK_RUNWAY_PYTHON, $env:ELK_RUNWAY_SUT, $env:ELK_RUNWAY_PACKAGES = $saved }
