[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"

[Environment]::SetEnvironmentVariable("GEMINI_API_KEY", $null, "User")
[Environment]::SetEnvironmentVariable("Gemini__Enabled", $null, "User")
[Environment]::SetEnvironmentVariable("Gemini__Model", $null, "User")

Remove-Item Env:GEMINI_API_KEY -ErrorAction SilentlyContinue
Remove-Item Env:Gemini__Enabled -ErrorAction SilentlyContinue
Remove-Item Env:Gemini__Model -ErrorAction SilentlyContinue

Write-Host "Gemini environment variables were removed for the current user." -ForegroundColor Green
