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
        Title = text["LifeAtlas"];
        Ui.StylePage(this, text);

        vm.Nodes.CollectionChanged += (_, _) => RefreshGraph();
        vm.Edges.CollectionChanged += (_, _) => RefreshGraph();
        vm.PropertyChanged += OnViewModelPropertyChanged;
        _graph.NodeSelected += (_, e) =>
        {
            vm.SelectNode(e.NodeId);
            _graph.SelectNode(e.NodeId);
        };

        var title = Ui.Label(text["LifeAtlas"], 24, true);
        var subtitle = Ui.Secondary(text["LifeAtlasHint"], 12);
        var summary = Ui.Secondary(string.Empty, 11);
        summary.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.Summary));

        var refresh = Ui.Small(text["Refresh"]);
        refresh.Command = vm.LoadCommand;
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
            Spacing = 2,
            Children = { title, subtitle, summary }
        }, 0, 0);
        header.Add(refresh, 1, 0);

        var search = Ui.Entry(text["AtlasSearchPlaceholder"], nameof(MemoryGraphViewModel.SearchText));
        var clearSearch = Ui.Small(text["Clear"]);
        clearSearch.Command = vm.ClearSearchCommand;
        var searchRow = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        searchRow.Add(search, 0, 0);
        searchRow.Add(clearSearch, 1, 0);

        var viewPicker = Ui.Picker(
            text["AtlasView"],
            new[]
            {
                text["AtlasTimeline"],
                text["AtlasAreas"],
                text["AtlasConnections"],
                text["AtlasInsights"]
            },
            nameof(MemoryGraphViewModel.SelectedViewIndex));

        var timeline = BuildTimeline(text);
        timeline.SetBinding(IsVisibleProperty, nameof(MemoryGraphViewModel.ShowTimeline));

        var areas = BuildAreas(text);
        areas.SetBinding(IsVisibleProperty, nameof(MemoryGraphViewModel.ShowAreas));

        var connections = BuildConnections(text);
        connections.SetBinding(IsVisibleProperty, nameof(MemoryGraphViewModel.ShowConnections));

        var insights = BuildInsights(text);
        insights.SetBinding(IsVisibleProperty, nameof(MemoryGraphViewModel.ShowInsights));

        var contentHost = new Grid();
        contentHost.Add(timeline);
        contentHost.Add(areas);
        contentHost.Add(connections);
        contentHost.Add(insights);

        var root = new Grid
        {
            Padding = new Thickness(18, 12, 18, 18),
            RowSpacing = 10,
            MaximumWidthRequest = 1280,
            HorizontalOptions = LayoutOptions.Center,
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star }
            }
        };
        root.Add(header, 0, 0);
        root.Add(searchRow, 0, 1);
        root.Add(viewPicker, 0, 2);
        root.Add(contentHost, 0, 3);
        Content = root;
    }

    private View BuildTimeline(LocalizationService text)
    {
        var list = new CollectionView
        {
            ItemsSource = _vm.TimelineItems,
            SelectionMode = SelectionMode.None,
            EmptyView = Ui.EmptyState(text["AtlasTimelineEmpty"], text["AtlasTimelineEmptyHint"]),
            ItemTemplate = new DataTemplate(() =>
            {
                var group = Ui.Secondary(string.Empty, 11);
                group.SetBinding(Label.TextProperty, nameof(AtlasTimelineItem.GroupTitle));
                var title = Ui.Label(string.Empty, 16, true);
                title.SetBinding(Label.TextProperty, "Node.Title");
                var summary = Ui.Secondary(string.Empty, 12);
                summary.SetBinding(Label.TextProperty, "Node.Summary");
                var meta = Ui.Secondary(string.Empty, 10);
                meta.SetBinding(Label.TextProperty, new MultiBinding
                {
                    StringFormat = "{0} • {1}",
                    Bindings =
                    {
                        new Binding(nameof(AtlasTimelineItem.KindTitle)),
                        new Binding(nameof(AtlasTimelineItem.DateText))
                    }
                });
                var open = Ui.Small(text["OpenInGraph"]);
                open.Command = _vm.SelectTimelineCommand;
                open.SetBinding(Button.CommandParameterProperty, ".");
                return Ui.Card(new VerticalStackLayout
                {
                    Spacing = 5,
                    Children = { group, title, summary, meta, open }
                });
            })
        };
        return list;
    }

    private View BuildAreas(LocalizationService text)
    {
        return new CollectionView
        {
            ItemsSource = _vm.AreaSummaries,
            SelectionMode = SelectionMode.None,
            ItemsLayout = new GridItemsLayout(2, ItemsLayoutOrientation.Vertical)
            {
                HorizontalItemSpacing = 10,
                VerticalItemSpacing = 10
            },
            ItemTemplate = new DataTemplate(() =>
            {
                var title = Ui.Label(string.Empty, 16, true);
                title.SetBinding(Label.TextProperty, nameof(AtlasAreaSummary.Title));
                var description = Ui.Secondary(string.Empty, 11);
                description.SetBinding(Label.TextProperty, nameof(AtlasAreaSummary.Description));
                var count = Ui.Secondary(string.Empty, 11);
                count.SetBinding(
                    Label.TextProperty,
                    new Binding(nameof(AtlasAreaSummary.Count), stringFormat: text["AtlasAreaCountFormat"]));
                var open = Ui.Small(text["ExploreArea"]);
                open.Command = _vm.SelectAreaCommand;
                open.SetBinding(Button.CommandParameterProperty, ".");
                return Ui.Card(new VerticalStackLayout
                {
                    Spacing = 6,
                    Children = { title, description, count, open }
                });
            })
        };
    }

    private View BuildConnections(LocalizationService text)
    {
        var zoomOut = Ui.Small("−");
        zoomOut.Clicked += (_, _) => _graph.ZoomOut();
        var zoomIn = Ui.Small("+");
        zoomIn.Clicked += (_, _) => _graph.ZoomIn();
        var reset = Ui.Small(text["FitGraph"]);
        reset.Clicked += (_, _) => _graph.ResetView();
        var controls = new HorizontalStackLayout
        {
            Spacing = 6,
            Children = { zoomOut, zoomIn, reset }
        };

        var graphCard = Ui.Card(new Grid
        {
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star }
            },
            Children = { controls }
        });
        if (graphCard.Content is Grid graphGrid)
        {
            graphGrid.Add(_graph, 0, 1);
        }
        graphCard.Padding = new Thickness(10);

        var selectedTitle = Ui.Label(string.Empty, 19, true);
        selectedTitle.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.SelectedTitle));
        var selectedSummary = Ui.Label(string.Empty, 13);
        selectedSummary.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.SelectedSummary));
        var selectedMetadata = Ui.Secondary(string.Empty, 11);
        selectedMetadata.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.SelectedMetadata));
        var selectedRelations = Ui.Secondary(string.Empty, 12);
        selectedRelations.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.SelectedRelations));

        var targetPicker = new Picker
        {
            Title = text["GraphRelationTarget"],
            ItemsSource = _vm.RelationTargets,
            ItemDisplayBinding = new Binding(nameof(MemoryNode.Title))
        };
        targetPicker.SetDynamicResource(Picker.TextColorProperty, "TextPrimary");
        targetPicker.SetBinding(Picker.SelectedItemProperty, nameof(MemoryGraphViewModel.SelectedTarget), BindingMode.TwoWay);

        var relationPicker = new Picker
        {
            Title = text["GraphRelationType"],
            ItemsSource = _vm.RelationOptions,
            ItemDisplayBinding = new Binding(nameof(MemoryRelationOption.Title))
        };
        relationPicker.SetDynamicResource(Picker.TextColorProperty, "TextPrimary");
        relationPicker.SetBinding(Picker.SelectedItemProperty, nameof(MemoryGraphViewModel.SelectedRelation), BindingMode.TwoWay);

        var createRelation = Ui.Primary(text["CreateRelation"]);
        createRelation.Command = _vm.CreateRelationCommand;
        var status = Ui.Secondary(string.Empty, 11);
        status.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.StatusMessage));

        var detail = Ui.Card(new VerticalStackLayout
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
                targetPicker,
                relationPicker,
                createRelation,
                status,
                Ui.ErrorLabel()
            }
        });
        detail.SetBinding(IsVisibleProperty, nameof(MemoryGraphViewModel.HasSelection));

        var hint = Ui.EmptyState(text["SelectMemoryNode"], text["AtlasGraphSelectHint"]);
        hint.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(MemoryGraphViewModel.HasSelection), converter: new InverseBoolConverter()));

        var detailScroll = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Spacing = 8,
                Children = { hint, detail }
            }
        };

        var layout = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
            }
        };
        layout.Add(graphCard, 0, 0);
        layout.Add(detailScroll, 1, 0);
        return layout;
    }

    private View BuildInsights(LocalizationService text)
    {
        return new CollectionView
        {
            ItemsSource = _vm.Insights,
            SelectionMode = SelectionMode.None,
            ItemTemplate = new DataTemplate(() =>
            {
                var title = Ui.Label(string.Empty, 17, true);
                title.SetBinding(Label.TextProperty, nameof(AtlasInsightItem.Title));
                var description = Ui.Label(string.Empty, 13);
                description.SetBinding(Label.TextProperty, nameof(AtlasInsightItem.Description));
                var evidence = Ui.Secondary(string.Empty, 11);
                evidence.SetBinding(Label.TextProperty, nameof(AtlasInsightItem.Evidence));
                return Ui.Card(new VerticalStackLayout
                {
                    Spacing = 6,
                    Children = { title, description, evidence }
                });
            })
        };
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
}
