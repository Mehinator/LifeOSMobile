using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Models;
using LifeOS.Application.Services;
using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.ViewModels;

public sealed record CaptureHistoryDisplayItem(
    Guid EntryId,
    string RawText,
    string TimeText,
    string Summary,
    string Destinations,
    bool CanUndo);

public sealed partial class BrainDumpViewModel(
    NarrativeCaptureService service,
    LocalizationService text,
    LifeContextService context) : BaseViewModel
{
    public ObservableCollection<CaptureHistoryDisplayItem> RecentEntries { get; } = new();

    [ObservableProperty] private string _inputText = string.Empty;
    [ObservableProperty] private string _resultText = string.Empty;
    [ObservableProperty] private bool _hasResult;

    [RelayCommand]
    public Task LoadAsync() => RunAsync(LoadCoreAsync);

    [RelayCommand]
    private Task ProcessAsync() => RunAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(InputText))
        {
            throw new InvalidOperationException(text["CaptureHint"]);
        }

        var result = await service.CaptureAndApplyAsync(InputText.Trim(), text.Language);
        ResultText = result.Receipt.Summary;
        HasResult = true;
        InputText = string.Empty;
        context.MarkMeaningfulActivity();
        await LoadCoreAsync();
    });

    [RelayCommand]
    private Task UndoAsync(CaptureHistoryDisplayItem? item) => RunAsync(async () =>
    {
        if (item is null)
        {
            return;
        }

        var receipt = await service.UndoAsync(item.EntryId, text.Language);
        ResultText = receipt.Summary;
        HasResult = true;
        await LoadCoreAsync();
    });


    [RelayCommand]
    private Task DeleteAsync(CaptureHistoryDisplayItem? item) => RunAsync(async () =>
    {
        if (item is null)
        {
            return;
        }

        await service.DeleteCaptureAsync(item.EntryId);
        ResultText = text["CaptureDeleted"];
        HasResult = true;
        await LoadCoreAsync();
    });

    [RelayCommand]
    private Task ClearAllAsync() => RunAsync(async () =>
    {
        await service.ClearCapturesAsync();
        ResultText = text["AllCapturesCleared"];
        HasResult = true;
        await LoadCoreAsync();
    });

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync();

    private async Task LoadCoreAsync()
    {
        var history = await service.GetHistoryAsync(50);
        Replace(RecentEntries, history.Select(ToDisplay));
    }

    private CaptureHistoryDisplayItem ToDisplay(CaptureHistoryItem item)
    {
        var receipt = item.Receipt;
        var summary = receipt?.Summary ?? item.ProcessingStatus switch
        {
            LifeOS.Domain.Enums.BrainDumpProcessingStatus.Pending => text["CaptureWaitingForAnalysis"],
            LifeOS.Domain.Enums.BrainDumpProcessingStatus.Failed => text["CaptureAnalysisUnavailable"],
            _ => text["CaptureKeptOnly"]
        };
        var destinations = receipt is null
            ? string.Empty
            : string.Join("\n", receipt.Items.Take(6).Select(DescribeReceiptItem));
        return new CaptureHistoryDisplayItem(
            item.EntryId,
            item.RawText,
            item.CreatedAtUtc.ToLocalTime().ToString(text.IsPersian ? "yyyy/MM/dd HH:mm" : "MMM d, HH:mm"),
            summary,
            destinations,
            receipt is { IsUndone: false } && receipt.Items.Any(x => x.CanUndo));
    }

    private string DescribeReceiptItem(NarrativeReceiptItem item)
    {
        var icon = item.Action switch
        {
            NarrativeReceiptAction.CompletedTask or NarrativeReceiptAction.CompletedHabit or NarrativeReceiptAction.LoggedActivity => "✓",
            NarrativeReceiptAction.BlockedTask or NarrativeReceiptAction.SkippedHabit => "!",
            NarrativeReceiptAction.PendingTask => "○",
            NarrativeReceiptAction.DeferredTask => "→",
            NarrativeReceiptAction.CanceledTask => "×",
            NarrativeReceiptAction.DuplicateIgnored => "↺",
            _ => "•"
        };
        var destination = item.EntityKind switch
        {
            NarrativeEntityKind.Task => text["Tasks"],
            NarrativeEntityKind.Habit => text["Habits"],
            _ => text["MyCaptures"]
        };
        return $"{icon} {item.Title} — {destination}";
    }

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> source)
    {
        target.Clear();
        foreach (var item in source)
        {
            target.Add(item);
        }
    }
}
