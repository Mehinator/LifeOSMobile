#!/usr/bin/env python3
from __future__ import annotations

import base64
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


def main() -> int:
    require(
        "src/LifeOS.Mobile/LifeOS.Mobile.csproj",
        "<ApplicationDisplayVersion>0.3.8</ApplicationDisplayVersion>",
        "<ApplicationVersion>13</ApplicationVersion>",
    )
    require(
        "src/LifeOS.Mobile/Platforms/Windows/Package.appxmanifest",
        'Version="0.3.8.0"',
        'DeviceCapability Name="microphone"',
    )
    require(
        "src/LifeOS.Mobile/Platforms/Android/AndroidManifest.xml",
        'android.permission.RECORD_AUDIO',
        'android.speech.RecognitionService',
        'android:usesCleartextTraffic="true"',
    )
    require(
        "src/LifeOS.Mobile/Services/AiProviderServices.cs",
        "ZistaraFree = 7",
        '"puter://user-pays"',
        '"gpt-5.4-nano"',
    )
    free_ai_source = read("src/LifeOS.Mobile/Services/FreeAiServices.cs")
    for marker in ("public sealed class PuterAiBridgeService", "FreeAiOperation.QuickCapture => 10"):
        if marker not in free_ai_source:
            raise AssertionError(f"Missing marker in FreeAiServices.cs: {marker}")
    encoded_html = re.search(r'Convert\.FromBase64String\(\s*"([A-Za-z0-9+/=]+)"', free_ai_source, re.S)
    if encoded_html is None:
        raise AssertionError("Embedded Puter bridge HTML was not found.")
    bridge_html = base64.b64decode(encoded_html.group(1)).decode("utf-8")
    for marker in ("https://js.puter.com/v2/", "puter.auth.signIn", "puter.ai.chat"):
        if marker not in bridge_html:
            raise AssertionError(f"Missing Puter bridge marker: {marker}")
    require(
        "src/LifeOS.Mobile/ViewModels/DashboardViewModel.cs",
        "CaptureAsync",
        "ShowWelcomeBack",
        "TreePulseToken",
        "BuildTodaySummaryAsync",
    )
    require(
        "src/LifeOS.Application/Services/BrainDumpService.cs",
        "CaptureAsync",
        "AnalyzeAsync",
        "AcceptSuggestionAsync",
        "IgnoreSuggestionAsync",
    )
    require(
        "src/LifeOS.Mobile.Infrastructure/Persistence/LifeOsDatabase.cs",
        "CurrentSchemaVersion = 9",
        'AddColumnIfMissingAsync("BrainDumpEntries", "SuggestionJson", "TEXT NULL")',
    )
    require(
        "src/LifeOS.Application/Services/GrowthServices.cs",
        "LinkOrRestoreAsync",
        "DeleteEdgeAsync",
    )
    require(
        "src/LifeOS.Application/Abstractions/Repositories.cs",
        "FindEdgeAsync",
        "GetByIdAsync(Guid id",
    )
    require(
        "src/LifeOS.Mobile.Infrastructure/Persistence/Repositories.cs",
        "public async Task<MemoryEdge?> FindEdgeAsync",
        "public async Task<BrainDumpEntry?> GetByIdAsync",
    )
    require("docs/RELEASE_0.3.8.md", "Zistara Free AI", "Acceptance checklist")

    source_roots = [ROOT / "src", ROOT / "tests"]
    secret_patterns = {
        "Google API key": re.compile(r"AIza[0-9A-Za-z_-]{30,}"),
        "OpenAI secret": re.compile(r"sk-[0-9A-Za-z]{20,}"),
        "Puter token": re.compile(r"puter_[0-9A-Za-z_-]{20,}"),
    }
    for source_root in source_roots:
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

    print("Zistara 0.3.8 release structure validated.")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except AssertionError as exc:
        print(f"Validation failed: {exc}", file=sys.stderr)
        raise SystemExit(1)
