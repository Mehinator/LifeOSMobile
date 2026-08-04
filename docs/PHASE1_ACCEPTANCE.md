# Zistara Alpha 1 Acceptance Checklist

## Branding

- [x] Product display name is Zistara.
- [x] Creator is shown as Mehran Farashahi / مهران فراشاهی.
- [x] Assembly metadata contains creator, product, company, and copyright.

## Local-first operation

- [x] Task, Goal, Habit, Memory, Coach, Check-in, Plan, and Review data use SQLite.
- [x] Normal BYOK operation does not require the ASP.NET API.
- [x] External AI failure preserves local functionality.

## AI Provider Center

- [x] Provider can be selected in UI.
- [x] Base URL and model can be configured.
- [x] Connection can be tested.
- [x] API key uses SecureStorage.
- [x] Key can be removed.
- [x] Output source is displayed.
- [x] Local fallback is explicit.

## Trust and context

- [x] Device/configured time zone is authoritative.
- [x] UTC timestamps and local dates are separated.
- [x] Last visit and last meaningful activity are tracked.
- [x] Return after absence is acknowledged.
- [x] Explicit Fact, Imported Fact, Observed Pattern, Inference, and Confirmed Inference exist.
- [x] Confirming an inference changes its status.
- [x] AI prompt prohibits unsupported motives.

## Brain Dump

- [x] Capture and classify Task, Goal, Habit, or Note.
- [x] Preserve raw input and provider.
- [x] Create a local entity.
- [x] Offer explicit Save as Memory for Note results.
- [x] Local fallback remains usable.

## Tasks and Goals

- [x] CRUD and soft delete.
- [x] Task status, priority, due date, life area, and goal link.
- [x] Task estimated minutes, minimum session, splitting, preferred time, and energy.
- [x] Goal importance and linked-task progress.

## Habits

- [x] Create, edit, and soft-delete.
- [x] Completed, Skipped, and Unknown states.
- [x] Unknown is represented by no explicit resolution row.
- [x] Unknown is not counted as explicit failure.
- [x] Seven-day history distinguishes ✓, ×, and ·.
- [x] Resolved consistency excludes Unknown days.
- [x] Explicit Skip ends the resolved streak; Unknown pauses it.

## Daily lifecycle

- [x] Morning focus and energy.
- [x] Evening reflection.
- [x] Check-ins persist by local date.

## Planner

- [x] Plan can be generated from Task, Goal, Habit, or Coach data.
- [x] Goal-only users can generate a goal step.
- [x] Total planned minutes do not exceed configured daily capacity.
- [x] Unsplittable/minimum-session rules are enforced.
- [x] Provider source and reason are shown.
- [x] Coach mission replaces a duplicate generic habit suggestion.

## Memory and Life Atlas

- [x] Create explicit memory.
- [x] Set kind, scope, sensitivity, importance, occurred date, and expiry.
- [x] Create relationships.
- [x] Confirm or delete memory.
- [x] Ask Zistara memory proposal requires confirmation.
- [x] Atlas provides timeline, fixed-area, focused-relationship, and insight views.
- [x] Focused graph supports pan, pinch/button zoom, fit, node selection, and relation creation.
- [x] Tasks, goals, habits, explicit conversation entities, and fixed life areas can appear in the atlas.
- [x] Unconfirmed inference has distinct styling.

## Ask Zistara

- [x] Receives authoritative local time and time zone.
- [x] Receives daily capacity, planned minutes, and remaining capacity.
- [x] Receives tasks, goals, habits, and confirmed/relevant memory.
- [x] Does not claim exact time slots without availability-block data.
- [x] Displays provider and evidence summary.

## Habit Coach

- [x] Start one program per habit.
- [x] Set minimum viable action and daily minute budget.
- [x] Generate one mission per local date.
- [x] Complete or explicitly skip a mission.
- [x] Sync mission result to habit resolution.
- [x] Award XP and calculate level.
- [x] Track recovery after explicit skipped missions.
- [x] Add pending mission to daily plan within capacity.

## Reports

- [x] Daily, weekly, and monthly measured periods.
- [x] Evidence-based suggestions are limited to the daily report.
- [x] Only explicit skipped habit activity contributes to missed habit count.
- [x] Goal progress summary.
- [x] Provider/local source label.
- [x] Fixed eight-area Life Wheel and evidence-gated performance scoring.

## Validation still required on developer machine

- [ ] `dotnet restore` on the target repository.
- [ ] core Release build.
- [ ] xUnit test execution.
- [ ] MAUI Windows build and runtime smoke test.
- [ ] MAUI Android build and runtime smoke test.
- [ ] real Gemini test using a rotated key.
- [ ] visual, accessibility, and RTL QA.
- [ ] release signing.
