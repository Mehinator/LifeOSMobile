# NU1010 fix

The project no longer uses NuGet Central Package Management. Package versions are declared directly in each `.csproj`, and `ManagePackageVersionsCentrally` is explicitly set to `false` at repository level.

This prevents parent `Directory.Packages.props` files and Visual Studio design-time restore caches from causing missing `PackageVersion` errors.

After extracting the project into a fresh directory, close Visual Studio and run:

```powershell
Get-ChildItem -Path . -Directory -Recurse -Force | Where-Object { $_.Name -in @("bin", "obj", ".vs") } | Remove-Item -Recurse -Force
dotnet restore .\LifeOS.sln --force-evaluate
.\scripts\build-windows.ps1
```
