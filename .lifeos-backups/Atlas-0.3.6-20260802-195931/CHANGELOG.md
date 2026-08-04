# Changelog

## 0.3.5 - Life Atlas, fixed life areas, habit directions, and period reports

- Standardized every user-facing life-area category to eight fixed areas: Business, Financial matters, Health, Family/Friends, Love/Romance, Personal Development/Spirituality, Recreation/Entertainment, and Living Environment.
- Added a short scoring explanation for every Life Wheel area and removed user editing of the area taxonomy.
- Applied the same fixed areas to tasks, goals, habits, memory, reports, AI classification, and Life Atlas.
- Added Build, Maintain, Reduce, and Quit habit directions, including a daily limit for reduction habits and slip-aware tracking for reduction/quit habits.
- Added daily, weekly, and monthly report periods; evidence-based action suggestions are shown only in the daily report.
- Replaced the decorative memory graph with Life Atlas views for timeline, life areas, focused relationships, and evidence-backed insights.
- Added conservative graph extraction from explicit conversation facts and synchronized tasks, goals, habits, and the fixed life areas into the atlas.
- Added focused graph cards, relationship labels, search, filters, pan, pinch/button zoom, fit-to-view, and relationship creation.
- Kept generated graph entities out of the ordinary Memory list and out of duplicate assistant context sections.
- Updated SQLite schema to version 8 while retaining legacy score columns only for safe migration of existing local data.
- Updated the application display version to 0.3.5.

## 0.3.4 - Conversational memory and interactive Life Graph

- Clarified Life Wheel inputs: three-month importance is a priority weight, while the target is the desired end-of-period level.
- Prevented a Life Wheel target from being lower than the current satisfaction level and added a domain test for the invariant.
- Replaced generic local chat fallback responses with contextual follow-up questions for fatigue, commuting, planning, and general conversation.
- Made local-fallback status explicit when the provider denies access, reaches quota, is unconfigured, or is unavailable.
- Changed chat memory capture so transient feelings and events request one clarifying detail before saving.
- Structured saved memories into a concise title, source text, and conversation-derived summary instead of copying the sentence as the title.
- Rebuilt Life Graph layout with separated numbered nodes, click-to-inspect details, pan, pinch/button zoom, reset, selection highlighting, and in-graph relationship creation.
- Synchronized Windows and MAUI application version metadata to 0.3.4.

## 0.3.3 - Life Wheel, performance scoring, memory and task workflow

- Added a first-run Life Wheel assessment across eight life domains with current, importance, target, and focus values.
- Added a radar-style Life Wheel visualization, history-ready persistence, overall level, balance score, and attention-domain calculation.
- Added a fixed-ideal performance score with task, habit, goal, planning, and reflection components plus evidence confidence.
- Replaced the unstable dashboard life-balance number with the Life Wheel and evidence-gated performance score.
- Added direct explicit-memory saving from chat commands and a save-to-memory action on user messages.
- Reworked Tasks for quick checkbox completion, title-click editing, responsive desktop/mobile layout, and reliable scrolling.
- Added local user-profile persistence. Only Personal user is enabled; Coach publisher and Organization user remain future account types.
- Added local database path, table counts, and backup creation to Diagnostics.
- Made weekly-review AI parsing accept either text or arrays and excluded habits without resolved evidence from the consistency average.
- Updated SQLite schema to version 7.

## 0.3.2 - Conversation, Memory, Reports and Help
- Keep recent Ask Zistara conversation turns in AI context.
- Disable the fixed 90-minute planning cap by default; users may opt in later.
- Rebuild Memory and Life Graph empty states and workflows.
- Explain report data requirements and show generation progress.
- Add a complete in-app Help & Guide section.

## 0.3.1 - Stabilization, diagnostics, and responsive UI

- Fixed SQLite query translation failures caused by calling `ToString(...)` inside sqlite-net expression trees.
- Added opt-in diagnostic logging with JSONL rotation, retention, redaction, copyable reports, and a diagnostics page.
- Added application, navigation, ViewModel command, AI provider, fallback, and SecureStorage diagnostic events.
- Split provider secrets by provider and migrated the legacy shared secret safely.
- Fixed API-key removal verification and stopped re-displaying stored secrets in the UI.
- Added human-readable AI provider errors instead of rendering raw HTML responses.
- Reworked AI Provider Center with explicit key state, connection state, responsive actions, and clearer form labels.
- Reworked Ask Zistara into a responsive chat layout with message bubbles, a fixed composer, progress feedback, and memory proposal actions.
- Changed the Windows navigation drawer from permanently locked to an on-demand flyout to prevent content clipping.
- Updated the application display version to 0.3.1.

## 0.3.0 - Zistara Alpha 1: Context & Coach Foundation

- Renamed the user-facing product to **Zistara** and added creator attribution for **Mehran Farashahi / مهران فراشاهی**.
- Added direct BYOK provider configuration in the MAUI UI for Gemini, OpenAI-compatible services, OpenRouter, Cloudflare-compatible endpoints, Ollama, and custom endpoints.
- Provider secrets now use platform SecureStorage; no key is embedded in source or SQLite.
- Added explicit provider attribution, connection testing, consent gating, and local fallback.
- Added authoritative time-zone-aware context and return-after-absence awareness.
- Added Morning Check-in and Evening Review persistence.
- Added task duration, minimum-session, split, preferred-time, and energy metadata.
- Reworked daily planning to enforce a configured capacity, support goal-only plans, and include Habit Coach missions.
- Added Completed, Skipped, and Unknown habit states. Unknown no longer counts as an explicit failure.
- Added idempotent SQLite migration from 0.2.x, preserving task data, plan/review attribution, planned minutes, and legacy habit completions.
- Added Memory Inbox, fact/inference trust status, confirmation, expiry, relationships, and Life Graph.
- Added Ask Zistara with bounded personal context, remaining capacity, evidence summary, and confirm-before-save memory proposals.
- Added Habit Coach foundation with minimum viable action, daily mission, XP, level, recovery, and report data.
- Added structural validation coverage and domain tests for trust, time/context entities, planning metadata, and resolved streak behavior.
- Updated documentation for Alpha boundaries, security, database schema 6, product blueprint, and roadmap.

## 0.2.0 - Gemini AI integration

- Added `GeminiAiProvider` using the official Gemini Interactions REST API.
- Added structured JSON output for Brain Dump classification, Daily Planner, and Weekly Review.
- Gemini is now the primary provider, followed by optional OpenAI and the local rule-based fallback.
- Added environment-variable key support through `GEMINI_API_KEY` and `GOOGLE_API_KEY`.
- Added `/api/v1/ai/status` without exposing secrets.
- Added secure Windows configuration, removal, and combined API/app startup scripts.
- Added a provider-level test with a fake HTTP handler.
- No API key is stored in source code, ZIP files, or mobile binaries.

## 0.1.8 - NuGet portability fix

- Removed Central Package Management (`Directory.Packages.props`).
- Added explicit `Version` values to every `PackageReference`.
- Explicitly disabled inherited Central Package Management in `Directory.Build.props`.
- Prevents NU1010 when the repository is placed below another folder containing NuGet central package settings or when Visual Studio fails to load the central file.
- Application display version updated to 0.1.8.

## 0.1.7 - Usable first-run dashboard and navigation

- Added a permanently visible navigation sidebar on Windows and a flyout menu on mobile.
- Added direct Dashboard actions for Brain Dump, Tasks, Goals, and Habits.
- Removed the duplicated Dashboard heading.
- Replaced misleading automatic empty-plan generation with an explicit first-run state.
- Added clear empty states for plans, habits, goals, and Life Balance.
- Prevented plan generation when no task or habit exists.
- Removed fixed-height nested collections from the Dashboard to avoid blank space and clipping.
- Added localized application header/subtitle and system-language default selection.

## 0.1.6 - MAUI UI compile fixes

- Fixed nullable `DateTimeOffset?` inference in task and goal editors.
- Removed control/helper name collisions for `Label`, `Entry`, `Editor`, and `Picker`.
- Fixed MAUI binding formatting by using explicit `Binding` objects.
- Fixed picker `ItemsSource` conversion from generic collections to a concrete list.
- Applied the same binding-format correction to Dashboard, Goals, and Habits pages.
- Kept the successful core/API build and 11 passing application tests from 0.1.5.

## 0.1.5 - Correct framework-specific restore

- Fixed `NETSDK1005` for referenced `net10.0` projects.
- Removed `-p:TargetFramework=...` from MAUI restore commands.
- Windows and Android scripts now build core/API/tests first.
- MAUI builds perform their own correct framework-aware restore.
- Native `dotnet` failures now stop PowerShell scripts immediately.

## 0.1.4 - Workload portability fix

- Removed the active `global.json` that pinned `workloadVersion` to `10.0.302`.
- Added `global.json.example` without a workload-version pin.
- Prevented Visual Studio/MSBuild SDK resolver failures on machines where that exact workload set is unavailable.
- Kept the MAUI `Application` namespace-collision fix from 0.1.3.

## 0.1.3 - 2026-07-30

- Fixed the `LifeOS.Application` namespace collision with `Microsoft.Maui.Controls.Application`.
- Added explicit MAUI `Application` aliases in app, theme, and settings code.
- Pinned the repository to .NET SDK 10.0.300 and workload set 10.0.302.
- Added single-command Windows and Android build scripts.
- Added the product phase roadmap and release gates.
- Kept Tizen outside the target frameworks and build scripts.

## 0.1.2

- Added workload diagnostics and OS-specific MAUI targets.

## 0.1.1

- Fixed Application-layer compile errors and updated the OpenAPI dependency.
