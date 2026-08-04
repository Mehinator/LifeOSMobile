# Zistara Alpha 1 — Context & Coach Foundation

Version: `0.3.0`

Created by **Mehran Farashahi — مهران فراشاهی**.

## Purpose

Alpha 1 proves one complete local loop:

```text
capture
→ distinguish fact from inference
→ remember with user control
→ calculate trustworthy time/capacity context
→ plan
→ act
→ explicitly resolve outcomes
→ review
→ adapt the Habit Coach
```

It is not presented as the finished commercial product.

## Product principles

### Truth

Every remembered claim has a `FactStatus`:

- `ExplicitFact`
- `ImportedFact`
- `ObservedPattern`
- `Inference`
- `ConfirmedInference`

An `Inference` cannot be treated as a fact. Confirming it converts it to `ConfirmedInference`.

### Time

- timestamps are stored in UTC;
- local dates are calculated by `IClock` using the device or selected time zone;
- the AI receives the authoritative local time as context;
- the AI is instructed not to invent the current time;
- `RecordedAt` and `OccurredAt` are distinct for memories.

### Presence and absence

- app sessions and meaningful activity are tracked locally;
- Zistara can acknowledge a return after an absence;
- a missing habit answer is `Unknown`;
- only an explicit `Skipped` result is counted as a missed habit activity;
- Unknown dates pause the resolved streak rather than automatically destroying it.

### Human control

AI is advisory. It cannot directly:

- write an unconfirmed memory;
- bypass the daily capacity rule;
- invent source entities;
- make a hidden destructive change;
- access the SQLite database directly.

## Alpha user model

Alpha 1 is local guest mode:

- one personal profile per application data store;
- no registration;
- no server identity;
- no sync;
- no community contribution;
- no billing.

The future account model is described in `PRODUCT_BLUEPRINT.md`.

## AI modes

### Local

Deterministic rule-based behavior; no network request.

### BYOK

The user selects a provider and enters their own key. Metadata is stored in Preferences; the key is stored in MAUI SecureStorage.

Supported configuration types:

- Gemini
- OpenAI
- OpenRouter
- Cloudflare/OpenAI-compatible endpoint
- Ollama
- custom OpenAI-compatible endpoint

Provider output is visibly labeled. Provider failure falls back locally.

## Acceptance scenarios

1. A user can run normal CRUD without the ASP.NET API.
2. A user can configure and test a provider in the UI.
3. A provider key is absent from SQLite and source files.
4. A user can create a memory, confirm an AI memory proposal, and explore timeline, fixed life areas, and focused relationships in Life Atlas.
5. An unconfirmed inference is visually distinguishable and is not used as a confirmed fact.
6. The app reports device/configured local time, not a model guess.
7. A return after multiple days is recognized.
8. Habit outcomes support Completed, Skipped, and Unknown.
9. The daily planner respects the configured minute capacity.
10. A goal without a task can produce a small goal step.
11. A Habit Coach creates one daily mission and records completion or explicit skip.
12. Morning and evening check-ins persist locally.
13. Daily, weekly, and monthly reports separate measured facts from interpretation; actionable suggestions are limited to the daily report.
14. Data survives application restart through SQLite.

## Deferred

- exact calendar time blocks and calendar sync;
- user accounts and PostgreSQL cloud sync;
- managed AI plans;
- community analytics;
- Coach Pack marketplace;
- payments and crypto;
- complete English/Fitness coach content;
- production telemetry, signing, and store submission.
