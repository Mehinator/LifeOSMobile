using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Abstractions;
using LifeOS.Application.Models;
using LifeOS.Application.Services;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;
using LifeOS.Mobile.Services;
using Microsoft.Maui.ApplicationModel;

namespace LifeOS.Mobile.ViewModels;

public sealed record TodayTaskItem(
    Guid Id,
    string Title,
    string Meta,
    TaskPriority Priority,
    bool IsAiSuggested);

public sealed record ReturnReviewItem(
    Guid Id,
    string Title,
    string Meta);

public sealed record CaptureReceiptDisplayItem(
    Guid Id,
    string Icon,
    string Title,
    string Detail,
    NarrativeReceiptAction Action,
    bool CanReschedule,
    bool CanCancel);

public sealed partial class DashboardViewModel(
    TaskService tasks,
    NarrativeCaptureService narrativeCapture,
    DailyPlannerService planner,
    ISpeechToTextService speech,
    TodayPriorityStore priorityStore,
    GrowthFeedbackService growth,
    IClock clock,
    LocalizationService text,
    IAiRuntimeStatus aiStatus,
    IAiProviderStore providerStore,
    LifeContextService lifeContext,
    PuterAiBridgeService freeAiBridge,
    PersonalAssistantContextBuilder assistantContext,
    DeviceAiClient aiClient) : BaseViewModel
{
    private bool _returnFlowHandled;
    private IReadOnlyList<TaskItem> _openTasks = Array.Empty<TaskItem>();
    private Guid? _latestCaptureEntryId;

    public ObservableCollection<TodayTaskItem> ImportantTasks { get; } = new();
    public ObservableCollection<ReturnReviewItem> ReturnItems { get; } = new();
    public ObservableCollection<CaptureReceiptDisplayItem> CaptureReceiptItems { get; } = new();

    [ObservableProperty] private string _welcomeMessage = string.Empty;
    [ObservableProperty] private string _todayDate = string.Empty;
    [ObservableProperty] private string _aiStatusText = string.Empty;
    [ObservableProperty] private string _quickCaptureText = string.Empty;
    [ObservableProperty] private string _captureStatus = string.Empty;
    [ObservableProperty] private string _voiceStatus = string.Empty;
    [ObservableProperty] private bool _canUseVoice;
    [ObservableProperty] private bool _hasImportantTasks;
    [ObservableProperty] private bool _showWelcomeBack;
    [ObservableProperty] private double _treeProgress = .08;
    [ObservableProperty] private string _treeStatus = string.Empty;
    [ObservableProperty] private int _treePulseToken;
    [ObservableProperty] private string _priorityStatus = string.Empty;
    [ObservableProperty] private bool _showFreeAiActivation;
    [ObservableProperty] private string _todaySummary = string.Empty;
    [ObservableProperty] private bool _hasTodaySummary;
    [ObservableProperty] private string _captureReceiptSummary = string.Empty;
    [ObservableProperty] private bool _hasCaptureReceipt;
    [ObservableProperty] private bool _canUndoCaptureReceipt;

    [RelayCommand]
    public Task LoadAsync() => RunAsync(LoadCoreAsync);

    [RelayCommand]
    private Task BuildTodaySummaryAsync() => RunAsync(async () =>
    {
        var context = await assistantContext.BuildAsync();
        TodaySummary = await aiClient.SummarizeTodayAsync(context, text.Language);
        HasTodaySummary = !string.IsNullOrWhiteSpace(TodaySummary);
    });

    [RelayCommand]
    private Task CaptureAsync() => RunAsync(async () =>
    {
        var value = QuickCaptureText?.Trim();
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(text["QuickCaptureRequired"]);
        }

        var entry = await narrativeCapture.CaptureAsync(value);
        _latestCaptureEntryId = entry.Id;
        QuickCaptureText = string.Empty;
        CaptureStatus = text["SavedInMyCaptures"];
        CaptureReceiptItems.Clear();
        CaptureReceiptSummary = string.Empty;
        HasCaptureReceipt = false;
        CanUndoCaptureReceipt = false;
        lifeContext.MarkMeaningfulActivity();

        _ = AnalyzeCaptureSafelyAsync(entry.Id);
    });

    [RelayCommand]
    private Task StartVoiceAsync() => RunAsync(async () =>
    {
        if (!speech.IsSupported)
        {
            VoiceStatus = text["VoiceUnavailable"];
            return;
        }

        VoiceStatus = text["VoiceListening"];
        var recognized = await speech.ListenAsync(text.Language);
        if (string.IsNullOrWhiteSpace(recognized))
        {
            VoiceStatus = text["VoiceNothingRecognized"];
            return;
        }

        QuickCaptureText = recognized.Trim();
        VoiceStatus = text["VoiceReadyToSave"];
    });

    [RelayCommand]
    private Task RescheduleReceiptTomorrowAsync(CaptureReceiptDisplayItem? item) => RunAsync(async () =>
    {
        if (item is null || !_latestCaptureEntryId.HasValue)
        {
            return;
        }

        var receipt = await narrativeCapture.RescheduleTomorrowAsync(
            _latestCaptureEntryId.Value,
            item.Id,
            text.Language);
        ApplyReceipt(receipt);
        await LoadTasksAsync();
    });

    [RelayCommand]
    private Task CancelReceiptItemAsync(CaptureReceiptDisplayItem? item) => RunAsync(async () =>
    {
        if (item is null || !_latestCaptureEntryId.HasValue)
        {
            return;
        }

        var receipt = await narrativeCapture.CancelItemAsync(
            _latestCaptureEntryId.Value,
            item.Id,
            text.Language);
        ApplyReceipt(receipt);
        await LoadTasksAsync();
    });

    [RelayCommand]
    private Task UndoCaptureReceiptAsync() => RunAsync(async () =>
    {
        if (!_latestCaptureEntryId.HasValue)
        {
            return;
        }

        var receipt = await narrativeCapture.UndoAsync(_latestCaptureEntryId.Value, text.Language);
        ApplyReceipt(receipt);
        await LoadTasksAsync();
    });

    [RelayCommand]
    private Task CompleteImportantTaskAsync(TodayTaskItem? item) => RunAsync(async () =>
    {
        if (item is null)
        {
            return;
        }

        await tasks.SetStatusAsync(item.Id, WorkItemStatus.Completed);
        priorityStore.Remove(item.Id);
        lifeContext.MarkMeaningfulActivity();
        if (growth.RecordImportantTask(item.Id))
        {
            TreePulseToken++;
            await growth.PlayAsync();
        }

        await LoadTasksAsync();
        UpdateTree();
    });

    [RelayCommand]
    private Task SuggestPrioritiesAsync() => RunAsync(async () =>
    {
        var generated = await planner.GenerateAsync(text.Language);
        var taskIds = _openTasks.Select(x => x.Id).ToHashSet();
        var suggested = generated.Items
            .OrderBy(x => x.Rank)
            .Select(x => x.SourceEntityId)
            .Where(taskIds.Contains)
            .Distinct()
            .Take(3)
            .ToArray();

        if (suggested.Length == 0)
        {
            suggested = SelectDefaultTasks(_openTasks).Select(x => x.Id).Take(3).ToArray();
        }

        priorityStore.Set(suggested);
        PriorityStatus = generated.Plan.GenerationSource == PlanGenerationSource.ArtificialIntelligence
            ? text["PrioritiesSuggestedByAi"]
            : text["PrioritiesSuggestedLocally"];
        await LoadTasksAsync(aiSuggestedIds: suggested.ToHashSet());
    });

    [RelayCommand]
    private Task ReturnToTodayAsync(ReturnReviewItem? item) => RunAsync(async () =>
    {
        if (item is null)
        {
            return;
        }

        priorityStore.Add(item.Id);
        RemoveReturnItem(item.Id);
        await LoadTasksAsync();
    });

    [RelayCommand]
    private Task ReturnForLaterAsync(ReturnReviewItem? item) => RunAsync(() =>
    {
        if (item is not null)
        {
            RemoveReturnItem(item.Id);
        }
        return Task.CompletedTask;
    });

    [RelayCommand]
    private Task ReturnNoLongerNeededAsync(ReturnReviewItem? item) => RunAsync(async () =>
    {
        if (item is null)
        {
            return;
        }

        await tasks.DeleteAsync(item.Id);
        priorityStore.Remove(item.Id);
        RemoveReturnItem(item.Id);
        await LoadTasksAsync();
    });

    [RelayCommand]
    private void FinishReturnFlow()
    {
        _returnFlowHandled = true;
        ShowWelcomeBack = false;
        ReturnItems.Clear();
    }

    private async Task LoadCoreAsync()
    {
        var context = lifeContext.GetSnapshot();
        TodayDate = context.LocalNow.ToString(text.IsPersian ? "yyyy/MM/dd" : "ddd, MMM d");
        WelcomeMessage = context.DaysSinceLastVisit >= 3
            ? text["WelcomeBackGentleTitle"]
            : lifeContext.BuildWelcomeMessage(text.IsPersian);
        CanUseVoice = speech.IsSupported;

        var provider = await providerStore.LoadAsync();
        var runtime = aiStatus.Current;
        AiStatusText = provider.Kind == AiProviderKind.ZistaraFree
            ? text["FreeAiNoInternalLimitStatus"]
            : runtime.IsAiConnected
                ? $"{runtime.ProviderName} / {runtime.Model}"
                : text["LocalFallback"];
        ShowFreeAiActivation = provider.Kind == AiProviderKind.ZistaraFree &&
            !freeAiBridge.Current.IsAuthenticated;

        await LoadTasksAsync();
        UpdateReturnFlow(context.DaysSinceLastVisit);
        UpdateTree();
    }

    private async Task LoadTasksAsync(HashSet<Guid>? aiSuggestedIds = null)
    {
        _openTasks = (await tasks.GetAllAsync(false))
            .Where(x => x.Status is not WorkItemStatus.Completed and not WorkItemStatus.Canceled)
            .ToArray();

        var selectedIds = priorityStore.Get();
        var byId = _openTasks.ToDictionary(x => x.Id);
        var selected = selectedIds
            .Where(byId.ContainsKey)
            .Select(x => byId[x])
            .ToList();

        foreach (var candidate in SelectDefaultTasks(_openTasks))
        {
            if (selected.Count >= 3)
            {
                break;
            }
            if (selected.All(x => x.Id != candidate.Id))
            {
                selected.Add(candidate);
            }
        }

        priorityStore.Set(selected.Select(x => x.Id));
        Replace(
            ImportantTasks,
            selected.Take(3).Select(x => new TodayTaskItem(
                x.Id,
                x.Title,
                BuildTaskMeta(x),
                x.Priority,
                aiSuggestedIds?.Contains(x.Id) == true)));
        HasImportantTasks = ImportantTasks.Count > 0;
    }

    private IEnumerable<TaskItem> SelectDefaultTasks(IEnumerable<TaskItem> values) =>
        values
            .OrderByDescending(x => x.Status == WorkItemStatus.Blocked)
            .ThenByDescending(IsDueTodayOrEarlier)
            .ThenByDescending(x => x.Priority)
            .ThenBy(x => x.DueDateUtc ?? DateTimeOffset.MaxValue)
            .ThenBy(x => x.SortOrder)
            .ThenBy(x => x.CreatedAtUtc);

    private bool IsDueTodayOrEarlier(TaskItem item)
    {
        if (!item.DueDateUtc.HasValue)
        {
            return false;
        }

        var due = DateOnly.FromDateTime(clock.ToLocal(item.DueDateUtc.Value).DateTime);
        return due <= clock.LocalToday;
    }

    private string BuildTaskMeta(TaskItem item)
    {
        var parts = new List<string>();
        if (item.Status == WorkItemStatus.Blocked)
        {
            parts.Add(text["Blocked"]);
        }
        else if (item.Status == WorkItemStatus.Deferred)
        {
            parts.Add(text["Deferred"]);
        }
        else
        {
            parts.Add(PriorityTitle(item.Priority));
        }

        if (item.DueDateUtc.HasValue)
        {
            var due = DateOnly.FromDateTime(clock.ToLocal(item.DueDateUtc.Value).DateTime);
            parts.Add(due < clock.LocalToday
                ? text["CarriedFromBefore"]
                : due == clock.LocalToday
                    ? text["DueToday"]
                    : due.ToString("yyyy/MM/dd"));
        }
        return string.Join(" • ", parts);
    }

    private void UpdateReturnFlow(int daysSinceLastVisit)
    {
        if (_returnFlowHandled || daysSinceLastVisit < 3 || _openTasks.Count == 0)
        {
            ShowWelcomeBack = false;
            ReturnItems.Clear();
            return;
        }

        Replace(
            ReturnItems,
            SelectDefaultTasks(_openTasks)
                .Take(5)
                .Select(x => new ReturnReviewItem(x.Id, x.Title, BuildTaskMeta(x))));
        ShowWelcomeBack = ReturnItems.Count > 0;
    }

    private void RemoveReturnItem(Guid id)
    {
        var item = ReturnItems.FirstOrDefault(x => x.Id == id);
        if (item is not null)
        {
            ReturnItems.Remove(item);
        }
        if (ReturnItems.Count == 0)
        {
            FinishReturnFlow();
        }
    }

    private async Task AnalyzeCaptureSafelyAsync(Guid entryId)
    {
        try
        {
            var result = await narrativeCapture.AnalyzeAndApplyAsync(entryId, text.Language);
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                _latestCaptureEntryId = entryId;
                ApplyReceipt(result.Receipt);
                CaptureStatus = text["CaptureAnalyzedAndApplied"];
                await LoadTasksAsync();
            });
        }
        catch (Exception ex)
        {
            AppDiagnostics.Write(
                DiagnosticLevel.Warning,
                "QuickCapture",
                "NarrativeAnalysisFailed",
                ex.Message,
                exception: ex);
            await MainThread.InvokeOnMainThreadAsync(() =>
                CaptureStatus = text["QuickCaptureSavedAiUnavailable"]);
        }
    }

    private void ApplyReceipt(NarrativeCaptureReceipt receipt)
    {
        CaptureReceiptSummary = receipt.Summary;
        Replace(CaptureReceiptItems, receipt.Items.Select(ToDisplayItem));
        HasCaptureReceipt = CaptureReceiptItems.Count > 0;
        CanUndoCaptureReceipt = !receipt.IsUndone && receipt.Items.Any(x => x.CanUndo);
    }

    private CaptureReceiptDisplayItem ToDisplayItem(NarrativeReceiptItem item)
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
        return new CaptureReceiptDisplayItem(
            item.Id,
            icon,
            item.Title,
            item.Detail,
            item.Action,
            item.CanReschedule,
            item.EntityKind == NarrativeEntityKind.Task &&
            item.Action is (NarrativeReceiptAction.BlockedTask or NarrativeReceiptAction.PendingTask or NarrativeReceiptAction.DeferredTask));
    }

    private void UpdateTree()
    {
        TreeProgress = growth.Progress;
        TreeStatus = growth.Points == 0
            ? text["TreeFirstStep"]
            : string.Format(text["TreeGrowthFormat"], growth.Points);
    }

    private string PriorityTitle(TaskPriority value) => value switch
    {
        TaskPriority.Critical => text["PriorityCritical"],
        TaskPriority.High => text["PriorityHigh"],
        TaskPriority.Low => text["PriorityLow"],
        _ => text["PriorityMedium"]
    };

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> source)
    {
        target.Clear();
        foreach (var item in source)
        {
            target.Add(item);
        }
    }
}
