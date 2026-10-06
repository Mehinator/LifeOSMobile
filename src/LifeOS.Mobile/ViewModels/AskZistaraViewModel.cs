using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Abstractions;
using LifeOS.Application.Models;
using LifeOS.Application.Services;
using LifeOS.Domain.Enums;
using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.ViewModels;

public sealed record AssistantChatMessage(
    string Text,
    bool IsUser,
    string Provider,
    string Evidence,
    DateTimeOffset CreatedAt);

public sealed partial class AskZistaraViewModel(
    IPersonalAssistant assistant,
    PersonalAssistantContextBuilder contextBuilder,
    MemoryService memoryService,
    LifeContextService lifeContext,
    LifeGraphCaptureService graphCapture,
    NarrativeCaptureService narrativeCapture,
    LocalizationService text,
    IAiRuntimeStatus aiStatus,
    IClock clock) : BaseViewModel
{
    private sealed record PendingMemoryCapture(
        string SourceText,
        MemoryProposal? Proposal,
        DateTimeOffset StartedAtUtc);

    private sealed record StructuredMemory(
        string Title,
        string OriginalText,
        string Summary,
        MemoryKind Kind,
        MemoryScope Scope,
        DateTimeOffset? OccurredAtUtc,
        DateTimeOffset? ValidUntilUtc);

    public ObservableCollection<AssistantChatMessage> Messages { get; } = new();

    [ObservableProperty] private string _message = string.Empty;
    [ObservableProperty] private string _providerStatus = string.Empty;
    [ObservableProperty] private string _proposalTitle = string.Empty;
    [ObservableProperty] private string _proposalSummary = string.Empty;
    [ObservableProperty] private bool _hasMemoryProposal;
    [ObservableProperty] private bool _isWaitingForMemoryDetail;
    [ObservableProperty] private string _captureReceipt = string.Empty;
    [ObservableProperty] private bool _hasCaptureReceipt;
    [ObservableProperty] private Guid? _captureReceiptEntryId;
    private MemoryProposal? _pendingProposal;
    private PendingMemoryCapture? _pendingCapture;

    [RelayCommand]
    private Task SendAsync() => RunAsync(async () =>
    {
        var value = Message.Trim();
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        var recentUserContext = string.Join(Environment.NewLine, Messages
            .Where(x => x.IsUser)
            .TakeLast(3)
            .Select(x => x.Text));
        Messages.Add(new AssistantChatMessage(value, true, string.Empty, string.Empty, clock.LocalNow));
        Message = string.Empty;

        if (_pendingCapture is not null)
        {
            await CompletePendingCaptureAsync(value);
            lifeContext.MarkMeaningfulActivity();
            return;
        }

        var explicitSaveRequested = IsExplicitSaveRequest(value);
        var context = await contextBuilder.BuildAsync();
        context = MinimizeContext(context, value);
        var conversation = Messages
            .Take(Math.Max(0, Messages.Count - 1))
            .TakeLast(4)
            .Select(x => new AssistantConversationTurn(
                x.IsUser ? "user" : "assistant",
                x.Text))
            .ToArray();
        context = context with { Conversation = conversation };

        var advice = await assistant.AskAsync(context, value, text.Language, CancellationToken.None);
        if (explicitSaveRequested)
        {
            await BeginMemoryCaptureAsync(value, advice.ProposedMemory, recentUserContext);
            ClearProposal();
        }
        else
        {
            AddAssistantMessage(
                advice.Message,
                advice.IsAiGenerated ? advice.Provider : text["LocalResponse"],
                advice.EvidenceSummary);
            ProviderStatus = BuildProviderStatus(advice);
            _pendingProposal = advice.ProposedMemory;
            HasMemoryProposal = _pendingProposal is not null;
            ProposalTitle = _pendingProposal?.Title ?? string.Empty;
            ProposalSummary = _pendingProposal?.Summary ?? string.Empty;
        }

        if (advice.IsAiGenerated && ShouldAnalyzeForCapture(value))
        {
            try
            {
                var capture = await narrativeCapture.CaptureAndApplyAsync(value, text.Language);
                CaptureReceipt = capture.Receipt.Summary;
                CaptureReceiptEntryId = capture.EntryId;
                HasCaptureReceipt = capture.Receipt.Items.Any(x =>
                    x.Action is not NarrativeReceiptAction.KeptAsCapture and not NarrativeReceiptAction.DuplicateIgnored);
            }
            catch
            {
                CaptureReceipt = text["ChatCaptureNotApplied"];
                CaptureReceiptEntryId = null;
                HasCaptureReceipt = false;
            }
        }
        else
        {
            CaptureReceipt = string.Empty;
            CaptureReceiptEntryId = null;
            HasCaptureReceipt = false;
        }

        await graphCapture.CaptureAsync(value);
        lifeContext.MarkMeaningfulActivity();
    });

    [RelayCommand]
    private Task SaveMessageMemoryAsync(AssistantChatMessage? message) => RunAsync(async () =>
    {
        if (message is null || !message.IsUser || string.IsNullOrWhiteSpace(message.Text))
        {
            return;
        }

        await BeginMemoryCaptureAsync(message.Text, null, null);
        lifeContext.MarkMeaningfulActivity();
    });

    [RelayCommand]
    private Task SaveMemoryProposalAsync() => RunAsync(async () =>
    {
        if (_pendingProposal is null)
        {
            return;
        }
        var memory = await memoryService.SaveProposalAsync(_pendingProposal);
        LogMemoryCreated(memory.Id, "ConfirmedAiProposal");
        ClearProposal();
        ProviderStatus = text["MemorySavedAfterConfirmation"];
        AddAssistantMessage(
            string.Format(text["MemorySavedWithTitle"], memory.Title),
            text["ZistaraMemory"],
            string.Empty);
        lifeContext.MarkMeaningfulActivity();
    });

    [RelayCommand]
    private void RejectMemoryProposal() => ClearProposal();

    [RelayCommand]
    private void ClearConversation()
    {
        Messages.Clear();
        ClearProposal();
        _pendingCapture = null;
        IsWaitingForMemoryDetail = false;
        ProviderStatus = string.Empty;
        CaptureReceipt = string.Empty;
        CaptureReceiptEntryId = null;
        HasCaptureReceipt = false;
    }

    [RelayCommand]
    private Task UndoCaptureAsync() => RunAsync(async () =>
    {
        if (!CaptureReceiptEntryId.HasValue)
        {
            return;
        }

        var receipt = await narrativeCapture.UndoAsync(CaptureReceiptEntryId.Value, text.Language);
        CaptureReceipt = receipt.Summary;
        HasCaptureReceipt = false;
    });

    private static AssistantContext MinimizeContext(AssistantContext context, string message)
    {
        var normalized = NarrativeText.Normalize(message);
        var tokens = normalized
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(x => x.Length >= 3)
            .Where(x => x is not ("امروز" or "فردا" or "امشب" or "الان" or "برای" or "میخوام" or "میخواهم" or "باید" or "چی" or "چیه" or "what" or "today" or "tomorrow" or "want" or "need"))
            .Distinct(StringComparer.Ordinal)
            .Take(12)
            .ToArray();

        bool Matches(string value)
        {
            if (tokens.Length == 0 || string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var candidate = NarrativeText.Normalize(value);
            return tokens.Any(token => candidate.Contains(token, StringComparison.Ordinal));
        }

        var asksForTasks = ContainsAny(normalized, "کار", "وظیفه", "تسک", "برنامه", "task", "plan", "schedule");
        var asksForGoals = ContainsAny(normalized, "هدف", "goal");
        var asksForHabits = ContainsAny(normalized, "عادت", "روتین", "habit", "routine");
        var asksForMemories = ContainsAny(normalized, "یادت", "یادم", "قبلا", "قبلاً", "حافظه", "گفتم", "remember", "memory", "told you");
        var asksForWheel = ContainsAny(normalized, "چرخ زندگی", "تعادل", "حوزه زندگی", "life wheel", "balance");

        var tasks = context.Tasks
            .Where(x => Matches(x.Title) || asksForTasks)
            .Take(8)
            .ToArray();
        var goals = context.Goals
            .Where(x => Matches(x.Title) || asksForGoals)
            .Take(5)
            .ToArray();
        var habits = context.Habits
            .Where(x => Matches(x.Title) || asksForHabits)
            .Take(6)
            .ToArray();
        var memories = context.Memories
            .Where(x => Matches(x.Title) || Matches(x.Summary) || asksForMemories)
            .Take(5)
            .ToArray();
        var lifeWheel = asksForWheel ? context.LifeWheel.Take(8).ToArray() : Array.Empty<AssistantLifeDomain>();

        return context with
        {
            Tasks = tasks,
            Goals = goals,
            Habits = habits,
            Memories = memories,
            LifeWheel = lifeWheel,
            Conversation = Array.Empty<AssistantConversationTurn>()
        };
    }

    private static bool ShouldAnalyzeForCapture(string value)
    {
        var trimmed = value.TrimEnd();
        if (trimmed.EndsWith("?", StringComparison.Ordinal) ||
            trimmed.EndsWith("؟", StringComparison.Ordinal))
        {
            return false;
        }

        var normalized = NarrativeText.Normalize(value);
        if (normalized.Length == 0)
        {
            return false;
        }

        string[] markers =
        [
            "باید", "میخوام", "می خواهم", "میخواهم", "میخام", "می خوام", "می خواستم",
            "یادم نره", "انجام دادم", "انجام شد", "کردم", "رفتم", "گرفتم", "خریدم",
            "نتونستم", "نتوانستم", "نشد", "بسته بود", "لغو شد", "موکول", "فردا", "امشب",
            "هر روز", "هر شب", "هر هفته", "عادت", "برنامه ریزی", "برنامه", "ساعت",
            "i need", "i want", "i will", "i did", "done", "could not", "tomorrow", "tonight",
            "every day", "every night", "schedule", "plan"
        ];
        return markers.Any(marker => normalized.Contains(marker, StringComparison.Ordinal));
    }

    private async Task BeginMemoryCaptureAsync(
        string value,
        MemoryProposal? proposal,
        string? fallbackContext)
    {
        var clean = ResolveMemorySource(value, proposal, fallbackContext);
        if (NeedsClarification(clean))
        {
            _pendingCapture = new PendingMemoryCapture(clean, proposal, clock.UtcNow);
            IsWaitingForMemoryDetail = true;
            ProviderStatus = text["MemoryAwaitingDetail"];
            AddAssistantMessage(
                BuildClarificationQuestion(clean),
                text["ZistaraMemory"],
                text["MemoryNotSavedYet"]);
            return;
        }

        var structured = BuildStructuredMemory(clean, null, proposal);
        var memory = await SaveStructuredMemoryAsync(structured, "ExplicitChatInstruction");
        ProviderStatus = text["MemorySavedDirectly"];
        AddAssistantMessage(
            string.Format(text["MemorySavedWithTitle"], memory.Title),
            text["ZistaraMemory"],
            string.Empty);
    }

    private async Task CompletePendingCaptureAsync(string detail)
    {
        var capture = _pendingCapture;
        if (capture is null)
        {
            return;
        }

        if (IsCancelCapture(detail))
        {
            _pendingCapture = null;
            IsWaitingForMemoryDetail = false;
            ProviderStatus = text["MemoryCaptureCancelled"];
            AddAssistantMessage(text["MemoryCaptureCancelled"], text["ZistaraMemory"], string.Empty);
            return;
        }

        _pendingCapture = null;
        IsWaitingForMemoryDetail = false;
        var structured = BuildStructuredMemory(capture.SourceText, detail, capture.Proposal);
        var memory = await SaveStructuredMemoryAsync(structured, "ClarifiedChatMemory");
        ProviderStatus = text["MemorySavedAfterDetail"];
        AddAssistantMessage(
            string.Format(text["MemorySavedWithTitle"], memory.Title),
            text["ZistaraMemory"],
            text["MemorySavedFromConversation"]);
    }

    private async Task<LifeOS.Domain.Entities.MemoryNode> SaveStructuredMemoryAsync(
        StructuredMemory structured,
        string source)
    {
        var memory = await memoryService.CreateExplicitAsync(
            structured.Title,
            structured.OriginalText,
            structured.Summary,
            structured.Kind,
            structured.Scope,
            MemorySensitivity.Private,
            4,
            structured.OccurredAtUtc,
            structured.ValidUntilUtc);
        await graphCapture.CaptureAsync(structured.OriginalText, memory.Id);
        LogMemoryCreated(memory.Id, source);
        return memory;
    }

    private StructuredMemory BuildStructuredMemory(
        string clean,
        string? detail,
        MemoryProposal? proposal)
    {
        var normalizedDetail = string.IsNullOrWhiteSpace(detail) ? null : detail.Trim();
        var title = string.IsNullOrWhiteSpace(proposal?.Title)
            ? BuildMemoryTitle(clean)
            : proposal!.Title.Trim();
        var summary = normalizedDetail is not null
            ? BuildClarifiedSummary(clean, normalizedDetail)
            : string.IsNullOrWhiteSpace(proposal?.Summary)
                ? BuildMemorySummary(clean)
                : proposal!.Summary.Trim();
        var original = normalizedDetail is null
            ? clean
            : $"{clean}{Environment.NewLine}{text["MemoryDetailLabel"]}: {normalizedDetail}";
        var kind = proposal?.Kind ?? InferMemoryKind(clean);
        DateTimeOffset? occurredAt = IsEventLike(clean) ? clock.UtcNow : null;

        return new StructuredMemory(
            Limit(title, 120),
            Limit(original, 1400),
            Limit(summary, 700),
            kind,
            proposal?.Scope ?? MemoryScope.LongTerm,
            occurredAt,
            proposal?.ValidUntilUtc);
    }

    private string BuildMemoryTitle(string clean)
    {
        var normalized = clean.ToLowerInvariant();
        if (ContainsAny(normalized, "خسته", "فرسوده", "بی‌حال", "tired", "exhausted"))
        {
            return ContainsAny(normalized, "عصر", "evening", "afternoon")
                ? text["MemoryTitleEveningFatigue"]
                : text["MemoryTitleFatigue"];
        }
        if (ContainsAny(normalized, "استرس", "نگران", "اضطراب", "stress", "anxious", "worried"))
        {
            return text["MemoryTitleStress"];
        }
        if (ContainsAny(normalized, "صبح", "morning") && ContainsAny(normalized, "تمرکز", "focus"))
        {
            return text["MemoryTitleMorningFocus"];
        }
        if (ContainsAny(normalized, "از سر کار", "محل کار", "work") && ContainsAny(normalized, "خونه", "خانه", "home"))
        {
            return text["MemoryTitleWorkReturn"];
        }

        var words = clean
            .Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Take(8)
            .ToArray();
        var compact = string.Join(" ", words).Trim(' ', '.', '،', ',', ':', ';');
        return string.IsNullOrWhiteSpace(compact) ? text["MemoryKindMemory"] : compact;
    }

    private string BuildMemorySummary(string clean)
    {
        var normalized = clean.Trim().TrimEnd('.', '!', '؟', '?');
        return text.IsPersian
            ? $"کاربر بیان کرده است: {normalized}."
            : $"The user stated: {normalized}.";
    }

    private string BuildClarifiedSummary(string clean, string detail)
    {
        var normalized = clean.Trim().TrimEnd('.', '!', '؟', '?');
        return text.IsPersian
            ? $"{normalized}. علت یا زمینه‌ای که کاربر ثبت کرده است: {detail.Trim().TrimEnd('.', '!', '؟', '?')}."
            : $"{normalized}. The cause or context recorded by the user was: {detail.Trim().TrimEnd('.', '!', '?')}.";
    }

    private string BuildClarificationQuestion(string clean)
    {
        var normalized = clean.ToLowerInvariant();
        if (ContainsAny(normalized, "خسته", "فرسوده", "بی‌حال", "tired", "exhausted"))
        {
            return text["MemoryAskFatigueReason"];
        }
        if (ContainsAny(normalized, "استرس", "نگران", "اضطراب", "stress", "anxious", "worried"))
        {
            return text["MemoryAskStressContext"];
        }
        return text["MemoryAskContext"];
    }

    private string BuildProviderStatus(AssistantAdvice advice)
    {
        if (advice.IsAiGenerated)
        {
            return $"{text["GeneratedBy"]}: {advice.Provider}";
        }

        var error = aiStatus.Current.LastError.ToLowerInvariant();
        if (ContainsAny(error, "quota", "rate limit", "429", "سهمیه"))
        {
            return text["LocalFallbackQuota"];
        }
        if (ContainsAny(error, "denied access", "forbidden", "403", "دسترسی"))
        {
            return text["LocalFallbackAccess"];
        }
        if (ContainsAny(error, "not configured", "consent is disabled"))
        {
            return text["LocalFallbackNotConfigured"];
        }
        return text["LocalFallbackUnavailable"];
    }

    private static bool NeedsClarification(string value)
    {
        var normalized = value.ToLowerInvariant();
        var isState = ContainsAny(
            normalized,
            "خسته", "فرسوده", "بی‌حال", "استرس", "نگران", "اضطراب", "غمگین", "عصبانی", "بی‌حوصله",
            "tired", "exhausted", "stressed", "anxious", "sad", "angry", "low energy");
        var alreadyExplained = ContainsAny(
            normalized,
            "چون", "به دلیل", "علتش", "دلیلش", "because", "due to", "reason was");
        return isState && !alreadyExplained;
    }

    private static bool IsEventLike(string value)
    {
        var normalized = value.ToLowerInvariant();
        return ContainsAny(
            normalized,
            "امروز", "دیشب", "دیروز", "صبح", "ظهر", "عصر", "امشب", "الان", "ساعت",
            "today", "yesterday", "last night", "this morning", "this evening", "now", "at ");
    }

    private static MemoryKind InferMemoryKind(string value)
    {
        var normalized = value.ToLowerInvariant();
        if (IsEventLike(value) || ContainsAny(normalized, "خسته", "استرس", "نگران", "tired", "stressed"))
        {
            return MemoryKind.Event;
        }
        if (ContainsAny(normalized, "ترجیح", "دوست دارم", "بهتر تمرکز", "prefer", "focus better"))
        {
            return MemoryKind.Preference;
        }
        if (ContainsAny(normalized, "تصمیم گرفتم", "تصمیم", "decided", "decision"))
        {
            return MemoryKind.Decision;
        }
        return MemoryKind.Memory;
    }

    private string ResolveMemorySource(
        string value,
        MemoryProposal? proposal,
        string? fallbackContext)
    {
        var clean = StripSaveInstruction(value);
        if (string.IsNullOrWhiteSpace(clean) || IsGenericReference(clean))
        {
            clean = !string.IsNullOrWhiteSpace(proposal?.OriginalText)
                ? proposal!.OriginalText
                : !string.IsNullOrWhiteSpace(fallbackContext)
                    ? fallbackContext.Trim()
                    : value.Trim();
        }
        return clean;
    }

    private void AddAssistantMessage(string message, string provider, string evidence)
    {
        Messages.Add(new AssistantChatMessage(
            message,
            false,
            provider,
            evidence,
            clock.LocalNow));
    }

    private void ClearProposal()
    {
        _pendingProposal = null;
        HasMemoryProposal = false;
        ProposalTitle = string.Empty;
        ProposalSummary = string.Empty;
    }

    private static void LogMemoryCreated(Guid id, string source)
    {
        AppDiagnostics.Write(
            DiagnosticLevel.Information,
            "Memory",
            "MemoryCreated",
            properties: new Dictionary<string, object?>
            {
                ["memoryId"] = id,
                ["source"] = source
            });
    }

    private static bool IsExplicitSaveRequest(string value)
    {
        var normalized = value.ToLowerInvariant();
        return new[]
        {
            "ذخیره کن", "به خاطر بسپار", "یادت بمونه", "یادت بماند", "در حافظه", "حافظه ذخیره",
            "remember this", "save this", "store this", "remember that"
        }.Any(normalized.Contains);
    }

    private static bool IsGenericReference(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();
        return normalized.Length < 12 || new[]
        {
            "اینها", "این ها", "این موارد", "موارد بالا", "حرف های بالا", "حرف‌های بالا",
            "همه را", "همه رو", "them", "the above", "these items"
        }.Any(normalized.Contains);
    }

    private static bool IsCancelCapture(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();
        return normalized is "لغو" or "بیخیال" or "بی‌خیال" or "cancel" or "never mind";
    }

    private static string StripSaveInstruction(string value)
    {
        var result = value.Trim();
        foreach (var phrase in new[]
                 {
                     "این را در حافظه ذخیره کن", "این رو در حافظه ذخیره کن", "در حافظه ذخیره کن",
                     "به خاطر بسپار که", "به خاطر بسپار", "یادت بمونه که", "یادت بماند که",
                     "remember this:", "remember that", "save this:", "store this:"
                 })
        {
            result = result.Replace(phrase, string.Empty, StringComparison.OrdinalIgnoreCase).Trim(' ', ':', '،', ',');
        }
        return result;
    }

    private static bool ContainsAny(string textValue, params string[] values) =>
        values.Any(textValue.Contains);

    private static string Limit(string value, int max) =>
        value.Length <= max ? value : value[..max];
}
