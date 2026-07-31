# Build Validation

## Structural validation

```powershell
python .\scripts\static_validate.py
```

Checks:

- JSON/XML parsing;
- solution/project references;
- C# delimiter balance;
- EN/FA localization parity and missing keys;
- known MAUI helper/binding regressions;
- unfinished-code markers;
- direct local-time bypasses (`DateTime.Today`, `DateTimeOffset.Now`, `DateTimeKind.Local`, `.LocalDateTime`).

## Core build and tests

```powershell
dotnet restore .\LifeOS.sln
dotnet build .\LifeOS.Core.slnf -c Release
dotnet test .\tests\LifeOS.Application.Tests\LifeOS.Application.Tests.csproj -c Release
```

## MAUI Windows

```powershell
dotnet build .\src\LifeOS.Mobile\LifeOS.Mobile.csproj `
  -f net10.0-windows10.0.19041.0 `
  -c Debug
```

## MAUI Android

```powershell
dotnet build .\src\LifeOS.Mobile\LifeOS.Mobile.csproj -f net10.0-android -c Debug
```

## Required smoke tests

1. open Zistara without starting the API;
2. create and reopen a Task;
3. set a Habit to Completed, Skipped, and Unknown;
4. save morning/evening check-ins;
5. generate a plan and confirm total minutes are within capacity;
6. create a memory and open Life Graph;
7. start and complete a Habit Coach mission;
8. configure a rotated Gemini key and test the connection;
9. verify provider attribution and local fallback;
10. close/reopen and verify SQLite persistence.

## Current package validation note

The source package is structurally validated by `scripts/static_validate.py`. A real .NET/MAUI build must be run on a machine with the required SDK, workloads, and platform SDKs before treating the package as a binary release.
