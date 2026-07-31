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

if ($Target -eq "Windows") {
    Write-Host "Validating Zistara source..." -ForegroundColor Cyan
    python .\scripts\static_validate.py
    if ($LASTEXITCODE -ne 0) {
        throw "Static validation failed with code $LASTEXITCODE."
    }

    Write-Host "Running Zistara for Windows..." -ForegroundColor Cyan
    Write-Host "BYOK providers are configured inside Settings > AI Provider Center; the ASP.NET API is not required." -ForegroundColor Yellow
    dotnet run --project $mobileProject -f net10.0-windows10.0.19041.0 -c Debug
    if ($LASTEXITCODE -ne 0) {
        throw "Zistara exited with code $LASTEXITCODE."
    }
    return
}

Write-Host "Starting the optional legacy/future managed-AI API..." -ForegroundColor Cyan
Write-Host "Normal Zistara BYOK usage does not require this process." -ForegroundColor Yellow

if ([string]::IsNullOrWhiteSpace($env:GEMINI_API_KEY)) {
    $storedKey = [Environment]::GetEnvironmentVariable("GEMINI_API_KEY", "User")
    if (-not [string]::IsNullOrWhiteSpace($storedKey)) {
        $env:GEMINI_API_KEY = $storedKey
    }
}

if ([string]::IsNullOrWhiteSpace($env:GEMINI_API_KEY)) {
    Write-Warning "GEMINI_API_KEY is not configured for the optional API. It will use its local fallback."
}

Write-Host "Building optional API..." -ForegroundColor Cyan
dotnet build $apiProject -c Debug
if ($LASTEXITCODE -ne 0) {
    throw "Optional API build failed with code $LASTEXITCODE."
}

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
                throw "The optional API exited before becoming ready."
            }
        }
    }

    if (-not $ready) {
        throw "The optional API did not become ready within 30 seconds."
    }

    Write-Host "Optional API is ready." -ForegroundColor Green
    $status = Invoke-RestMethod -Uri $aiStatusUrl -TimeoutSec 5
    $status | ConvertTo-Json -Depth 10 | Write-Host
    Write-Host "Press Ctrl+C to stop." -ForegroundColor Yellow
    Wait-Process -Id $apiProcess.Id
}
finally {
    if ($null -ne $apiProcess -and -not $apiProcess.HasExited) {
        Stop-Process -Id $apiProcess.Id -Force -ErrorAction SilentlyContinue
    }
}
