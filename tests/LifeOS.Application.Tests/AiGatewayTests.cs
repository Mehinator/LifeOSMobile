using LifeOS.Api.Infrastructure.Ai;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using LifeOS.Contracts;
using Microsoft.Extensions.Options;
using Xunit;

namespace LifeOS.Application.Tests;

public sealed class AiGatewayTests
{
    [Fact]
    public async Task Daily_plan_falls_back_when_provider_returns_unknown_source_ids()
    {
        var validTaskId = Guid.NewGuid();
        var provider = new StubProvider(_ => new DailyPlanResponse(
            "Unsafe response",
            new[]
            {
                new DailyPlanSuggestion(Guid.NewGuid(), "TopPriority", "Invented", 1, "Invented source")
            },
            "ignored"));
        var gateway = new AiGateway(provider);
        var request = new DailyPlanRequest(
            new DateOnly(2026, 7, 28),
            "en",
            new[]
            {
                new PlannerTaskCandidate(validTaskId, "Valid task", "High", null, 3, "Business", 90)
            },
            Array.Empty<PlannerHabitCandidate>());

        var result = await gateway.PlanAsync(request, CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(validTaskId, result.Items[0].SourceId);
        Assert.Contains("validation-fallback", result.Provider);
    }

    [Fact]
    public async Task Classification_clamps_confidence_and_restores_missing_title()
    {
        var provider = new StubProvider(_ => new BrainDumpClassificationResponse(
            "Task",
            " ",
            null,
            "Medium",
            "PersonalDevelopmentSpirituality",
            5m,
            "ignored"));
        var gateway = new AiGateway(provider);

        var result = await gateway.ClassifyAsync(
            new BrainDumpClassificationRequest("Renew passport", "en"),
            CancellationToken.None);

        Assert.Equal("Renew passport", result.Title);
        Assert.Equal(1m, result.Confidence);
        Assert.Equal("stub", result.Provider);
    }


    [Fact]
    public async Task Classification_normalizes_invalid_provider_enum_values()
    {
        var provider = new StubProvider(_ => new BrainDumpClassificationResponse(
            "Unknown",
            "Renew passport",
            null,
            "Impossible",
            "OuterSpace",
            .8m,
            "ignored"));
        var gateway = new AiGateway(provider);

        var result = await gateway.ClassifyAsync(
            new BrainDumpClassificationRequest("Renew passport", "en"),
            CancellationToken.None);

        Assert.Equal("Task", result.Type);
        Assert.Equal("Medium", result.Priority);
        Assert.Equal("PersonalDevelopmentSpirituality", result.LifeArea);
    }

    [Fact]
    public async Task Rule_based_plan_separates_top_and_recommended_tasks()
    {
        var gateway = new AiGateway(new RuleBasedAiProvider());
        var tasks = Enumerable.Range(1, 5)
            .Select(index => new PlannerTaskCandidate(
                Guid.NewGuid(),
                $"Task {index}",
                "High",
                null,
                3,
                "Business",
                100 - index))
            .ToArray();
        var request = new DailyPlanRequest(
            new DateOnly(2026, 7, 28),
            "en",
            tasks,
            Array.Empty<PlannerHabitCandidate>());

        var result = await gateway.PlanAsync(request, CancellationToken.None);

        Assert.Equal(3, result.Items.Count(x => x.ItemType == "TopPriority"));
        Assert.Equal(2, result.Items.Count(x => x.ItemType == "RecommendedTask"));
    }


    [Fact]
    public async Task Gemini_provider_sends_structured_schema_and_parses_output_text()
    {
        string? capturedApiKey = null;
        string? capturedBody = null;
        var handler = new StubHttpMessageHandler(async request =>
        {
            capturedApiKey = request.Headers.TryGetValues("x-goog-api-key", out var values)
                ? values.Single()
                : null;
            capturedBody = await request.Content!.ReadAsStringAsync();

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"output_text":"{\"type\":\"Task\",\"title\":\"Renew passport\",\"description\":null,\"priority\":\"High\",\"lifeArea\":\"PersonalDevelopmentSpirituality\",\"confidence\":0.92,\"provider\":\"gemini\"}"}""",
                    Encoding.UTF8,
                    "application/json")
            };
        });
        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://generativelanguage.googleapis.com/v1beta/")
        };
        var provider = new GeminiAiProvider(client, Options.Create(new GeminiOptions
        {
            Enabled = true,
            ApiKey = "test-key",
            Model = "gemini-test-model"
        }));
        var prompt = new AiPrompt<BrainDumpClassificationResponse>(
            "brain_dump_classification",
            "Classify the entry.",
            "{\"text\":\"Renew passport\"}",
            JsonNode.Parse("""{"type":"object"}""")!.AsObject(),
            () => throw new InvalidOperationException("Fallback should not run."));

        var result = await provider.GenerateAsync(prompt, CancellationToken.None);

        Assert.Equal("test-key", capturedApiKey);
        Assert.NotNull(capturedBody);
        Assert.Contains("gemini-test-model", capturedBody, StringComparison.Ordinal);
        Assert.Contains("response_format", capturedBody, StringComparison.Ordinal);
        Assert.Equal("Renew passport", result.Value.Title);
        Assert.Equal("gemini", result.Provider);
        Assert.True(result.IsAiGenerated);
    }

    private sealed class StubProvider(Func<Type, object> responseFactory) : IAiProvider
    {
        public Task<AiProviderResult<T>> GenerateAsync<T>(AiPrompt<T> prompt, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var value = (T)responseFactory(typeof(T));
            return Task.FromResult(new AiProviderResult<T>(value, "stub", true));
        }
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return responder(request);
        }
    }

}
