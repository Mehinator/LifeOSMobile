using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LifeOS.Application.Abstractions;
using LifeOS.Domain.Enums;

namespace LifeOS.Mobile.Services;

public sealed class DeviceAiClient(
    HttpClient httpClient,
    IAiProviderStore providerStore,
    IUserPrivacySettings privacySettings,
    IClock clock,
    IDiagnosticLogger diagnostics) :
    IBrainDumpClassifier,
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
        "Local rules",
        "local",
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
                Never convert an assumption into a fact. Classify the supplied text as Task, Goal, Habit, or Note.
                Keep the title concise. Use only these priority values: Low, Medium, High, Critical.
                Use only these life areas when supported by the text: Career, Health, Learning, PersonalDevelopment.
                If the area is unknown, return null. Return JSON only.
                """,
                payload,
                ct);

            var classification = Enum.TryParse<BrainDumpClassification>(result.Value.Type, true, out var parsedType)
                ? parsedType
                : BrainDumpClassification.Note;
            var priority = Enum.TryParse<TaskPriority>(result.Value.Priority, true, out var parsedPriority)
                ? parsedPriority
                : TaskPriority.Medium;
            LifeArea? area = Enum.TryParse<LifeArea>(result.Value.LifeArea, true, out var parsedArea)
                ? parsedArea
                : null;

            return new ClassificationAdvice(
                classification,
                Limit(result.Value.Title, 120, ShortTitle(text)),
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
        if (!privacySettings.AiProcessingAllowed)
        {
            SetLocal("AI processing consent is disabled.");
            return LocalAssistant(context, message, language);
        }

        try
        {
            var payload = JsonSerializer.Serialize(new { message, context }, JsonOptions);
            var result = await GenerateStructuredAsync<AssistantDto>(
                "ask_zistara",
                """
                You are Zistara, a personal life assistant with strict truth rules.
                The current time and date are exactly those supplied in context. Never estimate the clock yourself.
                ExplicitFact, ImportedFact, and ConfirmedInference may be treated as facts.
                ObservedPattern must be described as an observed pattern. Inference must never be stated as fact.
                Never guess motives. For example, learning a language does not imply migration, travel, work, or study.
                Use the supplied conversation history to understand follow-up questions. Do not answer each message as an unrelated new conversation.
                If required information is missing, ask one focused question or provide clearly labeled alternatives.
                Consider actual tasks, goals, habits, morning check-in, time, absence, confirmed memories, the Life Wheel self-assessment, and prior turns.
                Life Wheel values are self-reported current satisfaction, importance, target, and focus. Use them only as stated and never silently change them.
                Only consider daily capacity when hasCapacityLimit is true. When it is false, never mention or invent a capacity limit.
                Do not invent exact clock slots when no availability blocks are supplied. You may suggest durations or ask the user for their free windows.
                A proposedMemory is only a draft and will require user confirmation. Do not claim it was saved.
                Return JSON only with message, evidenceSummary, and optional proposedMemory.
                """,
                payload,
                ct);

            MemoryProposal? proposal = null;
            if (result.Value.ProposedMemory is { } memory &&
                !string.IsNullOrWhiteSpace(memory.Title) &&
                !string.IsNullOrWhiteSpace(memory.OriginalText))
            {
                proposal = new MemoryProposal(
                    Limit(memory.Title, 120, "Memory"),
                    Limit(memory.OriginalText, 1000, message),
                    Limit(memory.Summary, 500, memory.Title),
                    ParseEnum(memory.Kind, MemoryKind.Memory),
                    ParseEnum(memory.Scope, MemoryScope.Working),
                    ParseEnum(memory.FactStatus, FactStatus.Inference),
                    Math.Clamp(memory.Confidence, 0m, 1m),
                    memory.ValidUntilUtc);
            }

            return new AssistantAdvice(
                Limit(result.Value.Message, 3000, string.Empty),
                result.Provider,
                true,
                Limit(result.Value.EvidenceSummary, 1200, string.Empty),
                proposal);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await LogFallbackAsync("AskZistara", ex, ct);
            SetLocal(ex.Message);
            return LocalAssistant(context, message, language);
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
                "connection_test",
                "Return JSON with ok=true and a short message. Do not include any other data.",
                "{\"ping\":\"zistara\"}",
                ct,
                configuration);
            var success = result.Value.Ok;
            return new AiConnectionTestResult(success, result.Value.Message, result.Provider, configuration.Model);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            SetLocal(ex.Message);
            var code = ex is AiProviderException providerException
                ? providerException.Code
                : "UnexpectedError";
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

        var json = configuration.Kind == AiProviderKind.Gemini
            ? await CallGeminiAsync(configuration, combined, ct)
            : await CallOpenAiCompatibleAsync(configuration, combined, ct);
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
        return new ProviderResult<T>(value, configuration.DisplayName);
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
        var endpoint = $"{configuration.BaseUrl.TrimEnd('/')}/chat/completions";
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        if (!string.IsNullOrWhiteSpace(configuration.ApiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", configuration.ApiKey);
        }

        request.Content = JsonContent.Create(new
        {
            model = configuration.Model,
            temperature = 0.2,
            messages = new[]
            {
                new { role = "system", content = "Return one valid JSON object only." },
                new { role = "user", content = prompt }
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

    private static ClassificationAdvice LocalClassify(string text)
    {
        var value = text.Trim();
        var lower = value.ToLowerInvariant();
        var habit = ContainsAny(lower, "every day", "daily", "habit", "هر روز", "روزانه", "عادت");
        var goal = ContainsAny(lower, "i want to", "become", "learn", "می خواهم", "میخوام", "یاد بگیر", "هدف");
        var note = ContainsAny(lower, "note", "remember", "memory", "یادداشت", "به خاطر بسپار", "خاطره");
        var type = habit ? BrainDumpClassification.Habit : goal ? BrainDumpClassification.Goal : note ? BrainDumpClassification.Note : BrainDumpClassification.Task;
        var priority = ContainsAny(lower, "urgent", "asap", "فوری", "ضروری")
            ? TaskPriority.Critical
            : ContainsAny(lower, "important", "مهم") ? TaskPriority.High : TaskPriority.Medium;
        LifeArea? area = ContainsAny(lower, "exercise", "health", "ورزش", "سلامت")
            ? LifeArea.Health
            : ContainsAny(lower, "english", "book", "learn", "study", "انگلیسی", "کتاب", "یادگیری", "مطالعه")
                ? LifeArea.Learning
                : null;
        return new ClassificationAdvice(type, ShortTitle(value), null, priority, area, .6m, "Local rules");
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

    private static string SafeHost(string baseUrl) =>
        Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri)
            ? uri.Host
            : string.Empty;

    private void SetConnected(AiProviderConfiguration configuration)
    {
        _current = new AiRuntimeSnapshot(
            configuration.DisplayName,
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
    private static string ShortTitle(string text) => text.Length <= 80 ? text : $"{text[..77]}...";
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

    private sealed record ProviderResult<T>(T Value, string Provider);
    private sealed record ConnectionDto(bool Ok, string Message);
    private sealed record ClassificationDto(
        string Type,
        string Title,
        string? Description,
        string Priority,
        string? LifeArea,
        decimal Confidence);
    private sealed record PlanningDto(string Summary, IReadOnlyList<PlanningItemDto>? Items);
    private sealed record PlanningItemDto(
        string SourceId,
        string ItemType,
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
        string Kind,
        string Scope,
        string FactStatus,
        decimal Confidence,
        DateTimeOffset? ValidUntilUtc);
}
