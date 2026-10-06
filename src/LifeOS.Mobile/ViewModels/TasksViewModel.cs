using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Abstractions;
using LifeOS.Application.Services;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Mobile.ViewModels;

public sealed record GoalChoice(Guid? Id, string Title);

public sealed partial class TasksViewModel(
    TaskService service,
    GoalService goals,
    IClock clock) : BaseViewModel
{
    public ObservableCollection<TaskItem> Items { get; } = new();
    public ObservableCollection<GoalChoice> GoalChoices { get; } = new();

    [ObservableProperty] private string _editorTitle = string.Empty;
    [ObservableProperty] private string _description = string.Empty;
    [ObservableProperty] private int _selectedPriorityIndex = 1;
    [ObservableProperty] private int _selectedStatusIndex;
    [ObservableProperty] private int _selectedAreaIndex;
    [ObservableProperty] private GoalChoice? _selectedGoal;
    [ObservableProperty] private bool _useDueDate;
    [ObservableProperty] private DateTime _dueDate = clock.LocalToday.ToDateTime(TimeOnly.MinValue);
    [ObservableProperty] private bool _useStartTime;
    [ObservableProperty] private TimeSpan _startTime = new(9, 0, 0);
    [ObservableProperty] private bool _showCompleted;
    [ObservableProperty] private int _estimatedMinutes = 30;
    [ObservableProperty] private int _minimumSessionMinutes = 10;
    [ObservableProperty] private bool _canBeSplit = true;
    [ObservableProperty] private int _selectedPreferredTimeIndex;
    [ObservableProperty] private int _selectedEnergyIndex = 1;
    [ObservableProperty] private Guid? _editingId;
    [ObservableProperty] private bool _isEditorVisible;

    public bool IsEditing => EditingId.HasValue;

    // A start time only makes sense on a day, so choosing a time also turns the due date on.
    partial void OnUseStartTimeChanged(bool value)
    {
        if (value)
        {
            UseDueDate = true;
        }
    }

    public string FormatTime(DateTimeOffset utc) => LocalDayTime.LocalTime(clock, utc).ToString("HH:mm");

    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () =>
    {
        Replace(Items, await service.GetAllAsync(ShowCompleted));
        var choices = new List<GoalChoice> { new(null, "—") };
        choices.AddRange((await goals.GetAllWithProgressAsync())
            .Select(x => new GoalChoice(x.Goal.Id, x.Goal.Title)));
        var selectedGoalId = SelectedGoal?.Id;
        GoalChoices.Clear();
        foreach (var choice in choices)
        {
            GoalChoices.Add(choice);
        }
        SelectedGoal = GoalChoices.FirstOrDefault(x => x.Id == selectedGoalId)
            ?? GoalChoices.FirstOrDefault();
    });

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        var priority = (TaskPriority)Math.Clamp(SelectedPriorityIndex, 0, 3);
        var area = SelectedAreaIndex == 0 ? null : (LifeArea?)(SelectedAreaIndex - 1);
        DateTimeOffset? due = UseDueDate
            ? clock.ToUtcStartOfDay(DateOnly.FromDateTime(DueDate).AddDays(1)).AddTicks(-1)
            : null;
        var status = (WorkItemStatus)Math.Clamp(SelectedStatusIndex, 0, 5);
        var preferred = (PreferredTimeOfDay)Math.Clamp(SelectedPreferredTimeIndex, 0, 3);
        var energy = (EnergyRequirement)Math.Clamp(SelectedEnergyIndex, 0, 2);
        var estimated = Math.Clamp(EstimatedMinutes, 1, 1440);
        var minimum = Math.Clamp(MinimumSessionMinutes, 1, estimated);

        var day = UseDueDate ? DateOnly.FromDateTime(DueDate) : (DateOnly?)null;
        TimeOnly? startTime = day.HasValue && UseStartTime ? TimeOnly.FromTimeSpan(StartTime) : null;
        Guid savedId;

        if (EditingId.HasValue)
        {
            savedId = EditingId.Value;
            await service.UpdateAsync(
                EditingId.Value,
                EditorTitle,
                Description,
                priority,
                due,
                SelectedGoal?.Id,
                area,
                status,
                estimated,
                CanBeSplit,
                minimum,
                preferred,
                energy);
        }
        else
        {
            var created = await service.CreateAsync(
                EditorTitle,
                priority,
                due,
                SelectedGoal?.Id,
                area,
                Description,
                status,
                estimated,
                CanBeSplit,
                minimum,
                preferred,
                energy);
            savedId = created.Id;
        }

        await service.ScheduleAsync(savedId, day, startTime);

        ClearEditor();
        IsEditorVisible = false;
        Replace(Items, await service.GetAllAsync(ShowCompleted));
    });

    [RelayCommand]
    private void Edit(TaskItem item)
    {
        EditingId = item.Id;
        EditorTitle = item.Title;
        Description = item.Description ?? string.Empty;
        SelectedPriorityIndex = (int)item.Priority;
        SelectedStatusIndex = (int)item.Status;
        SelectedAreaIndex = item.LifeArea.HasValue ? (int)item.LifeArea.Value + 1 : 0;
        UseDueDate = item.DueDateUtc.HasValue;
        DueDate = item.DueDateUtc.HasValue
            ? clock.ToLocal(item.DueDateUtc.Value).Date
            : LocalDate();
        UseStartTime = item.ScheduledStartUtc.HasValue;
        StartTime = item.ScheduledStartUtc.HasValue
            ? LocalDayTime.LocalTime(clock, item.ScheduledStartUtc.Value).ToTimeSpan()
            : new TimeSpan(9, 0, 0);
        EstimatedMinutes = item.EstimatedMinutes;
        MinimumSessionMinutes = item.MinimumSessionMinutes;
        CanBeSplit = item.CanBeSplit;
        SelectedPreferredTimeIndex = (int)item.PreferredTimeOfDay;
        SelectedEnergyIndex = (int)item.RequiredEnergy;
        SelectedGoal = GoalChoices.FirstOrDefault(x => x.Id == item.GoalId)
            ?? GoalChoices.FirstOrDefault();
        IsEditorVisible = true;
        OnPropertyChanged(nameof(IsEditing));
    }

    [RelayCommand]
    private Task ToggleAsync(TaskItem item) => RunAsync(async () =>
    {
        await service.SetStatusAsync(
            item.Id,
            item.Status == WorkItemStatus.Completed
                ? WorkItemStatus.Pending
                : WorkItemStatus.Completed);
        Replace(Items, await service.GetAllAsync(ShowCompleted));
    });

    [RelayCommand]
    private Task DeleteAsync(TaskItem item) => RunAsync(async () =>
    {
        await service.DeleteAsync(item.Id);
        Replace(Items, await service.GetAllAsync(ShowCompleted));
    });

    [RelayCommand]
    private void NewTask()
    {
        ClearEditor();
        IsEditorVisible = true;
    }

    [RelayCommand]
    private void Cancel()
    {
        ClearEditor();
        IsEditorVisible = false;
    }

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync();

    private void ClearEditor()
    {
        EditingId = null;
        EditorTitle = string.Empty;
        Description = string.Empty;
        SelectedPriorityIndex = 1;
        SelectedStatusIndex = 0;
        SelectedAreaIndex = 0;
        UseDueDate = false;
        UseStartTime = false;
        StartTime = new TimeSpan(9, 0, 0);
        DueDate = LocalDate();
        SelectedGoal = GoalChoices.FirstOrDefault();
        EstimatedMinutes = 30;
        MinimumSessionMinutes = 10;
        CanBeSplit = true;
        SelectedPreferredTimeIndex = 0;
        SelectedEnergyIndex = 1;
        OnPropertyChanged(nameof(IsEditing));
    }

    private DateTime LocalDate() => clock.LocalToday.ToDateTime(TimeOnly.MinValue);

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> source)
    {
        target.Clear();
        foreach (var item in source)
        {
            target.Add(item);
        }
    }
}
