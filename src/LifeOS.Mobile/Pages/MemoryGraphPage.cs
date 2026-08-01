using System.ComponentModel;
using LifeOS.Domain.Entities;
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
        vm.PropertyChanged += OnViewModelPropertyChanged;
        _graph.NodeSelected += (_, e) =>
        {
            vm.SelectNode(e.NodeId);
            _graph.SelectNode(e.NodeId);
        };

        var summary = Ui.Secondary(string.Empty, 12);
        summary.SetBinding(
            Label.TextProperty,
            new Binding(nameof(MemoryGraphViewModel.Summary), stringFormat: text["GraphCountFormat"]));

        var refresh = Ui.Small(text["Refresh"]);
        refresh.Command = vm.LoadCommand;
        var zoomOut = Ui.Small("−");
        zoomOut.Clicked += (_, _) => _graph.ZoomOut();
        var zoomIn = Ui.Small("+");
        zoomIn.Clicked += (_, _) => _graph.ZoomIn();
        var reset = Ui.Small(text["ResetView"]);
        reset.Clicked += (_, _) => _graph.ResetView();

        var controls = new HorizontalStackLayout
        {
            Spacing = 6,
            HorizontalOptions = LayoutOptions.End,
            Children = { zoomOut, zoomIn, reset, refresh }
        };

        var header = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        header.Add(new VerticalStackLayout
        {
            Spacing = 3,
            Children =
            {
                summary,
                Ui.Secondary(text["GraphInteractionHint"], 11)
            }
        }, 0, 0);
        header.Add(controls, 1, 0);

        var graphCard = Ui.Card(_graph);
        graphCard.Padding = new Thickness(4);
        graphCard.SetBinding(IsVisibleProperty, nameof(MemoryGraphViewModel.HasNodes));

        var empty = Ui.EmptyState(text["GraphEmptyTitle"], text["GraphEmptyHint"]);
        empty.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(MemoryGraphViewModel.HasNodes), converter: new InverseBoolConverter()));

        var addMemory = Ui.Primary(text["AddFirstMemory"]);
        addMemory.Clicked += (_, _) => Navigate(AppRoutes.Memory);
        addMemory.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(MemoryGraphViewModel.HasNodes), converter: new InverseBoolConverter()));

        var selectedTitle = Ui.Label(string.Empty, 18, true);
        selectedTitle.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.SelectedTitle));
        var selectedSummary = Ui.Label(string.Empty, 14);
        selectedSummary.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.SelectedSummary));
        var selectedMetadata = Ui.Secondary(string.Empty, 11);
        selectedMetadata.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.SelectedMetadata));
        var selectedRelations = Ui.Secondary(string.Empty, 12);
        selectedRelations.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.SelectedRelations));

        var targetPicker = new Picker
        {
            Title = text["GraphRelationTarget"],
            ItemsSource = vm.RelationTargets,
            ItemDisplayBinding = new Binding(nameof(MemoryNode.Title))
        };
        targetPicker.SetDynamicResource(Picker.TextColorProperty, "TextPrimary");
        targetPicker.SetBinding(Picker.SelectedItemProperty, nameof(MemoryGraphViewModel.SelectedTarget), BindingMode.TwoWay);

        var relationPicker = new Picker
        {
            Title = text["GraphRelationType"],
            ItemsSource = vm.RelationOptions,
            ItemDisplayBinding = new Binding(nameof(MemoryRelationOption.Title))
        };
        relationPicker.SetDynamicResource(Picker.TextColorProperty, "TextPrimary");
        relationPicker.SetBinding(Picker.SelectedItemProperty, nameof(MemoryGraphViewModel.SelectedRelation), BindingMode.TwoWay);

        var createRelation = Ui.Primary(text["CreateRelation"]);
        createRelation.Command = vm.CreateRelationCommand;

        var relationEditor = new Grid
        {
            ColumnSpacing = 8,
            RowSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star }
            },
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto }
            }
        };
        relationEditor.Add(targetPicker, 0, 0);
        relationEditor.Add(relationPicker, 1, 0);
        relationEditor.Add(createRelation, 0, 1);
        Grid.SetColumnSpan(createRelation, 2);

        var status = Ui.Secondary(string.Empty, 11);
        status.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.StatusMessage));

        var details = Ui.Card(new VerticalStackLayout
        {
            Spacing = 7,
            Children =
            {
                Ui.Secondary(text["SelectedMemory"], 11),
                selectedTitle,
                selectedSummary,
                selectedMetadata,
                Ui.Secondary(text["MemoryRelations"], 11),
                selectedRelations,
                relationEditor,
                status
            }
        });
        details.SetBinding(IsVisibleProperty, nameof(MemoryGraphViewModel.HasSelection));

        var selectHint = Ui.EmptyState(text["SelectMemoryNode"], text["SelectMemoryNodeHint"]);
        selectHint.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(MemoryGraphViewModel.HasSelection), converter: new InverseBoolConverter()));

        var detailsContainer = new ScrollView
        {
            MaximumHeightRequest = 270,
            Content = new VerticalStackLayout
            {
                Spacing = 8,
                Children = { selectHint, details, Ui.ErrorLabel() }
            }
        };
        detailsContainer.SetBinding(IsVisibleProperty, nameof(MemoryGraphViewModel.HasNodes));

        var root = new Grid
        {
            Padding = new Thickness(18, 12, 18, 18),
            RowSpacing = 10,
            MaximumWidthRequest = 1200,
            HorizontalOptions = LayoutOptions.Center,
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star },
                new RowDefinition { Height = GridLength.Auto }
            }
        };
        var emptyPanel = new VerticalStackLayout
        {
            Spacing = 12,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children = { empty, addMemory }
        };
        emptyPanel.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(MemoryGraphViewModel.HasNodes), converter: new InverseBoolConverter()));

        var graphHost = new Grid();
        graphHost.Add(graphCard);
        graphHost.Add(emptyPanel);

        root.Add(header, 0, 0);
        root.Add(graphHost, 0, 1);
        root.Add(detailsContainer, 0, 2);
        Content = root;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
        RefreshGraph();
    }

    private void RefreshGraph()
    {
        _graph.SetData(_vm.Nodes.ToArray(), _vm.Edges.ToArray());
        _graph.SelectNode(_vm.SelectedNode?.Id);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MemoryGraphViewModel.SelectedNode))
        {
            _graph.SelectNode(_vm.SelectedNode?.Id);
        }
    }

    private static void Navigate(string route)
    {
        if (Shell.Current is AppShell shell)
        {
            shell.NavigateTo(route);
        }
    }
}
