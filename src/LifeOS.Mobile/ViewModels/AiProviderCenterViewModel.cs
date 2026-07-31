using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.ViewModels;

public sealed partial class AiProviderCenterViewModel(
    IAiProviderStore store,
    DeviceAiClient aiClient,
    LocalizationService text) : BaseViewModel
{
    private bool _loading;

    public IReadOnlyList<string> ProviderNames { get; } =
    [
        "Local rules",
        "Gemini",
        "OpenAI",
        "OpenRouter",
        "Cloudflare Workers AI",
        "Ollama",
        "Custom OpenAI-compatible"
    ];

    [ObservableProperty] private int _selectedProviderIndex;
    [ObservableProperty] private string _displayName = string.Empty;
    [ObservableProperty] private string _baseUrl = string.Empty;
    [ObservableProperty] private string _model = string.Empty;
    [ObservableProperty] private string _apiKey = string.Empty;
    [ObservableProperty] private bool _isEnabled = true;
    [ObservableProperty] private string _connectionStatus = string.Empty;
    [ObservableProperty] private bool _connectionSucceeded;
    [ObservableProperty] private bool _requiresApiKey;
    [ObservableProperty] private bool _requiresBaseUrl;

    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () =>
    {
        _loading = true;
        try
        {
            var configuration = await store.LoadAsync();
            SelectedProviderIndex = (int)configuration.Kind;
            Apply(configuration);
        }
        finally
        {
            _loading = false;
        }
    });

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        var configuration = BuildConfiguration();
        await store.SaveAsync(configuration);
        ConnectionStatus = text["AiSettingsSaved"];
        ConnectionSucceeded = true;
    });

    [RelayCommand]
    private Task TestAsync() => RunAsync(async () =>
    {
        var configuration = BuildConfiguration();
        await store.SaveAsync(configuration);
        var result = await aiClient.TestConfigurationAsync(configuration);
        ConnectionStatus = result.Success
            ? $"{text["ConnectionSuccessful"]} — {result.ProviderName} / {result.Model}"
            : $"{text["ConnectionFailed"]}: {result.Message}";
        ConnectionSucceeded = result.Success;
    });

    [RelayCommand]
    private Task RemoveKeyAsync() => RunAsync(async () =>
    {
        await store.RemoveSecretAsync();
        ApiKey = string.Empty;
        ConnectionStatus = text["ApiKeyRemoved"];
        ConnectionSucceeded = false;
    });

    partial void OnSelectedProviderIndexChanged(int value)
    {
        if (_loading)
        {
            UpdateVisibility((AiProviderKind)Math.Clamp(value, 0, 6));
            return;
        }

        var defaults = AiProviderStore.Default((AiProviderKind)Math.Clamp(value, 0, 6));
        Apply(defaults);
    }

    private void Apply(AiProviderConfiguration configuration)
    {
        DisplayName = configuration.DisplayName;
        BaseUrl = configuration.BaseUrl;
        Model = configuration.Model;
        ApiKey = configuration.ApiKey;
        IsEnabled = configuration.IsEnabled;
        UpdateVisibility(configuration.Kind);
        ConnectionStatus = configuration.Kind == AiProviderKind.Local
            ? text["LocalModeReady"]
            : text["TestConnectionHint"];
        ConnectionSucceeded = configuration.Kind == AiProviderKind.Local;
    }

    private void UpdateVisibility(AiProviderKind kind)
    {
        RequiresApiKey = kind is not (AiProviderKind.Local or AiProviderKind.Ollama);
        RequiresBaseUrl = kind is not (AiProviderKind.Local or AiProviderKind.Gemini);
    }

    private AiProviderConfiguration BuildConfiguration()
    {
        var kind = (AiProviderKind)Math.Clamp(SelectedProviderIndex, 0, 6);
        return new AiProviderConfiguration(
            kind,
            DisplayName,
            BaseUrl,
            Model,
            ApiKey,
            IsEnabled);
    }
}
