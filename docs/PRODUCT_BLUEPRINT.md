# Zistara Product Blueprint

## Product definition

**Zistara is a personal Life OS that remembers with permission, plans from real constraints, explains its recommendations, and coaches measurable growth.**

## Product pillars

```text
Life Manager
  tasks, goals, habits, time, daily plan

Life Memory
  facts, preferences, events, validity, graph

Life Assistant
  context-aware conversation and explainable proposals

Life Coach
  assessment, roadmap, mission, evaluation, report card
```

## Planned knowledge layers

1. general model knowledge;
2. curated Zistara domain knowledge;
3. private context and confirmed memory of the current user;
4. optional, aggregated, privacy-preserving community signals.

The model never receives unrestricted SQL access. A controlled context builder retrieves only relevant data.

## Future account architecture

### Guest

- local SQLite only;
- no registration;
- BYOK allowed;
- export/import before uninstall is the user's responsibility.

### Registered account

Planned authentication:

- email/password;
- Google;
- later Apple, Microsoft, passkeys, and magic links.

Planned server stack:

- ASP.NET Core Identity;
- PostgreSQL;
- `AccountId` on personal rows;
- row-level security;
- encrypted sync protocol;
- device/session management;
- account export and deletion.

### Workspaces

Future model:

```text
Account
  ├─ Personal workspace
  ├─ Family workspace
  └─ Team workspace
```

Alpha 1 implements only a local personal workspace.

## Future Coach architecture

Coach Engine lifecycle:

```text
assessment
→ competency profile
→ goal
→ roadmap
→ daily mission
→ evidence
→ evaluation
→ report card
→ adapted roadmap
```

Coach types:

- Learn Coach
- Practice Coach
- Build Coach
- Change Coach

Planned Coach Packs:

- Habit Coach
- English Coach
- IELTS Coach
- Fitness Coach
- Programming Coach
- Study Coach

Habit Coach is the first foundation because it validates time, memory, feedback, recovery, and planning with lower safety risk.

## Healthy gamification

Zistara should reward real-world progress, not screen time.

- XP from completed evidence-based missions;
- Level for activity and commitment;
- Mastery for demonstrated competence;
- healthy streak, consistency, recovery streak, and grace days;
- quests, skill tree, milestones, and report cards;
- no punishment for an unrecorded day;
- no dark patterns designed to keep the user inside the app.

## Future community analytics

Community insights must be a separate opt-in system.

Allowed direction:

- structured categories;
- duration buckets;
- time-of-day buckets;
- broad geography selected by the user;
- minimum cohort thresholds;
- aggregated metrics;
- privacy-preserving noise where appropriate.

Not allowed:

- raw memories;
- conversation text;
- personal graph export;
- exact location;
- individual-level sale or access;
- sensitive health or relationship text.

Community evidence is always weaker than the user's direct constraints and personal history.

## Future revenue architecture

Product quality comes first. Planned options:

- Zistara Pro;
- managed AI usage;
- specialist Coach Packs;
- coach marketplace;
- human coach + AI programs;
- family plan;
- optional B2B aggregate insights as a separate product.

Billing is provider-abstracted so later channels can include store billing, web checkout, or legally compliant crypto checkout without coupling the core Coach Engine to payment code.
