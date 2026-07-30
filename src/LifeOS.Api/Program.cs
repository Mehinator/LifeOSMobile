using System.Threading.RateLimiting;
using LifeOS.Api.Infrastructure.Ai;
using LifeOS.Contracts;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.Configure<OpenAiOptions>(
    builder.Configuration.GetSection(OpenAiOptions.SectionName));
builder.Services.AddHttpClient<OpenAiProvider>();
builder.Services.AddSingleton<RuleBasedAiProvider>();
builder.Services.AddScoped<IAiProvider, ResilientAiProvider>();
builder.Services.AddScoped<AiGateway>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("ai", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 30,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});

var app = builder.Build();

app.UseExceptionHandler();
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();
app.UseRateLimiter();
if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapGet("/api/v1/health", () => Results.Ok(new
{
    status = "ok",
    utc = DateTimeOffset.UtcNow
}));

app.MapPost("/api/v1/ai/classify-brain-dump", async (
    BrainDumpClassificationRequest request,
    AiGateway gateway,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Text))
        return Validation("text", "Text is required.");
    if (request.Text.Length > 4000)
        return Validation("text", "Text must be 4000 characters or fewer.");

    return (IResult)Results.Ok(await gateway.ClassifyAsync(request, ct));
}).RequireRateLimiting("ai");

app.MapPost("/api/v1/ai/generate-daily-plan", async (
    DailyPlanRequest request,
    AiGateway gateway,
    CancellationToken ct) =>
{
    if (request.Tasks is null || request.Habits is null)
        return Validation("candidates", "Task and habit candidate collections are required.");
    if (request.Tasks.Count > 100 || request.Habits.Count > 100)
        return Validation("candidates", "At most 100 task and 100 habit candidates are allowed.");

    return (IResult)Results.Ok(await gateway.PlanAsync(request, ct));
}).RequireRateLimiting("ai");

app.MapPost("/api/v1/ai/generate-weekly-review", async (
    WeeklyReviewRequest request,
    AiGateway gateway,
    CancellationToken ct) =>
{
    if (request.Goals is null || request.Habits is null)
        return Validation("metrics", "Goal and habit metric collections are required.");
    if (request.Goals.Count > 100 || request.Habits.Count > 100)
        return Validation("metrics", "At most 100 goal and 100 habit metrics are allowed.");
    if (request.WeekEnd < request.WeekStart)
        return Validation("weekEnd", "WeekEnd must not be before WeekStart.");

    return (IResult)Results.Ok(await gateway.ReviewAsync(request, ct));
}).RequireRateLimiting("ai");

app.Run();

static IResult Validation(string key, string message) =>
    Results.ValidationProblem(new Dictionary<string, string[]>
    {
        [key] = [message]
    });

public partial class Program { }
