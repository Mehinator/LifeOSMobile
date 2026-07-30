# Build validation

## Automated structural checks

Run:

```bash
python3 scripts/static_validate.py
```

The validator checks JSON/XML parsing, project references, solution entries, C# delimiter balance, localization key parity, and unfinished-code markers.

## Core build

```powershell
.\scripts\validate-core.ps1
```

## MAUI Windows build

```powershell
.\scripts\build-windows.ps1
```

## MAUI Android build

```powershell
.\scripts\build-android.ps1
```

The MAUI builds require the corresponding workloads and platform SDKs. Tizen is not required.
