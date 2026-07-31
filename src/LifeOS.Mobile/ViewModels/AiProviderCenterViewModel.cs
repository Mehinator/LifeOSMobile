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
    [ObservableProperty] private string _connectionFailureCode = string.Empty;
    [ObservableProperty] private bool _connectionSucceeded;
    [ObservableProperty] private bool _requiresApiKey;
    [ObservableProperty] private bool _requiresBaseUrl;
    [ObservableProperty] private bool _hasStoredApiKey;
    [ObservableProperty] private string _apiKeyStatus = string.Empty;
    [ObservableProperty] private bool _canRemoveKey;

    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () =>
    {
        _loading = true;
        try
        {
            var configuration = await store.LoadAsync();
            SelectedProviderIndex = (int)configuration.Kind;
            Apply(configuration, resetConnectionState: true);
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
        var saved = await store.LoadAsync(configuration.Kind);
        ApplySecretState(saved);
        ApiKey = string.Empty;
        ConnectionStatus = text["AiSettingsSavedNotTested"];
        ConnectionFailureCode = string.Empty;
        ConnectionSucceeded = configuration.Kind == AiProviderKind.Local;
    });

    [RelayCommand]
    private Task TestAsync() => RunAsync(async () =>
    {
        var configuration = BuildConfiguration();
        await store.SaveAsync(configuration);
        var saved = await store.LoadAsync(configuration.Kind);
        ApplySecretState(saved);
        ApiKey = string.Empty;

        if (RequiresApiKey && !HasStoredApiKey)
        {
            ConnectionStatus = text["ApiKeyRequired"];
            ConnectionFailureCode = "MissingApiKey";
            ConnectionSucceeded = false;
            return;
        }

        var result = await aiClient.TestConfigurationAsync(saved);
        ConnectionStatus = result.Success
            ? $"{text["ConnectionSuccessful"]} — {result.ProviderName} / {result.Model}"
            : result.Message;
        ConnectionFailureCode = result.FailureCode;
        ConnectionSucceeded = result.Success;
    });

    [RelayCommand]
    private Task RemoveKeyAsync() => RunAsync(async () =>
    {
        var kind = CurrentKind();
        await store.RemoveSecretAsync(kind);
        var configuration = await store.LoadAsync(kind);
        ApplySecretState(configuration);
        ApiKey = string.Empty;

        if (HasStoredApiKey)
        {
            throw new InvalidOperationException(text["ApiKeyRemoveFailed"]);
        }

        ConnectionStatus = text["ApiKeyRemoved"];
        ConnectionFailureCode = string.Empty;
        ConnectionSucceeded = kind == AiProviderKind.Local;
    });

    partial void OnSelectedProviderIndexChanged(int value)
    {
        var kind = (AiProviderKind)Math.Clamp(value, 0, 6);
        UpdateVisibility(kind);
        if (_loading)
        {
            return;
        }

        _ = LoadProviderAsync(kind);
    }

    private async Task LoadProviderAsync(AiProviderKind kind)
    {
        await RunAsync(async () =>
        {
            _loading = true;
            try
            {
                var configuration = await store.LoadAsync(kind);
                Apply(configuration, resetConnectionState: true);
            }
            finally
            {
                _loading = false;
            }
        });
    }

    private void Apply(AiProviderConfiguration configuration, bool resetConnectionState)
    {
        DisplayName = configuration.DisplayName;
        BaseUrl = configuration.BaseUrl;
        Model = configuration.Model;
        ApiKey = string.Empty;
        IsEnabled = configuration.IsEnabled;
        UpdateVisibility(configuration.Kind);
        ApplySecretState(configuration);

        if (!resetConnectionState)
        {
            return;
        }

        ConnectionFailureCode = string.Empty;
        ConnectionStatus = configuration.Kind == AiProviderKind.Local
            ? text["LocalModeReady"]
            : HasStoredApiKey
                ? text["ApiKeyStoredNotTested"]
                : text["ApiKeyNotStored"];
        ConnectionSucceeded = configuration.Kind == AiProviderKind.Local;
    }

    private void ApplySecretState(AiProviderConfiguration configuration)
    {
        HasStoredApiKey = !string.IsNullOrWhiteSpace(configuration.ApiKey);
        ApiKeyStatus = !RequiresApiKey
            ? text["ApiKeyNotRequired"]
            : HasStoredApiKey
                ? text["ApiKeyStored"]
                : text["ApiKeyNotStored"];
        CanRemoveKey = RequiresApiKey && HasStoredApiKey;
    }

    private void UpdateVisibility(AiProviderKind kind)
    {
        RequiresApiKey = kind is not (AiProviderKind.Local or AiProviderKind.Ollama);
        RequiresBaseUrl = kind is not (AiProviderKind.Local or AiProviderKind.Gemini);
        CanRemoveKey = RequiresApiKey && HasStoredApiKey;
    }

    private AiProviderConfiguration BuildConfiguration() =>
        new(
            CurrentKind(),
            DisplayName,
            BaseUrl,
            Model,
            ApiKey,
            IsEnabled);

    private AiProviderKind CurrentKind() =>
        (AiProviderKind)Math.Clamp(SelectedProviderIndex, 0, 6);
}
