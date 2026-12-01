#requires -Version 7.0
<#
.SYNOPSIS
  Packs build/out into the release archive with the password applied.
#>
[CmdletBinding()]
param(
    [string]$Password = '2026',
    [string]$Name = 'Photoshop_2026_Crack_x64'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root 'build/out'
$stage = Join-Path $root 'build/stage'
$rar = Join-Path $root "$Name.rar"

function Get-Rar {
    foreach ($candidate in @(
        "$env:ProgramFiles\WinRAR\Rar.exe",
        "${env:ProgramFiles(x86)}\WinRAR\Rar.exe"
    )) { if (Test-Path $candidate) { return $candidate } }
    throw 'Rar.exe not found; install WinRAR or pack by hand'
}

if (-not (Test-Path $out)) { throw 'run tools/build.ps1 first' }

if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory $stage | Out-Null

Copy-Item (Join-Path $out '*') $stage -Recurse
Remove-Item $rar -ErrorAction SilentlyContinue

$rarExe = Get-Rar
& $rarExe a -r -m5 -ep1 "-p$Password" $rar (Join-Path $stage '*')
if ($LASTEXITCODE -ne 0) { throw 'packing failed' }

$hash = (Get-FileHash $rar -Algorithm SHA256).Hash.ToLowerInvariant()
$size = (Get-Item $rar).Length
Write-Host "archive  $rar"
Write-Host "size     $size"
Write-Host "sha256   $hash"
Write-Host 'publish both numbers on the landing page' -ForegroundColor Yellow
