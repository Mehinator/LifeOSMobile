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
    LifeWheelService wheel,
    LocalizationService text) : BaseViewModel
{
    [ObservableProperty] private string _completedTasks = "0";
    [ObservableProperty] private string _missedActivities = "0";
    [ObservableProperty] private string _habitConsistency = "0%";
    [ObservableProperty] private string _goalProgressSummary = string.Empty;
    [ObservableProperty] private string _observations = string.Empty;
    [ObservableProperty] private string _recommendations = string.Empty;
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

    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () =>
    {
        ApplyPerformance(await performance.CalculateAsync());
        ApplyWheel(await wheel.GetLatestAsync());

        var latest = await weekly.GetLatestAsync();
        if (latest is not null)
        {
            ApplyReview(latest);
        }
        else
        {
            GoalProgressSummary = text["NoReviewYet"];
            Observations = text["NoReviewYet"];
            Recommendations = text["ReportsUsageHint"];
        }
    });

    [RelayCommand]
    private Task GenerateReviewAsync() => RunAsync(async () =>
    {
        GenerationStatus = text["GeneratingReview"];
        var review = await weekly.GenerateAsync(text.Language);
        ApplyReview(review);
        ApplyPerformance(await performance.CalculateAsync());
        GenerationStatus = text["ReviewGenerated"];
    });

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
            ? DomainTitle(summary.AttentionDomain.Value)
            : text["NoAssessmentYet"];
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
}
