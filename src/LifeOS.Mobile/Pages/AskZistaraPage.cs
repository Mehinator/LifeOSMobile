using System.Collections.Specialized;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.ApplicationModel;

namespace LifeOS.Mobile.Pages;

public sealed class AskZistaraPage : ContentPage
{
    private readonly CollectionView _messages;

    public AskZistaraPage(AskZistaraViewModel vm, LocalizationService text)
    {
        BindingContext = vm;
        Title = text["AskZistara"];
        Ui.StylePage(this, text);

        _messages = new CollectionView
        {
            ItemsSource = vm.Messages,
            SelectionMode = SelectionMode.None,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Thickness(0, 4),
            EmptyView = Ui.EmptyState(text["StartConversation"], text["AskZistaraEmptyHint"]),
            ItemTemplate = new DataTemplate(() => CreateMessageBubble(text, vm))
        };

        vm.Messages.CollectionChanged += OnMessagesChanged;

        var proposalTitle = Ui.Label(string.Empty, 15, true);
        proposalTitle.SetBinding(Label.TextProperty, nameof(AskZistaraViewModel.ProposalTitle));
        var proposalSummary = Ui.Secondary(string.Empty, 12);
        proposalSummary.SetBinding(Label.TextProperty, nameof(AskZistaraViewModel.ProposalSummary));

        var saveMemory = Ui.Primary(text["ConfirmAndSaveMemory"]);
        saveMemory.Command = vm.SaveMemoryProposalCommand;
        var rejectMemory = Ui.Small(text["Reject"]);
        rejectMemory.Command = vm.RejectMemoryProposalCommand;

        var proposalActions = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        proposalActions.Add(saveMemory, 0, 0);
        proposalActions.Add(rejectMemory, 1, 0);

        var proposalCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Label(text["MemoryProposal"], 16, true),
                Ui.Secondary(text["MemoryProposalNotice"], 11),
                proposalTitle,
                proposalSummary,
                proposalActions
            }
        });
        proposalCard.SetBinding(IsVisibleProperty, nameof(AskZistaraViewModel.HasMemoryProposal));

        var providerStatus = Ui.Secondary(string.Empty, 11);
        providerStatus.SetBinding(Label.TextProperty, nameof(AskZistaraViewModel.ProviderStatus));
        providerStatus.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(AskZistaraViewModel.ProviderStatus), converter: new NonEmptyStringConverter()));

        var captureReceipt = Ui.Secondary(string.Empty, 12);
        captureReceipt.SetBinding(Label.TextProperty, nameof(AskZistaraViewModel.CaptureReceipt));
        var undoCapture = Ui.Small(text["UndoCaptureChanges"]);
        undoCapture.Command = vm.UndoCaptureCommand;
        var captureCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 6,
            Children =
            {
                Ui.Label(text["ChatCaptureReceiptTitle"], 14, true),
                captureReceipt,
                undoCapture
            }
        });
        captureCard.SetBinding(IsVisibleProperty, nameof(AskZistaraViewModel.HasCaptureReceipt));

        var error = Ui.ErrorLabel();
        error.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(AskZistaraViewModel.ErrorMessage), converter: new NonEmptyStringConverter()));

        var input = Ui.Editor(text["AskAnything"], nameof(AskZistaraViewModel.Message));
        input.MinimumHeightRequest = 56;
        input.MaximumHeightRequest = 130;
        input.Margin = 0;

        var send = Ui.Primary(text["Send"]);
        send.Command = vm.SendCommand;
        send.WidthRequest = 96;
        send.VerticalOptions = LayoutOptions.End;
        send.SetBinding(
            IsEnabledProperty,
            new Binding(nameof(AskZistaraViewModel.IsBusy), converter: new InverseBoolConverter()));

        var composerGrid = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        composerGrid.Add(input, 0, 0);
        composerGrid.Add(send, 1, 0);

        var clear = Ui.Link(text["Clear"]);
        clear.Command = vm.ClearConversationCommand;
        var helperRow = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        helperRow.Add(providerStatus, 0, 0);
        helperRow.Add(clear, 1, 0);

        var composer = new Border
        {
            Padding = new Thickness(12),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Content = new VerticalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    composerGrid,
                    helperRow,
                    error
                }
            }
        };
        composer.SetDynamicResource(Border.BackgroundColorProperty, "CardBackground");
        composer.SetDynamicResource(Border.StrokeProperty, "BorderColor");

        var busy = new ActivityIndicator
        {
            HorizontalOptions = LayoutOptions.Center
        };
        busy.SetDynamicResource(ActivityIndicator.ColorProperty, "PrimaryColor");
        busy.SetBinding(ActivityIndicator.IsRunningProperty, nameof(AskZistaraViewModel.IsBusy));
        busy.SetBinding(ActivityIndicator.IsVisibleProperty, nameof(AskZistaraViewModel.IsBusy));

        var contentGrid = new Grid
        {
            Padding = new Thickness(16, 12, 16, 16),
            RowSpacing = 10,
            MaximumWidthRequest = Ui.ContentWidth,
            HorizontalOptions = LayoutOptions.Center,
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Star },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto }
            }
        };
        contentGrid.Add(_messages, 0, 0);
        contentGrid.Add(proposalCard, 0, 1);
        contentGrid.Add(captureCard, 0, 2);
        contentGrid.Add(busy, 0, 3);
        contentGrid.Add(composer, 0, 4);

        Content = contentGrid;
    }

    private Border CreateMessageBubble(LocalizationService text, AskZistaraViewModel vm)
    {
        var body = Ui.Label(string.Empty, 15);
        body.FlowDirection = text.FlowDirection;
        body.SetBinding(Label.TextProperty, nameof(AssistantChatMessage.Text));
        body.SetBinding(
            Label.TextColorProperty,
            new Binding(nameof(AssistantChatMessage.IsUser), converter: new ChatTextColorConverter()));

        var evidence = Ui.Secondary(string.Empty, 11);
        evidence.FlowDirection = text.FlowDirection;
        evidence.SetBinding(Label.TextProperty, nameof(AssistantChatMessage.Evidence));
        evidence.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(AssistantChatMessage.Evidence), converter: new NonEmptyStringConverter()));

        var provider = Ui.Secondary(string.Empty, 10);
        provider.FlowDirection = text.FlowDirection;
        provider.SetBinding(Label.TextProperty, nameof(AssistantChatMessage.Provider));
        provider.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(AssistantChatMessage.Provider), converter: new NonEmptyStringConverter()));

        var saveMemory = Ui.Small(text["SaveMessageToMemory"]);
        saveMemory.Command = vm.SaveMessageMemoryCommand;
        saveMemory.SetBinding(Button.CommandParameterProperty, ".");
        saveMemory.SetBinding(IsVisibleProperty, nameof(AssistantChatMessage.IsUser));

        var bubble = new Border
        {
            Padding = new Thickness(14, 11),
            Margin = new Thickness(0, 5),
            MaximumWidthRequest = 560,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Content = new VerticalStackLayout
            {
                Spacing = 6,
                Children = { body, evidence, provider, saveMemory }
            }
        };
        bubble.SetDynamicResource(Border.StrokeProperty, "BorderColor");
        bubble.SetBinding(
            View.HorizontalOptionsProperty,
            new Binding(nameof(AssistantChatMessage.IsUser), converter: new ChatBubbleAlignmentConverter()));
        bubble.SetBinding(
            BackgroundColorProperty,
            new Binding(nameof(AssistantChatMessage.IsUser), converter: new ChatBubbleColorConverter()));
        return bubble;
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add && e.NewItems is { Count: > 0 })
        {
            var item = e.NewItems[^1];
            MainThread.BeginInvokeOnMainThread(() => _messages.ScrollTo(item, position: ScrollToPosition.End, animate: true));
        }
    }
}
