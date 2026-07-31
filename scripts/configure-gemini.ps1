[CmdletBinding()]
param(
    [string]$Model = "gemini-3.6-flash"
)

$ErrorActionPreference = "Stop"

Write-Host "Optional Zistara backend Gemini configuration" -ForegroundColor Cyan
Write-Host "Normal BYOK usage should be configured inside Zistara > AI Provider Center." -ForegroundColor Yellow
Write-Host "This script configures only the optional ASP.NET backend and stores the key as a Windows user environment variable." -ForegroundColor Yellow
Write-Host ""

$secureKey = Read-Host "Paste your NEW Gemini API key" -AsSecureString
$pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureKey)

try {
    $plainKey = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)

    if ([string]::IsNullOrWhiteSpace($plainKey)) {
        throw "The API key cannot be empty."
    }

    [Environment]::SetEnvironmentVariable("GEMINI_API_KEY", $plainKey, "User")
    [Environment]::SetEnvironmentVariable("Gemini__Enabled", "true", "User")
    [Environment]::SetEnvironmentVariable("Gemini__Model", $Model, "User")

    # Make the values available in the current PowerShell session too.
    $env:GEMINI_API_KEY = $plainKey
    $env:Gemini__Enabled = "true"
    $env:Gemini__Model = $Model

    Write-Host "Gemini was configured for the optional backend for the current Windows user." -ForegroundColor Green
    Write-Host "Model: $Model"
    Write-Host "Open a new terminal before starting Visual Studio directly." -ForegroundColor Yellow
}
finally {
    if ($pointer -ne [IntPtr]::Zero) {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
    }

    $plainKey = $null
    $secureKey = $null
}
