[CmdletBinding()]
param([string]$SpecKitVersion = '1.5.1')

$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'validate-agent-surfaces.ps1') -SpecKitVersion $SpecKitVersion -WithProcesses
