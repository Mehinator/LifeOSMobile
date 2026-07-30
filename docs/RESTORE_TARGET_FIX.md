# NETSDK1005 restore target fix

Version 0.1.5 removes framework-forcing restore commands such as:

```powershell
dotnet restore LifeOS.Mobile.csproj -p:TargetFramework=net10.0-windows10.0.19041.0
```

That global MSBuild property was inherited by referenced class-library projects,
causing their `project.assets.json` files to be restored for the wrong target and
later fail with `NETSDK1005` for `net10.0`.

The build scripts now:

1. Delete stale `bin` and `obj` folders.
2. Build the core solution with its native `net10.0` targets.
3. Run tests.
4. Build the selected MAUI framework without `--no-restore`, allowing the SDK to
   restore every project using its own declared target framework.
