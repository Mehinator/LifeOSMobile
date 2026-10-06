using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LifeOS.Application.Abstractions;
using LifeOS.Application.Models;
using LifeOS.Application.Services;
using LifeOS.Domain.Enums;

namespace LifeOS.Mobile.Services;

public sealed class DeviceAiClient(
    HttpClient httpClient,
    IAiProviderStore providerStore,
    IUserPrivacySettings privacySettings,
    IClock clock,
    IDiagnosticLogger diagnostics) :
    IBrainDumpClassifier,
    INarrativeCaptureInterpreter,
    IDailyPlanAdvisor,
    IWeeklyReviewAdvisor,
    IPersonalAssistant,
    IAiRuntimeStatus
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private AiRuntimeSnapshot _current = new(
        "Zistara Free AI",
        "local-fallback",
        false,
        true,
        string.Empty,
        clock.UtcNow);

    public AiRuntimeSnapshot Current => _current;
    public event EventHandler? Changed;

    public async Task<ClassificationAdvice> ClassifyAsync(string text, string language, CancellationToken ct)
    {
        if (!privacySettings.AiProcessingAllowed)
        {
            SetLocal("AI processing consent is disabled.");
            return LocalClassify(text);
        }

        try
        {
            var payload = JsonSerializer.Serialize(new
            {
                text,
                language,
                instruction = "Classify only what the user explicitly wrote. Do not invent motives or life circumstances."
            }, JsonOptions);
            var result = await GenerateStructuredAsync<ClassificationDto>(
                "classify_brain_dump",
                """
                You are Zistara's conservative capture assistant.
                Never convert an assumption into a fact. Classify the supplied text as Task, Goal, Note, Memory, or Concern. Use Habit only when the user explicitly describes a repeated behavior.
                Keep the title concise. Use only these priority values: Low, Medium, High, Critical.
                Use only these fixed life areas when supported by the text: Business, Financial, Health, FamilyFriends, LoveRomance, PersonalDevelopmentSpirituality, RecreationEntertainment, LivingEnvironment.
                If the area is unknown, return null. Return JSON only.
                """,
                payload,
                ct);

            var classification = ParseEnum(result.Value.Type, BrainDumpClassification.Note);
            var priority = ParseEnum(result.Value.Priority, TaskPriority.Medium);
            LifeArea? area = Enum.TryParse<LifeArea>(JsonText(result.Value.LifeArea), true, out var parsedArea)
                ? parsedArea
                : null;

            return new ClassificationAdvice(
                classification,
                NarrativeText.SafeReminderTitle(text, text, result.Value.Title),
                LimitNullable(result.Value.Description, 800),
                priority,
                area,
                Math.Clamp(result.Value.Confidence, 0m, 1m),
                result.Provider);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await LogFallbackAsync("ClassifyBrainDump", ex, ct);
            SetLocal(ex.Message);
            return LocalClassify(text);
        }
    }

    public async Task<NarrativeInterpretation> InterpretAsync(
        NarrativeCaptureContext context,
        string language,
        CancellationToken ct)
    {
        if (!privacySettings.AiProcessingAllowed)
        {
            SetLocal("AI processing consent is disabled.");
            return LocalNarrative(context, language);
        }

        try
        {
            var payload = JsonSerializer.Serialize(context, JsonOptions);
            var result = await GenerateStructuredAsync<NarrativeDto>(
                "interpret_narrative_capture",
                """
                You are Zistara's conservative narrative-to-plan interpreter.
                Split the user's paragraph into every explicit event, completed action, blocked intention, unfinished intention, and repeated behavior.
                Use the supplied existing tasks and habits to match the same real-world item. Reuse an existing id only when it is genuinely the same activity; never match merely because two items share one generic word.
                For each event return:
                - title: a short reminder-style title of 2 to 5 words, such as "تماس با دکتر" or "کار روی پروژه زیستارا". Improve the wording, but never invent or alter a person, place, project, product, number, or important noun.
                - details: only useful context or the explicit reason something did not happen.
                - sourceEvidence: an exact contiguous quote copied from the user's text. Do not paraphrase this field.
                - targetKind: Task, Habit, Activity, or Note.
                - state: Completed, Blocked, Pending, Deferred, Canceled, or Observed.
                - matchedEntityId: one supplied task or habit id when the event is the same item, otherwise null.
                - dateOffsetDays: 0 for today/tonight, 1 for tomorrow, another explicit relative day when stated, otherwise null. Never invent a date.
                - confidence: 0 to 1.
                Past completed actions are Completed. An intention prevented by an explicit obstacle is Blocked. A future intention not yet done is Pending. A past activity with no plan-like meaning may be Activity/Observed.
                If the user reports a behavior that matches a daily habit or a task pattern, match and update it instead of creating a duplicate.
                Return one JSON object with an events array only. Return JSON only.
                """,
                payload,
                ct);

            var events = (result.Value.Events ?? Array.Empty<NarrativeEventDto>())
                .Where(x => !string.IsNullOrWhiteSpace(x.Title) || !string.IsNullOrWhiteSpace(x.SourceEvidence))
                .Take(12)
                .Select(x => new NarrativeEventAdvice(
                    Limit(x.Title, 70, NarrativeText.BuildReminderTitle(x.SourceEvidence)),
                    Limit(x.Details, 300, string.Empty),
                    Limit(x.SourceEvidence, 500, context.Text),
                    ParseEnum(x.TargetKind, NarrativeTargetKind.Note),
                    ParseEnum(x.State, NarrativeEventState.Observed),
                    Guid.TryParse(x.MatchedEntityId, out var matchedId) && matchedId != Guid.Empty ? matchedId : null,
                    x.DateOffsetDays,
                    Math.Clamp(x.Confidence, 0m, 1m)))
                .ToArray();

            if (events.Length == 0)
            {
                return LocalNarrative(context, language);
            }

            return new NarrativeInterpretation(events, result.Provider, true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await LogFallbackAsync("NarrativeCapture", ex, ct);
            SetLocal(ex.Message);
            return LocalNarrative(context, language);
        }
    }

    public async Task<PlanningAdvice> AdviseAsync(PlanningContext context, string language, CancellationToken ct)
    {
        if (!privacySettings.AiProcessingAllowed)
        {
            SetLocal("AI processing consent is disabled.");
            return LocalPlan(context, language);
        }

        try
        {
            var payload = JsonSerializer.Serialize(context, JsonOptions);
            var result = await GenerateStructuredAsync<PlanningDto>(
                "daily_capacity_plan",
                """
                You are Zistara's evidence-based daily planner.
                Use only the supplied tasks, goals, habits, dates, and explicit settings.
                Never infer a motive that is not present. Never claim the user has a migration, career, health, or relationship goal unless supplied.
                When hasCapacityLimit is true, total plannedMinutes must not exceed availableMinutes.
                When hasCapacityLimit is false, do not mention a daily capacity and do not invent a time limit.
                A task may be shortened only when canBeSplit is true and plannedMinutes is at least minimumSessionMinutes.
                You may include an active Goal as GoalStep when it has no concrete task.
                Valid itemType values: TopPriority, RecommendedTask, SuggestedHabit, GoalStep.
                Every item must use a supplied sourceId. Explain the evidence for each choice. Return JSON only.
                """,
                payload,
                ct);

            var validated = ValidatePlan(result.Value.Items, context);
            if (validated.Count == 0 && (context.Tasks.Count > 0 || context.Goals.Count > 0 || context.Habits.Any(x => !x.CompletedToday)))
            {
                return LocalPlan(context, language);
            }

            var defaultSummary = context.HasCapacityLimit
                ? (language.StartsWith("fa", StringComparison.OrdinalIgnoreCase)
                    ? "برنامه با توجه به سقف زمانی تنظیم‌شده ساخته شد."
                    : "The plan was created using the configured time cap.")
                : (language.StartsWith("fa", StringComparison.OrdinalIgnoreCase)
                    ? "برنامه امروز براساس اولویت‌ها و اطلاعات ثبت‌شده ساخته شد."
                    : "Today's plan was created from the recorded priorities and context.");
            return new PlanningAdvice(
                Limit(result.Value.Summary, 400, defaultSummary),
                validated,
                result.Provider,
                true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await LogFallbackAsync("DailyPlan", ex, ct);
            SetLocal(ex.Message);
            return LocalPlan(context, language);
        }
    }

    public async Task<ReviewAdvice> AdviseAsync(ReviewContext context, string language, CancellationToken ct)
    {
        if (!privacySettings.AiProcessingAllowed)
        {
            SetLocal("AI processing consent is disabled.");
            return LocalReview(context, language);
        }

        try
        {
            var payload = JsonSerializer.Serialize(context, JsonOptions);
            var result = await GenerateStructuredAsync<ReviewDto>(
                "weekly_review",
                """
                You are Zistara's evidence-based weekly reviewer.
                Use only the supplied metrics. Separate facts from suggestions. Do not invent causes.
                When a cause is unknown, explicitly say it is unknown and suggest a question the user can answer.
                Return concise observations and actionable recommendations as JSON only.
                """,
                payload,
                ct);
            var local = LocalReview(context, language);
            return new ReviewAdvice(
                Limit(JsonText(result.Value.Observations), 1000, local.Observations),
                Limit(JsonText(result.Value.Recommendations), 1000, local.Recommendations),
                result.Provider,
                true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await LogFallbackAsync("WeeklyReview", ex, ct);
            SetLocal(ex.Message);
            return LocalReview(context, language);
        }
    }

    public async Task<AssistantAdvice> AskAsync(
        AssistantContext context,
        string message,
        string language,
        CancellationToken ct)
    {
        var fa = language.StartsWith("fa", StringComparison.OrdinalIgnoreCase);
        if (!privacySettings.AiProcessingAllowed)
        {
            SetLocal("AI processing consent is disabled.");
            return new AssistantAdvice(
                fa
                    ? "برای گفت‌وگوی هوشمند، اجازه پردازش AI در تنظیمات خاموش است."
                    : "AI processing permission is disabled in settings.",
                "Local status",
                false,
                string.Empty,
                null);
        }

        try
        {
            var payload = JsonSerializer.Serialize(new { message, context }, JsonOptions);
            var chat = new ChatInput(
                JsonSerializer.Serialize(context with { Conversation = Array.Empty<AssistantConversationTurn>() }, JsonOptions),
                context.Conversation,
                message);
            var result = await GenerateTextAsync(
                "ask_zistara",
                """
                You are Zistara, a natural personal life assistant.
                Continue the supplied conversation instead of treating every message as a new chat.
                Answer directly in the user's language (Persian when the user writes Persian) with a warm, clear, non-repetitive tone.
                Never repeat or rephrase the user's last message back to them, and never ask a question they have just answered. Move the conversation forward: acknowledge briefly, then give one concrete helpful suggestion or ask one new focused question.
                When the user answers "yes" or "no", treat it as the answer to your previous question.
                Use only facts and context supplied to you. Never invent motives, memories, diagnoses, schedules, or completed actions.
                Distinguish recorded facts from observed patterns and unconfirmed inferences.
                Ask at most one focused question when essential information is missing.
                Do not return JSON, headings that look like a form, evidence fields, or a memory proposal. Return only the natural conversational reply.
                """,
                payload,
                ct,
                chat: chat);

            return new AssistantAdvice(
                Limit(result.Text, 4000, fa ? "پاسخی دریافت نشد." : "No response was received."),
                result.Provider,
                true,
                string.Empty,
                null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await LogFallbackAsync("AskZistara", ex, ct);
            SetLocal(ex.Message);
            return new AssistantAdvice(
                fa
                    ? "گفت‌وگوی ابری زیستارا فعلاً در دسترس نیست. پیام تازه‌ای در برنامه ثبت یا تبدیل نشد؛ کمی بعد دوباره تلاش کن."
                    : "Zistara's cloud conversation is temporarily unavailable. Nothing new was saved or converted; try again later.",
                "AI unavailable",
                false,
                string.Empty,
                null);
        }
    }

    public async Task<string> SummarizeTodayAsync(
        AssistantContext context,
        string language,
        CancellationToken ct = default)
    {
        if (!privacySettings.AiProcessingAllowed)
        {
            SetLocal("AI processing consent is disabled.");
            return LocalTodaySummary(context, language);
        }

        try
        {
            var payload = JsonSerializer.Serialize(context, JsonOptions);
            var result = await GenerateStructuredAsync<TodaySummaryDto>(
                "today_summary",
                """
                You are Zistara's calm daily summary assistant.
                Use only the supplied tasks, goals, habits, check-in, capacity, and confirmed context.
                Write one short paragraph with no guilt, no streak pressure, and no invented causes.
                Mention at most one useful next focus. Return JSON only with a summary property.
                """,
                payload,
                ct);
            return Limit(result.Value.Summary, 500, LocalTodaySummary(context, language));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await LogFallbackAsync("TodaySummary", ex, ct);
            SetLocal(ex.Message);
            return LocalTodaySummary(context, language);
        }
    }

    public async Task<AiConnectionTestResult> TestConfigurationAsync(
        AiProviderConfiguration configuration,
        CancellationToken ct = default)
    {
        if (configuration.Kind == AiProviderKind.Local)
        {
            SetLocal(string.Empty);
            return new AiConnectionTestResult(true, "Local mode is ready.", configuration.DisplayName, configuration.Model);
        }


        try
        {
            var result = await GenerateStructuredAsync<ConnectionDto>(
                "connection_test_structured",
                "Return JSON with ok=true and a short message. Do not include any other data.",
                "{\"ping\":\"zistara\"}",
                ct,
                configuration);
            if (!result.Value.Ok)
            {
                return new AiConnectionTestResult(false, result.Value.Message, result.Provider, configuration.Model, "StructuredTestFailed");
            }

            var textResult = await GenerateTextAsync(
                "connection_test_text",
                "Reply with the single word OK.",
                "ping",
                ct,
                configuration);
            var success = !string.IsNullOrWhiteSpace(textResult.Text);
            return new AiConnectionTestResult(
                success,
                success ? result.Value.Message : "The text response test failed.",
                RuntimeProviderName(configuration),
                configuration.Model,
                success ? string.Empty : "TextTestFailed");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            SetLocal(ex.Message);
            var code = ex switch
            {
                AiProviderException providerException => providerException.Code,
                PuterFreeAiException puterException => puterException.Code,
                _ => "UnexpectedError"
            };
            await diagnostics.LogAsync(
                DiagnosticLevel.Error,
                "AI",
                "ConnectionTestFailed",
                ex.Message,
                new Dictionary<string, object?>
                {
                    ["provider"] = configuration.Kind,
                    ["model"] = configuration.Model,
                    ["failureCode"] = code
                },
                ex,
                ct);
            return new AiConnectionTestResult(
                false,
                ex.Message,
                configuration.DisplayName,
                configuration.Model,
                code);
        }
    }

    private async Task<ProviderTextResult> GenerateTextAsync(
        string operation,
        string systemPrompt,
        string payload,
        CancellationToken ct,
        AiProviderConfiguration? explicitConfiguration = null,
        ChatInput? chat = null)
    {
        var configuration = explicitConfiguration ?? await providerStore.LoadAsync(ct: ct);
        if (!configuration.IsConfigured || configuration.Kind == AiProviderKind.Local)
        {
            throw new AiProviderException(
                "NotConfigured",
                "No external AI provider is configured.");
        }

        var startedAt = DateTimeOffset.UtcNow;
        await diagnostics.LogAsync(
            DiagnosticLevel.Information,
            "AI",
            "ProviderRequestStarted",
            properties: new Dictionary<string, object?>
            {
                ["operation"] = operation,
                ["provider"] = configuration.Kind,
                ["model"] = configuration.Model,
                ["baseHost"] = SafeHost(configuration.BaseUrl),
                ["responseMode"] = "text"
            },
            ct: ct);

        var text = configuration.Kind switch
        {
            AiProviderKind.ZistaraFree => await CallOpenAiCompatibleTextAsync(configuration, systemPrompt, payload, ct, chat),
            AiProviderKind.Gemini => await CallGeminiTextAsync(configuration, systemPrompt, payload, ct),
            _ => await CallOpenAiCompatibleTextAsync(configuration, systemPrompt, payload, ct, chat)
        };

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new AiProviderException("InvalidResponse", "The AI response was empty.");
        }

        SetConnected(configuration);
        await diagnostics.LogAsync(
            DiagnosticLevel.Information,
            "AI",
            "ProviderRequestCompleted",
            properties: new Dictionary<string, object?>
            {
                ["operation"] = operation,
                ["provider"] = configuration.Kind,
                ["model"] = configuration.Model,
                ["durationMs"] = (DateTimeOffset.UtcNow - startedAt).TotalMilliseconds,
                ["responseMode"] = "text"
            },
            ct: ct);
        return new ProviderTextResult(text.Trim(), RuntimeProviderName(configuration));
    }

    private async Task<string> CallGeminiTextAsync(
        AiProviderConfiguration configuration,
        string systemPrompt,
        string payload,
        CancellationToken ct)
    {
        var endpoint = $"{configuration.BaseUrl.TrimEnd('/')}/models/{Uri.EscapeDataString(configuration.Model)}:generateContent";
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.TryAddWithoutValidation("x-goog-api-key", configuration.ApiKey);
        request.Content = JsonContent.Create(new
        {
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new[] { new { text = $"{systemPrompt}\n\nConversation context JSON:\n{payload}" } }
                }
            },
            generationConfig = new
            {
                temperature = 0.55
            }
        });

        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateProviderExceptionAsync(configuration.DisplayName, response, body, ct);
        }

        using var document = JsonDocument.Parse(body);
        if (!document.RootElement.TryGetProperty("candidates", out var candidates) ||
            candidates.ValueKind != JsonValueKind.Array ||
            candidates.GetArrayLength() == 0 ||
            !candidates[0].TryGetProperty("content", out var content) ||
            !content.TryGetProperty("parts", out var parts) ||
            parts.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException("Gemini returned no content.");
        }

        foreach (var part in parts.EnumerateArray())
        {
            if (part.TryGetProperty("text", out var value) && value.ValueKind == JsonValueKind.String)
            {
                return value.GetString() ?? string.Empty;
            }
        }

        throw new InvalidOperationException("Gemini returned no text.");
    }

    private async Task<string> CallOpenAiCompatibleTextAsync(
        AiProviderConfiguration configuration,
        string systemPrompt,
        string payload,
        CancellationToken ct,
        ChatInput? chat = null)
    {
        // With a chat input, earlier turns are sent as real chat messages and the context goes into the
        // system prompt; otherwise the whole payload is a single user message.
        var messages = new List<object>();
        if (chat is null)
        {
            messages.Add(new { role = "system", content = systemPrompt });
            messages.Add(new { role = "user", content = payload });
        }
        else
        {
            messages.Add(new
            {
                role = "system",
                content = $"{systemPrompt}\n\nCurrent context (JSON, use only when relevant):\n{chat.ContextJson}"
            });
            foreach (var turn in chat.History.TakeLast(6))
            {
                messages.Add(new
                {
                    role = turn.Role.Equals("assistant", StringComparison.OrdinalIgnoreCase) ? "assistant" : "user",
                    content = turn.Text
                });
            }
            messages.Add(new { role = "user", content = chat.Message });
        }

        using var response = await SendChatAsync(configuration, new
        {
            model = configuration.Model,
            temperature = 0.55,
            messages
        }, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateProviderExceptionAsync(configuration.DisplayName, response, body, ct);
        }

        using var document = JsonDocument.Parse(body);
        if (!document.RootElement.TryGetProperty("choices", out var choices) ||
            choices.ValueKind != JsonValueKind.Array ||
            choices.GetArrayLength() == 0 ||
            !choices[0].TryGetProperty("message", out var responseMessage) ||
            !responseMessage.TryGetProperty("content", out var responseContent) ||
            responseContent.ValueKind != JsonValueKind.String)
        {
            throw new InvalidOperationException("The provider returned no chat completion content.");
        }

        return responseContent.GetString() ?? string.Empty;
    }

    private async Task<ProviderResult<T>> GenerateStructuredAsync<T>(
        string operation,
        string systemPrompt,
        string payload,
        CancellationToken ct,
        AiProviderConfiguration? explicitConfiguration = null)
    {
        var configuration = explicitConfiguration ?? await providerStore.LoadAsync(ct: ct);
        if (!configuration.IsConfigured || configuration.Kind == AiProviderKind.Local)
        {
            throw new AiProviderException(
                "NotConfigured",
                "No external AI provider is configured.");
        }

        var startedAt = DateTimeOffset.UtcNow;
        await diagnostics.LogAsync(
            DiagnosticLevel.Information,
            "AI",
            "ProviderRequestStarted",
            properties: new Dictionary<string, object?>
            {
                ["operation"] = operation,
                ["provider"] = configuration.Kind,
                ["model"] = configuration.Model,
                ["baseHost"] = SafeHost(configuration.BaseUrl)
            },
            ct: ct);

        var combined = $"""
            {systemPrompt}

            Operation: {operation}
            Input JSON:
            {payload}

            Respond with one valid JSON object. Do not use Markdown fences.
            """;

        var json = configuration.Kind switch
        {
            AiProviderKind.ZistaraFree => await CallOpenAiCompatibleAsync(configuration, combined, ct),
            AiProviderKind.Gemini => await CallGeminiAsync(configuration, combined, ct),
            _ => await CallOpenAiCompatibleAsync(configuration, combined, ct)
        };
        var value = JsonSerializer.Deserialize<T>(CleanJson(json), JsonOptions)
            ?? throw new AiProviderException(
                "InvalidResponse",
                "The AI response was empty or invalid.");
        SetConnected(configuration);
        await diagnostics.LogAsync(
            DiagnosticLevel.Information,
            "AI",
            "ProviderRequestCompleted",
            properties: new Dictionary<string, object?>
            {
                ["operation"] = operation,
                ["provider"] = configuration.Kind,
                ["model"] = configuration.Model,
                ["durationMs"] = (DateTimeOffset.UtcNow - startedAt).TotalMilliseconds
            },
            ct: ct);
        return new ProviderResult<T>(value, RuntimeProviderName(configuration));
    }

    private async Task<string> CallGeminiAsync(
        AiProviderConfiguration configuration,
        string prompt,
        CancellationToken ct)
    {
        var endpoint = $"{configuration.BaseUrl.TrimEnd('/')}/models/{Uri.EscapeDataString(configuration.Model)}:generateContent";
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.TryAddWithoutValidation("x-goog-api-key", configuration.ApiKey);
        request.Content = JsonContent.Create(new
        {
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new[] { new { text = prompt } }
                }
            },
            generationConfig = new
            {
                temperature = 0.2,
                responseMimeType = "application/json"
            }
        });

        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateProviderExceptionAsync(
                configuration.DisplayName,
                response,
                body,
                ct);
        }

        using var document = JsonDocument.Parse(body);
        if (!document.RootElement.TryGetProperty("candidates", out var candidates) ||
            candidates.ValueKind != JsonValueKind.Array ||
            candidates.GetArrayLength() == 0)
        {
            throw new InvalidOperationException("Gemini returned no candidate.");
        }

        var candidate = candidates[0];
        if (!candidate.TryGetProperty("content", out var content) ||
            !content.TryGetProperty("parts", out var parts) ||
            parts.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException("Gemini returned no content.");
        }

        foreach (var part in parts.EnumerateArray())
        {
            if (part.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
            {
                return text.GetString() ?? string.Empty;
            }
        }

        throw new InvalidOperationException("Gemini returned no text.");
    }

    private async Task<string> CallOpenAiCompatibleAsync(
        AiProviderConfiguration configuration,
        string prompt,
        CancellationToken ct)
    {
        using var response = await SendChatAsync(configuration, new
        {
            model = configuration.Model,
            temperature = 0.2,
            messages = new[]
            {
                new { role = "system", content = "Return one valid JSON object only." },
                new { role = "user", content = prompt }
            }
        }, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateProviderExceptionAsync(
                configuration.DisplayName,
                response,
                body,
                ct);
        }

        using var document = JsonDocument.Parse(body);
        if (!document.RootElement.TryGetProperty("choices", out var choices) ||
            choices.ValueKind != JsonValueKind.Array ||
            choices.GetArrayLength() == 0 ||
            !choices[0].TryGetProperty("message", out var responseMessage) ||
            !responseMessage.TryGetProperty("content", out var responseContent))
        {
            throw new InvalidOperationException("The provider returned no chat completion content.");
        }

        if (responseContent.ValueKind == JsonValueKind.String)
        {
            return responseContent.GetString() ?? string.Empty;
        }

        throw new InvalidOperationException("The provider returned an unsupported response format.");
    }

    // The built-in free AI is reached over networks that sometimes drop DNS or stall, so it gets
    // a few quick retries on connection-level failures. HTTP errors are never retried.
    private async Task<HttpResponseMessage> SendChatAsync(
        AiProviderConfiguration configuration,
        object payload,
        CancellationToken ct)
    {
        var endpoint = $"{configuration.BaseUrl.TrimEnd('/')}/chat/completions";
        var attempts = configuration.Kind == AiProviderKind.ZistaraFree ? 3 : 1;

        for (var attempt = 1; ; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = JsonContent.Create(payload)
            };
            AddAuth(request, configuration);

            using var attemptTimeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            attemptTimeout.CancelAfter(TimeSpan.FromSeconds(attempts > 1 ? 30 : 60));
            try
            {
                return await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, attemptTimeout.Token);
            }
            catch (Exception ex) when (
                attempt < attempts &&
                !ct.IsCancellationRequested &&
                ex is HttpRequestException or TaskCanceledException)
            {
                await diagnostics.LogAsync(
                    DiagnosticLevel.Warning,
                    "AI",
                    "ProviderRetry",
                    ex.Message,
                    new Dictionary<string, object?> { ["attempt"] = attempt, ["provider"] = configuration.Kind },
                    ct: ct);
                await Task.Delay(TimeSpan.FromSeconds(attempt * 2), ct);
            }
        }
    }

    private static void AddAuth(HttpRequestMessage request, AiProviderConfiguration configuration)
    {
        if (configuration.Kind == AiProviderKind.ZistaraFree)
        {
            request.Headers.TryAddWithoutValidation("x-zistara-install", ZistaraEndpoints.InstallId);
        }
        else if (!string.IsNullOrWhiteSpace(configuration.ApiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", configuration.ApiKey);
        }
    }

    private static IReadOnlyList<PlanningItem> ValidatePlan(
        IReadOnlyList<PlanningItemDto>? items,
        PlanningContext context)
    {
        if (items is null)
        {
            return Array.Empty<PlanningItem>();
        }

        var taskIds = context.Tasks.Select(x => x.Id).ToHashSet();
        var goalIds = context.Goals.Select(x => x.Id).ToHashSet();
        var habitIds = context.Habits.Where(x => !x.CompletedToday).Select(x => x.Id).ToHashSet();
        var result = new List<PlanningItem>();
        var seen = new HashSet<Guid>();

        foreach (var item in items.OrderBy(x => x.Rank))
        {
            if (!Guid.TryParse(item.SourceId, out var sourceId) || sourceId == Guid.Empty || !seen.Add(sourceId))
            {
                continue;
            }

            var type = ParseEnum(item.ItemType, PlanItemType.RecommendedTask);
            var valid = type switch
            {
                PlanItemType.SuggestedHabit => habitIds.Contains(sourceId),
                PlanItemType.GoalStep => goalIds.Contains(sourceId),
                _ => taskIds.Contains(sourceId)
            };
            if (!valid)
            {
                continue;
            }

            result.Add(new PlanningItem(
                sourceId,
                type,
                Limit(item.Title, 160, string.Empty),
                result.Count + 1,
                Limit(item.Reason, 300, string.Empty),
                Math.Max(0, item.PlannedMinutes)));
        }

        return result;
    }

    private static NarrativeInterpretation LocalNarrative(
        NarrativeCaptureContext context,
        string language)
    {
        var normalized = NarrativeText.Normalize(context.Text);
        var events = new List<NarrativeEventAdvice>();

        void Add(
            string title,
            NarrativeTargetKind kind,
            NarrativeEventState state,
            string details = "",
            int? dateOffsetDays = null)
        {
            var safeTitle = NarrativeText.SafeReminderTitle(context.Text, context.Text, title);
            var matched = FindNarrativeCandidateId(safeTitle, kind, context);
            if (events.Any(x =>
                x.TargetKind == kind &&
                x.State == state &&
                NarrativeText.Similarity(x.Title, safeTitle) >= .9d))
            {
                return;
            }

            events.Add(new NarrativeEventAdvice(
                safeTitle,
                details,
                context.Text,
                kind,
                state,
                matched,
                dateOffsetDays,
                .72m));
        }

        var isPersian = language.StartsWith("fa", StringComparison.OrdinalIgnoreCase);
        if (isPersian)
        {
            if ((normalized.Contains("سر کار", StringComparison.Ordinal) ||
                 normalized.Contains("محل کار", StringComparison.Ordinal)) &&
                ContainsAny(normalized, "رفتم", "بودم", "کارم تموم", "کارم تمام"))
            {
                Add("رفتن به محل کار", NarrativeTargetKind.Task, NarrativeEventState.Completed, dateOffsetDays: 0);
            }

            if (normalized.Contains("بستنی", StringComparison.Ordinal) &&
                ContainsAny(normalized, "بسته بود", "بسته بودش", "نتونستم", "نشد", "نخوردم"))
            {
                var reason = normalized.Contains("بسته", StringComparison.Ordinal)
                    ? "بستنی‌فروشی بسته بود"
                    : "امکان انجامش فراهم نشد";
                Add("بستنی خوردن", NarrativeTargetKind.Task, NarrativeEventState.Blocked, reason, 0);
            }

            if (normalized.Contains("شهربازی", StringComparison.Ordinal) &&
                ContainsAny(normalized, "رفتم", "بودم", "رفتیم"))
            {
                Add("رفتن به شهربازی", NarrativeTargetKind.Activity, NarrativeEventState.Completed, dateOffsetDays: 0);
            }

            if ((normalized.Contains("زیستارا", StringComparison.Ordinal) ||
                 normalized.Contains("پروژه", StringComparison.Ordinal)) &&
                ContainsAny(normalized, "میخوام", "میخواهم", "می خوام", "کار کنم", "ادامه بدم", "باید"))
            {
                Add("کار روی پروژه زیستارا", NarrativeTargetKind.Task, NarrativeEventState.Pending, dateOffsetDays: 0);
            }
        }
        else
        {
            if (ContainsAny(normalized, "went to work", "finished work"))
            {
                Add("Go to work", NarrativeTargetKind.Task, NarrativeEventState.Completed, dateOffsetDays: 0);
            }
            if (normalized.Contains("ice cream", StringComparison.Ordinal) &&
                ContainsAny(normalized, "closed", "couldn't", "could not"))
            {
                Add("Get ice cream", NarrativeTargetKind.Task, NarrativeEventState.Blocked, "The shop was closed", 0);
            }
            if (normalized.Contains("amusement park", StringComparison.Ordinal) &&
                ContainsAny(normalized, "went", "visited"))
            {
                Add("Visit amusement park", NarrativeTargetKind.Activity, NarrativeEventState.Completed, dateOffsetDays: 0);
            }
            if (normalized.Contains("zistara", StringComparison.Ordinal) &&
                ContainsAny(normalized, "want", "will", "work on"))
            {
                Add("Work on Zistara", NarrativeTargetKind.Task, NarrativeEventState.Pending, dateOffsetDays: 0);
            }
        }

        if (events.Count == 0)
        {
            var blocked = ContainsAny(normalized,
                "نتونستم", "نشد", "بسته بود", "انجام نشد", "couldn't", "could not", "blocked", "closed");
            var completed = ContainsAny(normalized,
                "انجام دادم", "کردم", "رفتم", "خوردم", "تمام کردم", "done", "finished", "went", "completed");
            var pending = ContainsAny(normalized,
                "میخوام", "میخواهم", "می‌خواهم", "باید", "قرار است", "want to", "need to", "will", "should");
            var state = blocked
                ? NarrativeEventState.Blocked
                : completed && !pending
                    ? NarrativeEventState.Completed
                    : NarrativeEventState.Pending;
            var title = NarrativeText.BuildReminderTitle(context.Text);
            Add(title, NarrativeTargetKind.Task, state, dateOffsetDays: NarrativeText.InferDateOffset(context.Text));
        }

        return new NarrativeInterpretation(events, "Local narrative rules", false);
    }

    private static Guid? FindNarrativeCandidateId(
        string title,
        NarrativeTargetKind kind,
        NarrativeCaptureContext context)
    {
        var task = context.Tasks
            .Select(x => new { x.Id, Score = NarrativeText.Similarity(title, x.Title) })
            .Where(x => x.Score >= .48d)
            .OrderByDescending(x => x.Score)
            .FirstOrDefault();
        var habit = context.Habits
            .Select(x => new { x.Id, Score = NarrativeText.Similarity(title, x.Title) })
            .Where(x => x.Score >= .46d)
            .OrderByDescending(x => x.Score)
            .FirstOrDefault();

        if (kind == NarrativeTargetKind.Habit && habit is not null)
        {
            return habit.Id;
        }
        if (task is null)
        {
            return habit?.Id;
        }
        if (habit is null)
        {
            return task.Id;
        }
        return habit.Score > task.Score + .08d ? habit.Id : task.Id;
    }

    private static ClassificationAdvice LocalClassify(string text)
    {
        var value = text.Trim();
        var lower = value.ToLowerInvariant();
        var habit = ContainsAny(lower, "every day", "daily", "habit", "هر روز", "روزانه", "عادت");
        var goal = ContainsAny(lower, "i want to", "become", "learn", "می خواهم", "می‌خواهم", "میخوام", "یاد بگیر", "هدف");
        var concern = ContainsAny(lower, "worried", "worry", "anxious", "concern", "نگران", "نگرانی", "اضطراب", "دلشوره");
        var memory = ContainsAny(lower, "memory", "remember when", "خاطره", "یادم میاد", "یادم آمد", "به یاد دارم");
        var note = ContainsAny(lower, "note", "remember", "یادداشت", "به خاطر بسپار");
        var type = habit
            ? BrainDumpClassification.Habit
            : goal
                ? BrainDumpClassification.Goal
                : concern
                    ? BrainDumpClassification.Concern
                    : memory
                        ? BrainDumpClassification.Memory
                        : note
                            ? BrainDumpClassification.Note
                            : BrainDumpClassification.Task;
        var priority = ContainsAny(lower, "urgent", "asap", "فوری", "ضروری")
            ? TaskPriority.Critical
            : ContainsAny(lower, "important", "مهم") ? TaskPriority.High : TaskPriority.Medium;
        LifeArea? area = LifeAreaCatalog.InferFromText(value);
        return new ClassificationAdvice(type, NarrativeText.BuildReminderTitle(value), null, priority, area, .6m, "Local rules");
    }

    private static PlanningAdvice LocalPlan(PlanningContext context, string language)
    {
        var fa = language.StartsWith("fa", StringComparison.OrdinalIgnoreCase);
        var items = new List<PlanningItem>();
        var remaining = context.HasCapacityLimit ? context.AvailableMinutes : int.MaxValue;

        foreach (var task in context.Tasks.OrderByDescending(x => x.LocalScore))
        {
            if (remaining < task.MinimumSessionMinutes)
            {
                continue;
            }
            var minutes = Math.Min(task.EstimatedMinutes, remaining);
            if (minutes < task.EstimatedMinutes && !task.CanBeSplit)
            {
                continue;
            }
            minutes = Math.Max(task.MinimumSessionMinutes, minutes);
            items.Add(new PlanningItem(
                task.Id,
                items.Count < 3 ? PlanItemType.TopPriority : PlanItemType.RecommendedTask,
                task.Title,
                items.Count + 1,
                context.HasCapacityLimit
                    ? (fa ? "براساس اولویت، موعد و ظرفیت تنظیم‌شده امروز" : "Based on priority, due date, and today's configured capacity")
                    : (fa ? "براساس اولویت و موعد" : "Based on priority and due date"),
                minutes));
            remaining -= minutes;
            if (remaining <= 0 || items.Count >= 5)
            {
                break;
            }
        }

        if (items.Count == 0 && context.Goals.Count > 0 && remaining >= 10)
        {
            var goal = context.Goals.OrderByDescending(x => x.Importance).First();
            var minutes = Math.Min(20, remaining);
            items.Add(new PlanningItem(
                goal.Id,
                PlanItemType.GoalStep,
                goal.Title,
                1,
                fa ? "یک گام کوچک و مشخص برای این هدف تعریف کن" : "Define one small concrete step for this goal",
                minutes));
            remaining -= minutes;
        }

        foreach (var habit in context.Habits.Where(x => !x.CompletedToday))
        {
            if (remaining < 5 || items.Count >= 7)
            {
                break;
            }
            var minutes = Math.Min(10, remaining);
            items.Add(new PlanningItem(
                habit.Id,
                PlanItemType.SuggestedHabit,
                habit.Title,
                items.Count + 1,
                fa ? "برای حفظ پیوستگی عادت" : "To protect habit consistency",
                minutes));
            remaining -= minutes;
        }

        return new PlanningAdvice(
            fa ? "برنامه با قواعد محلی و بدون حدس درباره زندگی تو ساخته شد." : "The plan was built locally without guessing about your life.",
            items,
            "Local rules",
            false);
    }

    private static ReviewAdvice LocalReview(ReviewContext context, string language)
    {
        var fa = language.StartsWith("fa", StringComparison.OrdinalIgnoreCase);
        var observations = fa
            ? $"این هفته {context.CompletedTaskCount} کار تکمیل شد و وضعیت {context.MissedActivityCount} فعالیت ناموفق یا عقب‌افتاده ثبت شده است."
            : $"You completed {context.CompletedTaskCount} tasks and have {context.MissedActivityCount} missed or overdue activities this week.";
        var recommendations = fa
            ? "یک تغییر کوچک و قابل‌اندازه‌گیری برای هفته بعد انتخاب کن؛ علت‌ها فقط پس از ثبت بازخورد تو مشخص می‌شوند."
            : "Choose one small measurable change for next week; causes remain unknown until you provide feedback.";
        return new ReviewAdvice(observations, recommendations, "Local rules", false);
    }

    private static AssistantAdvice LocalAssistant(AssistantContext context, string message, string language)
    {
        var fa = language.StartsWith("fa", StringComparison.OrdinalIgnoreCase);
        var normalized = message.Trim().ToLowerInvariant();
        string response;

        if (ContainsAny(normalized, "خسته", "فرسوده", "بی‌حال", "انرژی ندارم", "tired", "exhausted", "low energy"))
        {
            response = fa
                ? "متوجه شدم امروز احساس خستگی داشتی. برای اینکه درست بفهمم و اگر خواستی در حافظه ثبتش کنم، علتش بیشتر فشار کار بود، کم‌خوابی، مسیر برگشت یا چیز دیگری؟"
                : "I understand that you felt tired today. To understand it accurately and save it only if you choose, was it mainly work pressure, lack of sleep, the commute, or something else?";
        }
        else if (ContainsAny(normalized, "میام خونه", "می‌رسم خونه", "میرسم خونه", "میام خانه", "از سر کار", "coming home", "get home", "leaving work"))
        {
            response = fa
                ? "متوجه شدم که در مسیر برگشت از کار به خانه هستی. بعد از رسیدن بیشتر به استراحت نیاز داری یا می‌خواهی یک کار سبک هم برای امشب انتخاب کنیم؟"
                : "I understand that you are on your way home from work. After you arrive, do you mainly need rest, or should we choose one light task for tonight?";
        }
        else if (ContainsAny(normalized, "برنامه", "کارها", "چه کار کنم", "امروز چی", "plan", "tasks", "what should i do"))
        {
            var openMinutes = context.Tasks.Sum(x => x.EstimatedMinutes);
            response = context.HasCapacityLimit
                ? (fa
                    ? $"برای برنامه‌ریزی، {context.Tasks.Count} کار باز با مجموع تقریبی {openMinutes} دقیقه داری و سقف اختیاری امروز {context.DailyAvailableMinutes} دقیقه است. بازه آزاد و سطح انرژی‌ات را بگو تا برنامه واقع‌بینانه بچینیم."
                    : $"For planning, you have {context.Tasks.Count} open tasks totaling about {openMinutes} minutes, and today's optional cap is {context.DailyAvailableMinutes} minutes. Tell me your free window and energy level so we can build a realistic plan.")
                : (fa
                    ? $"برای برنامه‌ریزی، {context.Tasks.Count} کار باز داری. بازه آزاد و سطح انرژی‌ات را بگو تا بدون ساختن محدودیت فرضی، یک برنامه سبک یا کامل پیشنهاد بدهم."
                    : $"For planning, you have {context.Tasks.Count} open tasks. Tell me your free window and energy level so I can suggest a light or full plan without inventing a time limit.");
        }
        else if (ContainsAny(normalized, "سلام", "خوبی", "hello", "hi "))
        {
            response = fa
                ? "سلام. امروز دوست داری درباره وضعیتت حرف بزنیم، برنامه‌ات را مرتب کنیم یا چیزی را دقیق در حافظه ثبت کنیم؟"
                : "Hello. Would you like to talk about how you are doing, organize your plan, or record something accurately in memory?";
        }
        else
        {
            response = fa
                ? "متوجه شدم. دوست داری درباره‌اش بیشتر صحبت کنیم، آن را به حافظه بسپاریم، یا بر اساسش یک اقدام مشخص بسازیم؟"
                : "I understand. Would you like to discuss it further, save it to memory, or turn it into a specific action?";
        }

        return new AssistantAdvice(
            response,
            "Local rules",
            false,
            fa ? "پاسخ محلی مکالمه‌ای؛ بدون ادعای ذخیره یا استنتاج تأییدنشده" : "Conversational local response; no claim of saving or unconfirmed inference",
            null);
    }

    private static string LocalTodaySummary(AssistantContext context, string language)
    {
        var fa = language.StartsWith("fa", StringComparison.OrdinalIgnoreCase);
        var openTasks = context.Tasks.Count;
        var completedHabits = context.Habits.Count(x => x.CompletedToday);
        var openHabits = Math.Max(0, context.Habits.Count - completedHabits);
        var focus = context.Tasks
            .OrderByDescending(x => x.Priority)
            .ThenBy(x => x.DueDateUtc ?? DateTimeOffset.MaxValue)
            .FirstOrDefault()?.Title;

        if (fa)
        {
            var summary = $"امروز {openTasks} کار باز و {openHabits} عادت انجام‌نشده داری؛ {completedHabits} عادت هم انجام شده است.";
            return string.IsNullOrWhiteSpace(focus)
                ? $"{summary} لازم نیست روز را شلوغ کنی؛ یک قدم کوچک کافی است."
                : $"{summary} برای شروع می‌توانی فقط روی «{focus}» تمرکز کنی.";
        }

        var english = $"Today you have {openTasks} open tasks and {openHabits} unfinished habits; {completedHabits} habits are already complete.";
        return string.IsNullOrWhiteSpace(focus)
            ? $"{english} The day does not need to be crowded; one small step is enough."
            : $"{english} A calm next focus could be '{focus}'.";
    }

    private Task LogFallbackAsync(string operation, Exception exception, CancellationToken ct) =>
        diagnostics.LogAsync(
            DiagnosticLevel.Warning,
            "AI",
            "LocalFallbackActivated",
            exception.Message,
            new Dictionary<string, object?>
            {
                ["operation"] = operation,
                ["failureType"] = exception.GetType().Name
            },
            exception,
            ct);

    private async Task<AiProviderException> CreateProviderExceptionAsync(
        string providerName,
        HttpResponseMessage response,
        string body,
        CancellationToken ct)
    {
        var statusCode = (int)response.StatusCode;
        var providerMessage = TryReadProviderMessage(body);
        var (code, message) = statusCode switch
        {
            400 => ("BadRequest", $"{providerName} rejected the request. Check the selected model and provider settings."),
            401 => ("InvalidApiKey", $"{providerName} rejected the API key."),
            403 => ("Forbidden", $"{providerName} denied access. Check API key restrictions, account permissions, and provider availability for the current network region."),
            404 => ("ModelNotFound", $"The selected {providerName} model or endpoint was not found."),
            408 => ("Timeout", $"{providerName} did not respond in time."),
            429 => ("QuotaExceeded", $"{providerName} rate limit or quota was exceeded."),
            >= 500 => ("ProviderUnavailable", $"{providerName} is temporarily unavailable."),
            _ => ("HttpError", $"{providerName} returned HTTP {statusCode}.")
        };

        await diagnostics.LogAsync(
            DiagnosticLevel.Error,
            "AI",
            "ProviderHttpFailure",
            message,
            new Dictionary<string, object?>
            {
                ["provider"] = providerName,
                ["httpStatus"] = statusCode,
                ["failureCode"] = code,
                ["contentType"] = response.Content.Headers.ContentType?.MediaType ?? string.Empty,
                ["providerMessage"] = providerMessage
            },
            ct: ct);

        return new AiProviderException(code, message, statusCode);
    }

    private static string TryReadProviderMessage(string body)
    {
        if (string.IsNullOrWhiteSpace(body) ||
            body.Contains("<!DOCTYPE", StringComparison.OrdinalIgnoreCase) ||
            body.Contains("<html", StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.TryGetProperty("error", out var error))
            {
                if (error.ValueKind == JsonValueKind.Object &&
                    error.TryGetProperty("message", out var message) &&
                    message.ValueKind == JsonValueKind.String)
                {
                    return Limit(message.GetString(), 500, string.Empty);
                }
                if (error.ValueKind == JsonValueKind.String)
                {
                    return Limit(error.GetString(), 500, string.Empty);
                }
            }
        }
        catch (JsonException)
        {
        }

        return string.Empty;
    }

    private static string RuntimeProviderName(AiProviderConfiguration configuration) => configuration.Kind switch
    {
        AiProviderKind.ZistaraFree => "Zistara Free AI",
        AiProviderKind.Gemini => "Gemini",
        AiProviderKind.OpenAI => "OpenAI",
        AiProviderKind.OpenRouter => "OpenRouter",
        AiProviderKind.Cloudflare => "Cloudflare Workers AI",
        AiProviderKind.Ollama => "Ollama",
        AiProviderKind.CustomOpenAiCompatible => "Custom OpenAI-compatible",
        _ => "Local rules"
    };

    private static string SafeHost(string baseUrl) =>
        baseUrl.StartsWith("puter://", StringComparison.OrdinalIgnoreCase)
            ? "puter.com"
            : Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri)
                ? uri.Host
                : string.Empty;


    private void SetConnected(AiProviderConfiguration configuration)
    {
        _current = new AiRuntimeSnapshot(
            RuntimeProviderName(configuration),
            configuration.Model,
            true,
            false,
            string.Empty,
            clock.UtcNow);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void SetLocal(string error)
    {
        _current = new AiRuntimeSnapshot(
            "Local rules",
            "local",
            false,
            true,
            error,
            clock.UtcNow);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static TEnum ParseEnum<TEnum>(string? value, TEnum fallback) where TEnum : struct, Enum =>
        Enum.TryParse<TEnum>(value, true, out var parsed) ? parsed : fallback;

    private static TEnum ParseEnum<TEnum>(JsonElement value, TEnum fallback) where TEnum : struct, Enum
    {
        if (value.ValueKind == JsonValueKind.String)
        {
            return ParseEnum(value.GetString(), fallback);
        }

        if (value.ValueKind == JsonValueKind.Number &&
            value.TryGetInt32(out var numeric) &&
            Enum.IsDefined(typeof(TEnum), numeric))
        {
            return (TEnum)Enum.ToObject(typeof(TEnum), numeric);
        }

        if (value.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in value.EnumerateObject())
            {
                if (property.Name.Equals("value", StringComparison.OrdinalIgnoreCase) ||
                    property.Name.Equals("name", StringComparison.OrdinalIgnoreCase) ||
                    property.Name.Equals("kind", StringComparison.OrdinalIgnoreCase) ||
                    property.Name.Equals("type", StringComparison.OrdinalIgnoreCase))
                {
                    return ParseEnum(property.Value, fallback);
                }
            }
        }

        if (value.ValueKind == JsonValueKind.Array)
        {
            var first = value.EnumerateArray().FirstOrDefault();
            return first.ValueKind == JsonValueKind.Undefined ? fallback : ParseEnum(first, fallback);
        }

        return fallback;
    }

    private static string CleanJson(string value)
    {
        var trimmed = value.Trim();
        if (trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewLine = trimmed.IndexOf('\n');
            var lastFence = trimmed.LastIndexOf("```", StringComparison.Ordinal);
            if (firstNewLine >= 0 && lastFence > firstNewLine)
            {
                trimmed = trimmed[(firstNewLine + 1)..lastFence].Trim();
            }
        }
        return trimmed;
    }

    private static string JsonText(JsonElement value)
    {
        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? string.Empty,
            JsonValueKind.Array => string.Join(Environment.NewLine, value.EnumerateArray().Select(x =>
                x.ValueKind == JsonValueKind.String ? $"• {x.GetString()}" : $"• {x}")),
            JsonValueKind.Object => value.ToString(),
            _ => string.Empty
        };
    }

    private static bool ContainsAny(string text, params string[] values) => values.Any(text.Contains);
    private static string Limit(string? value, int max, string fallback)
    {
        var text = string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        return text.Length <= max ? text : text[..max];
    }
    private static string? LimitNullable(string? value, int max) =>
        string.IsNullOrWhiteSpace(value) ? null : Limit(value, max, string.Empty);

    private sealed class AiProviderException(
        string code,
        string message,
        int? httpStatus = null) : Exception(message)
    {
        public string Code { get; } = code;
        public int? HttpStatus { get; } = httpStatus;
    }

    private sealed record ChatInput(
        string ContextJson,
        IReadOnlyList<AssistantConversationTurn> History,
        string Message);
    private sealed record ProviderResult<T>(T Value, string Provider);
    private sealed record ProviderTextResult(string Text, string Provider);
    private sealed record ConnectionDto(bool Ok, string Message);
    private sealed record TodaySummaryDto(string Summary);
    private sealed record ClassificationDto(
        JsonElement Type,
        string Title,
        string? Description,
        JsonElement Priority,
        JsonElement LifeArea,
        decimal Confidence);
    private sealed record NarrativeDto(IReadOnlyList<NarrativeEventDto>? Events);
    private sealed record NarrativeEventDto(
        string Title,
        string Details,
        string SourceEvidence,
        JsonElement TargetKind,
        JsonElement State,
        string? MatchedEntityId,
        int? DateOffsetDays,
        decimal Confidence);
    private sealed record PlanningDto(string Summary, IReadOnlyList<PlanningItemDto>? Items);
    private sealed record PlanningItemDto(
        string SourceId,
        JsonElement ItemType,
        string Title,
        int Rank,
        string Reason,
        int PlannedMinutes);
    private sealed record ReviewDto(JsonElement Observations, JsonElement Recommendations);
    private sealed record AssistantDto(
        string Message,
        string EvidenceSummary,
        MemoryProposalDto? ProposedMemory);
    private sealed record MemoryProposalDto(
        string Title,
        string OriginalText,
        string Summary,
        JsonElement Kind,
        JsonElement Scope,
        JsonElement FactStatus,
        decimal Confidence,
        DateTimeOffset? ValidUntilUtc);
}
