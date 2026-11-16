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

/// <summary>One row in the Today, Tomorrow, Later or Done lists.</summary>
public sealed record BoardItem(
    Guid Id,
    string Title,
    TimeOnly? Time,
    string Meta,
    string TimeText,
    bool IsDone)
{
    public string CheckGlyph => IsDone ? "✓" : string.Empty;
    public TextDecorations Decorations => IsDone ? TextDecorations.Strikethrough : TextDecorations.None;
    public bool HasTime => Time.HasValue;
    public bool HasMeta => !string.IsNullOrEmpty(Meta);
}

/// <summary>One hour on the Today timeline and the tasks that start in it.</summary>
public sealed record TimelineRow(int Hour, string HourText, bool IsNow, IReadOnlyList<BoardItem> Items)
{
    public bool IsEmpty => Items.Count == 0;
}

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
    HabitService habits,
    NarrativeCaptureService narrativeCapture,
    ISpeechToTextService speech,
    GrowthFeedbackService growth,
    IClock clock,
    LocalizationService text,
    IAiRuntimeStatus aiStatus,
    IAiProviderStore providerStore,
    LifeContextService lifeContext) : BaseViewModel
{
    private bool _returnFlowHandled;
    private IReadOnlyList<TaskItem> _openTasks = Array.Empty<TaskItem>();
    private Guid? _latestCaptureEntryId;

    public ObservableCollection<BoardItem> TodayItems { get; } = new();
    public ObservableCollection<BoardItem> DoneItems { get; } = new();
    public ObservableCollection<BoardItem> TomorrowItems { get; } = new();
    public ObservableCollection<BoardItem> LaterItems { get; } = new();
    public ObservableCollection<BoardItem> HabitItems { get; } = new();
    public ObservableCollection<TimelineRow> Timeline { get; } = new();
    public ObservableCollection<ReturnReviewItem> ReturnItems { get; } = new();
    public ObservableCollection<CaptureReceiptDisplayItem> CaptureReceiptItems { get; } = new();

    [ObservableProperty] private string _welcomeMessage = string.Empty;
    [ObservableProperty] private string _todayDate = string.Empty;
    [ObservableProperty] private string _aiStatusText = string.Empty;
    [ObservableProperty] private string _quickCaptureText = string.Empty;
    [ObservableProperty] private string _captureStatus = string.Empty;
    [ObservableProperty] private string _voiceStatus = string.Empty;
    [ObservableProperty] private bool _canUseVoice;
    [ObservableProperty] private bool _showWelcomeBack;
    [ObservableProperty] private double _treeProgress = .08;
    [ObservableProperty] private string _treeStatus = string.Empty;
    [ObservableProperty] private int _treePulseToken;
    [ObservableProperty] private string _captureReceiptSummary = string.Empty;
    [ObservableProperty] private bool _hasCaptureReceipt;
    [ObservableProperty] private bool _canUndoCaptureReceipt;

    [ObservableProperty] private string _todayProgressText = string.Empty;
    [ObservableProperty] private bool _showTodayEmpty;
    [ObservableProperty] private double _todayProgress;
    [ObservableProperty] private bool _hasHabits;
    [ObservableProperty] private bool _hasUntimed;
    [ObservableProperty] private int _quickAddFocusToken;
    [ObservableProperty] private bool _hasDoneItems;
    [ObservableProperty] private bool _showDone;
    [ObservableProperty] private string _doneTitle = string.Empty;
    [ObservableProperty] private bool _hasTomorrow;
    [ObservableProperty] private bool _showTomorrow;
    [ObservableProperty] private string _tomorrowTitle = string.Empty;
    [ObservableProperty] private bool _hasLater;
    [ObservableProperty] private bool _showLater;
    [ObservableProperty] private string _laterTitle = string.Empty;

    [ObservableProperty] private string _quickAddTitle = string.Empty;
    [ObservableProperty] private bool _quickAddHasTime;
    [ObservableProperty] private TimeSpan _quickAddTime = new(9, 0, 0);

    [RelayCommand]
    public Task LoadAsync() => RunAsync(LoadCoreAsync);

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

    /// <summary>Ticks a task off, or reopens it when it is already done.</summary>
    [RelayCommand]
    private Task ToggleTaskAsync(BoardItem? item) => RunAsync(async () =>
    {
        if (item is null)
        {
            return;
        }

        if (item.IsDone)
        {
            await tasks.SetStatusAsync(item.Id, WorkItemStatus.Pending);
        }
        else
        {
            await tasks.SetStatusAsync(item.Id, WorkItemStatus.Completed);
            lifeContext.MarkMeaningfulActivity();
            if (growth.RecordImportantTask(item.Id))
            {
                TreePulseToken++;
                await growth.PlayAsync();
            }
        }

        await LoadTasksAsync();
        UpdateTree();
    });

    [RelayCommand]
    private Task MoveToTodayAsync(BoardItem? item) => MoveAsync(item, clock.LocalToday);

    [RelayCommand]
    private Task MoveToTomorrowAsync(BoardItem? item) => MoveAsync(item, clock.LocalToday.AddDays(1));

    [RelayCommand]
    private Task QuickAddTodayAsync() => QuickAddAsync(clock.LocalToday);

    [RelayCommand]
    private Task QuickAddTomorrowAsync() => QuickAddAsync(clock.LocalToday.AddDays(1));

    [RelayCommand]
    private void ToggleQuickAddTime() => QuickAddHasTime = !QuickAddHasTime;

    [RelayCommand]
    private void ToggleDone() => ShowDone = !ShowDone;

    [RelayCommand]
    private void ToggleTomorrow() => ShowTomorrow = !ShowTomorrow;

    [RelayCommand]
    private void ToggleLater() => ShowLater = !ShowLater;

    [RelayCommand]
    private Task ReturnToTodayAsync(ReturnReviewItem? item) => RunAsync(async () =>
    {
        if (item is null)
        {
            return;
        }

        await tasks.ScheduleAsync(item.Id, clock.LocalToday, null);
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

    /// <summary>Ticks a habit for today, or clears the tick. A habit without a tick is "not recorded", never a failure.</summary>
    [RelayCommand]
    private Task ToggleHabitAsync(BoardItem? item) => RunAsync(async () =>
    {
        if (item is null)
        {
            return;
        }

        await habits.ToggleTodayAsync(item.Id);
        lifeContext.MarkMeaningfulActivity();
        await LoadHabitsAsync();
    });

    private async Task LoadHabitsAsync()
    {
        var today = await habits.GetTodayAsync();
        Replace(HabitItems, today.Select(x => new BoardItem(x.Habit.Id, x.Habit.Title, null, string.Empty, string.Empty, x.CompletedToday)));
        HasHabits = HabitItems.Count > 0;
    }

    private Task MoveAsync(BoardItem? item, DateOnly day) => RunAsync(async () =>
    {
        if (item is null)
        {
            return;
        }

        await tasks.ScheduleAsync(item.Id, day, item.Time);
        await LoadTasksAsync();
    });

    private Task QuickAddAsync(DateOnly day) => RunAsync(async () =>
    {
        var title = QuickAddTitle?.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new InvalidOperationException(text["QuickAddTitleRequired"]);
        }

        TimeOnly? time = QuickAddHasTime ? TimeOnly.FromTimeSpan(QuickAddTime) : null;
        await tasks.CreatePlannedAsync(title, day, time);
        QuickAddTitle = string.Empty;
        QuickAddHasTime = false;
        lifeContext.MarkMeaningfulActivity();
        await LoadTasksAsync();
    });

    private async Task LoadCoreAsync()
    {
        var context = lifeContext.GetSnapshot();
        TodayDate = text.IsPersian
            ? PersianDateFormatter.Format(clock.LocalToday)
            : context.LocalNow.ToString("dddd, MMM d");
        WelcomeMessage = context.DaysSinceLastVisit >= 3
            ? text["WelcomeBackGentleTitle"]
            : lifeContext.BuildWelcomeMessage(text.IsPersian);
        CanUseVoice = speech.IsSupported;

        var provider = await providerStore.LoadAsync();
        var runtime = aiStatus.Current;
        AiStatusText = provider.Kind == AiProviderKind.ZistaraFree
            ? text["FreeAiBetaStatus"]
            : runtime.IsAiConnected
                ? $"{runtime.ProviderName} / {runtime.Model}"
                : text["LocalFallback"];

        await LoadTasksAsync();
        await LoadHabitsAsync();
        UpdateReturnFlow(context.DaysSinceLastVisit);
        UpdateTree();
    }

    private async Task LoadTasksAsync()
    {
        var all = await tasks.GetAllAsync(true);
        _openTasks = all
            .Where(x => !x.IsDeleted && x.Status is not WorkItemStatus.Completed and not WorkItemStatus.Canceled)
            .ToArray();

        var board = TodayBoardBuilder.Build(all, clock);
        // Tasks without a time form a short list above the timeline; tasks with a time sit at their hour, done or not.
        Replace(TodayItems, board.Today.Where(x => !x.Time.HasValue).Select(x => ToItem(x, false)));
        var done = board.DoneToday.Select(WithTodayTime).ToArray();
        Replace(DoneItems, done.Where(x => !x.Time.HasValue).Select(x => ToItem(x, true)));
        HasUntimed = TodayItems.Count > 0;
        BuildTimeline(board.Today.Where(x => x.Time.HasValue).Select(x => ToItem(x, false))
            .Concat(done.Where(x => x.Time.HasValue).Select(x => ToItem(x, true))));
        Replace(TomorrowItems, board.Tomorrow.Select(x => ToItem(x, false)));
        Replace(LaterItems, board.Later.Select(x => ToItem(x, false)));

        TodayProgressText = board.TodayTotal == 0
            ? string.Empty
            : text.Digits(string.Format(text["TodayProgressFormat"], board.TodayDone, board.TodayTotal));
        TodayProgress = board.TodayTotal == 0 ? 0 : (double)board.TodayDone / board.TodayTotal;
        ShowTodayEmpty = board.TodayTotal == 0;
        HasDoneItems = DoneItems.Count > 0;
        DoneTitle = text.Digits($"{text["DoneTodayList"]} ({DoneItems.Count})");
        HasTomorrow = TomorrowItems.Count > 0;
        TomorrowTitle = text.Digits($"{text["TomorrowList"]} ({TomorrowItems.Count})");
        HasLater = LaterItems.Count > 0;
        LaterTitle = text.Digits($"{text["LaterList"]} ({LaterItems.Count})");
    }

    /// <summary>
    /// One row per hour that matters today: a few fixed marks so the day has a shape, every hour that holds a task,
    /// and the current hour.
    /// </summary>
    private void BuildTimeline(IEnumerable<BoardItem> timed)
    {
        var byHour = timed.GroupBy(x => x.Time!.Value.Hour).ToDictionary(x => x.Key, x => x.OrderBy(i => i.Time).ToArray());
        var now = clock.LocalNow.Hour;
        var hours = new SortedSet<int>(new[] { 6, 9, 12, 15, 18, 21 });
        hours.UnionWith(byHour.Keys);
        hours.Add(now);
        Replace(Timeline, hours.Select(hour => new TimelineRow(
            hour,
            text.Digits($"{hour:00}:00"),
            hour == now,
            byHour.TryGetValue(hour, out var items) ? items : Array.Empty<BoardItem>())));
    }

    /// <summary>A finished task keeps its place on the timeline when it was planned for a time today.</summary>
    private BoardTask WithTodayTime(BoardTask value)
    {
        if (value.Time.HasValue || value.Task.ScheduledStartUtc is not { } start || LocalDayTime.LocalDate(clock, start) != clock.LocalToday)
        {
            return value;
        }

        return value with { Time = LocalDayTime.LocalTime(clock, start) };
    }

    /// <summary>Tapping an hour on the timeline prepares the add box for a task at that hour.</summary>
    [RelayCommand]
    private void PickHour(TimelineRow? row)
    {
        if (row is null)
        {
            return;
        }

        QuickAddTime = new TimeSpan(row.Hour, 0, 0);
        QuickAddHasTime = true;
        QuickAddFocusToken++;
    }

    private BoardItem ToItem(BoardTask value, bool isDone) =>
        new(
            value.Task.Id,
            value.Task.Title,
            value.Time,
            BuildMeta(value),
            value.Time.HasValue ? text.Digits(value.Time.Value.ToString("HH:mm")) : string.Empty,
            isDone);

    private string BuildMeta(BoardTask value)
    {
        var parts = new List<string>();
        var task = value.Task;
        if (task.Status == WorkItemStatus.Blocked)
        {
            parts.Add(text["Blocked"]);
        }
        else if (task.Status == WorkItemStatus.Deferred)
        {
            parts.Add(text["Deferred"]);
        }

        if (task.Priority >= TaskPriority.High)
        {
            parts.Add(PriorityTitle(task.Priority));
        }

        if (value.IsCarriedOver)
        {
            parts.Add(text["CarriedFromBefore"]);
        }
        else if (value.Day is { } day && day > clock.LocalToday.AddDays(1))
        {
            parts.Add(text.IsPersian ? PersianDateFormatter.Format(day, includeWeekday: false) : day.ToString("yyyy/MM/dd"));
        }

        return string.Join(" • ", parts);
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
