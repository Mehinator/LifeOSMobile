using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Mobile.Services;
using MauiApplication = Microsoft.Maui.Controls.Application;

namespace LifeOS.Mobile.ViewModels;

public sealed record TimeZoneChoice(string Id, string DisplayName);

public sealed partial class SettingsViewModel : BaseViewModel
{
    private readonly PreferencesSettings _settings;
    private readonly LocalizationService _text;
    private readonly ThemeService _theme;

    public SettingsViewModel(
        PreferencesSettings settings,
        LocalizationService text,
        ThemeService theme)
    {
        _settings = settings;
        _text = text;
        _theme = theme;
        _usePersian = text.IsPersian;
        _darkTheme = theme.IsDark;
        _aiConsent = settings.AiProcessingAllowed;
        _dailyAvailableMinutes = settings.DailyAvailableMinutes;
        _useDeviceTimeZone = settings.UseDeviceTimeZone;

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
    [ObservableProperty] private bool _useDeviceTimeZone;
    [ObservableProperty] private TimeZoneChoice? _selectedTimeZone;

    partial void OnDarkThemeChanged(bool value) => _theme.Apply(value);
    partial void OnAiConsentChanged(bool value) => _settings.AiProcessingAllowed = value;
    partial void OnDailyAvailableMinutesChanged(int value) =>
        _settings.DailyAvailableMinutes = Math.Clamp(value, 15, 720);
    partial void OnUseDeviceTimeZoneChanged(bool value) => _settings.UseDeviceTimeZone = value;
    partial void OnSelectedTimeZoneChanged(TimeZoneChoice? value)
    {
        if (value is not null)
        {
            _settings.TimeZoneId = value.Id;
        }
    }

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
