using LifeOS.Domain.Entities;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class MemoryPage : ContentPage
{
    private readonly MemoryViewModel _vm;

    public MemoryPage(MemoryViewModel vm, LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["Memory"];
        Ui.StylePage(this, text);

        var title = Ui.Entry(text["MemoryTitle"], nameof(MemoryViewModel.Title));
        var original = Ui.Editor(text["MemoryOriginalText"], nameof(MemoryViewModel.OriginalText));
        original.MinimumHeightRequest = 100;
        var summary = Ui.Editor(text["MemorySummary"], nameof(MemoryViewModel.Summary));
        summary.MinimumHeightRequest = 72;

        var kind = Ui.Picker(text["MemoryKind"], Ui.MemoryKinds(text), nameof(MemoryViewModel.SelectedKindIndex));
        var area = Ui.Picker(text["LifeArea"], Ui.Areas(text, includeNone: true), nameof(MemoryViewModel.SelectedAreaIndex));
        var scope = Ui.Picker(text["MemoryScope"], Ui.MemoryScopes(text), nameof(MemoryViewModel.SelectedScopeIndex));
        var sensitivity = Ui.Picker(text["Sensitivity"], Ui.SensitivityLevels(text), nameof(MemoryViewModel.SelectedSensitivityIndex));

        var importance = new Slider { Minimum = 1, Maximum = 5 };
        importance.SetBinding(Slider.ValueProperty, nameof(MemoryViewModel.Importance), BindingMode.TwoWay);
        var importanceText = Ui.Secondary(string.Empty, 12);
        importanceText.SetBinding(
            Label.TextProperty,
            new Binding(nameof(MemoryViewModel.Importance), stringFormat: $"{text["Importance"]}: {{0}}"));

        var useOccurred = new Switch();
        useOccurred.SetBinding(Switch.IsToggledProperty, nameof(MemoryViewModel.UseOccurredDate), BindingMode.TwoWay);
        var occurredDate = new DatePicker();
        occurredDate.SetBinding(DatePicker.DateProperty, nameof(MemoryViewModel.OccurredDate), BindingMode.TwoWay);
        occurredDate.SetBinding(IsVisibleProperty, nameof(MemoryViewModel.UseOccurredDate));

        var useExpiry = new Switch();
        useExpiry.SetBinding(Switch.IsToggledProperty, nameof(MemoryViewModel.UseExpiry), BindingMode.TwoWay);
        var expiryDate = new DatePicker();
        expiryDate.SetBinding(DatePicker.DateProperty, nameof(MemoryViewModel.ExpiryDate), BindingMode.TwoWay);
        expiryDate.SetBinding(IsVisibleProperty, nameof(MemoryViewModel.UseExpiry));

        var related = new Picker
        {
            Title = text["RelatedMemory"],
            ItemDisplayBinding = new Binding(nameof(MemoryChoice.Title))
        };
        related.SetDynamicResource(Picker.TextColorProperty, "TextPrimary");
        related.SetBinding(Picker.ItemsSourceProperty, nameof(MemoryViewModel.RelatedChoices));
        related.SetBinding(Picker.SelectedItemProperty, nameof(MemoryViewModel.SelectedRelatedMemory), BindingMode.TwoWay);
        var relation = Ui.Picker(text["Relation"], Ui.MemoryRelations(text), nameof(MemoryViewModel.SelectedRelationIndex));

        var save = Ui.Primary(text["SaveMemory"]);
        save.Command = vm.SaveCommand;
        save.SetBinding(IsEnabledProperty, new Binding(nameof(MemoryViewModel.IsBusy), converter: new InverseBoolConverter()));

        var openGraph = Ui.Outline(text["OpenLifeGraph"]);
        openGraph.Clicked += (_, _) => Navigate(AppRoutes.LifeGraph);
        var openHelp = Ui.Small(text["HowMemoryWorks"]);
        openHelp.Clicked += (_, _) => Navigate(AppRoutes.Help);

        var status = Ui.Secondary(string.Empty, 12);
        status.SetBinding(Label.TextProperty, nameof(MemoryViewModel.StatusMessage));
        status.SetBinding(IsVisibleProperty, new Binding(nameof(MemoryViewModel.StatusMessage), converter: new NonEmptyStringConverter()));

        var form = Ui.Card(new VerticalStackLayout
        {
            Spacing = 11,
            Children =
            {
                Ui.Label(text["AddMemory"], 20, true),
                Ui.Secondary(text["MemoryTrustNote"], 12),
                title,
                original,
                summary,
                kind,
                area,
                scope,
                sensitivity,
                importanceText,
                importance,
                Ui.SettingRow(text["OccurredDate"], useOccurred),
                occurredDate,
                Ui.SettingRow(text["Expires"], useExpiry),
                expiryDate,
                related,
                relation,
                save,
                status,
                Ui.ErrorLabel()
            }
        });

        var memoryList = new VerticalStackLayout { Spacing = 8 };
        BindableLayout.SetItemsSource(memoryList, vm.Items);
        BindableLayout.SetItemTemplate(memoryList, new DataTemplate(() => CreateMemoryCard(vm, text)));

        var empty = Ui.EmptyState(text["NoMemoriesYet"], text["NoMemoriesHint"]);
        empty.SetBinding(IsVisibleProperty, new Binding(nameof(MemoryViewModel.HasItems), converter: new InverseBoolConverter()));

        var actions = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        actions.Add(openGraph, 0, 0);
        actions.Add(openHelp, 1, 0);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(18, 12, 18, 30),
                Spacing = 14,
                MaximumWidthRequest = 980,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    actions,
                    form,
                    Ui.Label(text["SavedMemories"], 20, true),
                    empty,
                    memoryList
                }
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }

    private static Border CreateMemoryCard(MemoryViewModel vm, LocalizationService text)
    {
        var title = Ui.Label(string.Empty, 16, true);
        title.SetBinding(Label.TextProperty, nameof(MemoryNode.Title));
        var summary = Ui.Secondary(string.Empty, 13);
        summary.SetBinding(Label.TextProperty, nameof(MemoryNode.Summary));
        var status = Ui.Secondary(string.Empty, 11);
        status.SetBinding(
            Label.TextProperty,
            new Binding(nameof(MemoryNode.FactStatus), converter: new EnumTextConverter(text)));

        var confirm = Ui.Small(text["Confirm"]);
        confirm.Command = vm.ConfirmCommand;
        confirm.SetBinding(Button.CommandParameterProperty, ".");
        confirm.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(MemoryNode.IsUserConfirmed), converter: new InverseBoolConverter()));

        var delete = Ui.Small(text["Delete"]);
        delete.Command = vm.DeleteCommand;
        delete.SetBinding(Button.CommandParameterProperty, ".");
        delete.TextColor = Color.FromArgb("#D63031");

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 7,
            Children =
            {
                title,
                summary,
                status,
                new HorizontalStackLayout { Spacing = 8, Children = { confirm, delete } }
            }
        });
    }

    private static void Navigate(string route)
    {
        if (Shell.Current is AppShell shell)
        {
            shell.NavigateTo(route);
        }
    }
}
