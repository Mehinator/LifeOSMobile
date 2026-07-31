# Security and Privacy

## Current Alpha threat boundary

Alpha 1 is a local-first single-user app. SQLite contains personal life data. External AI is optional.

## Provider keys

- never hardcode keys;
- never place keys in `appsettings.json`, source, Git, logs, crash reports, screenshots, or normal export files;
- BYOK keys are stored in .NET MAUI SecureStorage;
- provider metadata is stored separately in Preferences;
- a key shared in chat or an issue must be rotated;
- keys are not synchronized in Alpha 1.

## AI data flow

```text
local repositories
→ bounded context builder
→ selected provider
→ validated advice
→ user confirmation/domain rules
→ local repository
```

The provider does not receive direct database access.

## Consent

When AI processing consent is disabled:

- no external classification request;
- no external planning request;
- no external review request;
- no external Ask Zistara request;
- local rules remain available.

## Memory controls

- manual memories are explicit facts;
- AI memory proposals are drafts;
- user confirmation is required before persistence;
- inferences remain labeled;
- memories can expire;
- memories can be soft-deleted;
- sensitive text is not included in future community analytics by default.

## Time integrity

All persisted timestamps are UTC. Local date and time are calculated by the configured clock service. The model is not an authority for current time.

## Known Alpha limitations

- local SQLite is not encrypted by this repository;
- no application PIN/biometric lock;
- no cloud end-to-end encryption because sync is absent;
- no production certificate pinning;
- no security audit or penetration test;
- no release signing validation;
- SecureStorage availability and backup behavior vary by platform.

These items are release gates before storing highly sensitive real-world data at scale.
