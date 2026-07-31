using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Mobile.Infrastructure.Persistence;
using LifeOS.Mobile.Services;
using Microsoft.Maui.ApplicationModel.DataTransfer;

namespace LifeOS.Mobile.ViewModels;

public sealed partial class DiagnosticsViewModel(
    IDiagnosticLogger diagnostics,
    LifeOsDatabase database,
    LocalizationService text) : BaseViewModel
{
    [ObservableProperty] private bool _loggingEnabled = diagnostics.IsEnabled;
    [ObservableProperty] private string _summary = string.Empty;
    [ObservableProperty] private string _logText = string.Empty;
    [ObservableProperty] private string _actionStatus = string.Empty;
    [ObservableProperty] private string _databasePath = database.DatabasePath;
    [ObservableProperty] private string _databaseSummary = string.Empty;

    partial void OnLoggingEnabledChanged(bool value)
    {
        diagnostics.IsEnabled = value;
        _ = RefreshAsync();
    }

    [RelayCommand]
    public Task LoadAsync() => RefreshAsync();

    [RelayCommand]
    private Task RefreshAsync() => RunAsync(async () =>
    {
        var snapshot = await diagnostics.GetSummaryAsync();
        Summary = string.Format(
            text["DiagnosticsSummaryFormat"],
            snapshot.FileCount,
            FormatBytes(snapshot.TotalBytes),
            snapshot.LastEntryUtc?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? text["None"]);
        LogText = await diagnostics.BuildReportAsync(500);
        var counts = await database.GetTableCountsAsync();
        DatabaseSummary = string.Join(Environment.NewLine, counts.Select(x => $"{x.Key}: {x.Value}"));
        DatabasePath = database.DatabasePath;
        ActionStatus = string.Empty;
    });

    [RelayCommand]
    private Task CopyAsync() => RunAsync(async () =>
    {
        var report = await diagnostics.BuildReportAsync(500);
        await Clipboard.Default.SetTextAsync(report);
        LogText = report;
        ActionStatus = text["DiagnosticsCopied"];
    });

    [RelayCommand]
    private Task CopyDatabasePathAsync() => RunAsync(async () =>
    {
        await Clipboard.Default.SetTextAsync(database.DatabasePath);
        ActionStatus = text["DatabasePathCopied"];
    });

    [RelayCommand]
    private Task BackupDatabaseAsync() => RunAsync(async () =>
    {
        var path = await database.CreateBackupAsync();
        await Clipboard.Default.SetTextAsync(path);
        ActionStatus = string.Format(text["DatabaseBackupCreated"], path);
    });

    [RelayCommand]
    private Task ClearAsync() => RunAsync(async () =>
    {
        await diagnostics.ClearAsync();
        ActionStatus = text["DiagnosticsCleared"];
        await RefreshCoreAsync();
    });

    private async Task RefreshCoreAsync()
    {
        var snapshot = await diagnostics.GetSummaryAsync();
        Summary = string.Format(
            text["DiagnosticsSummaryFormat"],
            snapshot.FileCount,
            FormatBytes(snapshot.TotalBytes),
            snapshot.LastEntryUtc?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? text["None"]);
        LogText = await diagnostics.BuildReportAsync(500);
        var counts = await database.GetTableCountsAsync();
        DatabaseSummary = string.Join(Environment.NewLine, counts.Select(x => $"{x.Key}: {x.Value}"));
    }

    private static string FormatBytes(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024d:0.0} KB",
        _ => $"{bytes / 1024d / 1024d:0.0} MB"
    };
}
