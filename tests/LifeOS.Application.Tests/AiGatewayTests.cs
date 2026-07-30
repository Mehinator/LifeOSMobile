using LifeOS.Api.Infrastructure.Ai;
using LifeOS.Contracts;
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
                new PlannerTaskCandidate(validTaskId, "Valid task", "High", null, 3, "Career", 90)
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
            "PersonalDevelopment",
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
        Assert.Equal("PersonalDevelopment", result.LifeArea);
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
                "Career",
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

    private sealed class StubProvider(Func<Type, object> responseFactory) : IAiProvider
    {
        public Task<AiProviderResult<T>> GenerateAsync<T>(AiPrompt<T> prompt, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var value = (T)responseFactory(typeof(T));
            return Task.FromResult(new AiProviderResult<T>(value, "stub", true));
        }
    }
}
