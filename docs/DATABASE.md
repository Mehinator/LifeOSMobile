# Zistara Alpha 1 Local Database

File: `zistara-alpha1.db3` in the MAUI application data directory.

A legacy `lifeos-phase1.db3` is copied once when the Zistara database does not yet exist.

Current schema version: **6**.

Startup performs idempotent migrations for existing 0.2.x databases: task planning columns, plan/review provider attribution, planned minutes, and legacy habit completions are preserved and migrated into explicit habit activities.

## Tables

| Table | Purpose |
|---|---|
| `Tasks` | Task data plus planning metadata |
| `Goals` | Goal definition and status |
| `Habits` | Habit definition |
| `HabitCompletions` | Legacy/current completion evidence |
| `HabitActivities` | Explicit Completed or Skipped answer per habit/date; absence means Unknown |
| `BrainDumpEntries` | Raw capture, result, provider, linked entity |
| `Notes` | Note output from Brain Dump |
| `DailyPlans` | One plan per local date, generation source, and persisted provider attribution |
| `DailyPlanItems` | Ranked plan items and planned minutes |
| `DailyCheckIns` | Morning focus/energy and evening reflection |
| `WeeklyReviews` | Measured weekly metrics, narrative, and persisted provider attribution |
| `LifeBalanceSnapshots` | Area and overall scores |
| `MemoryNodes` | User memory and trust metadata |
| `MemoryEdges` | Graph relationships |
| `HabitCoachPrograms` | Active Habit Coach programs, XP, recovery |
| `CoachMissions` | Daily coach mission and resolution |
| `SchemaVersions` | Applied schema versions |

## Important unique indexes

- `HabitCompletions(HabitId, CompletionDate)`
- `HabitActivities(HabitId, ActivityDate)`
- `DailyPlans(PlanDate)`
- `DailyCheckIns(Date)`
- `WeeklyReviews(WeekStartDate)`
- `LifeBalanceSnapshots(SnapshotDate)`
- `MemoryEdges(SourceNodeId, TargetNodeId, RelationType)`
- `HabitCoachPrograms(HabitId)`
- `CoachMissions(ProgramId, ScheduledDate)`

## Time representation

- timestamps: Unix epoch milliseconds in UTC;
- local dates: invariant `yyyy-MM-dd` strings;
- conversion: `IClock` and selected/device time zone.

## Secret boundary

AI provider keys are not stored in SQLite. They use platform SecureStorage.

## Future cloud model

The planned server model uses PostgreSQL with `AccountId`, workspace isolation, row-level security, audit records, and explicit sync contracts. It is not implemented in Alpha 1.
