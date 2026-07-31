# Gemini setup for LifeOS

## Security rule

Never put a Gemini API key in:

- `appsettings.json`
- a `.cs` file
- the MAUI mobile project
- Git commits
- screenshots, tickets, or chat messages

The API key is read by `LifeOS.Api` from the `GEMINI_API_KEY` environment variable. The mobile app talks only to the local LifeOS API.

## Configure on Windows

From the repository root:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\scripts\configure-gemini.ps1
```

Paste a newly generated Gemini key when prompted. The script stores it as a Windows user environment variable and never writes it into the repository.

## Verify the backend

Run:

```powershell
.\scripts\run-development.ps1 -Target ApiOnly
```

Then open:

```text
http://localhost:5180/api/v1/ai/status
```

Expected result:

```json
{
  "primaryProvider": "gemini",
  "gemini": {
    "enabled": true,
    "configured": true,
    "model": "gemini-3.6-flash"
  },
  "localFallback": true
}
```

## Run API and Windows app together

```powershell
.\scripts\run-development.ps1
```

In the application, open Settings and enable AI processing consent. Without this consent, LifeOS intentionally uses its local deterministic fallback.

## Provider order

1. Gemini
2. OpenAI, only when separately configured
3. Local rule-based fallback

No provider failure prevents Task, Goal, Habit, or Note management from working.

## Revoke a key

If a key was posted publicly or sent in a chat, revoke it in Google AI Studio and create a replacement. To remove the local environment variable:

```powershell
.\scripts\remove-gemini-key.ps1
```
