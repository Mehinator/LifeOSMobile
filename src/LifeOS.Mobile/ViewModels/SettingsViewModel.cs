using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Mobile.Services;
using MauiApplication = Microsoft.Maui.Controls.Application;

namespace LifeOS.Mobile.ViewModels;

public sealed partial class SettingsViewModel : BaseViewModel
{
    private readonly PreferencesSettings _settings;private readonly LocalizationService _text;private readonly ThemeService _theme;
    public SettingsViewModel(PreferencesSettings settings,LocalizationService text,ThemeService theme)
    {
        _settings=settings;_text=text;_theme=theme;_usePersian=text.IsPersian;_darkTheme=theme.IsDark;_aiConsent=settings.AiProcessingAllowed;
    }
    [ObservableProperty] private bool _usePersian;
    [ObservableProperty] private bool _darkTheme;
    [ObservableProperty] private bool _aiConsent;
    partial void OnDarkThemeChanged(bool value)=>_theme.Apply(value);
    partial void OnAiConsentChanged(bool value)=>_settings.AiProcessingAllowed=value;
    [RelayCommand] private void ApplyLanguage(){_text.SetLanguage(UsePersian?"fa":"en");if (MauiApplication.Current is App app)app.ReloadShell();}
}
