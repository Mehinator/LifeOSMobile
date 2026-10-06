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
        "<ApplicationDisplayVersion>0.3.8.2</ApplicationDisplayVersion>",
        "<ApplicationVersion>15</ApplicationVersion>",
    )
    require(
        "src/LifeOS.Mobile/Platforms/Windows/Package.appxmanifest",
        'Version="0.3.8.2"',
    )

    require(
        "src/LifeOS.Mobile/Services/AiProviderServices.cs",
        '"https://opencode.ai/zen/v1"',
        '"hy3-free"',
        'configuration.BaseUrl.StartsWith("puter://"',
        'string.Equals(configuration.Model, "gpt-5.4-nano"',
    )
    require(
        "src/LifeOS.Mobile/Services/DeviceAiClient.cs",
        'AiProviderKind.ZistaraFree => await CallOpenAiCompatibleTextAsync',
        'AiProviderKind.ZistaraFree => await CallOpenAiCompatibleAsync',
        '"connection_test_structured"',
        '"connection_test_text"',
        'AiProviderKind.ZistaraFree => "Zistara Free AI"',
        "Nothing new was saved or converted",
    )
    forbid(
        "src/LifeOS.Mobile/Services/DeviceAiClient.cs",
        "freeAiBridge.",
        "PuterAiBridgeService freeAiBridge",
    )
    forbid(
        "src/LifeOS.Mobile/MauiProgram.cs",
        "AddSingleton<PuterAiBridgeService>",
    )
    forbid(
        "src/LifeOS.Mobile/AppShell.cs",
        "PuterAiBridgeService",
        "PuterAiBridgeView",
    )
    forbid(
        "src/LifeOS.Mobile/Pages/AiProviderCenterPage.cs",
        "PuterAiBridgeService",
        "PuterAiBridgeView",
    )
    forbid(
        "src/LifeOS.Mobile/ViewModels/AiProviderCenterViewModel.cs",
        "PuterAiBridgeService",
        "_freeAiBridge",
    )

    require(
        "src/LifeOS.Application/Services/NarrativeCaptureService.cs",
        "receipt with { Items = receipt.Items ?? Array.Empty<NarrativeReceiptItem>() }",
        ".ThenByDescending(x => x.Item.UpdatedAtUtc)",
        "HasExactEvidence",
        "IsStateSupported",
        "IsHabitSupported",
        "normalizedEvent.Confidence < 0.65m",
        "DeleteCaptureAsync",
        "ClearCapturesAsync",
    )
    require(
        "src/LifeOS.Application/Abstractions/Repositories.cs",
        "SoftDeleteAsync(Guid id",
        "SoftDeleteAllAsync(DateTimeOffset now",
    )
    require(
        "src/LifeOS.Mobile.Infrastructure/Persistence/Repositories.cs",
        "public async Task SoftDeleteAsync",
        "public async Task SoftDeleteAllAsync",
    )
    require(
        "src/LifeOS.Mobile/ViewModels/BrainDumpViewModel.cs",
        "private Task DeleteAsync",
        "private Task ClearAllAsync",
        "ClearCapturesAsync",
    )
    require(
        "src/LifeOS.Mobile/Pages/BrainDumpPage.cs",
        'text["ClearAllCaptures"]',
        'text["DeleteCapture"]',
    )

    require(
        "src/LifeOS.Mobile/ViewModels/AskZistaraViewModel.cs",
        "MinimizeContext(context, value)",
        ".TakeLast(4)",
        "CaptureAndApplyAsync(value, text.Language)",
        "private Task UndoCaptureAsync",
        'trimmed.EndsWith("؟"',
    )
    require(
        "src/LifeOS.Mobile/Pages/AskZistaraPage.cs",
        'text["ChatCaptureReceiptTitle"]',
        "UndoCaptureCommand",
    )

    require(
        "src/LifeOS.Mobile/AppShell.cs",
        "private readonly Stack<string> _history",
        "private void NavigateBack()",
        "BackButtonBehavior",
        'AddNavigationItem(AppRoutes.World, text["MyWorld"]',
    )

    require(
        "tests/LifeOS.Application.Tests/CoreLogicTests.cs",
        "Ai_evidence_must_come_from_original_text",
        "Completion_state_requires_completion_evidence",
        "Habit_requires_repetition_evidence",
    )

    require("README.md", "version 0.3.8.2", "hy3-free")
    require("README.fa.md", "نسخه 0.3.8.2", "hy3-free")
    require("CHANGELOG.md", "## 0.3.8.2 - Free AI stabilization and trustworthy capture")

    require(
        "docs/RELEASE_0.3.8.2.md",
        "Zistara Free AI — Beta",
        "hy3-free",
        "source evidence",
        "four recent conversation turns",
    )

    # Guard the precedence bug already seen in 0.3.8.
    bad_switch = re.compile(r"%\s*\w+\s+switch\s*\{")
    for path in (ROOT / "src").rglob("*.cs"):
        text = path.read_text(encoding="utf-8", errors="ignore")
        if bad_switch.search(text):
            raise AssertionError(
                f"Possible modulo/switch precedence regression: {path.relative_to(ROOT)}"
            )

    # Basic secret scan.
    secret_patterns = {
        "Google API key": re.compile(r"AIza[0-9A-Za-z_-]{30,}"),
        "OpenAI secret": re.compile(r"sk-[0-9A-Za-z]{20,}"),
        "Bearer token": re.compile(r"Bearer\s+[0-9A-Za-z._-]{30,}"),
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

    print("Zistara 0.3.8.2 release structure validated.")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except AssertionError as exc:
        print(f"Validation failed: {exc}", file=sys.stderr)
        raise SystemExit(1)
