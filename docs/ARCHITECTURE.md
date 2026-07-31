# Zistara Alpha 1 Architecture

## Dependency direction

```text
LifeOS.Domain
    ↑
LifeOS.Application
    ↑
LifeOS.Mobile.Infrastructure
    ↑
LifeOS.Mobile
```

Optional server path:

```text
LifeOS.Contracts
    ↑
LifeOS.Api.Infrastructure
    ↑
LifeOS.Api
```

The technical project names remain `LifeOS.*`; the product branding is Zistara.

## Local runtime

```text
MAUI Page / ViewModel
  → Application Service
    → Domain Entity
    → SQLite Repository
```

## BYOK AI runtime

```text
MAUI feature
  → bounded context
  → DeviceAiClient
  → selected external provider
  → validation and fallback
  → user confirmation/domain invariant
  → SQLite
```

The normal BYOK path does not require the ASP.NET API.

## Trust boundary

- `IClock` is the time authority.
- `MemoryNode.FactStatus` separates fact, pattern, and inference.
- `MemoryService.SaveProposalAsync` turns a user-confirmed inference into `ConfirmedInference`.
- `HabitActivity` stores explicit Completed or Skipped answers; no row means Unknown.
- planner output is revalidated and capacity-limited after AI generation.
- source IDs must belong to the supplied task/goal/habit context.
- AI cannot write directly to repositories.

## Core domain

- `TaskItem`
- `Goal`
- `Habit`, `HabitCompletion`, `HabitActivity`
- `BrainDumpEntry`, `NoteItem`
- `DailyPlan`, `DailyPlanItem`
- `DailyCheckIn`
- `WeeklyReview`, `LifeBalanceSnapshot`
- `MemoryNode`, `MemoryEdge`
- `HabitCoachProgram`, `CoachMission`

## Services

- `BrainDumpService`
- `DailyPlannerService`
- `WeeklyReviewService`
- `LifeBalanceService`
- `MemoryService`
- `DailyLifecycleService`
- `HabitCoachService`
- `PersonalAssistantContextBuilder`

## Persistence

SQLite is the source of truth in Alpha 1. Repositories are replaceable for future sync. GUID IDs, audit timestamps, soft delete, and schema versioning are retained.

## Future server architecture

A registered, multi-device version will introduce:

- ASP.NET Core Identity;
- PostgreSQL;
- Account/Workspace isolation;
- sync change feed and conflict rules;
- server-side managed AI;
- aggregate analytics isolated from personal storage.

These are blueprint items, not hidden unfinished runtime modules.
