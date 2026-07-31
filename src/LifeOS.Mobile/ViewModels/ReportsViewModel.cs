using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Services;
using LifeOS.Domain.Entities;
using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.ViewModels;

public sealed partial class ReportsViewModel(WeeklyReviewService weekly,LifeBalanceService balance,LocalizationService text) : BaseViewModel
{
    [ObservableProperty] private string _completedTasks="0";
    [ObservableProperty] private string _missedActivities="0";
    [ObservableProperty] private string _habitConsistency="0%";
    [ObservableProperty] private string _goalProgressSummary=string.Empty;
    [ObservableProperty] private string _observations=string.Empty;
    [ObservableProperty] private string _recommendations=string.Empty;
    [ObservableProperty] private string _reviewSource=string.Empty;
    [ObservableProperty] private string _overallScore="--";
    [ObservableProperty] private string _careerScore="--";
    [ObservableProperty] private string _healthScore="--";
    [ObservableProperty] private string _learningScore="--";
    [ObservableProperty] private string _personalScore="--";

    [RelayCommand] public Task LoadAsync()=>RunAsync(async()=>
    {
        ApplyBalance(await balance.CalculateAsync());
        var latest=await weekly.GetLatestAsync();
        if(latest is not null)ApplyReview(latest);
    });
    [RelayCommand] private Task GenerateReviewAsync()=>RunAsync(async()=>ApplyReview(await weekly.GenerateAsync(text.Language)));
    private void ApplyReview(WeeklyReview r)
    {
        CompletedTasks=r.CompletedTaskCount.ToString();
        MissedActivities=r.MissedActivityCount.ToString();
        HabitConsistency=$"{r.HabitConsistency:0.#}%";
        GoalProgressSummary=r.GoalProgressSummary;
        Observations=r.Observations;
        Recommendations=r.Recommendations;
        ReviewSource=r.GenerationSource == LifeOS.Domain.Enums.PlanGenerationSource.ArtificialIntelligence
            ? text["GeneratedBy"] + ": " + (string.IsNullOrWhiteSpace(r.ProviderName) ? "AI" : r.ProviderName)
            : text["GeneratedLocally"];
    }
    private void ApplyBalance(LifeBalanceSnapshot x){OverallScore=F(x.OverallScore);CareerScore=F(x.CareerScore);HealthScore=F(x.HealthScore);LearningScore=F(x.LearningScore);PersonalScore=F(x.PersonalDevelopmentScore);}
    private static string F(decimal? value)=>value?.ToString("0.0")??"--";
}
