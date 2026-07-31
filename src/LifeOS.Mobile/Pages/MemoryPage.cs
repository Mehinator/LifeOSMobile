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
        var summary = Ui.Editor(text["MemorySummary"], nameof(MemoryViewModel.Summary));
        var kind = Ui.Picker(text["MemoryKind"], Ui.MemoryKinds(text), nameof(MemoryViewModel.SelectedKindIndex));
        var scope = Ui.Picker(text["MemoryScope"], Ui.MemoryScopes(text), nameof(MemoryViewModel.SelectedScopeIndex));
        var sensitivity = Ui.Picker(text["Sensitivity"], Ui.SensitivityLevels(text), nameof(MemoryViewModel.SelectedSensitivityIndex));

        var importance = new Entry
        {
            Keyboard = Keyboard.Numeric,
            WidthRequest = 90,
            HorizontalTextAlignment = TextAlignment.Center
        };
        importance.SetDynamicResource(Entry.TextColorProperty, "TextPrimary");
        importance.SetBinding(Entry.TextProperty, nameof(MemoryViewModel.Importance), BindingMode.TwoWay);
        var importanceText = Ui.Secondary(string.Empty);
        importanceText.SetBinding(Label.TextProperty,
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

        var editor = Ui.Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                Ui.Label(text["MemoryInbox"], 20, true),
                Ui.Secondary(text["MemoryTrustNote"], 12),
                title,
                original,
                summary,
                kind,
                scope,
                sensitivity,
                new HorizontalStackLayout { Spacing = 10, Children = { importanceText, importance } },
                Ui.SettingRow(text["OccurredDate"], useOccurred),
                occurredDate,
                Ui.SettingRow(text["Expires"], useExpiry),
                expiryDate,
                related,
                relation,
                save,
                Ui.ErrorLabel()
            }
        });

        var list = new CollectionView
        {
            ItemsSource = vm.Items,
            SelectionMode = SelectionMode.None,
            ItemTemplate = new DataTemplate(() =>
            {
                var nodeTitle = Ui.Label(string.Empty, 16, true);
                nodeTitle.SetBinding(Label.TextProperty, nameof(MemoryNode.Title));
                var nodeSummary = Ui.Secondary(string.Empty, 13);
                nodeSummary.SetBinding(Label.TextProperty, nameof(MemoryNode.Summary));
                var status = Ui.Secondary(string.Empty, 11);
                status.SetBinding(Label.TextProperty,
                    new Binding(nameof(MemoryNode.FactStatus), converter: new EnumTextConverter(text)));
                var confirm = Ui.Small(text["Confirm"]);
                confirm.Command = vm.ConfirmCommand;
                confirm.SetBinding(Button.CommandParameterProperty, ".");
                confirm.SetBinding(IsVisibleProperty,
                    new Binding(nameof(MemoryNode.IsUserConfirmed), converter: new InverseBoolConverter()));
                var delete = Ui.Small(text["Delete"]);
                delete.Command = vm.DeleteCommand;
                delete.SetBinding(Button.CommandParameterProperty, ".");
                delete.TextColor = Color.FromArgb("#D63031");

                return Ui.Card(new VerticalStackLayout
                {
                    Spacing = 6,
                    Children =
                    {
                        nodeTitle,
                        nodeSummary,
                        status,
                        new HorizontalStackLayout { Spacing = 7, Children = { confirm, delete } }
                    }
                });
            })
        };

        var editorScroll = new ScrollView { Content = editor };
        var layout = new Grid
        {
            Padding = 18,
            ColumnSpacing = 14,
            RowSpacing = 12,
            ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Star } },
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star }
            }
        };
        layout.Add(editorScroll, 0, 0);
        layout.Add(list, 0, 1);
        layout.SizeChanged += (_, _) =>
        {
            var wide = layout.Width >= 900;
            layout.ColumnDefinitions.Clear();
            layout.RowDefinitions.Clear();
            if (wide)
            {
                layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(420) });
                layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
                layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Star });
                Grid.SetColumn(editorScroll, 0);
                Grid.SetRow(editorScroll, 0);
                Grid.SetColumn(list, 1);
                Grid.SetRow(list, 0);
                editorScroll.MaximumHeightRequest = -1;
            }
            else
            {
                layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
                layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Star });
                Grid.SetColumn(editorScroll, 0);
                Grid.SetRow(editorScroll, 0);
                Grid.SetColumn(list, 0);
                Grid.SetRow(list, 1);
                editorScroll.MaximumHeightRequest = 520;
            }
        };
        Content = layout;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }
}
