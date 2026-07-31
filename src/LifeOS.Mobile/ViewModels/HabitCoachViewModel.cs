using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Services;
using LifeOS.Domain.Entities;
using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.ViewModels;

public sealed record HabitChoice(Guid Id, string Title);

public sealed partial class HabitCoachViewModel(
    HabitCoachService coach,
    HabitService habits,
    LifeContextService context) : BaseViewModel
{
    public ObservableCollection<HabitChoice> HabitChoices { get; } = new();
    public ObservableCollection<HabitCoachDashboard> Programs { get; } = new();

    [ObservableProperty] private HabitChoice? _selectedHabit;
    [ObservableProperty] private string _minimumVersion = string.Empty;
    [ObservableProperty] private int _dailyMinuteBudget = 10;
    [ObservableProperty] private string _reflection = string.Empty;
    [ObservableProperty] private bool _hasHabits;
    [ObservableProperty] private bool _hasPrograms;

    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () =>
    {
        var selectedId = SelectedHabit?.Id;
        HabitChoices.Clear();
        foreach (var habit in (await habits.GetTodayAsync()).Select(x => x.Habit))
        {
            HabitChoices.Add(new HabitChoice(habit.Id, habit.Title));
        }
        SelectedHabit = HabitChoices.FirstOrDefault(x => x.Id == selectedId) ?? HabitChoices.FirstOrDefault();
        HasHabits = HabitChoices.Count > 0;
        Replace(Programs, await coach.GetDashboardsAsync());
        HasPrograms = Programs.Count > 0;
    });

    [RelayCommand]
    private Task StartAsync() => RunAsync(async () =>
    {
        if (SelectedHabit is null)
        {
            throw new InvalidOperationException("Choose a habit first.");
        }
        var minimum = string.IsNullOrWhiteSpace(MinimumVersion)
            ? $"Do the smallest useful version of {SelectedHabit.Title}."
            : MinimumVersion;
        await coach.StartAsync(SelectedHabit.Id, minimum, DailyMinuteBudget);
        MinimumVersion = string.Empty;
        context.MarkMeaningfulActivity();
        await LoadAsync();
    });

    [RelayCommand]
    private Task CompleteAsync(HabitCoachDashboard dashboard) => RunAsync(async () =>
    {
        await coach.CompleteTodayAsync(dashboard.Program.Id, Reflection);
        Reflection = string.Empty;
        context.MarkMeaningfulActivity();
        await LoadAsync();
    });

    [RelayCommand]
    private Task SkipAsync(HabitCoachDashboard dashboard) => RunAsync(async () =>
    {
        await coach.SkipTodayAsync(dashboard.Program.Id, Reflection);
        Reflection = string.Empty;
        context.MarkMeaningfulActivity();
        await LoadAsync();
    });

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> values)
    {
        target.Clear();
        foreach (var value in values)
        {
            target.Add(value);
        }
    }
}
