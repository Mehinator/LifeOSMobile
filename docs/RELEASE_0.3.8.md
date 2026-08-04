# Zistara 0.3.8 - Simple Today and Gentle Return

## Release mission

Version 0.3.8 makes Zistara easier to use every day. It does not redesign the Atlas or add commercial features. The release concentrates on a calm Today workspace, capture in seconds, optional keyless cloud AI, personal API connections, gentle return after an absence, and a small non-punitive growth-tree response.

## Product scope

### Today workspace

The first page is now **Today** and contains only:

- one to three important tasks;
- a user-triggered calm summary of today;
- a primary quick-capture field;
- voice-to-text capture when the operating system supports it;
- Ask Zistara;
- a small growth tree;
- secondary links to the rest of the product.

Atlas, reports, charts, and detailed analysis stay available from secondary navigation and are not placed on the start page.

### Quick capture

A thought is saved locally before any AI request begins. Category, area, tag, priority, and date are not required at capture time.

After the durable save, Zistara may suggest one of:

- Task;
- Goal;
- Habit;
- Note;
- Memory;
- Concern.

The user can accept the suggestion, change the type, or ignore it. AI, network, parsing, authentication, and quota failures never discard the raw capture.

### Zistara Free AI

The default provider for a new installation is **Zistara Free AI**, implemented with Puter.js User-Pays AI:

- no developer API key is embedded in the source, APK, or Windows package;
- cloud use requires a one-time user-triggered Puter activation/permission flow;
- each user uses their own Puter allowance;
- Zistara also applies conservative local daily limits per feature;
- when activation is skipped, quota ends, the network fails, or Puter is unavailable, local rules remain usable.

The current local limits are:

| Operation | Daily local limit |
|---|---:|
| Quick-capture classification | 10 |
| Today priority assistance | 2 |
| Ask Zistara | 3 |
| Today summary | 1 |
| Weekly review | 1 |

These are product-side safety limits, not a promise about the provider's monthly allowance. Puter's own allowance and policies may change independently.

### Personal AI connection

AI settings retain optional personal providers:

- Gemini;
- OpenAI;
- OpenRouter;
- Cloudflare-compatible endpoint;
- Ollama;
- custom OpenAI-compatible endpoint;
- Local rules.

Personal keys stay in MAUI SecureStorage. A user can test a provider, remove its key, disable it, or return to Zistara Free AI. Zistara Pro is represented only as a future access-mode contract; there is no price, purchase page, advertisement, or paywall in 0.3.8.

### Gentle return

After at least three days away, Zistara uses a calm return flow instead of a red overdue list. Up to five open items are presented with three choices:

- Important today;
- Keep for later;
- No longer needed.

No-longer-needed uses the existing soft-delete path. The UI does not describe the absence as failure, laziness, a broken streak, or debt.

### Growth-tree micro feedback

Completing an important task adds one deduplicated local growth event and triggers a short visual response. Haptics are optional, sound is optional and off by default, and absence never removes points or damages the tree.

## Data and migration

SQLite schema version is **9**.

`BrainDumpEntries` adds `SuggestionJson`. Existing rows remain valid. The migration is idempotent and does not delete prior captures.

New persistent behavior also uses platform Preferences for:

- daily Today priority IDs;
- local Free AI counters;
- growth-tree points and deduplicated event IDs;
- selected AI provider metadata.

Secrets are not stored in Preferences or SQLite.

## Voice capture

- Android uses the system `SpeechRecognizer` and requires microphone permission.
- Windows uses `Windows.Media.SpeechRecognition` and requires packaged app identity plus microphone capability.
- Unsupported platforms hide the voice action.
- Audio files are not retained by Zistara in this release.

System speech services may send audio to their own remote recognition service depending on the device implementation.

## Privacy boundary

- Core data is local-first.
- Free cloud AI is optional and inactive until the user performs the activation action.
- Only the bounded text/context required for the requested AI operation is sent.
- No Puter developer key exists in the client.
- Personal API secrets stay in SecureStorage.
- Diagnostic logs must not contain secrets or full private prompt content.

## Acceptance checklist

### Core

- [ ] New user lands on Today without training.
- [ ] A text thought is saved in under 10 seconds.
- [ ] Saved capture remains after closing and reopening the app.
- [ ] Capture succeeds with internet disabled.
- [ ] AI suggestion can be accepted, changed, or ignored.
- [ ] At most three important tasks appear.
- [ ] Today summary works with cloud AI and local fallback.
- [ ] Completing an important task updates the tree once.
- [ ] Repeating the same completion does not duplicate growth.

### Free AI

- [ ] AI settings load the Puter activation panel.
- [ ] Activation is initiated by the visible user button.
- [ ] Connection test succeeds after activation.
- [ ] Quick capture, priority help, and Ask Zistara use the cloud when available.
- [ ] Local fallback works before activation and after network failure.
- [ ] Finishing a local feature quota does not block capture, tasks, goals, habits, memory, or Atlas.

### Personal API

- [ ] Existing personal provider configuration is preserved during upgrade.
- [ ] Provider can be selected and tested.
- [ ] Key can be removed.
- [ ] User can return to Free AI.

### Return flow

- [ ] A simulated absence of at least three days opens the gentle return card.
- [ ] No red failure or lost-streak language is shown.
- [ ] Today, Later, and No-longer-needed actions work.
- [ ] No-longer-needed soft-deletes only the selected task.

### Platforms

- [ ] Windows Debug build succeeds.
- [ ] Android Debug build succeeds.
- [ ] Android microphone permission flow works.
- [ ] Android Puter sign-in popup/permission flow works inside the MAUI WebView.
- [ ] Persian RTL and English LTR remain usable.
- [ ] Dark and light themes remain readable.

## Known validation boundary

Repository static validation checks C# structure, project references, and localization parity. A real .NET MAUI Windows and Android build, Puter authentication popup, system speech recognizer, and device permission behavior must still be validated on the target Windows machine and physical Android device before the release is considered complete.
