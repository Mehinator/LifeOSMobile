using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class MemoryGraphPage : ContentPage
{
    private readonly MemoryGraphViewModel _vm;
    private readonly MemoryGraphCanvas _graph = new();

    public MemoryGraphPage(MemoryGraphViewModel vm, LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["LifeGraph"];
        Ui.StylePage(this, text);

        vm.Nodes.CollectionChanged += (_, _) => RefreshGraph();
        vm.Edges.CollectionChanged += (_, _) => RefreshGraph();

        var refresh = Ui.Small(text["Refresh"]);
        refresh.Command = vm.LoadCommand;
        var addMemory = Ui.Primary(text["AddFirstMemory"]);
        addMemory.Clicked += (_, _) => Navigate(AppRoutes.Memory);
        var help = Ui.Outline(text["HowLifeGraphWorks"]);
        help.Clicked += (_, _) => Navigate(AppRoutes.Help);

        var summary = Ui.Secondary(string.Empty, 12);
        summary.SetBinding(
            Label.TextProperty,
            new Binding(nameof(MemoryGraphViewModel.Summary), stringFormat: text["GraphCountFormat"]));

        var graphCard = Ui.Card(_graph);
        graphCard.SetBinding(IsVisibleProperty, nameof(MemoryGraphViewModel.HasNodes));

        var empty = Ui.EmptyState(text["GraphEmptyTitle"], text["GraphEmptyHint"]);
        empty.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(MemoryGraphViewModel.HasNodes), converter: new InverseBoolConverter()));

        var actions = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        actions.Add(summary, 0, 0);
        actions.Add(refresh, 1, 0);
        actions.Add(help, 2, 0);

        var content = new VerticalStackLayout
        {
            Padding = new Thickness(18, 12, 18, 30),
            Spacing = 12,
            MaximumWidthRequest = 1100,
            HorizontalOptions = LayoutOptions.Center,
            Children =
            {
                actions,
                Ui.Secondary(text["GraphHint"], 12),
                empty,
                addMemory,
                graphCard,
                Ui.ErrorLabel()
            }
        };
        addMemory.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(MemoryGraphViewModel.HasNodes), converter: new InverseBoolConverter()));

        Content = new ScrollView { Content = content };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
        RefreshGraph();
    }

    private void RefreshGraph() => _graph.SetData(_vm.Nodes.ToArray(), _vm.Edges.ToArray());

    private static void Navigate(string route)
    {
        if (Shell.Current is AppShell shell)
        {
            shell.NavigateTo(route);
        }
    }
}
