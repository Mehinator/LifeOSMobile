# Gemini setup for Zistara

## Normal Alpha 1 usage: BYOK inside the app

Zistara Alpha 1 does not require the ASP.NET API for normal personal use.

1. Open **Settings**.
2. Open **AI Provider Center**.
3. Select **Gemini**.
4. Enter the model and a newly generated API key.
5. Select **Test connection**.
6. Enable AI processing consent in Settings.

The key is stored with .NET MAUI SecureStorage on that device. It is not written to SQLite, `appsettings.json`, source files, Git, or the source ZIP.

Default model for the current release:

```text
gemini-3.6-flash
```

The model field remains editable so the user can choose another model supported by their account.

## Security rule

Never put a Gemini API key in:

- `appsettings.json`;
- a `.cs` file;
- Git commits;
- screenshots, tickets, or chat messages;
- a source ZIP.

A key that has already been shared publicly or in a chat must be revoked and replaced before use.

## Optional ASP.NET backend

The old/future managed-AI backend remains in the solution for later account and subscription work. It is not required by the direct BYOK flow.

Configure only that optional backend with:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\scripts\configure-gemini.ps1
```

Then run it separately:

```powershell
.\scripts\run-development.ps1 -Target ApiOnly
```

Backend status endpoint:

```text
http://localhost:5180/api/v1/ai/status
```

The environment-variable key used by this optional backend is separate from the SecureStorage key entered in the Zistara UI.

## Run Zistara for Windows

```powershell
.\scripts\run-development.ps1
```

This starts the MAUI application directly. Configure BYOK inside **Settings > AI Provider Center**.

## Local fallback

When consent is disabled, no provider is configured, the connection fails, or the device is offline, Zistara continues with its local deterministic fallback. The UI labels whether a result came from the configured provider or local rules.
