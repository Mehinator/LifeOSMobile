# Phase 1 Local Database

The SQLite database is stored in the MAUI application data directory as `lifeos-phase1.db3`.

## Tables

| Table | Purpose |
|---|---|
| `Tasks` | Task title, status, priority, due date, goal link, life area, completion, audit, soft delete |
| `Goals` | Goal details, importance, life area, target date, completion, audit, soft delete |
| `Habits` | Daily habit definition and activation state |
| `HabitCompletions` | One completion record per habit and local date |
| `BrainDumpEntries` | Raw capture, classification, confidence, provider, processing result |
| `Notes` | Note content created from Brain Dump |
| `DailyPlans` | One generated plan per local date |
| `DailyPlanItems` | Ranked task/habit recommendations belonging to a plan |
| `WeeklyReviews` | Weekly deterministic metrics and generated narrative |
| `LifeBalanceSnapshots` | Daily score snapshot for four life areas |
| `SchemaVersions` | Applied local schema versions |

## Important constraints

- `HabitCompletions(HabitId, CompletionDate)` is unique.
- `DailyPlans(PlanDate)` is unique.
- `WeeklyReviews(WeekStartDate)` is unique.
- `LifeBalanceSnapshots(SnapshotDate)` is unique.
- User-created aggregate identifiers are GUIDs.
- Tasks, goals, habits, brain dumps, and notes support soft delete.

## Phase 1 schema version

Current schema version: `2`.

SQLite table initialization is idempotent. New additive fields are applied through sqlite-net table migration behavior. Destructive migration, cloud reconciliation, and conflict resolution are future concerns and are not implemented in Phase 1.
