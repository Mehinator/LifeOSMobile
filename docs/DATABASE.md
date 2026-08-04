# Zistara Alpha 1 Local Database

File: `zistara-alpha1.db3` in the MAUI application data directory.

A legacy `lifeos-phase1.db3` is copied once when the Zistara database does not yet exist.

Current schema version: **9**.

Startup performs idempotent migrations for existing databases. Version 8 preserved existing data while mapping older task, goal, habit, Life Wheel, and balance categories into the fixed eight-area taxonomy. Version 9 adds durable post-save AI suggestion JSON to Brain Dump entries. Legacy score columns remain internal migration inputs only.

## Tables

| Table | Purpose |
|---|---|
| `Tasks` | Task data plus planning metadata |
| `Goals` | Goal definition and status |
| `Habits` | Habit definition, fixed life area, Build/Maintain/Reduce/Quit direction, and optional reduction limit |
| `HabitCompletions` | Legacy/current completion evidence |
| `HabitActivities` | Explicit Completed or Skipped answer per habit/date; absence means Unknown |
| `BrainDumpEntries` | Raw capture, post-save suggestion JSON, result, provider, linked entity |
| `Notes` | Note output from Brain Dump |
| `DailyPlans` | One plan per local date, generation source, and persisted provider attribution |
| `DailyPlanItems` | Ranked plan items and planned minutes |
| `DailyCheckIns` | Morning focus/energy and evening reflection |
| `WeeklyReviews` | Persisted weekly AI/local review narrative and provider attribution |
| `LifeBalanceSnapshots` | Area and overall scores |
| `MemoryNodes` | User memories plus Life Atlas entities such as people, organizations, activities, games, roles, tasks, goals, habits, emotions, routines, and fixed life areas |
| `MemoryEdges` | Graph relationships |
| `HabitCoachPrograms` | Active Habit Coach programs, XP, recovery |
| `CoachMissions` | Daily coach mission and resolution |
| `LocalUserProfiles` | Local personal profile metadata |
| `LifeWheelAssessments` | Fixed eight-area Life Wheel assessments by date |
| `PerformanceSnapshots` | Evidence-gated performance score components |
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

## Fixed life-area taxonomy

The same non-editable eight areas are used by the Life Wheel, tasks, goals, habits, memory/atlas links, AI classification, and reports:

1. Business
2. Financial matters
3. Health
4. Family / friends
5. Love & romance
6. Personal development / spirituality
7. Recreation & entertainment
8. Living environment
