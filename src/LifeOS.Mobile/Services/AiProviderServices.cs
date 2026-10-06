using System.Text.Json;
using Microsoft.Maui.Storage;

namespace LifeOS.Mobile.Services;

public static class ZistaraEndpoints
{
    // Worker deployed from server/ai-proxy (see its README).
    public const string FreeAiBaseUrl = "https://zistara-ai.ybjsghsjhsj.workers.dev/v1";
    public const string FreeAiModel = "zistara-free";

    public static bool FreeAiIsConfigured => !FreeAiBaseUrl.Contains("REPLACE-ME", StringComparison.Ordinal);

    // Anonymous per-install id used only for the free AI's daily limit.
    public static string InstallId
    {
        get
        {
            const string key = "zistara.install-id";
            var id = Preferences.Default.Get(key, string.Empty);
            if (id.Length == 0)
            {
                id = Guid.NewGuid().ToString("N");
                Preferences.Default.Set(key, id);
            }
            return id;
        }
    }
}

public enum AiAccessMode
{
    ZistaraFree = 0,
    PersonalApi = 1,
    ZistaraPro = 2
}

public enum AiProviderKind
{
    Local = 0,
    Gemini = 1,
    OpenAI = 2,
    OpenRouter = 3,
    Cloudflare = 4,
    Ollama = 5,
    CustomOpenAiCompatible = 6,
    ZistaraFree = 7
}

public sealed record AiProviderConfiguration(
    AiProviderKind Kind,
    string DisplayName,
    string BaseUrl,
    string Model,
    string ApiKey,
    bool IsEnabled)
{
    public bool HasRequiredSecret =>
        Kind is AiProviderKind.Local or AiProviderKind.Ollama or AiProviderKind.ZistaraFree ||
        !string.IsNullOrWhiteSpace(ApiKey);

    public bool IsConfigured =>
        IsEnabled &&
        !string.IsNullOrWhiteSpace(Model) &&
        (Kind is AiProviderKind.Gemini or AiProviderKind.ZistaraFree || !string.IsNullOrWhiteSpace(BaseUrl)) &&
        HasRequiredSecret &&
        (Kind != AiProviderKind.ZistaraFree || ZistaraEndpoints.FreeAiIsConfigured);
}

public sealed record AiConnectionTestResult(
    bool Success,
    string Message,
    string ProviderName,
    string Model,
    string FailureCode = "");

public sealed record AiRuntimeSnapshot(
    string ProviderName,
    string Model,
    bool IsAiConnected,
    bool IsLocalFallback,
    string LastError,
    DateTimeOffset CheckedAtUtc);

public interface IAiProviderStore
{
    Task<AiProviderConfiguration> LoadAsync(
        AiProviderKind? kind = null,
        CancellationToken ct = default);

    Task SaveAsync(
        AiProviderConfiguration configuration,
        CancellationToken ct = default);

    Task RemoveSecretAsync(
        AiProviderKind kind,
        CancellationToken ct = default);
}

public interface IAiRuntimeStatus
{
    AiRuntimeSnapshot Current { get; }
    event EventHandler? Changed;
}

public sealed class AiProviderStore(IDiagnosticLogger diagnostics) : IAiProviderStore
{
    private const string SelectedProviderKey = "ai.provider.selected.v2";
    private const string LegacyMetadataKey = "ai.provider.metadata.v1";
    private const string LegacySecretKey = "zistara.ai.provider.secret";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<AiProviderConfiguration> LoadAsync(
        AiProviderKind? kind = null,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var selectedKind = kind ?? ReadSelectedKind();
        var metadata = ReadMetadata(selectedKind);
        var secret = await ReadSecretAsync(selectedKind, ct);

        await diagnostics.LogAsync(
            DiagnosticLevel.Trace,
            "SecureStorage",
            "ProviderConfigurationLoaded",
            properties: new Dictionary<string, object?>
            {
                ["provider"] = selectedKind,
                ["secretFound"] = !string.IsNullOrWhiteSpace(secret),
                ["enabled"] = metadata.IsEnabled
            },
            ct: ct);

        return metadata with { ApiKey = secret };
    }

    public async Task SaveAsync(
        AiProviderConfiguration configuration,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var normalized = Normalize(configuration);
        Preferences.Default.Set(SelectedProviderKey, (int)normalized.Kind);
        Preferences.Default.Set(
            MetadataKey(normalized.Kind),
            JsonSerializer.Serialize(
                new AiProviderMetadata(
                    normalized.Kind,
                    normalized.DisplayName,
                    normalized.BaseUrl,
                    normalized.Model,
                    normalized.IsEnabled),
                JsonOptions));

        var secretUpdated = false;
        if (!string.IsNullOrWhiteSpace(normalized.ApiKey))
        {
            await SecureStorage.Default.SetAsync(SecretKey(normalized.Kind), normalized.ApiKey.Trim());
            secretUpdated = true;
        }

        await diagnostics.LogAsync(
            DiagnosticLevel.Information,
            "SecureStorage",
            "ProviderConfigurationSaved",
            properties: new Dictionary<string, object?>
            {
                ["provider"] = normalized.Kind,
                ["secretUpdated"] = secretUpdated,
                ["enabled"] = normalized.IsEnabled,
                ["model"] = normalized.Model
            },
            ct: ct);
    }

    public async Task RemoveSecretAsync(
        AiProviderKind kind,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var key = SecretKey(kind);
        var removeResult = SecureStorage.Default.Remove(key);

        // Also remove the v0.3 shared key when it belongs to the selected provider.
        var legacy = ReadLegacyMetadata();
        if (legacy?.Kind == kind)
        {
            SecureStorage.Default.Remove(LegacySecretKey);
        }

        var remaining = await SecureStorage.Default.GetAsync(key);
        if (!string.IsNullOrWhiteSpace(remaining))
        {
            await diagnostics.LogAsync(
                DiagnosticLevel.Error,
                "SecureStorage",
                "ProviderSecretRemoveFailed",
                properties: new Dictionary<string, object?>
                {
                    ["provider"] = kind,
                    ["removeReturned"] = removeResult,
                    ["secretStillPresent"] = true
                },
                ct: ct);
            throw new InvalidOperationException("The API key is still present in secure storage.");
        }

        await diagnostics.LogAsync(
            DiagnosticLevel.Information,
            "SecureStorage",
            "ProviderSecretRemoved",
            properties: new Dictionary<string, object?>
            {
                ["provider"] = kind,
                ["removeReturned"] = removeResult,
                ["secretStillPresent"] = false
            },
            ct: ct);
    }

    public static AiProviderConfiguration Default(AiProviderKind kind) => kind switch
    {
        AiProviderKind.ZistaraFree => new(
            kind,
            "Zistara Free AI",
            ZistaraEndpoints.FreeAiBaseUrl,
            ZistaraEndpoints.FreeAiModel,
            string.Empty,
            true),
        AiProviderKind.Gemini => new(
            kind,
            "Gemini",
            "https://generativelanguage.googleapis.com/v1beta",
            "gemini-3.6-flash",
            string.Empty,
            true),
        AiProviderKind.OpenAI => new(
            kind,
            "OpenAI",
            "https://api.openai.com/v1",
            string.Empty,
            string.Empty,
            true),
        AiProviderKind.OpenRouter => new(
            kind,
            "OpenRouter",
            "https://openrouter.ai/api/v1",
            string.Empty,
            string.Empty,
            true),
        AiProviderKind.Cloudflare => new(
            kind,
            "Cloudflare Workers AI",
            string.Empty,
            "@cf/meta/llama-3.1-8b-instruct",
            string.Empty,
            true),
        AiProviderKind.Ollama => new(
            kind,
            "Ollama",
            "http://localhost:11434/v1",
            "llama3.2",
            string.Empty,
            true),
        AiProviderKind.CustomOpenAiCompatible => new(
            kind,
            "Custom OpenAI-compatible",
            string.Empty,
            string.Empty,
            string.Empty,
            true),
        _ => new(
            AiProviderKind.Local,
            "Local rules",
            string.Empty,
            "local",
            string.Empty,
            true)
    };

    private AiProviderKind ReadSelectedKind()
    {
        if (Preferences.Default.ContainsKey(SelectedProviderKey))
        {
            return (AiProviderKind)Math.Clamp(
                Preferences.Default.Get(SelectedProviderKey, (int)AiProviderKind.ZistaraFree),
                0,
                7);
        }

        return ReadLegacyMetadata()?.Kind ?? AiProviderKind.ZistaraFree;
    }

    private AiProviderConfiguration ReadMetadata(AiProviderKind kind)
    {
        // The built-in free provider is owned by the app, so stale endpoints/models saved by
        // earlier versions (Puter, OpenCode) never override the current one. Enabled state is kept.
        if (kind == AiProviderKind.ZistaraFree)
        {
            var saved = TryReadMetadata(Preferences.Default.Get(MetadataKey(kind), string.Empty));
            return Default(kind) with { IsEnabled = saved?.IsEnabled ?? true };
        }

        var json = Preferences.Default.Get(MetadataKey(kind), string.Empty);
        if (TryReadMetadata(json) is { } metadata)
        {
            return ToConfiguration(metadata);
        }

        var legacy = ReadLegacyMetadata();
        if (legacy?.Kind == kind)
        {
            var migrated = ToConfiguration(legacy);
            Preferences.Default.Set(
                MetadataKey(kind),
                JsonSerializer.Serialize(
                    new AiProviderMetadata(
                        migrated.Kind,
                        migrated.DisplayName,
                        migrated.BaseUrl,
                        migrated.Model,
                        migrated.IsEnabled),
                    JsonOptions));
            Preferences.Default.Set(SelectedProviderKey, (int)kind);
            return migrated;
        }

        return Default(kind);
    }

    private async Task<string> ReadSecretAsync(AiProviderKind kind, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        try
        {
            var secret = await SecureStorage.Default.GetAsync(SecretKey(kind));
            if (!string.IsNullOrWhiteSpace(secret))
            {
                return secret;
            }

            var legacy = ReadLegacyMetadata();
            if (legacy?.Kind != kind)
            {
                return string.Empty;
            }

            var legacySecret = await SecureStorage.Default.GetAsync(LegacySecretKey);
            if (string.IsNullOrWhiteSpace(legacySecret))
            {
                return string.Empty;
            }

            await SecureStorage.Default.SetAsync(SecretKey(kind), legacySecret);
            SecureStorage.Default.Remove(LegacySecretKey);
            return legacySecret;
        }
        catch (Exception ex)
        {
            await diagnostics.LogAsync(
                DiagnosticLevel.Error,
                "SecureStorage",
                "ProviderSecretReadFailed",
                properties: new Dictionary<string, object?> { ["provider"] = kind },
                exception: ex,
                ct: ct);
            return string.Empty;
        }
    }

    private static string MetadataKey(AiProviderKind kind) =>
        $"ai.provider.metadata.v2.{kind.ToString().ToLowerInvariant()}";

    private static string SecretKey(AiProviderKind kind) =>
        $"zistara.ai.secret.{kind.ToString().ToLowerInvariant()}";

    private static AiProviderMetadata? ReadLegacyMetadata() =>
        TryReadMetadata(Preferences.Default.Get(LegacyMetadataKey, string.Empty));

    private static AiProviderMetadata? TryReadMetadata(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<AiProviderMetadata>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static AiProviderConfiguration ToConfiguration(AiProviderMetadata metadata) =>
        new(
            metadata.Kind,
            metadata.DisplayName,
            metadata.BaseUrl,
            metadata.Model,
            string.Empty,
            metadata.IsEnabled);

    private static AiProviderConfiguration Normalize(AiProviderConfiguration configuration)
    {
        var defaults = Default(configuration.Kind);
        return configuration with
        {
            DisplayName = string.IsNullOrWhiteSpace(configuration.DisplayName)
                ? defaults.DisplayName
                : configuration.DisplayName.Trim(),
            BaseUrl = string.IsNullOrWhiteSpace(configuration.BaseUrl)
                ? defaults.BaseUrl
                : configuration.BaseUrl.Trim().TrimEnd('/'),
            Model = string.IsNullOrWhiteSpace(configuration.Model)
                ? defaults.Model
                : configuration.Model.Trim(),
            ApiKey = configuration.ApiKey?.Trim() ?? string.Empty
        };
    }

    private sealed record AiProviderMetadata(
        AiProviderKind Kind,
        string DisplayName,
        string BaseUrl,
        string Model,
        bool IsEnabled);
}
