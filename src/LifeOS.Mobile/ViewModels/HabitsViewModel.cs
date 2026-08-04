using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Models;
using LifeOS.Application.Services;
using LifeOS.Domain.Enums;

namespace LifeOS.Mobile.ViewModels;

public sealed partial class HabitsViewModel(HabitService service) : BaseViewModel
{
    public ObservableCollection<HabitDayStatus> Items { get; } = new();

    [ObservableProperty] private string _editorTitle = string.Empty;
    [ObservableProperty] private string _description = string.Empty;
    private int _selectedAreaIndex = (int)LifeArea.PersonalDevelopmentSpirituality;

    public int SelectedAreaIndex
    {
        get => _selectedAreaIndex;
        set => SetProperty(ref _selectedAreaIndex, value);
    }
    [ObservableProperty] private int _selectedDirectionIndex;
    [ObservableProperty] private int _dailyLimitMinutes = 30;
    [ObservableProperty] private Guid? _editingId;

    public bool IsEditing => EditingId.HasValue;
    public bool ShowDailyLimit => SelectedDirectionIndex == (int)HabitDirection.Reduce;

    partial void OnSelectedDirectionIndexChanged(int value) => OnPropertyChanged(nameof(ShowDailyLimit));

    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () => Replace(Items, await service.GetTodayAsync()));

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        var area = (LifeArea)Math.Clamp(SelectedAreaIndex, 0, 7);
        var direction = (HabitDirection)Math.Clamp(SelectedDirectionIndex, 0, 3);
        int? limit = direction == HabitDirection.Reduce
            ? Math.Clamp(DailyLimitMinutes, 1, 1440)
            : null;

        if (EditingId.HasValue)
        {
            await service.UpdateAsync(
                EditingId.Value,
                EditorTitle,
                area,
                true,
                Description,
                direction,
                limit);
        }
        else
        {
            await service.CreateAsync(EditorTitle, area, Description, direction, limit);
        }

        Clear();
        Replace(Items, await service.GetTodayAsync());
    });

    [RelayCommand]
    private void Edit(HabitDayStatus item)
    {
        EditingId = item.Habit.Id;
        EditorTitle = item.Habit.Title;
        Description = item.Habit.Description ?? string.Empty;
        SelectedAreaIndex = (int)item.Habit.LifeArea;
        SelectedDirectionIndex = (int)item.Habit.Direction;
        DailyLimitMinutes = item.Habit.DailyLimitMinutes ?? 30;
        OnPropertyChanged(nameof(IsEditing));
    }

    [RelayCommand]
    private Task ToggleAsync(HabitDayStatus item) => RunAsync(async () =>
    {
        await service.ToggleTodayAsync(item.Habit.Id);
        Replace(Items, await service.GetTodayAsync());
    });

    [RelayCommand]
    private Task SkipAsync(HabitDayStatus item) => RunAsync(async () =>
    {
        await service.SkipTodayAsync(item.Habit.Id);
        Replace(Items, await service.GetTodayAsync());
    });

    [RelayCommand]
    private Task DeleteAsync(HabitDayStatus item) => RunAsync(async () =>
    {
        await service.DeleteAsync(item.Habit.Id);
        Replace(Items, await service.GetTodayAsync());
    });

    [RelayCommand]
    private void Cancel() => Clear();

    private void Clear()
    {
        EditingId = null;
        EditorTitle = Description = string.Empty;
        SelectedAreaIndex = (int)LifeArea.PersonalDevelopmentSpirituality;
        SelectedDirectionIndex = (int)HabitDirection.Build;
        DailyLimitMinutes = 30;
        OnPropertyChanged(nameof(IsEditing));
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
