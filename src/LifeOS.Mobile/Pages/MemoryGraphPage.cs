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
        Content = new VerticalStackLayout
        {
            Padding = new Thickness(18),
            Spacing = 10,
            Children =
            {
                Ui.Label(text["LifeGraph"], 26, true),
                Ui.Secondary(text["GraphHint"], 12),
                refresh,
                Ui.Card(_graph),
                Ui.ErrorLabel()
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
        RefreshGraph();
    }

    private void RefreshGraph() => _graph.SetData(_vm.Nodes.ToArray(), _vm.Edges.ToArray());
}
