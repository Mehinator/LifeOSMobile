# Changelog

## 0.3.10 - Simple redesign and reminders at the start time

- Today is now a day timeline: tasks sit at their hour, tapping an hour prepares a task at that time, tasks without a time are listed above, and the add box is pinned at the bottom.

- New look: Vazirmatn font, warm neutral surfaces, one green accent, round tick buttons, and Persian digits.
- Navigation is now five tabs (Today, Tasks, Habits, Zistara, More) instead of a drawer with 17 entries. Other screens open from More with a normal back button.
- Today was rebuilt around the daily loop: add a task, tick tasks and habits, see tomorrow, tell Zistara what happened. The growth tree, AI status line and extra navigation buttons were removed from it.
- Tasks, Habits, Goals and Memory ask only for a name (plus day and time for tasks); the remaining fields are folded under "More options".
- Reports now start with what happened and what to do next; the scoring details are folded. Settings are grouped by purpose.
- The app icon and splash screen are green to match the new accent.

- A task with a start time now reminds you at that time. Android uses a system alarm, so the reminder arrives when the app is closed and is scheduled again after a restart or an app update. Windows shows a toast while Zistara is running.
- Each reminder has three buttons: Done, In 15 min, and Tomorrow. They update the task without opening the app.
- Reminders follow the task list automatically: finishing, deleting, or re-timing a task (from any screen or from an AI capture) cancels or moves its reminder.
- Added a Reminders switch in Settings (on by default). Android 13+ asks for notification permission the first time a timed task exists.
- Removed leftover `.before-*` backup copies of source files.
- Updated MAUI version metadata to 0.3.10 / build 17.

## 0.3.9 - Daily list, task times, and a working free AI

- Today is now a real daily list: today, tomorrow, and later/no-date lists with one-tap ticking, a progress count, a done-today list, and unfinished work from earlier days carried into today instead of disappearing.
- Added quick add on Today ("for today" / "for tomorrow") with an optional start time, and move-to-today / move-to-tomorrow actions.
- Tasks now have an optional exact start time (`ScheduledStartUtc`, stored in UTC, converted with the device time zone and daylight-saving aware). The task editor has a start-time field and the task list shows the time. This is the foundation for reminders; no notification is sent yet.
- Persian users now see the Solar Hijri date and weekday on Today.
- Removed the dead OpenCode/Puter free-AI backends. Zistara Free AI now calls a small Cloudflare Workers AI proxy (`server/ai-proxy`) that needs no third-party key, limits each install to 60 requests per day, and works with a swappable model. The app retries dropped connections and sends earlier chat turns as real messages so replies stop echoing the user.
- Added the core of the Memory Vault: memories as Obsidian-compatible Markdown files with two-way sync, tombstone-to-trash on delete, and relevance-based retrieval for Persian and English. It is not wired into the UI yet.
- New app icon and splash screen: a sprout inside a ring of eight dots (the eight Life Wheel areas).
- Added docs/PRODUCT_STRATEGY.fa.md with the product gap analysis, researched design rules, and phased roadmap.
- Schema version 10; updated MAUI version metadata to 0.3.9 / build 16.

## 0.3.8.2 - Free AI stabilization and trustworthy capture

- Replaced the active Puter/gpt-5.4-nano free path with the replaceable Zistara Free AI Beta test backend using `hy3-free` through the OpenCode Zen OpenAI-compatible endpoint.
- Kept BYOK providers while simplifying normal Free AI setup and hiding backend model details from ordinary product flow.
- Connection tests now exercise both structured and text requests, and Ask Zistara reports provider failure instead of generating a fake local conversation response.
- Actionable chat messages can enter narrative capture after a successful AI reply and show an undoable receipt.
- Added evidence/state/Habit guards before AI-generated narrative changes are auto-applied, while preserving semantic duplicate matching and short safe titles.
- Reduced Ask Zistara cloud context to four recent turns plus only locally matched relevant tasks, goals, habits, memories, or Life Wheel data.
- Added delete-one and clear-all actions to My Captures using soft deletion; already-created tasks and habits are intentionally preserved.
- Added root-route back history for secondary Shell pages.
- Included the null-safe legacy receipt fix and corrected Habit candidate ordering from the 0.3.8.1 test cycle.
- Updated MAUI version metadata to 0.3.8.2 / build 15.

## 0.3.8.1 - Narrative actions, duplicate protection, and calmer navigation

- Reworked quick capture into a narrative-to-plan engine that can complete an existing task or habit, mark a blocked attempt, keep an unfinished intention open, log a completed unplanned activity, or create a new item only when needed.
- Added semantic matching against existing tasks, today's habit outcomes, recent captures, and previously completed patterns so natural phrases update the same real-world item instead of creating repeated records.
- Serialized capture analysis and added exact and semantic duplicate guards for back-to-back submissions; repeated completion does not grant duplicate progress or create another item.
- Added short reminder-style titles such as `تماس با دکتر`, protected important nouns from model rewriting, and reject unsafe generated titles such as `دکتر` becoming `دکستر`.
- Added visible capture receipts with destination, blocked reason, reschedule-to-tomorrow, cancel, and one-action undo while preserving the original narrative in My Captures.
- Simplified primary navigation to Today, My Captures, Zistara, and My World; tasks, goals, habits, Atlas, reports, settings, and diagnostics remain available inside My World.
- Removed all Zistara-enforced daily AI blocking. The current Puter model remains `gpt-5.4-nano`; any external allowance or availability remains controlled by Puter.
- Changed Ask Zistara to natural text responses instead of a required structured JSON envelope so a malformed memory/evidence field no longer discards the conversation.
- Added Blocked, Deferred, and Canceled task states to the editor and excluded canceled work from active plans, assistant context, overdue totals, and goal progress.
- Updated MAUI version metadata to 0.3.8.1 / build 14.

## 0.3.8 - Simple Today and gentle return

- Replaced the start dashboard with a calm Today workspace containing up to three important tasks, quick capture, Ask Zistara, a small growth tree, and secondary navigation.
- Made quick capture durable before AI processing and removed mandatory category, life-area, tag, priority, and date fields from the first-save path.
- Added post-save Task, Goal, Habit, Note, Memory, and Concern suggestions with accept, change, and ignore actions.
- Added optional voice-to-text capture through the Android and Windows system speech services without retaining audio files.
- Added Zistara Free AI using Puter.js User-Pays AI, with no developer API key embedded in the client, user-triggered activation, conservative local feature quotas, and deterministic local fallback.
- Rebuilt AI settings around Free AI, optional personal API providers, connection testing, key removal, disabling, and return to Free AI.
- Added the future `AiAccessMode` contract for Free, Personal, and Pro without adding pricing, purchase, advertising, or a paywall.
- Added a gentle return flow after at least three days away, with Today, Later, and No-longer-needed decisions and no failure or lost-streak language.
- Added a non-punitive mini growth tree with deduplicated important-task events, short animation, optional haptics, and optional sound.
- Added SQLite schema version 9 and persisted AI suggestion JSON without deleting existing Brain Dump captures.
- Kept Atlas, reports, memory, tasks, goals, habits, personal providers, and the 0.3.7 relationship deletion fixes available.
- Updated MAUI version metadata to 0.3.8 / build 13.

## 0.3.7.1 - Relationship deletion and atlas hit-test fix

- Added an explicit delete action for every relationship shown in the node details drawer.
- Added a confirmation prompt before removing a relationship.
- Relationship deletion now creates a tombstone so automatic atlas synchronization does not recreate a relationship the user removed.
- Recreating the same relationship from the atlas restores the existing tombstone and avoids unique-index conflicts.
- Fixed mirrored hover and hit-testing in Persian/RTL layouts by keeping the graph coordinate surface left-to-right.
- Updated the application display version to 0.3.7.1.

## 0.3.7 - Atlas interaction and navigation stabilization

- Replaced the Atlas view dropdown with a visible tab bar for the map, timeline, life areas, and insights.
- Made a single click select a node and show an in-canvas preview; double-click or press-and-hold opens a temporary details drawer instead of a permanently fixed panel.
- Enlarged the invisible hit target around every node and selected the nearest eligible node to make dense clusters easier to use.
- Added pointer hover, node halos, relation-aware dimming, clearer relationship colors, and a distinct destination highlight while creating a relationship.
- Replaced relationship target/type dropdowns with a guided flow: choose the source, click a destination node, then choose a common relationship chip.
- Improved timeline, life-area, and insight cards without changing the underlying local-first data model.
- Made AI memory-proposal enum parsing tolerant of string, numeric, and object-shaped values so an unexpected `proposedMemory.kind` no longer discards the whole response.
- Added the master Persian product proposal to `docs/` as the long-term product reference.
- Updated the application display version to 0.3.7.
## 0.3.6 - Radial Life Atlas and deliberate node interaction

- Rebuilt the relationship canvas as a stable radial atlas with the local user at the center and all eight fixed life areas always visible around it.
- Positioned single-area items inside their area territory and multi-area items between the related territories, with deterministic collision avoidance for a stable layout.
- Replaced large graph cards with compact circular nodes; a tap reveals only the title, while double-tap or press-and-hold opens full details and relationships.
- Kept relationship lines hidden by default and emphasized only the relationships of the detail-selected node to reduce visual noise.
- Added source/reason, recorded or occurred time, and all connected life areas to the node detail panel.
- Added a phone-specific vertical atlas layout while retaining the wider desktop graph/detail split.
- Preserved the user node and all eight area anchors during search filtering.
- Added multi-area text inference so an explicit memory can belong to more than one life area when the user's statement clearly mentions multiple areas.
- Updated the application display version to 0.3.6.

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
