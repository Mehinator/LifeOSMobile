# Zistara 0.3.8.1 — Narrative actions and calmer navigation

## Product intent

This patch turns free-form capture into a transparent way to update the user's actual day. A sentence or paragraph is preserved in **My Captures**, interpreted into explicit events, matched against existing tasks and habits, and applied only once. The user sees a receipt and can undo the applied changes.

## User-visible behavior

Given a narrative such as:

> امروز رفتم سر کار، بستنی‌فروشی بسته بود، رفتم شهربازی و بعد می‌خواهم روی پروژه زیستارا کار کنم.

Zistara can produce:

- **رفتن به محل کار** — today's matching task or habit is completed;
- **بستنی خوردن** — blocked with the recorded reason and an option to move it to tomorrow;
- **رفتن به شهربازی** — logged as a completed narrative activity when no plan exists;
- **کار روی پروژه زیستارا** — matched to an existing open task or created as a pending task.

The same real-world item is not recreated when the user repeats it. A later statement can instead complete, block, defer, cancel, or enrich the existing item.

## Trust rules

- The source narrative is retained in My Captures.
- Important nouns from the user's evidence are protected when a short reminder title is generated.
- An unsafe title such as `تماس با دکستر` for source text containing `دکتر` is rejected and rebuilt conservatively.
- Completion requires explicit evidence in the current capture; a past pattern alone does not claim that today's activity happened.
- Exact repeated captures within the duplicate window do not create another task or completion.
- Capture analyses are serialized to prevent two back-to-back submissions from racing into duplicate records.
- Every applied receipt is reversible.

## AI behavior

- Zistara Free AI remains Puter-backed with `gpt-5.4-nano` in this patch.
- Zistara does not enforce a daily request cap.
- Puter's own allowance and availability remain external constraints.
- Ask Zistara uses natural text output rather than requiring an `AssistantDto` JSON envelope.
- A malformed structured field can no longer replace a valid chat response with repetitive local conversation text.

## Navigation

The visible primary navigation is limited to:

1. Today
2. My Captures
3. Zistara
4. My World

Tasks, goals, habits, Habit Coach, memory, Atlas, Life Wheel, reports, AI providers, settings, diagnostics, help, and about remain reachable through My World or internal routes.

## Task states

The task editor now supports:

- Pending
- In progress
- Completed
- Blocked
- Deferred
- Canceled

Canceled work is excluded from active planning, assistant context, overdue totals, and goal-progress denominators.

## Acceptance checklist

- [ ] Typed `فردا باید با دکتر تماس بگیرم` becomes the short title `تماس با دکتر`.
- [ ] An AI suggestion containing `دکستر` is rejected when the source contains `دکتر`.
- [ ] Repeating the same capture immediately does not create a second task.
- [ ] `می‌خواهم بستنی بخورم` followed by `بستنی‌فروشی بسته بود` updates the same item to Blocked.
- [ ] A blocked task can be moved to tomorrow from its receipt.
- [ ] `روی زیستارا کار کردم` completes an existing matching task instead of creating another one.
- [ ] Repeating a completion on the same day does not add another completion or growth reward.
- [ ] Undo restores previous task/habit state and preserves the original capture.
- [ ] Ask Zistara returns a natural reply when the cloud provider succeeds.
- [ ] No internal `3/day`, `2/day`, or similar Zistara AI block remains.
- [ ] Only the four primary destinations are visible in the flyout.
- [ ] Existing tasks, goals, habits, memories, Atlas links, provider configuration, and local database remain intact after upgrade.

## Validation commands

```powershell
python .\scripts\static_validate.py
python .\scripts\validate-release-0.3.8.1.py

dotnet test .\tests\LifeOS.Application.Tests\LifeOS.Application.Tests.csproj -c Debug
dotnet build .\src\LifeOS.Mobile\LifeOS.Mobile.csproj -f net10.0-windows10.0.19041.0 -c Debug
dotnet build .\src\LifeOS.Mobile\LifeOS.Mobile.csproj -f net10.0-android -c Debug
```
