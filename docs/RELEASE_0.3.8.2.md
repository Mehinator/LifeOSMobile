# Zistara 0.3.8.2 — Free AI Stabilization

## Goal
Make the current AI workflow usable for testing without a personal API key, while preventing provider failures from silently turning into misleading conversational answers.

## Free AI
- Default user-facing mode: **Zistara Free AI — Beta**.
- Test model: OpenCode Zen `hy3-free` (`opencode/hy3-free` in OpenCode configuration notation).
- API path used by the app: OpenAI-compatible `https://opencode.ai/zen/v1/chat/completions`.
- No internal quota is imposed by Zistara. External availability and provider policy can still change.
- The model is intentionally hidden from normal product UX and remains replaceable behind the Zistara Free AI brand.

## Reliability changes
- Removed the Puter activation path from the active Zistara Free AI flow.
- Connection test now verifies both structured JSON and natural text paths.
- Ask Zistara does not generate a fake local conversational answer when the provider fails.
- Runtime provider labels are derived from the actual provider kind rather than an editable display name.
- Existing 0.3.8.1 Puter/gpt-5.4-nano free-provider metadata migrates automatically to the new free endpoint/model.

## Capture and navigation changes
- Fixed legacy capture receipts whose Items collection is null.
- Fixed the Habit candidate ordering compile error (`x.Item.UpdatedAtUtc`).
- My Captures supports deleting one capture and clearing all captures (soft delete; converted tasks/habits remain).
- Actionable Ask Zistara messages are also sent to the narrative capture engine after a successful AI response and show an undoable receipt.
- Ask Zistara sends at most four recent conversation turns and only locally matched task/goal/habit/memory context; Life Wheel context is opt-in by topic.
- Secondary Shell destinations expose a back action backed by root-route history.

## Safety
- Raw provider response bodies and user prompts are still not written to normal diagnostics.
- AI-generated narrative events must provide source evidence present in the user text; unsupported state changes and unsupported Habit creation are kept only in My Captures.
- Narrative title anchor safety remains active and the automatic-apply confidence floor is raised to 0.65.
- Free AI failure does not make the core local app unusable.

## Verification limitations
The release package was statically validated in the Linux build environment. The .NET MAUI SDK is not installed there, so Windows/Android compilation must be run on the target development machine.
