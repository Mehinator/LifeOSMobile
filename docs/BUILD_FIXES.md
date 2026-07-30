# Build fixes through 0.1.3

## C# compile fixes

- Removed the unnecessary `new` keyword from `Result<T>.Success(T)`.
- Renamed nested consistency variables in weekly-review logic.
- Resolved the namespace collision between `LifeOS.Application` and `Microsoft.Maui.Controls.Application` by using the `MauiApplication` alias in `App.cs`, theme services, and settings.

## Dependency fix

- Pinned `Microsoft.OpenApi` to `2.7.5` instead of the vulnerable `2.0.0` line.

## MAUI target and workload fixes

- Windows evaluates only Android and Windows targets.
- macOS evaluates Android and iOS targets.
- Tizen is not a target framework.
- `global.json` pins SDK `10.0.300` and workload set `10.0.302` so workload resolution is identical inside and outside the repository.
- Build scripts never install workloads. Install MAUI through Visual Studio Installer on Windows.

## Recommended commands

Windows:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\scripts\build-windows.ps1
```

Android:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\scripts\build-android.ps1
```

Diagnostics:

```powershell
.\scripts\diagnose-build-windows.ps1 -Target Windows
.\scripts\diagnose-build-windows.ps1 -Target Android
```

## Cascading metadata errors

Errors reporting that `LifeOS.Application.dll` was not found are downstream failures. Resolve the first C# compile error in `LifeOS.Application` or the MAUI project; the metadata errors then disappear.
