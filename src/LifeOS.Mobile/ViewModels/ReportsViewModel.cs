using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Services;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;
using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.ViewModels;

public sealed partial class ReportsViewModel(
    WeeklyReviewService weekly,
    PerformanceScoreService performance,
    ReportingInsightsService reporting,
    LifeWheelService wheel,
    LocalizationService text) : BaseViewModel
{
    [ObservableProperty] private int _selectedPeriodIndex;
    [ObservableProperty] private string _periodRange = string.Empty;
    [ObservableProperty] private string _completedTasks = "0";
    [ObservableProperty] private string _missedActivities = "0";
    [ObservableProperty] private string _habitConsistency = "--";
    [ObservableProperty] private string _goalProgressSummary = string.Empty;
    [ObservableProperty] private string _observations = string.Empty;
    [ObservableProperty] private string _recommendations = string.Empty;
    [ObservableProperty] private string _dailySuggestions = string.Empty;
    [ObservableProperty] private string _reviewSource = string.Empty;
    [ObservableProperty] private string _performanceScore = "--";
    [ObservableProperty] private string _taskReliability = "--";
    [ObservableProperty] private string _habitScore = "--";
    [ObservableProperty] private string _goalMomentum = "--";
    [ObservableProperty] private string _planningRealism = "--";
    [ObservableProperty] private string _reflectionRecovery = "--";
    [ObservableProperty] private string _scoreConfidence = string.Empty;
    [ObservableProperty] private string _scoreEvidence = string.Empty;
    [ObservableProperty] private bool _hasOfficialScore;
    [ObservableProperty] private string _lifeWheelLevel = "--";
    [ObservableProperty] private string _lifeWheelBalance = "--";
    [ObservableProperty] private string _lifeWheelAttention = "--";
    [ObservableProperty] private bool _hasLifeWheel;
    [ObservableProperty] private string _readinessMessage = string.Empty;
    [ObservableProperty] private string _generationStatus = string.Empty;
    [ObservableProperty] private bool _showWeeklyGenerate;
    [ObservableProperty] private bool _showDailySuggestions;

    public ReportPeriod SelectedPeriod => (ReportPeriod)Math.Clamp(SelectedPeriodIndex, 0, 2);

    partial void OnSelectedPeriodIndexChanged(int value)
    {
        OnPropertyChanged(nameof(SelectedPeriod));
        _ = LoadPeriodCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () =>
    {
        ApplyPerformance(await performance.CalculateAsync());
        ApplyWheel(await wheel.GetLatestAsync());
        await LoadPeriodCoreAsync();
    });

    [RelayCommand]
    private Task LoadPeriodAsync() => RunAsync(LoadPeriodCoreAsync);

    [RelayCommand]
    private Task GenerateReviewAsync() => RunAsync(async () =>
    {
        if (SelectedPeriod != ReportPeriod.Weekly)
        {
            await LoadPeriodCoreAsync();
            return;
        }

        GenerationStatus = text["GeneratingReview"];
        var review = await weekly.GenerateAsync(text.Language);
        ApplyReview(review);
        ApplyPerformance(await performance.CalculateAsync());
        GenerationStatus = text["ReviewGenerated"];
    });

    private async Task LoadPeriodCoreAsync()
    {
        var snapshot = await reporting.BuildAsync(SelectedPeriod, text.Language);
        ApplyPeriod(snapshot);
        ShowWeeklyGenerate = SelectedPeriod == ReportPeriod.Weekly;
        ShowDailySuggestions = SelectedPeriod == ReportPeriod.Daily;
        GenerationStatus = string.Empty;

        if (SelectedPeriod == ReportPeriod.Weekly)
        {
            var latest = await weekly.GetLatestAsync();
            if (latest is not null)
            {
                ApplyReview(latest);
            }
            else
            {
                ReviewSource = text["GeneratedLocally"];
            }
        }
        else
        {
            ReviewSource = text["GeneratedLocally"];
        }
    }

    private void ApplyPeriod(PeriodReportSnapshot snapshot)
    {
        PeriodRange = string.Format(
            text["ReportRangeFormat"],
            snapshot.StartDate.ToString("yyyy/MM/dd"),
            snapshot.EndDate.ToString("yyyy/MM/dd"));
        CompletedTasks = snapshot.CompletedTaskCount.ToString();
        MissedActivities = snapshot.OverdueTaskCount.ToString();
        HabitConsistency = snapshot.HabitSuccessPercent.HasValue
            ? $"{snapshot.HabitSuccessPercent:0.#}%"
            : "--";
        GoalProgressSummary = snapshot.GoalProgressSummary;
        Observations = snapshot.Observation;
        DailySuggestions = snapshot.Period == ReportPeriod.Daily
            ? string.Join(Environment.NewLine, snapshot.Suggestions.Select((x, i) => $"{i + 1}. {x}"))
            : string.Empty;
        Recommendations = DailySuggestions;
    }

    private void ApplyReview(WeeklyReview review)
    {
        CompletedTasks = review.CompletedTaskCount.ToString();
        MissedActivities = review.MissedActivityCount.ToString();
        HabitConsistency = $"{review.HabitConsistency:0.#}%";
        GoalProgressSummary = review.GoalProgressSummary;
        Observations = review.Observations;
        Recommendations = review.Recommendations;
        ReviewSource = review.GenerationSource == PlanGenerationSource.ArtificialIntelligence
            ? text["GeneratedBy"] + ": " + (string.IsNullOrWhiteSpace(review.ProviderName) ? "AI" : review.ProviderName)
            : text["GeneratedLocally"];
    }

    private void ApplyPerformance(PerformanceSnapshot snapshot)
    {
        HasOfficialScore = snapshot.Confidence != LifeOS.Domain.Enums.ScoreConfidence.Insufficient;
        PerformanceScore = HasOfficialScore ? $"{snapshot.OverallScore:0.#}" : "--";
        TaskReliability = $"{snapshot.TaskReliability:0.#}";
        HabitScore = $"{snapshot.HabitConsistency:0.#}";
        GoalMomentum = $"{snapshot.GoalMomentum:0.#}";
        PlanningRealism = $"{snapshot.PlanningRealism:0.#}";
        ReflectionRecovery = $"{snapshot.ReflectionRecovery:0.#}";
        ScoreConfidence = snapshot.Confidence switch
        {
            LifeOS.Domain.Enums.ScoreConfidence.High => text["ConfidenceHigh"],
            LifeOS.Domain.Enums.ScoreConfidence.Medium => text["ConfidenceMedium"],
            LifeOS.Domain.Enums.ScoreConfidence.Low => text["ConfidenceLow"],
            _ => text["ConfidenceInsufficient"]
        };
        ScoreEvidence = string.Format(text["ScoreEvidenceFormat"], snapshot.ActiveDays, snapshot.EvidenceCount);
        ReadinessMessage = HasOfficialScore
            ? text["PerformanceScoreReady"]
            : text["PerformanceBaselineBuilding"];
    }

    private void ApplyWheel(LifeWheelSummary summary)
    {
        HasLifeWheel = summary.Assessments.Count > 0;
        LifeWheelLevel = HasLifeWheel ? $"{summary.OverallLevel:0.#}" : "--";
        LifeWheelBalance = HasLifeWheel ? $"{summary.BalanceScore:0.#}" : "--";
        LifeWheelAttention = summary.AttentionDomain.HasValue
            ? LifeAreaCatalog.Title(text, summary.AttentionDomain.Value)
            : text["NoAssessmentYet"];
    }
}
