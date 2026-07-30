#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
python3 scripts/static_validate.py
dotnet restore LifeOS.Core.slnf
dotnet build LifeOS.Core.slnf --configuration Release --no-restore
dotnet test tests/LifeOS.Application.Tests/LifeOS.Application.Tests.csproj --configuration Release --no-build
