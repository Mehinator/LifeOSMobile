# MAUI UI compile fixes in v0.1.6

The core solution, API, and 11 application tests built successfully on the user's machine.
The remaining failures were isolated to the MAUI UI project.

## Corrected error groups

1. `CS0173` for nullable dates
   - Explicitly declares `DateTimeOffset?` for optional due and target dates.

2. `CS0119` in `Ui.cs`
   - Helper methods named `Label`, `Entry`, `Editor`, and `Picker` collided with MAUI control type names.
   - Uses explicit aliases (`MauiLabel`, `MauiEntry`, `MauiEditor`, `MauiPicker`).

3. Invalid `stringFormat` arguments
   - Replaces unsupported direct `SetBinding(..., stringFormat: ...)` calls with `new Binding(..., stringFormat: ...)`.
   - Corrected Dashboard, Goals, and Habits pages.

4. `CS0266` for Picker items
   - The helper accepts `IEnumerable<string>` and materializes it with `ToList()` for MAUI `ItemsSource`.

## Verification command

```powershell
.\scripts\build-windows.ps1
```

No workload changes are required when `android` and `maui-windows` already appear in `dotnet workload list`.
