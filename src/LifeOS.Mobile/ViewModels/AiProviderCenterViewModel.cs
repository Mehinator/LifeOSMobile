using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Mobile.Services;
using Microsoft.Maui.ApplicationModel;

namespace LifeOS.Mobile.ViewModels;

public sealed partial class AiProviderCenterViewModel : BaseViewModel
{
    private static readonly AiProviderKind[] ProviderKinds =
    [
        AiProviderKind.ZistaraFree,
        AiProviderKind.Gemini,
        AiProviderKind.OpenAI,
        AiProviderKind.OpenRouter,
        AiProviderKind.Cloudflare,
        AiProviderKind.Ollama,
        AiProviderKind.CustomOpenAiCompatible,
        AiProviderKind.Local
    ];

    private readonly IAiProviderStore _store;
    private readonly DeviceAiClient _aiClient;
    private readonly LocalizationService _text;
    private readonly PuterAiBridgeService _freeAiBridge;
    private readonly FreeAiQuotaService _quota;
    private bool _loading;

    public AiProviderCenterViewModel(
        IAiProviderStore store,
        DeviceAiClient aiClient,
        LocalizationService text,
        PuterAiBridgeService freeAiBridge,
        FreeAiQuotaService quota)
    {
        _store = store;
        _aiClient = aiClient;
        _text = text;
        _freeAiBridge = freeAiBridge;
        _quota = quota;
        _freeAiBridge.Changed += OnFreeAiChanged;
    }

    public IReadOnlyList<string> ProviderNames { get; } =
    [
        "Zistara Free AI",
        "Gemini",
        "OpenAI",
        "OpenRouter",
        "Cloudflare Workers AI",
        "Ollama",
        "Custom OpenAI-compatible",
        "Local rules"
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
    [ObservableProperty] private bool _isFreeMode;
    [ObservableProperty] private bool _isPersonalMode;
    [ObservableProperty] private string _freeAiStatus = string.Empty;
    [ObservableProperty] private string _freeAiQuotaText = string.Empty;

    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () =>
    {
        _loading = true;
        try
        {
            var configuration = await _store.LoadAsync();
            SelectedProviderIndex = IndexOf(configuration.Kind);
            Apply(configuration, resetConnectionState: true);
            ApplyFreeAiState();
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
        await _store.SaveAsync(configuration);
        var saved = await _store.LoadAsync(configuration.Kind);
        ApplySecretState(saved);
        ApiKey = string.Empty;
        ConnectionStatus = configuration.Kind == AiProviderKind.ZistaraFree
            ? _text["FreeAiSelected"]
            : _text["AiSettingsSavedNotTested"];
        ConnectionFailureCode = string.Empty;
        ConnectionSucceeded = configuration.Kind == AiProviderKind.Local ||
            (configuration.Kind == AiProviderKind.ZistaraFree && _freeAiBridge.Current.IsAuthenticated);
        ApplyFreeAiState();
    });

    [RelayCommand]
    private Task TestAsync() => RunAsync(async () =>
    {
        var configuration = BuildConfiguration();
        await _store.SaveAsync(configuration);
        var saved = await _store.LoadAsync(configuration.Kind);
        ApplySecretState(saved);
        ApiKey = string.Empty;

        if (RequiresApiKey && !HasStoredApiKey)
        {
            ConnectionStatus = _text["ApiKeyRequired"];
            ConnectionFailureCode = "MissingApiKey";
            ConnectionSucceeded = false;
            return;
        }

        var result = await _aiClient.TestConfigurationAsync(saved);
        ConnectionStatus = result.Success
            ? $"{_text["ConnectionSuccessful"]} — {result.ProviderName} / {result.Model}"
            : result.Message;
        ConnectionFailureCode = result.FailureCode;
        ConnectionSucceeded = result.Success;
        ApplyFreeAiState();
    });

    [RelayCommand]
    private Task UseFreeAiAsync() => RunAsync(async () =>
    {
        var configuration = AiProviderStore.Default(AiProviderKind.ZistaraFree);
        await _store.SaveAsync(configuration);
        _loading = true;
        try
        {
            SelectedProviderIndex = IndexOf(AiProviderKind.ZistaraFree);
            Apply(configuration, resetConnectionState: true);
        }
        finally
        {
            _loading = false;
        }
        ApplyFreeAiState();
    });

    [RelayCommand]
    private Task RefreshFreeAiAsync() => RunAsync(async () =>
    {
        await _freeAiBridge.RefreshStatusAsync();
        ApplyFreeAiState();
    });

    [RelayCommand]
    private Task RemoveKeyAsync() => RunAsync(async () =>
    {
        var kind = CurrentKind();
        await _store.RemoveSecretAsync(kind);
        var configuration = await _store.LoadAsync(kind);
        ApplySecretState(configuration);
        ApiKey = string.Empty;

        if (HasStoredApiKey)
        {
            throw new InvalidOperationException(_text["ApiKeyRemoveFailed"]);
        }

        ConnectionStatus = _text["ApiKeyRemoved"];
        ConnectionFailureCode = string.Empty;
        ConnectionSucceeded = kind == AiProviderKind.Local;
    });

    partial void OnSelectedProviderIndexChanged(int value)
    {
        var kind = KindAt(value);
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
                var configuration = await _store.LoadAsync(kind);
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
        ConnectionStatus = configuration.Kind switch
        {
            AiProviderKind.ZistaraFree => _text["FreeAiSelected"],
            AiProviderKind.Local => _text["LocalModeReady"],
            _ when HasStoredApiKey => _text["ApiKeyStoredNotTested"],
            _ => _text["ApiKeyNotStored"]
        };
        ConnectionSucceeded = configuration.Kind == AiProviderKind.Local ||
            (configuration.Kind == AiProviderKind.ZistaraFree && _freeAiBridge.Current.IsAuthenticated);
        ApplyFreeAiState();
    }

    private void ApplySecretState(AiProviderConfiguration configuration)
    {
        HasStoredApiKey = !string.IsNullOrWhiteSpace(configuration.ApiKey);
        ApiKeyStatus = !RequiresApiKey
            ? _text["ApiKeyNotRequired"]
            : HasStoredApiKey
                ? _text["ApiKeyStored"]
                : _text["ApiKeyNotStored"];
        CanRemoveKey = RequiresApiKey && HasStoredApiKey;
    }

    private void UpdateVisibility(AiProviderKind kind)
    {
        IsFreeMode = kind == AiProviderKind.ZistaraFree;
        IsPersonalMode = kind is not (AiProviderKind.ZistaraFree or AiProviderKind.Local);
        RequiresApiKey = kind is not (AiProviderKind.Local or AiProviderKind.Ollama or AiProviderKind.ZistaraFree);
        RequiresBaseUrl = kind is not (AiProviderKind.Local or AiProviderKind.Gemini or AiProviderKind.ZistaraFree);
        CanRemoveKey = RequiresApiKey && HasStoredApiKey;
        ApplyFreeAiState();
    }

    private void ApplyFreeAiState()
    {
        var state = _freeAiBridge.Current;
        FreeAiStatus = state.IsAuthenticated
            ? _text["FreeAiActive"]
            : state.BrowserReady
                ? _text["FreeAiActivationReady"]
                : _text["FreeAiLoading"];
        FreeAiQuotaText = string.Format(
            _text["FreeAiQuotaFormat"],
            _quota.Remaining(FreeAiOperation.QuickCapture),
            _quota.Remaining(FreeAiOperation.TodayPriorities),
            _quota.Remaining(FreeAiOperation.AskZistara));
        if (IsFreeMode)
        {
            ConnectionSucceeded = state.IsAuthenticated;
            ConnectionStatus = state.IsAuthenticated
                ? _text["FreeAiActive"]
                : _text["FreeAiSelected"];
        }
    }

    private void OnFreeAiChanged(object? sender, EventArgs e) =>
        MainThread.BeginInvokeOnMainThread(ApplyFreeAiState);

    private AiProviderConfiguration BuildConfiguration() =>
        new(
            CurrentKind(),
            DisplayName,
            BaseUrl,
            Model,
            ApiKey,
            IsEnabled);

    private AiProviderKind CurrentKind() => KindAt(SelectedProviderIndex);

    private static AiProviderKind KindAt(int index) =>
        ProviderKinds[Math.Clamp(index, 0, ProviderKinds.Length - 1)];

    private static int IndexOf(AiProviderKind kind)
    {
        var index = Array.IndexOf(ProviderKinds, kind);
        return index < 0 ? 0 : index;
    }
}
