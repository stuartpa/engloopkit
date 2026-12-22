[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$OutputPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Set-Location $root

if (Test-Path -LiteralPath $OutputPath) {
    throw "Generated coverage output already exists: $OutputPath"
}
New-Item -ItemType Directory -Path $OutputPath | Out-Null
$OutputPath = (Resolve-Path -LiteralPath $OutputPath).Path

dotnet build 'tests/EngLoopKit.Loop.Generated/ModelProgramTests.csproj' -c Debug --nologo
if ($LASTEXITCODE -ne 0) { throw 'Generated test project build failed.' }
dotnet build 'src/EngLoopKit.Tool/EngLoopKit.Tool.csproj' -c Debug --nologo
if ($LASTEXITCODE -ne 0) { throw 'Production module build failed.' }

$currentModules = Join-Path $root 'src/EngLoopKit.Tool/bin/Debug/net10.0'
$bindingDirectory = Join-Path $root 'tests/EngLoopKit.Loop.Generated/bin/Debug/net10.0/BindingAssets'
$boundModules = @('EngLoopKit.Core', 'EngLoopKit.Components.Numbering', 'EngLoopKit.Components.StateMachine')
$otherModules = @('EngLoopKit.Components.DocumentValidation', 'EngLoopKit.Components.Overlay', 'engloopkit')
$modules = $boundModules + $otherModules

[xml]$directProject = Get-Content -LiteralPath (Join-Path $root 'tests/EngLoopKit.Tests/EngLoopKit.Tests.csproj') -Raw
$collector = @($directProject.SelectNodes("/Project/ItemGroup/PackageReference[@Include='coverlet.collector']"))
if ($collector.Count -ne 1 -or [string]::IsNullOrWhiteSpace($collector[0].Version)) {
    throw 'The direct test project must pin one Coverlet collector version.'
}
$packageRoot = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $env:USERPROFILE '.nuget/packages' }
$adapter = Join-Path $packageRoot ("coverlet.collector/$($collector[0].Version)/build/netstandard2.0")
if (-not (Test-Path -LiteralPath (Join-Path $adapter 'coverlet.collector.dll') -PathType Leaf)) {
    throw "Pinned Coverlet collector is missing: $adapter"
}
$settings = Join-Path $OutputPath 'functional.runsettings'
$escapedBindingDirectory = [System.Security.SecurityElement]::Escape($bindingDirectory)
$include = ($modules | ForEach-Object { "[$_]*" }) -join ','
@"
<?xml version="1.0" encoding="utf-8"?>
<RunSettings>
  <DataCollectionRunSettings>
    <DataCollectors>
      <DataCollector friendlyName="XPlat Code Coverage">
        <Configuration>
          <Format>cobertura,json</Format>
          <UseSourceLink>false</UseSourceLink>
          <Include>$include</Include>
          <IncludeDirectory>$escapedBindingDirectory</IncludeDirectory>
        </Configuration>
      </DataCollector>
    </DataCollectors>
  </DataCollectionRunSettings>
</RunSettings>
"@ | Set-Content -LiteralPath $settings -Encoding utf8NoBOM

$staged = [System.Collections.Generic.List[string]]::new()
try {
    foreach ($module in $modules) {
        foreach ($extension in @('dll', 'pdb')) {
            $source = Join-Path $currentModules "$module.$extension"
            $destination = Join-Path $bindingDirectory "$module.$extension"
            $exists = Test-Path -LiteralPath $destination -PathType Leaf
            if ($extension -eq 'dll' -and $module -in $boundModules -and -not $exists) {
                throw "Generated binding is missing $module; regenerate the suite."
            }
            if ($exists) {
                if ((Get-FileHash -LiteralPath $source).Hash -ne (Get-FileHash -LiteralPath $destination).Hash) {
                    throw "Generated binding output does not match $module.$extension; regenerate the suite."
                }
            }
            else {
                $staged.Add($destination)
                Copy-Item -LiteralPath $source -Destination $destination
            }
        }
    }

    dotnet test 'tests/EngLoopKit.Loop.Generated/ModelProgramTests.csproj' -c Debug --no-build --no-restore --nologo `
        --test-adapter-path $adapter --settings $settings --collect:'XPlat Code Coverage' --results-directory $OutputPath
    if ($LASTEXITCODE -ne 0) { throw 'Generated functional coverage failed.' }
}
finally {
    foreach ($path in $staged) {
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path }
    }
}
$reports = @(Get-ChildItem -LiteralPath $OutputPath -Recurse -Filter coverage.json -File)
if ($reports.Count -ne 1) { throw 'Expected exactly one generated coverage JSON report.' }
$coverage = Get-Content -LiteralPath $reports[0].FullName -Raw | ConvertFrom-Json -AsHashtable
foreach ($module in $modules) {
    if (-not $coverage.ContainsKey("$module.dll") -or $coverage["$module.dll"].Count -eq 0) {
        throw "Generated coverage is missing instrumented paths for $module."
    }
}
$hits = 0
foreach ($file in $coverage['EngLoopKit.Core.dll'].Values) {
    foreach ($class in $file.Values) {
        foreach ($method in $class.Values) {
            foreach ($count in $method.Lines.Values) { $hits += [long]$count }
        }
    }
}
if ($hits -le 0) { throw 'Generated coverage contains no executed Core lines.' }
Write-Output "GENERATED_COVERAGE_PASS report=$($reports[0].FullName)"
