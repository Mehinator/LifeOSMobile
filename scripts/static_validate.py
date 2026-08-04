#!/usr/bin/env python3
"""Dependency-free structural validation for the Zistara source tree.

Generated/build folders are intentionally excluded because they can contain
non-source XML, generated C#, locked files, and temporary MSIX/XAML artifacts.
"""
from __future__ import annotations

import json
import re
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

try:
    from pygments import lex
    from pygments.lexers.dotnet import CSharpLexer
    from pygments.token import Token
except ImportError:
    lex = None

ROOT = Path(__file__).resolve().parents[1]
ERRORS: list[str] = []
EXCLUDED_DIRS = {
    ".git",
    ".vs",
    ".lifeos-backups",
    "bin",
    "obj",
    "node_modules",
    "dist",
    "build",
    "coverage",
    ".next",
    ".nuxt",
    ".turbo",
    ".cache",
}


def error(message: str) -> None:
    ERRORS.append(message)


def is_source_path(path: Path) -> bool:
    try:
        relative_parts = path.relative_to(ROOT).parts
    except ValueError:
        return False
    return not any(part in EXCLUDED_DIRS for part in relative_parts)


def source_files(pattern: str, base: Path | None = None) -> list[Path]:
    search_root = base or ROOT
    return [path for path in search_root.rglob(pattern) if is_source_path(path)]


for path in source_files("*.json"):
    try:
        json.loads(path.read_text(encoding="utf-8"))
    except Exception as exc:  # noqa: BLE001 - validator should report every parser failure
        error(f"JSON {path.relative_to(ROOT)}: {exc}")

for pattern in ("*.csproj", "*.props", "*.targets", "*.xml", "*.xaml", "*.plist", "*.manifest"):
    for path in source_files(pattern):
        try:
            ET.parse(path)
        except Exception as exc:  # noqa: BLE001
            error(f"XML {path.relative_to(ROOT)}: {exc}")

if lex is not None:
    pairs = {")": "(", "]": "[", "}": "{"}
    for path in source_files("*.cs"):
        stack: list[tuple[str, int, int]] = []
        line = 1
        column = 0
        for token_type, value in lex(path.read_text(encoding="utf-8"), CSharpLexer()):
            if token_type in Token.Comment or token_type in Token.Literal.String:
                line += value.count("\n")
                column = len(value.rsplit("\n", 1)[-1]) if "\n" in value else column + len(value)
                continue
            for char in value:
                if char == "\n":
                    line += 1
                    column = 0
                    continue
                column += 1
                if char in "([{":
                    stack.append((char, line, column))
                elif char in ")]}":
                    if not stack or stack[-1][0] != pairs[char]:
                        error(f"C# {path.relative_to(ROOT)}:{line}:{column}: unmatched {char}")
                        stack.clear()
                        break
                    stack.pop()
        if stack:
            char, opening_line, opening_column = stack[-1]
            error(f"C# {path.relative_to(ROOT)}:{opening_line}:{opening_column}: unclosed {char}")
else:
    print("Notice: pygments is unavailable; skipping lexical C# delimiter validation.")

for project in source_files("*.csproj"):
    project_tree = ET.parse(project)
    for reference in project_tree.findall(".//ProjectReference"):
        include = reference.attrib.get("Include")
        if include:
            normalized_include = include.replace("\\", "/")
            if not (project.parent / normalized_include).resolve().exists():
                error(f"Missing ProjectReference in {project.relative_to(ROOT)}: {include}")

solution_text = (ROOT / "LifeOS.sln").read_text(encoding="utf-8")
for project_path in re.findall(r'Project\("[^"]+"\) = "[^"]+", "([^"]+\.csproj)"', solution_text):
    resolved = ROOT / Path(project_path.replace("\\", "/"))
    if not resolved.exists():
        error(f"Missing solution project: {resolved.relative_to(ROOT)}")

localization_path = ROOT / "src/LifeOS.Mobile/Services/AppServices.cs"
localization_text = localization_path.read_text(encoding="utf-8")
en_block = localization_text.split(
    "private static readonly IReadOnlyDictionary<string,string> En=", 1
)[1].split("private static readonly IReadOnlyDictionary<string,string> Fa=", 1)[0]
fa_block = localization_text.split(
    "private static readonly IReadOnlyDictionary<string,string> Fa=", 1
)[1].split("public string Language", 1)[0]
key_pattern = re.compile(r'\["([^"]+)"\]\s*=')
en_keys = key_pattern.findall(en_block)
fa_keys = key_pattern.findall(fa_block)
if len(en_keys) != len(set(en_keys)):
    error("Duplicate English localization key.")
if len(fa_keys) != len(set(fa_keys)):
    error("Duplicate Persian localization key.")
if set(en_keys) != set(fa_keys):
    error(
        f"Localization mismatch. EN-only={sorted(set(en_keys)-set(fa_keys))}; "
        f"FA-only={sorted(set(fa_keys)-set(en_keys))}"
    )

used_keys: set[str] = set()
for path in source_files("*.cs", ROOT / "src/LifeOS.Mobile"):
    if path == localization_path:
        continue
    used_keys.update(re.findall(r'\b(?:t|text)\["([^"]+)"\]', path.read_text(encoding="utf-8")))
missing_keys = used_keys - set(en_keys)
if missing_keys:
    error(f"Missing localization keys: {sorted(missing_keys)}")

# User-facing local dates must come from IClock/SystemClock rather than process-local guesses.
for path in [
    *source_files("*.cs", ROOT / "src/LifeOS.Mobile"),
    *source_files("*.cs", ROOT / "src/LifeOS.Application"),
]:
    content = path.read_text(encoding="utf-8")
    for forbidden in ("DateTime.Today", "DateTimeOffset.Now", "DateTimeKind.Local", ".LocalDateTime"):
        if forbidden in content:
            error(f"Time authority bypass ({forbidden}) in {path.relative_to(ROOT)}")


# sqlite-net cannot translate .NET ToString calls inside expression trees.
repositories_path = ROOT / "src/LifeOS.Mobile.Infrastructure/Persistence/Repositories.cs"
repositories_text = repositories_path.read_text(encoding="utf-8")
for match in re.finditer(r"\.Where\s*\([^;]*?ToString\s*\(", repositories_text, re.DOTALL):
    line_number = repositories_text.count("\n", 0, match.start()) + 1
    error(
        "sqlite-net expression contains ToString inside Where in "
        f"{repositories_path.relative_to(ROOT)}:{line_number}; precompute the string before the query."
    )

# Guard against MAUI binding/helper regressions that previously caused compile failures.
for path in source_files("*.cs", ROOT / "src/LifeOS.Mobile"):
    content = path.read_text(encoding="utf-8")
    for line_number, line in enumerate(content.splitlines(), start=1):
        if "SetBinding(" in line and "stringFormat:" in line and "new Binding(" not in line:
            error(
                f"Invalid direct stringFormat SetBinding call in "
                f"{path.relative_to(ROOT)}:{line_number}"
            )

ui_helper = (ROOT / "src/LifeOS.Mobile/Pages/Ui.cs").read_text(encoding="utf-8")
for control_name in ("Label", "Entry", "Editor", "Picker"):
    if f"new {control_name}" in ui_helper:
        error(
            f"Ui.cs must alias the MAUI {control_name} type because a helper method "
            f"has the same name."
        )

for path in [*source_files("*.cs"), *source_files("*.md")]:
    content = path.read_text(encoding="utf-8", errors="ignore")
    for marker in ("NotImplementedException", "TODO:", "FIXME:"):
        if marker in content:
            error(f"{marker} in {path.relative_to(ROOT)}")

cs_files = source_files("*.cs")
project_files = source_files("*.csproj")
print(
    f"Checked {len(cs_files)} C# files, "
    f"{len(project_files)} projects, and {len(en_keys)} localization keys."
)
if ERRORS:
    print("\n".join(ERRORS), file=sys.stderr)
    sys.exit(1)
print("Static validation passed.")
