using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Abstractions;
using LifeOS.Application.Models;
using LifeOS.Application.Services;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;
using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.ViewModels;

public sealed partial class DashboardViewModel(
    DailyPlannerService planner,
    IDailyPlanRepository plans,
    TaskService tasks,
    HabitService habits,
    GoalService goals,
    LifeBalanceService balance,
    IClock clock,
    LocalizationService text) : BaseViewModel
{
    public ObservableCollection<DailyPlanItem> PlanItems { get; } = new();
    public ObservableCollection<HabitDayStatus> TodayHabits { get; } = new();
    public ObservableCollection<GoalWithProgress> ActiveGoals { get; } = new();

    [ObservableProperty] private string _planSummary = string.Empty;
    [ObservableProperty] private string _balanceScore = "--";
    [ObservableProperty] private string _balanceMessage = string.Empty;
    [ObservableProperty] private bool _hasPlan;
    [ObservableProperty] private bool _hasHabits;
    [ObservableProperty] private bool _hasGoals;
    [ObservableProperty] private bool _isEmpty;
    [ObservableProperty] private bool _canGeneratePlan;

    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () =>
    {
        var openTasks = await tasks.GetAllAsync(false);
        var todayHabits = await habits.GetTodayAsync();
        var activeGoals = (await goals.GetAllWithProgressAsync())
            .Where(x => x.Goal.Status != GoalStatus.Completed)
            .Take(3)
            .ToArray();

        Replace(TodayHabits, todayHabits);
        Replace(ActiveGoals, activeGoals);

        HasHabits = TodayHabits.Count > 0;
        HasGoals = ActiveGoals.Count > 0;
        CanGeneratePlan = openTasks.Count > 0 || TodayHabits.Count > 0;
        IsEmpty = openTasks.Count == 0 && TodayHabits.Count == 0 && ActiveGoals.Count == 0;

        var saved = await plans.GetByDateAsync(clock.LocalToday, CancellationToken.None);
        if (saved is null)
        {
            PlanItems.Clear();
            HasPlan = false;
            PlanSummary = text["PlanNotGenerated"];
        }
        else
        {
            ApplyPlan(saved.Value.Plan, saved.Value.Items);
        }

        var snapshot = await balance.CalculateAsync();
        if (snapshot.OverallScore.HasValue)
        {
            BalanceScore = snapshot.OverallScore.Value.ToString("0.0");
            BalanceMessage = string.Empty;
        }
        else
        {
            BalanceScore = "--";
            BalanceMessage = text["BalanceNeedsData"];
        }
    });

    [RelayCommand]
    public Task GeneratePlanAsync() => RunAsync(async () =>
    {
        if (!CanGeneratePlan)
        {
            PlanSummary = text["AddDataBeforePlan"];
            PlanItems.Clear();
            HasPlan = false;
            return;
        }

        var generated = await planner.GenerateAsync(text.Language);
        ApplyPlan(generated.Plan, generated.Items);
    });

    private void ApplyPlan(DailyPlan plan, IReadOnlyList<DailyPlanItem> items)
    {
        PlanSummary = plan.Summary;
        Replace(PlanItems, items);
        HasPlan = items.Count > 0;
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
