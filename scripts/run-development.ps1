[CmdletBinding()]
param(
    [ValidateSet("Windows", "ApiOnly")]
    [string]$Target = "Windows"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$apiProject = Join-Path $root "src\LifeOS.Api\LifeOS.Api.csproj"
$mobileProject = Join-Path $root "src\LifeOS.Mobile\LifeOS.Mobile.csproj"
$apiHealthUrl = "http://localhost:5180/api/v1/health"
$aiStatusUrl = "http://localhost:5180/api/v1/ai/status"

Set-Location $root

if ([string]::IsNullOrWhiteSpace($env:GEMINI_API_KEY)) {
    $storedKey = [Environment]::GetEnvironmentVariable("GEMINI_API_KEY", "User")
    if (-not [string]::IsNullOrWhiteSpace($storedKey)) {
        $env:GEMINI_API_KEY = $storedKey
    }
}

if ([string]::IsNullOrWhiteSpace($env:GEMINI_API_KEY)) {
    Write-Warning "GEMINI_API_KEY is not configured. The API will use the local rule-based fallback."
    Write-Host "Run .\scripts\configure-gemini.ps1 with a NEW key." -ForegroundColor Yellow
}

Write-Host "Building LifeOS API..." -ForegroundColor Cyan
dotnet build $apiProject -c Debug
if ($LASTEXITCODE -ne 0) {
    throw "LifeOS API build failed with code $LASTEXITCODE."
}

Write-Host "Starting LifeOS API on http://localhost:5180 ..." -ForegroundColor Cyan
$apiProcess = Start-Process -FilePath "dotnet" -ArgumentList @(
    "run",
    "--project", $apiProject,
    "--launch-profile", "http",
    "--no-build"
) -WorkingDirectory $root -PassThru

try {
    $ready = $false
    for ($attempt = 1; $attempt -le 30; $attempt++) {
        Start-Sleep -Seconds 1
        try {
            $null = Invoke-RestMethod -Uri $apiHealthUrl -TimeoutSec 2
            $ready = $true
            break
        }
        catch {
            if ($apiProcess.HasExited) {
                throw "LifeOS API exited before becoming ready. Build the API and retry."
            }
        }
    }

    if (-not $ready) {
        throw "LifeOS API did not become ready within 30 seconds."
    }

    Write-Host "API is ready." -ForegroundColor Green
    $status = Invoke-RestMethod -Uri $aiStatusUrl -TimeoutSec 5
    Write-Host ("Gemini configured: {0}; model: {1}" -f $status.gemini.configured, $status.gemini.model)

    if ($Target -eq "ApiOnly") {
        Write-Host "API-only mode. Press Ctrl+C to stop." -ForegroundColor Yellow
        Wait-Process -Id $apiProcess.Id
        return
    }

    Write-Host "Building and running the Windows app..." -ForegroundColor Cyan
    dotnet run --project $mobileProject -f net10.0-windows10.0.19041.0 -c Debug
    if ($LASTEXITCODE -ne 0) {
        throw "The Windows app exited with code $LASTEXITCODE."
    }
}
finally {
    if ($null -ne $apiProcess -and -not $apiProcess.HasExited) {
        Stop-Process -Id $apiProcess.Id -Force -ErrorAction SilentlyContinue
    }
}
