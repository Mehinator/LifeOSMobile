# MAUI workload repair on Windows

The LifeOS project does not target Tizen. The `maui-tizen` message can be a misleading workload-resolver result when a required MAUI workload is missing.

## Required installation route

When Visual Studio is used on Windows, install and repair MAUI through **Visual Studio Installer**:

1. Close all Visual Studio instances.
2. Open **Visual Studio Installer**.
3. Select the installed Visual Studio instance and choose **Modify**.
4. Enable **.NET Multi-platform App UI development**.
5. Keep its default optional components selected, including Android SDK setup and Microsoft OpenJDK.
6. Apply the changes and restart Windows if requested.

Do not mix Visual Studio-managed MAUI workloads with `dotnet workload install` or `dotnet workload restore` unless Visual Studio is not being used to manage the installation.

## Verify the selected SDK

Run from a new x64 PowerShell window:

```powershell
where.exe dotnet
dotnet --info
dotnet workload list
```

The first selected executable must be:

```text
C:\Program Files\dotnet\dotnet.exe
```

It must not be:

```text
C:\Program Files (x86)\dotnet\dotnet.exe
```

For a Visual Studio-managed installation, `dotnet workload list` normally contains workload IDs such as `android` and `maui-windows`.

## Build LifeOS

Core/API/tests only:

```powershell
.\scripts\diagnose-build-windows.ps1 -Target Core
```

Windows MAUI:

```powershell
.\scripts\diagnose-build-windows.ps1 -Target Windows
```

Android MAUI:

```powershell
.\scripts\diagnose-build-windows.ps1 -Target Android
```
