# Workload compatibility

The distributable project intentionally does not include an active `global.json`.

A pinned `workloadVersion` is machine-specific and can stop Visual Studio/MSBuild
from resolving even ordinary `Microsoft.NET.Sdk` projects when that exact workload
set is not installed locally.

The project therefore uses the currently selected x64 .NET 10 SDK and the MAUI
workload installed on the developer machine. `global.json.example` is provided only
as an optional SDK pin. Do not add a `workloadVersion` unless the same workload set
is installed on every development and CI machine.
