# LifeOS 0.2.0 - Gemini-ready backend

This release adds a real Gemini provider to the ASP.NET Core backend.

## What works through Gemini

- Brain Dump classification
- Daily plan selection and explanations
- Weekly observations and recommendations

## Provider resilience

The backend attempts providers in this order:

1. Gemini
2. OpenAI, only if separately configured
3. Local rule-based fallback

A provider outage does not prevent local CRUD or deterministic planning from working.

## Required local steps

1. Revoke any API key that has been shared publicly or in chat.
2. Create a replacement Gemini key.
3. Run `scripts/configure-gemini.ps1` and paste the replacement key locally.
4. Run `scripts/run-development.ps1` to start both the API and Windows app.
5. Enable AI-processing consent in the app Settings page.

## Security

No provider key is present in the repository, ZIP, configuration JSON, or mobile binary. The development script stores the key as a Windows user environment variable.
