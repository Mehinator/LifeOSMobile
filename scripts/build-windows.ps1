[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug'
)

$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')

function Invoke-DotNet {
    param(
        [Parameter(Mandatory = $true)]
        [string[]]$Arguments
    )

    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
}

Write-Host "Removing stale bin and obj folders..." -ForegroundColor Cyan
Get-ChildItem -Path . -Directory -Recurse -Force |
    Where-Object { $_.Name -in @('bin', 'obj') } |
    Remove-Item -Recurse -Force

Write-Host "Installed workloads:" -ForegroundColor Cyan
Invoke-DotNet -Arguments @('workload', 'list')

Write-Host "Building core, API, and tests..." -ForegroundColor Cyan
Invoke-DotNet -Arguments @('build', '.\LifeOS.Core.slnf', '--configuration', $Configuration)
Invoke-DotNet -Arguments @('test', '.\tests\LifeOS.Application.Tests\LifeOS.Application.Tests.csproj', '--configuration', $Configuration, '--no-build')

Write-Host "Building MAUI Windows target..." -ForegroundColor Cyan
Invoke-DotNet -Arguments @(
    'build',
    '.\src\LifeOS.Mobile\LifeOS.Mobile.csproj',
    '--framework',
    'net10.0-windows10.0.19041.0',
    '--configuration',
    $Configuration
)

Write-Host "Windows build completed successfully." -ForegroundColor Green
