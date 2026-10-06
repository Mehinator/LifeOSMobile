// Zistara Free AI proxy: OpenAI-compatible /v1/chat/completions on top of Cloudflare Workers AI.
// No third-party key is needed; the model runs through the `AI` binding.

const MODEL_MAP = {
  "zistara-free": "@cf/meta/llama-3.3-70b-instruct-fp8-fast",
};
const MAX_BODY_BYTES = 64 * 1024;
const MAX_OUTPUT_TOKENS = 1200;

const json = (body, status = 200, extra = {}) =>
  new Response(JSON.stringify(body), {
    status,
    headers: { "content-type": "application/json; charset=utf-8", ...extra },
  });

const error = (status, code, message) => json({ error: { type: code, message } }, status);

// Counts requests per install per UTC day in KV. Not atomic, which is fine for abuse control.
async function checkQuota(env, installId) {
  const limit = Number(env.DAILY_LIMIT_PER_INSTALL || 60);
  const day = new Date().toISOString().slice(0, 10);
  const key = `q:${day}:${installId}`;
  const used = Number((await env.QUOTA.get(key)) || 0);
  if (used >= limit) return { ok: false, used, limit };
  await env.QUOTA.put(key, String(used + 1), { expirationTtl: 60 * 60 * 36 });
  return { ok: true, used: used + 1, limit };
}

export default {
  async fetch(request, env) {
    const url = new URL(request.url);

    if (url.pathname === "/health") return json({ ok: true });
    if (url.pathname !== "/v1/chat/completions") return error(404, "not_found", "Unknown endpoint.");
    if (request.method !== "POST") return error(405, "method_not_allowed", "Use POST.");

    const installId = request.headers.get("x-zistara-install") || "";
    if (!/^[A-Za-z0-9-]{16,64}$/.test(installId)) {
      return error(401, "install_required", "Missing or invalid install id.");
    }

    const length = Number(request.headers.get("content-length") || 0);
    if (length > MAX_BODY_BYTES) return error(413, "too_large", "Request is too large.");

    let body;
    try {
      body = await request.json();
    } catch {
      return error(400, "bad_json", "Body must be JSON.");
    }

    const messages = Array.isArray(body.messages) ? body.messages : [];
    const valid = messages.length > 0 &&
      messages.every((m) => m && typeof m.content === "string" && ["system", "user", "assistant"].includes(m.role));
    if (!valid) return error(400, "bad_messages", "messages must be a non-empty chat array.");

    const quota = await checkQuota(env, installId);
    if (!quota.ok) {
      return error(429, "quota_exceeded", "Daily free AI limit reached. Try again tomorrow or add your own provider.");
    }

    const model = MODEL_MAP[body.model] || MODEL_MAP["zistara-free"];
    try {
      const result = await env.AI.run(model, {
        messages,
        temperature: typeof body.temperature === "number" ? Math.min(Math.max(body.temperature, 0), 1.2) : 0.4,
        max_tokens: MAX_OUTPUT_TOKENS,
      });
      const content = typeof result.response === "string" ? result.response : JSON.stringify(result.response ?? "");
      return json(
        {
          id: `chatcmpl-${crypto.randomUUID()}`,
          object: "chat.completion",
          created: Math.floor(Date.now() / 1000),
          model: body.model || "zistara-free",
          choices: [{ index: 0, message: { role: "assistant", content }, finish_reason: "stop" }],
        },
        200,
        { "x-zistara-quota-remaining": String(quota.limit - quota.used) },
      );
    } catch (e) {
      return error(502, "upstream_failed", "The AI model is temporarily unavailable.");
    }
  },
};
