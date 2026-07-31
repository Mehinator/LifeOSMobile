using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class AskZistaraPage : ContentPage
{
    public AskZistaraPage(AskZistaraViewModel vm, LocalizationService text)
    {
        BindingContext = vm;
        Title = text["AskZistara"];
        Ui.StylePage(this, text);

        var messages = new CollectionView
        {
            ItemsSource = vm.Messages,
            SelectionMode = SelectionMode.None,
            ItemTemplate = new DataTemplate(() =>
            {
                var body = Ui.Label(string.Empty, 14);
                body.SetBinding(Label.TextProperty, nameof(AssistantChatMessage.Text));
                var provider = Ui.Secondary(string.Empty, 10);
                provider.SetBinding(Label.TextProperty, nameof(AssistantChatMessage.Provider));
                var evidence = Ui.Secondary(string.Empty, 11);
                evidence.SetBinding(Label.TextProperty, nameof(AssistantChatMessage.Evidence));
                return Ui.Card(new VerticalStackLayout
                {
                    Spacing = 5,
                    Children = { body, evidence, provider }
                });
            })
        };

        var input = Ui.Editor(text["AskAnything"], nameof(AskZistaraViewModel.Message));
        input.MinimumHeightRequest = 70;
        var send = Ui.Primary(text["Send"]);
        send.Command = vm.SendCommand;
        var clear = Ui.Small(text["Clear"]);
        clear.Command = vm.ClearConversationCommand;
        var status = Ui.Secondary(string.Empty, 12);
        status.SetBinding(Label.TextProperty, nameof(AskZistaraViewModel.ProviderStatus));

        var proposalTitle = Ui.Label(string.Empty, 15, true);
        proposalTitle.SetBinding(Label.TextProperty, nameof(AskZistaraViewModel.ProposalTitle));
        var proposalSummary = Ui.Secondary(string.Empty, 12);
        proposalSummary.SetBinding(Label.TextProperty, nameof(AskZistaraViewModel.ProposalSummary));
        var saveMemory = Ui.Primary(text["ConfirmAndSaveMemory"]);
        saveMemory.Command = vm.SaveMemoryProposalCommand;
        var rejectMemory = Ui.Small(text["Reject"]);
        rejectMemory.Command = vm.RejectMemoryProposalCommand;
        var proposalCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Label(text["MemoryProposal"], 17, true),
                Ui.Secondary(text["MemoryProposalNotice"], 11),
                proposalTitle,
                proposalSummary,
                new HorizontalStackLayout { Spacing = 8, Children = { saveMemory, rejectMemory } }
            }
        });
        proposalCard.SetBinding(IsVisibleProperty, nameof(AskZistaraViewModel.HasMemoryProposal));

        var grid = new Grid
        {
            Padding = 18,
            RowSpacing = 10,
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto }
            }
        };
        grid.Add(Ui.Label(text["AskZistara"], 26, true), 0, 0);
        grid.Add(messages, 0, 1);
        grid.Add(proposalCard, 0, 2);
        grid.Add(input, 0, 3);
        grid.Add(new VerticalStackLayout
        {
            Spacing = 6,
            Children =
            {
                new HorizontalStackLayout { Spacing = 8, Children = { send, clear } },
                status,
                Ui.ErrorLabel()
            }
        }, 0, 4);
        Content = grid;
    }
}
