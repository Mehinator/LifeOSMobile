using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LifeOS.Api.Infrastructure.Ai;

public sealed class GeminiOptions
{
    public const string SectionName = "Gemini";

    public bool Enabled { get; set; } = true;
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gemini-3.6-flash";
    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta/";
}

public sealed class OpenAiOptions
{
    public const string SectionName = "OpenAI";

    public bool Enabled { get; set; }
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://api.openai.com/v1/";
}

public sealed record AiPrompt<T>(
    string Operation,
    string SystemPrompt,
    string UserPayload,
    JsonObject Schema,
    Func<T> Fallback);

public sealed record AiProviderResult<T>(T Value, string Provider, bool IsAiGenerated);

public interface IAiProvider
{
    Task<AiProviderResult<T>> GenerateAsync<T>(AiPrompt<T> prompt, CancellationToken ct);
}

public sealed class RuleBasedAiProvider : IAiProvider
{
    public Task<AiProviderResult<T>> GenerateAsync<T>(AiPrompt<T> prompt, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(new AiProviderResult<T>(prompt.Fallback(), "rule-based", false));
    }
}

public sealed class GeminiAiProvider(HttpClient client, IOptions<GeminiOptions> options) : IAiProvider
{
    private readonly GeminiOptions _options = options.Value;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<AiProviderResult<T>> GenerateAsync<T>(AiPrompt<T> prompt, CancellationToken ct)
    {
        if (!_options.Enabled || string.IsNullOrWhiteSpace(_options.ApiKey) || string.IsNullOrWhiteSpace(_options.Model))
        {
            throw new InvalidOperationException("Gemini is not configured.");
        }

        var combinedPrompt = $"""
            {prompt.SystemPrompt}

            Operation: {prompt.Operation}
            Input data (JSON):
            {prompt.UserPayload}

            Follow the supplied JSON schema exactly. Do not wrap the response in Markdown.
            """;

        using var request = new HttpRequestMessage(HttpMethod.Post, "interactions");
        request.Headers.TryAddWithoutValidation("x-goog-api-key", _options.ApiKey);
        request.Content = JsonContent.Create(new
        {
            model = _options.Model,
            input = combinedPrompt,
            response_format = new
            {
                type = "text",
                mime_type = "application/json",
                schema = prompt.Schema
            }
        });

        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Gemini returned {(int)response.StatusCode} ({response.ReasonPhrase}). Response: {Limit(body, 1000)}");
        }

        using var document = JsonDocument.Parse(body);
        var outputText = ExtractGeminiOutputText(document.RootElement)
            ?? throw new InvalidOperationException("Gemini response did not contain output_text.");

        var value = JsonSerializer.Deserialize<T>(outputText, JsonOptions)
            ?? throw new InvalidOperationException("Gemini structured response was empty.");

        return new AiProviderResult<T>(value, "gemini", true);
    }

    private static string? ExtractGeminiOutputText(JsonElement root)
    {
        if (TryReadString(root, "output_text", out var outputText) ||
            TryReadString(root, "outputText", out outputText))
        {
            return outputText;
        }

        foreach (var propertyName in new[] { "output", "outputs", "candidates" })
        {
            if (root.TryGetProperty(propertyName, out var container) && TryFindText(container, out outputText))
            {
                return outputText;
            }
        }

        return null;
    }

    private static bool TryFindText(JsonElement element, out string? text)
    {
        text = null;

        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                if (TryReadString(element, "text", out text) ||
                    TryReadString(element, "output_text", out text) ||
                    TryReadString(element, "outputText", out text))
                {
                    return true;
                }

                foreach (var property in element.EnumerateObject())
                {
                    if (property.NameEquals("input") || property.NameEquals("model"))
                    {
                        continue;
                    }

                    if (TryFindText(property.Value, out text))
                    {
                        return true;
                    }
                }

                break;

            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    if (TryFindText(item, out text))
                    {
                        return true;
                    }
                }

                break;

            case JsonValueKind.String:
                var candidate = element.GetString();
                if (!string.IsNullOrWhiteSpace(candidate) && LooksLikeJson(candidate))
                {
                    text = candidate;
                    return true;
                }

                break;
        }

        return false;
    }

    private static bool TryReadString(JsonElement element, string propertyName, out string? value)
    {
        value = null;
        if (element.ValueKind != JsonValueKind.Object ||
            !element.TryGetProperty(propertyName, out var property) ||
            property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = property.GetString();
        return !string.IsNullOrWhiteSpace(value);
    }

    private static bool LooksLikeJson(string value)
    {
        var trimmed = value.TrimStart();
        return trimmed.StartsWith('{') || trimmed.StartsWith('[');
    }

    private static string Limit(string value, int maximumLength) =>
        value.Length <= maximumLength ? value : value[..maximumLength];
}

public sealed class OpenAiProvider(HttpClient client, IOptions<OpenAiOptions> options) : IAiProvider
{
    private readonly OpenAiOptions _options = options.Value;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<AiProviderResult<T>> GenerateAsync<T>(AiPrompt<T> prompt, CancellationToken ct)
    {
        if (!_options.Enabled || string.IsNullOrWhiteSpace(_options.ApiKey) || string.IsNullOrWhiteSpace(_options.Model))
        {
            throw new InvalidOperationException("OpenAI is not configured.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(_options.BaseUrl), "responses"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        request.Content = JsonContent.Create(new
        {
            model = _options.Model,
            input = new object[]
            {
                new
                {
                    role = "system",
                    content = new[] { new { type = "input_text", text = prompt.SystemPrompt } }
                },
                new
                {
                    role = "user",
                    content = new[] { new { type = "input_text", text = prompt.UserPayload } }
                }
            },
            text = new
            {
                format = new
                {
                    type = "json_schema",
                    name = prompt.Operation,
                    strict = true,
                    schema = prompt.Schema
                }
            }
        });

        using var response = await client.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"OpenAI returned {(int)response.StatusCode}: {body}");
        }

        using var document = JsonDocument.Parse(body);
        var outputText = ExtractOpenAiOutputText(document.RootElement)
            ?? throw new InvalidOperationException("OpenAI response did not contain output_text.");
        var value = JsonSerializer.Deserialize<T>(outputText, JsonOptions)
            ?? throw new InvalidOperationException("OpenAI structured response was empty.");

        return new AiProviderResult<T>(value, "openai", true);
    }

    private static string? ExtractOpenAiOutputText(JsonElement root)
    {
        if (!root.TryGetProperty("output", out var output) || output.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var item in output.EnumerateArray())
        {
            if (!item.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var part in content.EnumerateArray())
            {
                if (part.TryGetProperty("type", out var type) &&
                    type.GetString() == "output_text" &&
                    part.TryGetProperty("text", out var text))
                {
                    return text.GetString();
                }
            }
        }

        return null;
    }
}

public sealed class ResilientAiProvider(
    GeminiAiProvider gemini,
    OpenAiProvider openAi,
    RuleBasedAiProvider fallback,
    ILogger<ResilientAiProvider> logger) : IAiProvider
{
    public async Task<AiProviderResult<T>> GenerateAsync<T>(AiPrompt<T> prompt, CancellationToken ct)
    {
        try
        {
            return await gemini.GenerateAsync(prompt, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Gemini failed for operation {Operation}; trying OpenAI.", prompt.Operation);
        }

        try
        {
            return await openAi.GenerateAsync(prompt, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "OpenAI failed for operation {Operation}; using local fallback.", prompt.Operation);
        }

        return await fallback.GenerateAsync(prompt, ct);
    }
}
