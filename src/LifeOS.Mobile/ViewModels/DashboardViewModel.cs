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
    PerformanceScoreService performance,
    LifeWheelService wheel,
    DailyLifecycleService lifecycle,
    IClock clock,
    LocalizationService text,
    IAiRuntimeStatus aiStatus,
    IAiProviderStore providerStore,
    LifeContextService lifeContext,
    IPlanningSettings planningSettings) : BaseViewModel
{
    public ObservableCollection<DailyPlanItem> PlanItems { get; } = new();
    public ObservableCollection<HabitDayStatus> TodayHabits { get; } = new();
    public ObservableCollection<GoalWithProgress> ActiveGoals { get; } = new();

    [ObservableProperty] private string _planSummary = string.Empty;
    [ObservableProperty] private string _planSource = string.Empty;
    [ObservableProperty] private string _balanceScore = "--";
    [ObservableProperty] private string _balanceMessage = string.Empty;
    [ObservableProperty] private string _performanceScore = "--";
    [ObservableProperty] private string _performanceMessage = string.Empty;
    [ObservableProperty] private string _wheelLevel = "--";
    [ObservableProperty] private string _wheelAttention = "--";
    [ObservableProperty] private string _welcomeMessage = string.Empty;
    [ObservableProperty] private string _aiStatusText = string.Empty;
    [ObservableProperty] private string _capacityText = string.Empty;
    [ObservableProperty] private string _morningFocus = string.Empty;
    [ObservableProperty] private int _selectedEnergyIndex = 1;
    [ObservableProperty] private string _eveningReflection = string.Empty;
    [ObservableProperty] private string _morningStatus = string.Empty;
    [ObservableProperty] private string _eveningStatus = string.Empty;
    [ObservableProperty] private bool _showMorningCheckIn;
    [ObservableProperty] private bool _showEveningCheckIn;
    [ObservableProperty] private bool _isAiConnected;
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
        CanGeneratePlan = openTasks.Count > 0 || TodayHabits.Count > 0 || ActiveGoals.Count > 0;
        IsEmpty = openTasks.Count == 0 && TodayHabits.Count == 0 && ActiveGoals.Count == 0;
        WelcomeMessage = lifeContext.BuildWelcomeMessage(text.IsPersian);
        CapacityText = planningSettings.UseDailyCapacityLimit
            ? (text.IsPersian
                ? $"سقف اختیاری برنامه امروز: {planningSettings.DailyAvailableMinutes} دقیقه"
                : $"Optional daily plan cap: {planningSettings.DailyAvailableMinutes} minutes")
            : (text.IsPersian
                ? "برای برنامه امروز سقف زمانی ثابتی فعال نیست."
                : "No fixed time cap is enabled for today's plan.");

        var contextSnapshot = lifeContext.GetSnapshot();
        var checkIn = await lifecycle.GetTodayAsync();
        MorningFocus = checkIn.MorningFocus;
        SelectedEnergyIndex = (int)checkIn.MorningEnergy;
        EveningReflection = checkIn.EveningReflection;
        MorningStatus = checkIn.HasMorningCheckIn ? text["MorningSaved"] : string.Empty;
        EveningStatus = checkIn.HasEveningCheckIn ? text["EveningSaved"] : string.Empty;
        ShowMorningCheckIn = contextSnapshot.LocalNow.Hour < 18 || checkIn.HasMorningCheckIn;
        ShowEveningCheckIn = contextSnapshot.LocalNow.Hour >= 17 || checkIn.HasEveningCheckIn;

        var provider = await providerStore.LoadAsync();
        var runtime = aiStatus.Current;
        IsAiConnected = runtime.IsAiConnected;
        AiStatusText = runtime.IsAiConnected
            ? $"{text["AiConnected"]}: {runtime.ProviderName} / {runtime.Model}"
            : provider.Kind == AiProviderKind.Local || !provider.IsConfigured
                ? text["LocalFallback"]
                : $"{provider.DisplayName} configured • {text["LocalFallback"]} until tested";

        var saved = await plans.GetByDateAsync(clock.LocalToday, CancellationToken.None);
        if (saved is null)
        {
            PlanItems.Clear();
            HasPlan = false;
            PlanSummary = text["PlanNotGenerated"];
            PlanSource = string.Empty;
        }
        else
        {
            ApplyPlan(saved.Value.Plan, saved.Value.Items);
        }

        var performanceSnapshot = await performance.CalculateAsync();
        if (performanceSnapshot.Confidence == ScoreConfidence.Insufficient)
        {
            PerformanceScore = "--";
            PerformanceMessage = text["PerformanceBaselineBuilding"];
        }
        else
        {
            PerformanceScore = performanceSnapshot.OverallScore.ToString("0.#");
            PerformanceMessage = text["PerformanceScoreReady"];
        }

        var wheelSummary = await wheel.GetLatestAsync();
        if (wheelSummary.Assessments.Count == 0)
        {
            BalanceScore = "--";
            WheelLevel = "--";
            WheelAttention = text["NoAssessmentYet"];
            BalanceMessage = text["LifeWheelFirstAssessmentHint"];
        }
        else
        {
            BalanceScore = wheelSummary.BalanceScore.ToString("0.#");
            WheelLevel = wheelSummary.OverallLevel.ToString("0.#");
            WheelAttention = wheelSummary.AttentionDomain.HasValue
                ? DomainTitle(wheelSummary.AttentionDomain.Value)
                : "--";
            BalanceMessage = string.Empty;
        }
    });

    [RelayCommand]
    private Task SaveMorningAsync() => RunAsync(async () =>
    {
        await lifecycle.SaveMorningAsync(
            MorningFocus,
            (DailyEnergyLevel)Math.Clamp(SelectedEnergyIndex, 0, 2));
        MorningStatus = text["MorningSaved"];
        lifeContext.MarkMeaningfulActivity();
    });

    [RelayCommand]
    private Task SaveEveningAsync() => RunAsync(async () =>
    {
        await lifecycle.SaveEveningAsync(EveningReflection);
        EveningStatus = text["EveningSaved"];
        lifeContext.MarkMeaningfulActivity();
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
        lifeContext.MarkMeaningfulActivity();
        var runtime = aiStatus.Current;
        IsAiConnected = runtime.IsAiConnected;
        AiStatusText = runtime.IsAiConnected
            ? $"{text["AiConnected"]}: {runtime.ProviderName} / {runtime.Model}"
            : text["LocalFallback"];
    });

    private void ApplyPlan(DailyPlan plan, IReadOnlyList<DailyPlanItem> items)
    {
        PlanSummary = plan.Summary;
        PlanSource = plan.GenerationSource == PlanGenerationSource.ArtificialIntelligence
            ? text["GeneratedBy"] + ": " + (string.IsNullOrWhiteSpace(plan.ProviderName) ? "AI" : plan.ProviderName)
            : text["GeneratedLocally"];
        Replace(PlanItems, items);
        HasPlan = items.Count > 0;
    }

    private string DomainTitle(LifeWheelDomain domain) => domain switch
    {
        LifeWheelDomain.HealthEnergy => text["WheelHealthEnergy"],
        LifeWheelDomain.MentalWellbeing => text["WheelMentalWellbeing"],
        LifeWheelDomain.Relationships => text["WheelRelationships"],
        LifeWheelDomain.Career => text["WheelCareer"],
        LifeWheelDomain.Finance => text["WheelFinance"],
        LifeWheelDomain.LearningGrowth => text["WheelLearningGrowth"],
        LifeWheelDomain.Recreation => text["WheelRecreation"],
        _ => text["WheelMeaningContribution"]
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
