using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class BrainDumpPage : ContentPage
{
    private readonly BrainDumpViewModel _vm;

    public BrainDumpPage(BrainDumpViewModel vm, LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["MyCaptures"];
        Ui.StylePage(this, text);

        var editor = Ui.Editor(text["QuickCapturePrompt"], nameof(BrainDumpViewModel.InputText));
        editor.MinimumHeightRequest = 110;
        editor.MaximumHeightRequest = 220;
        var save = Ui.Primary(text["SaveAndUnderstand"]);
        save.Command = vm.ProcessCommand;
        var result = Ui.Label(string.Empty, 14, true);
        result.SetBinding(Label.TextProperty, nameof(BrainDumpViewModel.ResultText));
        var resultCard = Ui.Card(result);
        resultCard.SetBinding(IsVisibleProperty, nameof(BrainDumpViewModel.HasResult));

        var refresh = Ui.Small(text["Refresh"]);
        refresh.Command = vm.RefreshCommand;
        var clearAll = Ui.Small(text["ClearAllCaptures"]);
        clearAll.Clicked += async (_, _) =>
        {
            var confirmed = await DisplayAlert(
                text["ClearAllCaptures"],
                text["ClearAllCapturesConfirm"],
                text["Delete"],
                text["Cancel"]);
            if (confirmed)
            {
                await vm.ClearAllCommand.ExecuteAsync(null);
            }
        };

        var recent = new CollectionView
        {
            ItemsSource = vm.RecentEntries,
            SelectionMode = SelectionMode.None,
            EmptyView = Ui.EmptyState(text["NoCapturesYet"], text["NoCapturesYetHint"]),
            ItemTemplate = new DataTemplate(() =>
            {
                var raw = Ui.Label(string.Empty, 14, true);
                raw.SetBinding(Label.TextProperty, nameof(CaptureHistoryDisplayItem.RawText));
                var time = Ui.Secondary(string.Empty, 10);
                time.SetBinding(Label.TextProperty, nameof(CaptureHistoryDisplayItem.TimeText));
                var summary = Ui.Secondary(string.Empty, 12);
                summary.SetBinding(Label.TextProperty, nameof(CaptureHistoryDisplayItem.Summary));
                var destinations = Ui.Label(string.Empty, 12);
                destinations.SetBinding(Label.TextProperty, nameof(CaptureHistoryDisplayItem.Destinations));
                var undo = Ui.Small(text["UndoCaptureChanges"]);
                undo.Command = vm.UndoCommand;
                undo.SetBinding(Button.CommandParameterProperty, ".");
                undo.SetBinding(IsVisibleProperty, nameof(CaptureHistoryDisplayItem.CanUndo));
                var delete = Ui.Small(text["DeleteCapture"]);
                delete.Clicked += async (sender, _) =>
                {
                    if (sender is not Button button || button.BindingContext is not CaptureHistoryDisplayItem current)
                    {
                        return;
                    }
                    var confirmed = await DisplayAlert(
                        text["DeleteCapture"],
                        text["DeleteCaptureConfirm"],
                        text["Delete"],
                        text["Cancel"]);
                    if (confirmed)
                    {
                        await vm.DeleteCommand.ExecuteAsync(current);
                    }
                };
                return Ui.Card(new VerticalStackLayout
                {
                    Spacing = 6,
                    Children =
                    {
                        raw, time, summary, destinations,
                        new HorizontalStackLayout { Spacing = 8, Children = { undo, delete } }
                    }
                });
            })
        };

        var busy = new ActivityIndicator();
        busy.SetDynamicResource(ActivityIndicator.ColorProperty, "PrimaryColor");
        busy.SetBinding(ActivityIndicator.IsRunningProperty, nameof(BrainDumpViewModel.IsBusy));
        busy.SetBinding(IsVisibleProperty, nameof(BrainDumpViewModel.IsBusy));

        var root = new Grid
        {
            Padding = new Thickness(18, 14, 18, 20),
            RowSpacing = 10,
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star }
            }
        };
        root.Add(new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                Ui.Label(text["MyCaptures"], 27, true),
                Ui.Secondary(text["MyCapturesHint"], 12)
            }
        }, 0, 0);
        root.Add(Ui.Card(new VerticalStackLayout { Spacing = 8, Children = { editor, save } }), 0, 1);
        root.Add(resultCard, 0, 2);
        root.Add(new HorizontalStackLayout
        {
            Spacing = 8,
            Children = { Ui.Label(text["RecentEntries"], 18, true), refresh, clearAll, busy }
        }, 0, 3);
        root.Add(recent, 0, 4);
        Content = root;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }
}
