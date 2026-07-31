using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Abstractions;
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
    LocalizationService text,
    IClock clock) : BaseViewModel
{
    public ObservableCollection<AssistantChatMessage> Messages { get; } = new();

    [ObservableProperty] private string _message = string.Empty;
    [ObservableProperty] private string _providerStatus = string.Empty;
    [ObservableProperty] private string _proposalTitle = string.Empty;
    [ObservableProperty] private string _proposalSummary = string.Empty;
    [ObservableProperty] private bool _hasMemoryProposal;
    private MemoryProposal? _pendingProposal;

    [RelayCommand]
    private Task SendAsync() => RunAsync(async () =>
    {
        var value = Message.Trim();
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        var explicitSaveRequested = IsExplicitSaveRequest(value);
        var recentUserContext = string.Join(Environment.NewLine, Messages
            .Where(x => x.IsUser)
            .TakeLast(3)
            .Select(x => x.Text));
        Messages.Add(new AssistantChatMessage(value, true, string.Empty, string.Empty, clock.LocalNow));
        Message = string.Empty;
        var context = await contextBuilder.BuildAsync();
        var conversation = Messages
            .Take(Math.Max(0, Messages.Count - 1))
            .TakeLast(10)
            .Select(x => new AssistantConversationTurn(
                x.IsUser ? "user" : "assistant",
                x.Text))
            .ToArray();
        context = context with { Conversation = conversation };
        var advice = await assistant.AskAsync(context, value, text.Language, CancellationToken.None);
        Messages.Add(new AssistantChatMessage(
            advice.Message,
            false,
            advice.Provider,
            advice.EvidenceSummary,
            clock.LocalNow));

        if (explicitSaveRequested)
        {
            await SaveExplicitTextAsync(value, advice.ProposedMemory, recentUserContext);
            _pendingProposal = null;
            HasMemoryProposal = false;
            ProposalTitle = string.Empty;
            ProposalSummary = string.Empty;
            ProviderStatus = text["MemorySavedDirectly"];
        }
        else
        {
            ProviderStatus = advice.IsAiGenerated
                ? $"{text["GeneratedBy"]}: {advice.Provider}"
                : text["GeneratedLocally"];
            _pendingProposal = advice.ProposedMemory;
            HasMemoryProposal = _pendingProposal is not null;
            ProposalTitle = _pendingProposal?.Title ?? string.Empty;
            ProposalSummary = _pendingProposal?.Summary ?? string.Empty;
        }

        lifeContext.MarkMeaningfulActivity();
    });

    [RelayCommand]
    private Task SaveMessageMemoryAsync(AssistantChatMessage? message) => RunAsync(async () =>
    {
        if (message is null || !message.IsUser || string.IsNullOrWhiteSpace(message.Text))
        {
            return;
        }
        await SaveExplicitTextAsync(message.Text, null, null);
        ProviderStatus = text["MemorySavedDirectly"];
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
        AppDiagnostics.Write(
            DiagnosticLevel.Information,
            "Memory",
            "MemoryCreated",
            properties: new Dictionary<string, object?>
            {
                ["memoryId"] = memory.Id,
                ["source"] = "ConfirmedAiProposal"
            });
        _pendingProposal = null;
        HasMemoryProposal = false;
        ProposalTitle = string.Empty;
        ProposalSummary = string.Empty;
        ProviderStatus = text["MemorySavedAfterConfirmation"];
        lifeContext.MarkMeaningfulActivity();
    });

    [RelayCommand]
    private void RejectMemoryProposal()
    {
        _pendingProposal = null;
        HasMemoryProposal = false;
        ProposalTitle = string.Empty;
        ProposalSummary = string.Empty;
    }

    [RelayCommand]
    private void ClearConversation()
    {
        Messages.Clear();
        RejectMemoryProposal();
        ProviderStatus = string.Empty;
    }

    private async Task SaveExplicitTextAsync(string value, MemoryProposal? proposal, string? fallbackContext)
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
        var title = proposal?.Title;
        if (string.IsNullOrWhiteSpace(title))
        {
            title = clean.Length <= 80 ? clean : $"{clean[..77]}...";
        }
        var summary = string.IsNullOrWhiteSpace(proposal?.Summary) ? clean : proposal!.Summary;
        var memory = await memoryService.CreateExplicitAsync(
            title,
            clean,
            summary,
            proposal?.Kind ?? MemoryKind.Memory,
            proposal?.Scope ?? MemoryScope.LongTerm,
            MemorySensitivity.Private,
            4,
            null,
            proposal?.ValidUntilUtc);
        AppDiagnostics.Write(
            DiagnosticLevel.Information,
            "Memory",
            "MemoryCreated",
            properties: new Dictionary<string, object?>
            {
                ["memoryId"] = memory.Id,
                ["source"] = "ExplicitChatInstruction"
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
}
