using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Services;
using LifeOS.Domain.Enums;
using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.ViewModels;

public sealed class LifeWheelDomainInput : INotifyPropertyChanged
{
    private int _satisfaction;
    private int _importance;
    private int _target;
    private bool _isFocus;

    public LifeWheelDomainInput(LifeWheelDomain domain, string title, int satisfaction, int importance, int target, bool isFocus)
    {
        Domain = domain;
        Title = title;
        _satisfaction = Math.Clamp(satisfaction, 0, 10);
        _importance = Math.Clamp(importance, 0, 10);
        _target = Math.Clamp(Math.Max(target, _satisfaction), 0, 10);
        _isFocus = isFocus;
    }

    public LifeWheelDomain Domain { get; }
    public string Title { get; }
    public int Satisfaction
    {
        get => _satisfaction;
        set
        {
            var normalized = Math.Clamp(value, 0, 10);
            if (!Set(ref _satisfaction, normalized))
            {
                return;
            }

            if (_target < normalized)
            {
                Set(ref _target, normalized, nameof(Target));
            }
        }
    }

    public int Importance { get => _importance; set => Set(ref _importance, Math.Clamp(value, 0, 10)); }
    public int Target { get => _target; set => Set(ref _target, Math.Clamp(Math.Max(value, Satisfaction), 0, 10)); }
    public bool IsFocus { get => _isFocus; set => Set(ref _isFocus, value); }

    public event PropertyChangedEventHandler? PropertyChanged;

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}

public sealed partial class LifeWheelViewModel(
    LifeWheelService wheel,
    UserProfileService profiles,
    PreferencesSettings settings,
    LocalizationService text) : BaseViewModel
{
    public ObservableCollection<LifeWheelDomainInput> Domains { get; } = new();

    [ObservableProperty] private string _displayName = string.Empty;
    [ObservableProperty] private string _overallLevel = "--";
    [ObservableProperty] private string _balanceScore = "--";
    [ObservableProperty] private string _attentionDomain = "--";
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _hasAssessment;

    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () =>
    {
        var profile = await profiles.GetAsync();
        DisplayName = profile?.DisplayName ?? string.Empty;
        var summary = await wheel.GetLatestAsync();
        var source = summary.Assessments.Count == 0
            ? LifeWheelService.Defaults().Select(x => new LifeWheelDomainInput(
                x.Domain, DomainTitle(x.Domain), x.Satisfaction, x.Importance, x.Target, x.IsFocus))
            : summary.Assessments.Select(x => new LifeWheelDomainInput(
                x.Domain, DomainTitle(x.Domain), x.Satisfaction, x.Importance, x.Target, x.IsFocus));
        Domains.Clear();
        foreach (var item in source.OrderBy(x => x.Domain))
        {
            Domains.Add(item);
        }
        ApplySummary(summary);
        StatusMessage = summary.Assessments.Count == 0 ? text["LifeWheelFirstAssessmentHint"] : string.Empty;
    });

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        var selectedFocus = Domains.Where(x => x.IsFocus).ToArray();
        if (selectedFocus.Length > 2)
        {
            throw new InvalidOperationException(text["LifeWheelFocusLimit"]);
        }

        if (selectedFocus.Length == 0)
        {
            foreach (var item in Domains
                         .OrderByDescending(x => Math.Max(0, x.Target - x.Satisfaction) * Math.Max(1, x.Importance))
                         .Take(2))
            {
                item.IsFocus = true;
            }
        }

        foreach (var item in Domains)
        {
            item.Target = Math.Max(item.Target, item.Satisfaction);
        }

        var summary = await wheel.SaveAsync(Domains.Select(x =>
            (x.Domain, x.Satisfaction, x.Importance, x.Target, x.IsFocus)).ToArray());
        await profiles.SaveAsync(DisplayName, LocalAccountType.Personal, true);
        settings.OnboardingCompleted = true;
        ApplySummary(summary);
        StatusMessage = text["LifeWheelSaved"];
    });

    private void ApplySummary(LifeWheelSummary summary)
    {
        HasAssessment = summary.Assessments.Count > 0;
        OverallLevel = summary.Assessments.Count == 0 ? "--" : $"{summary.OverallLevel:0.#}";
        BalanceScore = summary.Assessments.Count == 0 ? "--" : $"{summary.BalanceScore:0.#}";
        AttentionDomain = summary.AttentionDomain.HasValue ? DomainTitle(summary.AttentionDomain.Value) : "--";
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
