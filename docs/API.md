# AI Integration Paths

## Alpha default: direct BYOK

The MAUI app can call the user's selected provider directly:

- Gemini native REST
- OpenAI-compatible Chat Completions endpoints
- OpenAI
- OpenRouter
- Cloudflare-compatible custom endpoint
- Ollama
- custom endpoint

The provider key is stored in SecureStorage. AI consent must be enabled. Failures fall back to local rules.

## Optional ASP.NET Core gateway

The solution still contains the previous API gateway for development and future managed AI:

```text
GET  /api/v1/health
GET  /api/v1/ai/status
POST /api/v1/ai/classify-brain-dump
POST /api/v1/ai/generate-daily-plan
POST /api/v1/ai/generate-weekly-review
```

The API is not required for normal Alpha 1 BYOK operation.

## Provider output rules

- response must be JSON;
- source IDs are validated;
- invalid or empty results fall back locally;
- authoritative metrics are calculated in application code;
- planner capacity is enforced after provider output;
- current date/time is supplied as context;
- memory proposals require confirmation.

## Future managed AI

A commercial managed-AI service will require authentication, account quotas, cost controls, abuse protection, HTTPS, secret management, audit, and data-retention policy before public deployment.
