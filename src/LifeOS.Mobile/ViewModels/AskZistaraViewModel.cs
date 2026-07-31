using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Abstractions;
using LifeOS.Application.Services;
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

        Messages.Add(new AssistantChatMessage(value, true, string.Empty, string.Empty, clock.LocalNow));
        Message = string.Empty;
        var context = await contextBuilder.BuildAsync();
        var advice = await assistant.AskAsync(context, value, text.Language, CancellationToken.None);
        Messages.Add(new AssistantChatMessage(
            advice.Message,
            false,
            advice.Provider,
            advice.EvidenceSummary,
            clock.LocalNow));
        ProviderStatus = advice.IsAiGenerated
            ? $"{text["GeneratedBy"]}: {advice.Provider}"
            : text["GeneratedLocally"];
        _pendingProposal = advice.ProposedMemory;
        HasMemoryProposal = _pendingProposal is not null;
        ProposalTitle = _pendingProposal?.Title ?? string.Empty;
        ProposalSummary = _pendingProposal?.Summary ?? string.Empty;
        lifeContext.MarkMeaningfulActivity();
    });

    [RelayCommand]
    private Task SaveMemoryProposalAsync() => RunAsync(async () =>
    {
        if (_pendingProposal is null)
        {
            return;
        }
        await memoryService.SaveProposalAsync(_pendingProposal);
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
}
