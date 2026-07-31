# LifeOS AI — Phase 1

> Current package: **0.2.0**


LifeOS AI is an offline-first personal life organizer built with .NET MAUI, ASP.NET Core Web API, SQLite, Clean Architecture, MVVM, dependency injection, and replaceable AI providers.

This repository implements **only Phase 1**. Future capabilities are represented by extension-friendly boundaries, not unfinished production features.

## Phase 1 included

- Brain Dump capture with automatic Task, Goal, Habit, or Note classification
- Local rule-based classification when AI is disabled or unavailable
- Task create, edit, status, completion/reopen, priority, due date, life area, optional goal link, and soft delete
- Goal create, edit, completion/reopen, automatic linked-task progress, and soft delete
- Daily habit create, edit, completion toggle, seven-day history, consistency, streak, and soft delete
- Daily Planner with up to three top priorities, two recommended tasks, and two suggested habits
- Weekly Review with completed tasks, goal progress, habit consistency, missed activities, observations, and recommendations
- Four-area Life Balance Score: Career, Health, Learning, and Personal Development
- English and Persian UI, including RTL layout
- Light and dark themes
- Local SQLite persistence and offline operation
- ASP.NET Core AI gateway with rate limiting, structured-output validation, OpenAI adapter, and deterministic fallback
- Unit tests, static validation, and GitHub Actions core CI

## Architecture

```text
LifeOS.Mobile
  presentation, Shell navigation, MVVM, localization, themes
        |
LifeOS.Application
  use cases, deterministic planning/review/scoring rules
        |
LifeOS.Domain
  entities, invariants, enums

LifeOS.Mobile.Infrastructure
  SQLite repositories, clock, resilient AI HTTP client

LifeOS.Api
  Phase 1 AI-only HTTP endpoints
        |
LifeOS.Api.Infrastructure
  provider abstraction, OpenAI adapter, rule-based fallback
```

All user-owned Phase 1 data remains in the mobile SQLite database. The API has no Task, Goal, Habit, user-account, synchronization, or cloud-storage endpoints.

## Prerequisites

- .NET 10 SDK compatible with `global.json`
- .NET MAUI workload for mobile/desktop builds
- Android SDK for Android builds
- Windows App SDK prerequisites for Windows builds
- macOS and Xcode for iOS builds

On Windows, install **.NET Multi-platform App UI development** from Visual Studio Installer. This package pins SDK `10.0.300` and workload set `10.0.302` in `global.json`.

## Repair and build on Windows

Install the **.NET Multi-platform App UI development** workload through Visual Studio Installer, close Visual Studio, and run from an x64 PowerShell terminal:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\scripts\build-windows.ps1
```

Build Android with:

```powershell
.\scripts\build-android.ps1
```

On Windows, this revision excludes the iOS target. iOS is enabled when the project is evaluated on macOS. A `maui-tizen` error does not mean this project targets Tizen; it can be a misleading workload-resolution error caused by an incomplete or mismatched MAUI installation.

## Validate the core solution

Linux/macOS:

```bash
./scripts/validate-core.sh
```

Windows PowerShell:

```powershell
./scripts/validate-core.ps1
```

Equivalent commands:

```bash
python3 scripts/static_validate.py
dotnet restore LifeOS.Core.slnf
dotnet build LifeOS.Core.slnf --configuration Release --no-restore
dotnet test tests/LifeOS.Application.Tests/LifeOS.Application.Tests.csproj --configuration Release --no-build
```

`LifeOS.Core.slnf` deliberately excludes the MAUI presentation project so domain, application, persistence, API, and tests can be validated without installing mobile workloads.

## Run the API

```bash
dotnet run --project src/LifeOS.Api
```

Development endpoints:

```text
GET  http://localhost:5180/api/v1/health
POST http://localhost:5180/api/v1/ai/classify-brain-dump
POST http://localhost:5180/api/v1/ai/generate-daily-plan
POST http://localhost:5180/api/v1/ai/generate-weekly-review
```

Development OpenAPI JSON:

```text
http://localhost:5180/openapi/v1.json
```

## Run the MAUI app

Android:

```bash
dotnet build src/LifeOS.Mobile/LifeOS.Mobile.csproj -f net10.0-android
```

Windows:

```bash
dotnet build src/LifeOS.Mobile/LifeOS.Mobile.csproj -f net10.0-windows10.0.19041.0
```

iOS, on macOS with Xcode:

```bash
dotnet build src/LifeOS.Mobile/LifeOS.Mobile.csproj -f net10.0-ios
```

The Android emulator uses `http://10.0.2.2:5180/`. Windows and the iOS Simulator use `http://localhost:5180/`. For a physical device, change `ApiDefaults.BaseUrl` in `src/LifeOS.Mobile/Services/AppServices.cs` to a reachable HTTPS address.

## Enable OpenAI

The API works without an API key by using the deterministic provider. To enable OpenAI, use user secrets:

```bash
dotnet user-secrets set "OpenAI:Enabled" "true" --project src/LifeOS.Api
dotnet user-secrets set "OpenAI:ApiKey" "YOUR_KEY" --project src/LifeOS.Api
dotnet user-secrets set "OpenAI:Model" "YOUR_SUPPORTED_MODEL" --project src/LifeOS.Api
```

The user must also enable AI processing consent in the mobile Settings page. Provider credentials are never stored in the mobile application.

## Development networking

- Android clear-text HTTP is enabled only to support local emulator development.
- Use HTTPS and remove broad clear-text allowances before release.
- The Phase 1 API is an AI gateway, not a public multi-user backend. Add production authentication before exposing a paid provider endpoint to the internet.

## Deliberately not implemented

- User accounts and authentication
- Cloud synchronization or multi-device support
- AI memory or vector storage
- Calendar synchronization
- Finance, relationships, family management, or health-device integrations
- Voice assistant, wearables, smart notifications, or collaboration
- Team workspaces, event sourcing, microservices, or message brokers

See `docs/PHASE1_ACCEPTANCE.md` for the exact product boundary and `docs/BUILD_VALIDATION.md` for validation status.

## SDK and workload compatibility

The distributable intentionally has no active `global.json`. Pinning a specific `workloadVersion` can break SDK resolution on another machine. `global.json.example` is optional and deliberately does not pin a workload version.

## First run

On Windows, the navigation sidebar is always visible. Start with **Brain Dump**, **Tasks**, **Goals**, or **Habits**. The Dashboard intentionally does not generate an empty plan; it becomes active after at least one task or habit is created.


## Gemini AI setup

Gemini is the primary AI provider in version 0.2.0. Never hardcode a provider key in the repository or MAUI app.

On Windows:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\scripts\configure-gemini.ps1
.\scripts\run-development.ps1
```

The key is stored as the current Windows user's `GEMINI_API_KEY` environment variable. The backend exposes a secret-free status endpoint at `http://localhost:5180/api/v1/ai/status`. Enable AI processing consent in the app Settings page before testing Brain Dump, Daily Plan, and Weekly Review.

See `docs/GEMINI_SETUP.md` for security and troubleshooting details.
