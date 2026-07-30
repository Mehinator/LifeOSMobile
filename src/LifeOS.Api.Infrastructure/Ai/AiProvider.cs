using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace LifeOS.Api.Infrastructure.Ai;

public sealed class OpenAiOptions
{
    public const string SectionName="OpenAI";
    public bool Enabled { get; set; }
    public string ApiKey { get; set; }=string.Empty;
    public string Model { get; set; }=string.Empty;
    public string BaseUrl { get; set; }="https://api.openai.com/v1/";
}

public sealed record AiPrompt<T>(string Operation,string SystemPrompt,string UserPayload,JsonObject Schema,Func<T> Fallback);
public sealed record AiProviderResult<T>(T Value,string Provider,bool IsAiGenerated);

public interface IAiProvider { Task<AiProviderResult<T>> GenerateAsync<T>(AiPrompt<T> prompt,CancellationToken ct); }

public sealed class RuleBasedAiProvider : IAiProvider
{
    public Task<AiProviderResult<T>> GenerateAsync<T>(AiPrompt<T> prompt,CancellationToken ct)
    { ct.ThrowIfCancellationRequested(); return Task.FromResult(new AiProviderResult<T>(prompt.Fallback(),"rule-based",false)); }
}

public sealed class OpenAiProvider(HttpClient client,IOptions<OpenAiOptions> options) : IAiProvider
{
    private readonly OpenAiOptions _options=options.Value;
    private static readonly JsonSerializerOptions JsonOptions=new(JsonSerializerDefaults.Web){PropertyNameCaseInsensitive=true};

    public async Task<AiProviderResult<T>> GenerateAsync<T>(AiPrompt<T> prompt,CancellationToken ct)
    {
        if(!_options.Enabled||string.IsNullOrWhiteSpace(_options.ApiKey)||string.IsNullOrWhiteSpace(_options.Model))
            throw new InvalidOperationException("OpenAI is not configured.");
        using var request=new HttpRequestMessage(HttpMethod.Post,new Uri(new Uri(_options.BaseUrl),"responses"));
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",_options.ApiKey);
        request.Content=JsonContent.Create(new
        {
            model=_options.Model,
            input=new object[]{new{role="system",content=new[]{new{type="input_text",text=prompt.SystemPrompt}}},new{role="user",content=new[]{new{type="input_text",text=prompt.UserPayload}}}},
            text=new{format=new{type="json_schema",name=prompt.Operation,strict=true,schema=prompt.Schema}}
        });
        using var response=await client.SendAsync(request,ct);
        var body=await response.Content.ReadAsStringAsync(ct);
        if(!response.IsSuccessStatusCode)throw new HttpRequestException($"OpenAI returned {(int)response.StatusCode}: {body}");
        using var document=JsonDocument.Parse(body);
        var outputText=ExtractOutputText(document.RootElement)??throw new InvalidOperationException("OpenAI response did not contain output_text.");
        var value=JsonSerializer.Deserialize<T>(outputText,JsonOptions)??throw new InvalidOperationException("OpenAI structured response was empty.");
        return new AiProviderResult<T>(value,"openai",true);
    }

    private static string? ExtractOutputText(JsonElement root)
    {
        if(!root.TryGetProperty("output",out var output)||output.ValueKind!=JsonValueKind.Array)return null;
        foreach(var item in output.EnumerateArray())
        {
            if(!item.TryGetProperty("content",out var content)||content.ValueKind!=JsonValueKind.Array)continue;
            foreach(var part in content.EnumerateArray())
                if(part.TryGetProperty("type",out var type)&&type.GetString()=="output_text"&&part.TryGetProperty("text",out var text))return text.GetString();
        }
        return null;
    }
}

public sealed class ResilientAiProvider(OpenAiProvider primary,RuleBasedAiProvider fallback) : IAiProvider
{
    public async Task<AiProviderResult<T>> GenerateAsync<T>(AiPrompt<T> prompt,CancellationToken ct)
    {
        try{return await primary.GenerateAsync(prompt,ct);}catch(Exception ex) when(ex is not OperationCanceledException){return await fallback.GenerateAsync(prompt,ct);}
    }
}
