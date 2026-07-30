[CmdletBinding()]
param(
    [switch]$BuildAndroid
)

$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')

Write-Host 'This compatibility script no longer installs or restores workloads.' -ForegroundColor Yellow
Write-Host 'It builds Windows first and optionally Android.' -ForegroundColor Yellow

& (Join-Path $PSScriptRoot 'build-windows.ps1')

if ($BuildAndroid)
{
    & (Join-Path $PSScriptRoot 'build-android.ps1')
}
