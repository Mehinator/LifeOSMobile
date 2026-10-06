# Zistara AI proxy

OpenAI-compatible endpoint for the built-in free AI, running on Cloudflare Workers AI. It needs no external API key.

## Deploy (once)

```powershell
cd server/ai-proxy
npx wrangler login
npx wrangler kv namespace create QUOTA   # copy the id into wrangler.toml
npx wrangler deploy
```

Wrangler prints the Worker URL, such as `https://zistara-ai.<account>.workers.dev`. Put `<that URL>/v1` in `ZistaraEndpoints.FreeAiBaseUrl`
([AiProviderServices.cs](../../src/LifeOS.Mobile/Services/AiProviderServices.cs)).

Check it:

```powershell
curl https://zistara-ai.<account>.workers.dev/health
```

## Behavior

- Each install sends `x-zistara-install` and gets `DAILY_LIMIT_PER_INSTALL` requests per UTC day (default 60).
- The model is chosen server-side, so it can be swapped without an app update (edit `MODEL_MAP`).
- Requests and answers are not stored. Only the per-install counter is kept in KV, for 36 hours.
- Where `workers.dev` is filtered, attach a custom domain to the Worker.
