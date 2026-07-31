using System.Text.Json;
using Microsoft.Maui.Storage;

namespace LifeOS.Mobile.Services;

public enum AiProviderKind
{
    Local = 0,
    Gemini = 1,
    OpenAI = 2,
    OpenRouter = 3,
    Cloudflare = 4,
    Ollama = 5,
    CustomOpenAiCompatible = 6
}

public sealed record AiProviderConfiguration(
    AiProviderKind Kind,
    string DisplayName,
    string BaseUrl,
    string Model,
    string ApiKey,
    bool IsEnabled)
{
    public bool HasRequiredSecret => Kind is AiProviderKind.Local or AiProviderKind.Ollama || !string.IsNullOrWhiteSpace(ApiKey);
    public bool IsConfigured => IsEnabled && !string.IsNullOrWhiteSpace(Model) &&
        (Kind == AiProviderKind.Gemini || !string.IsNullOrWhiteSpace(BaseUrl)) && HasRequiredSecret;
}

public sealed record AiConnectionTestResult(bool Success, string Message, string ProviderName, string Model);

public sealed record AiRuntimeSnapshot(
    string ProviderName,
    string Model,
    bool IsAiConnected,
    bool IsLocalFallback,
    string LastError,
    DateTimeOffset CheckedAtUtc);

public interface IAiProviderStore
{
    Task<AiProviderConfiguration> LoadAsync(CancellationToken ct = default);
    Task SaveAsync(AiProviderConfiguration configuration, CancellationToken ct = default);
    Task RemoveSecretAsync(CancellationToken ct = default);
}

public interface IAiRuntimeStatus
{
    AiRuntimeSnapshot Current { get; }
    event EventHandler? Changed;
}

public sealed class AiProviderStore : IAiProviderStore
{
    private const string MetadataKey = "ai.provider.metadata.v1";
    private const string SecretKey = "zistara.ai.provider.secret";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<AiProviderConfiguration> LoadAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var metadataJson = Preferences.Default.Get(MetadataKey, string.Empty);
        AiProviderConfiguration metadata;
        try
        {
            metadata = string.IsNullOrWhiteSpace(metadataJson)
                ? Default(AiProviderKind.Local)
                : JsonSerializer.Deserialize<AiProviderMetadata>(metadataJson, JsonOptions) is { } saved
                    ? new AiProviderConfiguration(saved.Kind, saved.DisplayName, saved.BaseUrl, saved.Model, string.Empty, saved.IsEnabled)
                    : Default(AiProviderKind.Local);
        }
        catch (JsonException)
        {
            metadata = Default(AiProviderKind.Local);
        }

        string secret;
        try
        {
            secret = await SecureStorage.Default.GetAsync(SecretKey) ?? string.Empty;
        }
        catch (Exception)
        {
            secret = string.Empty;
        }

        return metadata with { ApiKey = secret };
    }

    public async Task SaveAsync(AiProviderConfiguration configuration, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var normalized = Normalize(configuration);
        var metadata = new AiProviderMetadata(
            normalized.Kind,
            normalized.DisplayName,
            normalized.BaseUrl,
            normalized.Model,
            normalized.IsEnabled);
        Preferences.Default.Set(MetadataKey, JsonSerializer.Serialize(metadata, JsonOptions));

        if (string.IsNullOrWhiteSpace(normalized.ApiKey))
        {
            SecureStorage.Default.Remove(SecretKey);
        }
        else
        {
            await SecureStorage.Default.SetAsync(SecretKey, normalized.ApiKey.Trim());
        }
    }

    public Task RemoveSecretAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        SecureStorage.Default.Remove(SecretKey);
        return Task.CompletedTask;
    }

    public static AiProviderConfiguration Default(AiProviderKind kind) => kind switch
    {
        AiProviderKind.Gemini => new(kind, "Gemini", "https://generativelanguage.googleapis.com/v1beta", "gemini-3.6-flash", string.Empty, true),
        AiProviderKind.OpenAI => new(kind, "OpenAI", "https://api.openai.com/v1", string.Empty, string.Empty, true),
        AiProviderKind.OpenRouter => new(kind, "OpenRouter", "https://openrouter.ai/api/v1", string.Empty, string.Empty, true),
        AiProviderKind.Cloudflare => new(kind, "Cloudflare Workers AI", string.Empty, "@cf/meta/llama-3.1-8b-instruct", string.Empty, true),
        AiProviderKind.Ollama => new(kind, "Ollama", "http://localhost:11434/v1", "llama3.2", string.Empty, true),
        AiProviderKind.CustomOpenAiCompatible => new(kind, "Custom OpenAI-compatible", string.Empty, string.Empty, string.Empty, true),
        _ => new(AiProviderKind.Local, "Local rules", string.Empty, "local", string.Empty, true)
    };

    private static AiProviderConfiguration Normalize(AiProviderConfiguration configuration)
    {
        var defaults = Default(configuration.Kind);
        return configuration with
        {
            DisplayName = string.IsNullOrWhiteSpace(configuration.DisplayName) ? defaults.DisplayName : configuration.DisplayName.Trim(),
            BaseUrl = string.IsNullOrWhiteSpace(configuration.BaseUrl) ? defaults.BaseUrl : configuration.BaseUrl.Trim().TrimEnd('/'),
            Model = string.IsNullOrWhiteSpace(configuration.Model) ? defaults.Model : configuration.Model.Trim(),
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
