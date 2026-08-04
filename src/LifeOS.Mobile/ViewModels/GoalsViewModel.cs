using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Abstractions;
using LifeOS.Application.Models;
using LifeOS.Application.Services;
using LifeOS.Domain.Enums;

namespace LifeOS.Mobile.ViewModels;

public sealed partial class GoalsViewModel(
    GoalService service,
    IClock clock) : BaseViewModel
{
    public ObservableCollection<GoalWithProgress> Items { get; } = new();

    [ObservableProperty] private string _editorTitle = string.Empty;
    [ObservableProperty] private string _description = string.Empty;
    [ObservableProperty] private int _importance = 3;
    [ObservableProperty] private int _selectedAreaIndex = (int)LifeArea.PersonalDevelopmentSpirituality;
    [ObservableProperty] private bool _useTargetDate;
    [ObservableProperty] private DateTime _targetDate = clock.LocalToday.AddMonths(1).ToDateTime(TimeOnly.MinValue);
    [ObservableProperty] private Guid? _editingId;

    public bool IsEditing => EditingId.HasValue;

    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () =>
        Replace(Items, await service.GetAllWithProgressAsync()));

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        var area = (LifeArea)Math.Clamp(SelectedAreaIndex, 0, 7);
        DateTimeOffset? target = UseTargetDate
            ? clock.ToUtcStartOfDay(DateOnly.FromDateTime(TargetDate).AddDays(1)).AddTicks(-1)
            : null;

        if (EditingId.HasValue)
        {
            await service.UpdateAsync(
                EditingId.Value,
                EditorTitle,
                Math.Clamp(Importance, 1, 5),
                area,
                target,
                Description);
        }
        else
        {
            await service.CreateAsync(
                EditorTitle,
                Math.Clamp(Importance, 1, 5),
                area,
                target,
                Description);
        }

        Clear();
        Replace(Items, await service.GetAllWithProgressAsync());
    });

    [RelayCommand]
    private void Edit(GoalWithProgress item)
    {
        var goal = item.Goal;
        EditingId = goal.Id;
        EditorTitle = goal.Title;
        Description = goal.Description ?? string.Empty;
        Importance = goal.Importance;
        SelectedAreaIndex = (int)goal.LifeArea;
        UseTargetDate = goal.TargetDateUtc.HasValue;
        TargetDate = goal.TargetDateUtc.HasValue
            ? clock.ToLocal(goal.TargetDateUtc.Value).Date
            : DefaultTargetDate();
        OnPropertyChanged(nameof(IsEditing));
    }

    [RelayCommand]
    private Task ToggleAsync(GoalWithProgress item) => RunAsync(async () =>
    {
        await service.SetStatusAsync(
            item.Goal.Id,
            item.Goal.Status == GoalStatus.Completed
                ? GoalStatus.Active
                : GoalStatus.Completed);
        Replace(Items, await service.GetAllWithProgressAsync());
    });

    [RelayCommand]
    private Task DeleteAsync(GoalWithProgress item) => RunAsync(async () =>
    {
        await service.DeleteAsync(item.Goal.Id);
        Replace(Items, await service.GetAllWithProgressAsync());
    });

    [RelayCommand]
    private void Cancel() => Clear();

    private void Clear()
    {
        EditingId = null;
        EditorTitle = string.Empty;
        Description = string.Empty;
        Importance = 3;
        SelectedAreaIndex = (int)LifeArea.PersonalDevelopmentSpirituality;
        UseTargetDate = false;
        TargetDate = DefaultTargetDate();
        OnPropertyChanged(nameof(IsEditing));
    }

    private DateTime DefaultTargetDate() =>
        clock.LocalToday.AddMonths(1).ToDateTime(TimeOnly.MinValue);

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> source)
    {
        target.Clear();
        foreach (var item in source)
        {
            target.Add(item);
        }
    }
}
