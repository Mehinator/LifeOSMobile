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
        Title = text["BrainDump"];
        Ui.StylePage(this, text);

        var editor = Ui.Editor(text["CaptureHint"], nameof(BrainDumpViewModel.InputText));
        editor.MinimumHeightRequest = 190;
        var button = Ui.Primary(text["Organize"]);
        button.Command = vm.ProcessCommand;
        var result = Ui.Label(string.Empty, 15, true);
        result.SetBinding(Label.TextProperty, nameof(BrainDumpViewModel.ResultText));
        var saveAsMemory = Ui.Outline(text["SaveAsMemory"]);
        saveAsMemory.Command = vm.SaveAsMemoryCommand;
        saveAsMemory.SetBinding(IsVisibleProperty, nameof(BrainDumpViewModel.CanSaveAsMemory));
        var memoryStatus = Ui.Secondary(string.Empty, 12);
        memoryStatus.SetBinding(Label.TextProperty, nameof(BrainDumpViewModel.MemorySaveStatus));
        var resultCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children = { result, saveAsMemory, memoryStatus }
        });
        resultCard.SetBinding(IsVisibleProperty, nameof(BrainDumpViewModel.HasResult));

        var busy = new ActivityIndicator();
        busy.SetDynamicResource(ActivityIndicator.ColorProperty, "PrimaryColor");
        busy.SetBinding(ActivityIndicator.IsRunningProperty, nameof(BrainDumpViewModel.IsBusy));
        busy.SetBinding(IsVisibleProperty, nameof(BrainDumpViewModel.IsBusy));

        var recent = new CollectionView
        {
            ItemsSource = vm.RecentEntries,
            SelectionMode = SelectionMode.None,
            HeightRequest = 360,
            ItemTemplate = new DataTemplate(() =>
            {
                var raw = Ui.Label(string.Empty, 14, true);
                raw.SetBinding(Label.TextProperty, "RawText");
                var classification = Ui.Secondary(string.Empty);
                classification.SetBinding(
                    Label.TextProperty,
                    new Binding(
                        "Classification",
                        converter: new BrainDumpEnumTextConverter(text),
                        stringFormat: $"{text["Classification"]}: {{0}}"));
                var status = Ui.Secondary(string.Empty);
                status.SetBinding(
                    Label.TextProperty,
                    new Binding(
                        "ProcessingStatus",
                        converter: new BrainDumpEnumTextConverter(text),
                        stringFormat: $"{text["Status"]}: {{0}}"));
                var provider = Ui.Secondary(string.Empty, 10);
                provider.SetBinding(
                    Label.TextProperty,
                    new Binding("AiProvider", stringFormat: $"{text["GeneratedBy"]}: {{0}}"));
                return Ui.Card(new VerticalStackLayout
                {
                    Spacing = 4,
                    Children = { raw, classification, status, provider }
                });
            })
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 18,
                Spacing = 14,
                Children =
                {
                    Ui.Label(text["BrainDump"], 28, true),
                    Ui.Secondary(text["LocalMode"]),
                    Ui.Card(editor),
                    button,
                    busy,
                    resultCard,
                    Ui.ErrorLabel(),
                    Ui.Label(text["RecentEntries"], 20, true),
                    recent
                }
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }
}
