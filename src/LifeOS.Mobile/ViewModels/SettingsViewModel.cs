using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Services;
using LifeOS.Domain.Enums;
using LifeOS.Mobile.Services;
using MauiApplication = Microsoft.Maui.Controls.Application;

namespace LifeOS.Mobile.ViewModels;

public sealed record TimeZoneChoice(string Id, string DisplayName);

public sealed partial class SettingsViewModel : BaseViewModel
{
    private readonly PreferencesSettings _settings;
    private readonly LocalizationService _text;
    private readonly ThemeService _theme;
    private readonly IDiagnosticLogger _diagnostics;
    private readonly UserProfileService _profiles;
    private readonly ReminderService _reminders;

    public SettingsViewModel(
        PreferencesSettings settings,
        LocalizationService text,
        ThemeService theme,
        IDiagnosticLogger diagnostics,
        UserProfileService profiles,
        ReminderService reminders)
    {
        _reminders = reminders;
        _taskRemindersEnabled = settings.TaskRemindersEnabled;
        _settings = settings;
        _text = text;
        _theme = theme;
        _diagnostics = diagnostics;
        _profiles = profiles;
        _usePersian = text.IsPersian;
        _darkTheme = theme.IsDark;
        _aiConsent = settings.AiProcessingAllowed;
        _dailyAvailableMinutes = settings.DailyAvailableMinutes;
        _useDailyCapacityLimit = settings.UseDailyCapacityLimit;
        _useDeviceTimeZone = settings.UseDeviceTimeZone;
        _diagnosticLoggingEnabled = diagnostics.IsEnabled;
        _growthHapticsEnabled = settings.GrowthHapticsEnabled;
        _growthSoundEnabled = settings.GrowthSoundEnabled;

        var zones = TimeZoneInfo.GetSystemTimeZones()
            .OrderBy(x => x.BaseUtcOffset)
            .ThenBy(x => x.DisplayName)
            .Select(x => new TimeZoneChoice(x.Id, $"{x.DisplayName} ({x.Id})"));
        foreach (var zone in zones)
        {
            TimeZones.Add(zone);
        }

        _selectedTimeZone = TimeZones.FirstOrDefault(x => x.Id == settings.TimeZoneId)
            ?? TimeZones.FirstOrDefault(x => x.Id == TimeZoneInfo.Local.Id)
            ?? TimeZones.FirstOrDefault();
    }

    public ObservableCollection<TimeZoneChoice> TimeZones { get; } = new();

    [ObservableProperty] private bool _usePersian;
    [ObservableProperty] private bool _darkTheme;
    [ObservableProperty] private bool _aiConsent;
    [ObservableProperty] private int _dailyAvailableMinutes;
    [ObservableProperty] private bool _useDailyCapacityLimit;
    [ObservableProperty] private bool _useDeviceTimeZone;
    [ObservableProperty] private TimeZoneChoice? _selectedTimeZone;
    [ObservableProperty] private bool _diagnosticLoggingEnabled;
    [ObservableProperty] private bool _growthHapticsEnabled;
    [ObservableProperty] private bool _growthSoundEnabled;
    [ObservableProperty] private bool _taskRemindersEnabled;
    [ObservableProperty] private string _displayName = string.Empty;
    [ObservableProperty] private string _accountTypeLabel = string.Empty;
    [ObservableProperty] private string _profileStatus = string.Empty;

    partial void OnDarkThemeChanged(bool value) => _theme.Apply(value);
    partial void OnAiConsentChanged(bool value) => _settings.AiProcessingAllowed = value;
    partial void OnDailyAvailableMinutesChanged(int value) =>
        _settings.DailyAvailableMinutes = Math.Clamp(value, 15, 720);
    partial void OnUseDailyCapacityLimitChanged(bool value) =>
        _settings.UseDailyCapacityLimit = value;
    partial void OnUseDeviceTimeZoneChanged(bool value) => _settings.UseDeviceTimeZone = value;
    partial void OnDiagnosticLoggingEnabledChanged(bool value) => _diagnostics.IsEnabled = value;
    partial void OnGrowthHapticsEnabledChanged(bool value) => _settings.GrowthHapticsEnabled = value;
    partial void OnGrowthSoundEnabledChanged(bool value) => _settings.GrowthSoundEnabled = value;
    partial void OnTaskRemindersEnabledChanged(bool value)
    {
        _settings.TaskRemindersEnabled = value;
        _ = _reminders.SyncAsync();
    }
    partial void OnSelectedTimeZoneChanged(TimeZoneChoice? value)
    {
        if (value is not null)
        {
            _settings.TimeZoneId = value.Id;
        }
    }


    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () =>
    {
        var profile = await _profiles.GetAsync();
        DisplayName = profile?.DisplayName ?? string.Empty;
        AccountTypeLabel = _text["PersonalAccount"];
        ProfileStatus = string.Empty;
    });

    [RelayCommand]
    private Task SaveProfileAsync() => RunAsync(async () =>
    {
        await _profiles.SaveAsync(
            DisplayName,
            LocalAccountType.Personal,
            _settings.OnboardingCompleted);
        AccountTypeLabel = _text["PersonalAccount"];
        ProfileStatus = _text["ProfileSaved"];
    });

    [RelayCommand]
    private void ApplyLanguage()
    {
        _text.SetLanguage(UsePersian ? "fa" : "en");
        if (MauiApplication.Current is App app)
        {
            app.ReloadShell();
        }
    }
}
