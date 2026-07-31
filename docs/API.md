# Phase 1 AI API

Base path: `/api/v1`

## `GET /health`

Returns API status and current UTC timestamp.

## `POST /ai/classify-brain-dump`

Classifies one entry as `Task`, `Goal`, `Habit`, or `Note` and returns normalized title, priority, life area, confidence, and provider.

Guards:

- text is required
- maximum 4,000 characters
- provider enums are normalized to allowed values
- confidence is clamped to 0–1

## `POST /ai/generate-daily-plan`

Receives pre-ranked task and habit candidates. The API may return at most:

- 3 `TopPriority` task items
- 2 `RecommendedTask` items
- 2 `SuggestedHabit` items

Every `SourceId` must exist in the input candidate set. Invented identifiers are discarded. If no valid suggestion remains, the deterministic plan is returned.

Candidate collections are limited to 100 tasks and 100 habits.

## `POST /ai/generate-weekly-review`

Receives deterministic aggregate metrics and generates only observations and recommendations. The provider is instructed not to invent metrics.

Goal and habit collections are each limited to 100 entries, and the week end must not precede the week start.

## Cross-cutting behavior

- Fixed-window rate limit: 30 AI requests per minute per remote IP.
- Development OpenAPI document: `/openapi/v1.json`.
- Provider failure automatically falls back to deterministic output.
- Provider API keys remain on the server.


## `GET /ai/status`

Returns provider readiness without returning API keys. The response reports whether Gemini and OpenAI are enabled/configured, the selected model names, and whether local fallback is available.

## Gemini provider

The primary provider calls the official Gemini Interactions endpoint with `response_format.mime_type` set to `application/json` and the operation JSON schema supplied in `response_format.schema`.

Provider order:

1. Gemini
2. OpenAI when configured
3. Rule-based local fallback

Gemini reads its key from `GEMINI_API_KEY`, `GOOGLE_API_KEY`, or normal ASP.NET Core `Gemini:ApiKey` configuration. Keys must never be stored in the mobile application.
