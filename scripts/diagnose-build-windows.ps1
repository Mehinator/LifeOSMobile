[CmdletBinding()]
param(
    [ValidateSet('Core', 'Windows', 'Android')]
    [string]$Target = 'Android'
)

$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')

function Write-Section([string]$Title) {
    Write-Host "`n== $Title ==" -ForegroundColor Cyan
}

Write-Section '.NET executable resolution'
$dotnetCandidates = @(where.exe dotnet 2>$null)
if ($dotnetCandidates.Count -eq 0) {
    throw '.NET SDK was not found in PATH.'
}

$dotnetPath = (Get-Command dotnet).Source
$dotnetCandidates | ForEach-Object { Write-Host $_ }
Write-Host "Selected: $dotnetPath" -ForegroundColor Yellow

if ($dotnetPath -match 'Program Files \(x86\)') {
    throw @"
The x86 .NET SDK is selected. .NET MAUI requires the x64 SDK.
Remove C:\Program Files (x86)\dotnet from PATH or uninstall the x86 SDK,
then reopen Visual Studio and PowerShell.
"@
}

Write-Section '.NET SDK information'
dotnet --info

Write-Section 'Installed workloads'
$workloadOutput = dotnet workload list | Out-String
Write-Host $workloadOutput

$hasMaui = $workloadOutput -match '(?im)^\s*maui\s'
$hasWindows = $hasMaui -or ($workloadOutput -match '(?im)^\s*maui-windows\s')
$hasAndroid = $hasMaui -or ($workloadOutput -match '(?im)^\s*(android|maui-android)\s')

if ($Target -eq 'Windows' -and -not $hasWindows) {
    throw @"
The MAUI Windows workload is not installed for the selected x64 .NET SDK.
Close Visual Studio, open Visual Studio Installer, choose Modify, and install
'.NET Multi-platform App UI development' with its default optional components.
Do not run dotnet workload install/restore if Visual Studio Installer manages MAUI.
"@
}

if ($Target -eq 'Android' -and -not $hasAndroid) {
    throw @"
The Android workload is not installed for the selected x64 .NET SDK.
Close Visual Studio, open Visual Studio Installer, choose Modify, and install
'.NET Multi-platform App UI development' with its default optional components,
including Android SDK setup and Microsoft OpenJDK.
Do not install maui-tizen; that message is a misleading workload-resolver result.
"@
}

Write-Section 'Removing stale build output'
Get-ChildItem -Path . -Directory -Recurse -Force |
    Where-Object { $_.Name -in @('bin', 'obj') } |
    Remove-Item -Recurse -Force

Write-Section 'Building Core, API, and tests'
dotnet restore .\LifeOS.Core.slnf
dotnet build .\LifeOS.Core.slnf --configuration Debug --no-restore
dotnet test .\tests\LifeOS.Application.Tests\LifeOS.Application.Tests.csproj `
    --configuration Debug `
    --no-build

if ($Target -eq 'Core') {
    Write-Host "`nCore build completed successfully." -ForegroundColor Green
    exit 0
}

$mobileProject = '.\src\LifeOS.Mobile\LifeOS.Mobile.csproj'
$framework = if ($Target -eq 'Android') {
    'net10.0-android'
} else {
    'net10.0-windows10.0.19041.0'
}

Write-Section "Building MAUI target with framework-specific restore: $framework"
dotnet build $mobileProject `
    --configuration Debug `
    --framework $framework

Write-Host "`n$Target build completed successfully." -ForegroundColor Green
