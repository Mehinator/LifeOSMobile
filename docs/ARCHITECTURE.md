# LifeOS Phase 1 Architecture

## Architectural rule

The codebase anticipates the complete LifeOS product vision, but only Phase 1 behavior is implemented. Future readiness is provided through stable interfaces, GUID identifiers, audit fields, soft delete, provider boundaries, and database schema versioning—not through placeholder modules or speculative services.

## Dependency direction

```text
Domain <- Application <- Mobile.Infrastructure <- Mobile composition root
Contracts <- Api.Infrastructure <- Api composition root
Contracts <- Mobile.Infrastructure
```

- `LifeOS.Domain` has no infrastructure dependency.
- `LifeOS.Application` depends only on Domain.
- `LifeOS.Mobile.Infrastructure` implements Application repository and AI-client interfaces.
- `LifeOS.Mobile` owns presentation and dependency composition.
- `LifeOS.Contracts` contains transport-only AI request/response records.
- `LifeOS.Api.Infrastructure` isolates provider-specific code.
- `LifeOS.Api` exposes only the Phase 1 AI gateway.

## Runtime data boundary

```text
MAUI UI
  -> Application service
      -> SQLite repository

MAUI AI client
  -> ASP.NET Core AI endpoint
      -> IAiProvider
          -> OpenAI or deterministic fallback
```

CRUD and reporting metrics do not depend on network access. The API receives only the candidates or aggregate metrics required for a specific AI operation. The API never receives the entire local database.

## Core aggregates

- `TaskItem`: status and completion timestamp invariant
- `Goal`: importance, life area, completion status; progress is calculated from linked tasks
- `Habit` and `HabitCompletion`: one completion per habit per local date
- `BrainDumpEntry`: raw input, processing state, classification, provider, and created entity link
- `DailyPlan` and `DailyPlanItem`: stable daily output rather than regenerating on every render
- `WeeklyReview`: deterministic metrics plus provider-generated narrative
- `LifeBalanceSnapshot`: normalized score for four Phase 1 life areas

## AI safety boundary

AI providers return structured advice only. They cannot write to SQLite, execute SQL, delete entities, or calculate authoritative metrics.

```text
Provider response
  -> schema/transport parsing
  -> gateway normalization and source-ID validation
  -> application command
  -> domain invariant
  -> repository
```

Daily Plan source identifiers must match candidate identifiers supplied by the application. Unknown, duplicated, or over-limit suggestions are ignored; an entirely invalid plan falls back to deterministic local ranking.

## Offline behavior

- AI consent disabled: no AI HTTP call is made.
- API unreachable or malformed response: local deterministic classification/planning/review is used.
- SQLite remains the source of truth.
- No background synchronization or recurring polling exists in Phase 1.

## Future extension points only

- `IAiProvider` can support Gemini without changing application use cases.
- GUID and soft-delete fields support future synchronization conflict handling.
- `SchemaVersionRecord` supports future local migrations.
- Repository interfaces allow SQLite to coexist with a future sync store.

Authentication, cloud storage, vector memory, calendar sync, finance, health integrations, voice, wearables, teams, and multi-device synchronization are intentionally absent.
