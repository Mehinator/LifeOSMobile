# Zistara — Your Personal Life OS

> **Alpha 1 / version 0.3.8**
> Created by **Mehran Farashahi — مهران فراشاهی**

Zistara is a local-first personal life system built with .NET MAUI, Clean Architecture, MVVM, SQLite, and replaceable AI providers. It is designed around three trust rules:

1. an unconfirmed AI inference is never presented as a fact;
2. current time comes from the device and selected time zone, never from a language-model guess;
3. an unrecorded day remains **Unknown**, not automatically **Failed**.

This repository keeps the established technical namespaces (`LifeOS.*`) while the product name displayed to users is **Zistara**.

## Version 0.3.8 focus

- A calm **Today** start page with one to three important tasks, quick capture, Ask Zistara, a small growth tree, and secondary access to the rest of the product
- Durable capture before AI processing; category, area, tag, priority, and date are not required for the first save
- Post-save Task, Goal, Habit, Note, Memory, or Concern suggestions that can be accepted, changed, or ignored
- Android and Windows system speech-to-text without retaining audio files in Zistara
- **Zistara Free AI** with no developer API key, optional user-triggered Puter activation, bounded local quotas, and deterministic local fallback
- Optional personal API providers and a one-action return to Free AI
- A shame-free return flow after an absence
- A short non-punitive growth-tree response after an important task

> Free cloud AI is not an unlimited guarantee. Each user receives their own Puter monthly allowance, and Zistara applies additional local daily feature limits. Core local features continue to work without AI.

## What Alpha 1 contains

- Tasks with status, priority, due date, goal link, estimated duration, minimum session, split support, preferred time, and energy requirement
- Goals with linked-task progress
- Habits across the same fixed eight Life Wheel areas, with Build, Maintain, Reduce, and Quit directions plus explicit `Completed`, `Skipped`, and `Unknown` daily states
- Capacity-aware daily planning that never deliberately exceeds the configured daily minute budget
- Goal steps and Habit Coach missions in the daily plan
- Morning check-in and evening review
- Return-after-absence awareness
- Brain Dump classification with visible provider attribution and local fallback
- Optional conversion of a Note capture into a confirmed private memory
- User-controlled memory with fact status, scope, sensitivity, importance, validity, confirmation, and relationships
- Life Atlas with direct tab navigation, an easier radial map, hover/click previews, temporary detail drawers, guided relationship creation, timeline, fixed life-area, and evidence-based insight views
- Ask Zistara with current time, remaining capacity, tasks, goals, habits, and confirmed memories as context
- A confirmation gate before an AI-proposed memory is persisted
- Habit Coach foundation: minimum viable action, daily mission, XP, level, consistency, recovery, complete/skip feedback
- Daily, weekly, and monthly reports; evidence-based suggestions are intentionally limited to the daily report
- A fixed eight-area Life Wheel used everywhere: Business, Financial matters, Health, Family/Friends, Love/Romance, Personal Development/Spirituality, Recreation/Entertainment, and Living Environment
- English and Persian RTL UI
- Light and dark themes
- AI Provider Center with Zistara Free AI by default plus optional Gemini, OpenAI, OpenRouter, Cloudflare-compatible, Ollama, and custom OpenAI-compatible personal providers
- API keys stored in .NET MAUI SecureStorage, not SQLite, Git, source files, or normal exports
- Offline deterministic behavior when no provider is configured, consent is disabled, or a provider fails

## Important Alpha boundary

Alpha 1 is a **single-person, local-device product foundation**. It does not yet include:

- account registration or cloud sync;
- shared/family workspaces;
- calendar integration or exact free-time blocks;
- Zistara Pro AI and billing (future contract only; no purchase UI in 0.3.8);
- payments, crypto checkout, Coach Pack sales, or marketplace;
- community analytics;
- English/Fitness Coach Packs;
- release signing or store publication.

The older ASP.NET Core AI gateway remains in the solution for future managed-AI and server use. Normal BYOK operation in the MAUI app no longer requires manually starting that API.

## Solution structure

```text
LifeOS.Domain
  entities and invariants: tasks, memory, context, habit activity, coach

LifeOS.Application
  use cases, capacity rules, trust-aware planning and review

LifeOS.Mobile.Infrastructure
  SQLite repositories and authoritative clock

LifeOS.Mobile
  Zistara MAUI UI, SecureStorage provider settings, direct BYOK AI clients

LifeOS.Api / LifeOS.Api.Infrastructure / LifeOS.Contracts
  optional legacy/future managed AI gateway
```

## Requirements

- .NET SDK 10.0.300 or a compatible .NET 10 SDK
- .NET MAUI workload
- Visual Studio with **.NET Multi-platform App UI development** for Windows/Android development
- Android SDK for Android builds

The repository intentionally has no active `global.json`; `global.json.example` is optional.

## Validate and build

From the repository root:

```powershell
python .\scripts\static_validate.py

dotnet restore .\LifeOS.sln
dotnet build .\LifeOS.Core.slnf -c Release
dotnet test .\tests\LifeOS.Application.Tests\LifeOS.Application.Tests.csproj -c Release

dotnet build .\src\LifeOS.Mobile\LifeOS.Mobile.csproj `
  -f net10.0-windows10.0.19041.0 `
  -c Debug
```

Android:

```powershell
dotnet build .\src\LifeOS.Mobile\LifeOS.Mobile.csproj -f net10.0-android -c Debug
```

Convenience scripts remain in `scripts/`.

## First-run flow

1. The app opens directly on **Today**.
2. Capture one thought; the local save completes before any AI request.
3. To use keyless cloud AI, open Personal AI Connection and press the visible Puter activation button. Activation is optional.
4. Optionally configure and test a personal provider; its key remains in SecureStorage.
5. Review one to three important tasks or ask Zistara to help choose them.
6. Tasks, Goals, Habits, Memory, Atlas, Reports, and the rest of Alpha remain available from secondary navigation.

## AI safety behavior

The model does not receive the SQLite database. Zistara constructs a bounded context containing only data needed for the current operation. AI output is treated as advice and validated before domain data is changed.

- Memory proposals are drafts until the user confirms them.
- The assistant is instructed not to infer motives such as migration from “I want to learn a language.”
- Exact time comes from `IClock` and the configured time zone.
- Planner capacity is enforced again after AI output.
- Provider failure switches to local deterministic rules and is shown in the UI.

## Secret handling

Never commit API keys. The key previously shared in a chat or ticket must be considered exposed and rotated. Zistara stores the active BYOK secret in platform SecureStorage.

## Documentation

- [Alpha 1 product boundary](docs/ZISTARA_ALPHA1.md)
- [Product blueprint](docs/PRODUCT_BLUEPRINT.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Database](docs/DATABASE.md)
- [Security and privacy](docs/SECURITY.md)
- [Acceptance checklist](docs/PHASE1_ACCEPTANCE.md)
- [Build validation](docs/BUILD_VALIDATION.md)

## Release documentation

- `docs/RELEASE_0.3.8.md`
