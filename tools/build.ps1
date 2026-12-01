#requires -Version 7.0
<#
.SYNOPSIS
  Builds ps-patch and stages the release archive.
.DESCRIPTION
  Release only. Debug builds are not shipped because the anchors in config/ are
  taken from the retail payload and that is the only thing we test against.
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$proj = Join-Path $root 'src/PhotoshopPatch.csproj'
$out = Join-Path $root 'build/out'

Write-Host '== ps-patch build ==' -ForegroundColor Cyan
Write-Host "   configuration $Configuration"

if ($Configuration -eq 'Debug') {
    Write-Warning 'debug builds are unsupported for release packaging'
}

Push-Location $root
try {
    if (Test-Path $out) { Remove-Item $out -Recurse -Force }
    New-Item -ItemType Directory $out | Out-Null

    dotnet publish $proj -c $Configuration -r win-x64 --self-contained false -o $out
    if ($LASTEXITCODE -ne 0) { throw 'publish failed' }

    if (-not $SkipTests) {
        Write-Host '== tests ==' -ForegroundColor Cyan
        dotnet test (Join-Path $root 'tests/PhotoshopPatch.Tests.csproj') -c $Configuration
        if ($LASTEXITCODE -ne 0) { throw 'tests failed' }
    }

    Copy-Item (Join-Path $root 'config') $out -Recurse
    $exe = Get-ChildItem $out -Filter 'ps-patch.exe' -Recurse | Select-Object -First 1
    if (-not $exe) { throw 'no binary produced' }

    $key = & $exe.FullName keygen ci-seed
    if ($LASTEXITCODE -ne 0) { throw 'keygen smoke test failed' }
    Write-Host "derived $key" -ForegroundColor DarkGray
}
finally {
    Pop-Location
}

Write-Host 'build/out ready' -ForegroundColor Green
