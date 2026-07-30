$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
python scripts/static_validate.py
dotnet restore LifeOS.Core.slnf
dotnet build LifeOS.Core.slnf --configuration Release --no-restore
dotnet test tests/LifeOS.Application.Tests/LifeOS.Application.Tests.csproj --configuration Release --no-build
