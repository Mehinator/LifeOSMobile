#!/usr/bin/env python3
from __future__ import annotations

import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def read(relative: str) -> str:
    path = ROOT / relative
    if not path.is_file():
        raise AssertionError(f"Missing required file: {relative}")
    return path.read_text(encoding="utf-8")


def require(relative: str, *markers: str) -> None:
    text = read(relative)
    for marker in markers:
        if marker not in text:
            raise AssertionError(f"Missing marker in {relative}: {marker}")


def forbid(relative: str, *markers: str) -> None:
    text = read(relative)
    for marker in markers:
        if marker in text:
            raise AssertionError(f"Forbidden marker in {relative}: {marker}")


def main() -> int:
    require(
        "src/LifeOS.Mobile/LifeOS.Mobile.csproj",
        "<ApplicationDisplayVersion>0.3.8.1</ApplicationDisplayVersion>",
        "<ApplicationVersion>14</ApplicationVersion>",
    )
    require(
        "src/LifeOS.Mobile/Platforms/Windows/Package.appxmanifest",
        'Version="0.3.8.1"',
        'DeviceCapability Name="microphone"',
    )
    require(
        "src/LifeOS.Application/Models/NarrativeCaptureModels.cs",
        "NarrativeCaptureContext",
        "NarrativeCaptureReceipt",
        "DuplicateIgnored",
        "SkippedHabit",
    )
    require(
        "src/LifeOS.Application/Services/NarrativeCaptureService.cs",
        "_analysisGate",
        "ExactDuplicateWindow",
        "SafeReminderTitle",
        'return "تماس با دکتر";',
        "RescheduleTomorrowAsync",
        "UndoAsync",
        "WorkItemStatus.Blocked",
    )
    require(
        "src/LifeOS.Mobile/Services/DeviceAiClient.cs",
        "INarrativeCaptureInterpreter",
        "InterpretAsync",
        "GenerateTextAsync",
        "Return only the natural conversational reply.",
    )
    forbid(
        "src/LifeOS.Mobile/Services/DeviceAiClient.cs",
        "MapQuotaOperation",
        "freeAiQuota.TryConsume",
    )
    require(
        "src/LifeOS.Mobile/Services/FreeAiServices.cs",
        "PuterAiBridgeService",
        "Convert.FromBase64String",
    )
    forbid(
        "src/LifeOS.Mobile/Services/FreeAiServices.cs",
        "FreeAiQuotaService",
        "FreeAiOperation",
        "TryConsume",
    )
    require(
        "src/LifeOS.Mobile/AppShell.cs",
        'AddNavigationItem(AppRoutes.Dashboard, text["Today"]',
        'AddNavigationItem(AppRoutes.BrainDump, text["MyCaptures"]',
        'AddNavigationItem(AppRoutes.AskZistara, text["Zistara"]',
        'AddNavigationItem(AppRoutes.World, text["MyWorld"]',
        "bool visible = true",
    )
    require(
        "src/LifeOS.Mobile/Pages/WorldPage.cs",
        "LifeAndMemory",
        "PlansAndRoutines",
        "InsightsAndSettings",
    )
    require(
        "tests/LifeOS.Application.Tests/CoreLogicTests.cs",
        "Smart_title_rejects_invented_word_and_keeps_doctor",
        'Assert.Equal("تماس با دکتر", title);',
        "Semantic_similarity_recognizes_rephrased_duplicate",
    )
    require(
        "docs/RELEASE_0.3.8.1.md",
        "Narrative actions",
        "Acceptance checklist",
        "No internal `3/day`",
    )

    ai_provider = read("src/LifeOS.Mobile/Services/AiProviderServices.cs")
    if '"gpt-5.4-nano"' not in ai_provider:
        raise AssertionError("The selected Puter model is no longer gpt-5.4-nano.")

    secret_patterns = {
        "Google API key": re.compile(r"AIza[0-9A-Za-z_-]{30,}"),
        "OpenAI secret": re.compile(r"sk-[0-9A-Za-z]{20,}"),
        "Puter token": re.compile(r"puter_[0-9A-Za-z_-]{20,}"),
    }
    for source_root in (ROOT / "src", ROOT / "tests"):
        for path in source_root.rglob("*"):
            if not path.is_file() or path.suffix.lower() not in {".cs", ".json", ".xml", ".csproj"}:
                continue
            text = path.read_text(encoding="utf-8", errors="ignore")
            for label, pattern in secret_patterns.items():
                if pattern.search(text):
                    raise AssertionError(f"Possible embedded {label}: {path.relative_to(ROOT)}")

    static = subprocess.run(
        [sys.executable, str(ROOT / "scripts" / "static_validate.py")],
        cwd=ROOT,
        check=False,
    )
    if static.returncode != 0:
        raise AssertionError(f"static_validate.py failed with exit code {static.returncode}")

    print("Zistara 0.3.8.1 release structure validated.")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except AssertionError as exc:
        print(f"Validation failed: {exc}", file=sys.stderr)
        raise SystemExit(1)
