using System.ComponentModel;
using LifeOS.Domain.Entities;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Layouts;

namespace LifeOS.Mobile.Pages;

public sealed class MemoryGraphPage : ContentPage
{
    private readonly MemoryGraphViewModel _vm;
    private readonly MemoryGraphCanvas _graph;
    private readonly Dictionary<int, Button> _tabButtons = new();

    public MemoryGraphPage(MemoryGraphViewModel vm, LocalizationService text)
    {
        _vm = vm;
        _graph = new MemoryGraphCanvas(text["AtlasOpenDetailsHint"]);
        BindingContext = vm;
        Title = text["LifeAtlas"];
        Ui.StylePage(this, text);

        vm.Nodes.CollectionChanged += (_, _) => RefreshGraph();
        vm.Edges.CollectionChanged += (_, _) => RefreshGraph();
        vm.PropertyChanged += OnViewModelPropertyChanged;

        _graph.NodeSelected += (_, e) =>
        {
            vm.HandleCanvasNode(e.NodeId);
            RefreshGraphSelection();
        };
        _graph.NodeDetailsRequested += (_, e) =>
        {
            vm.OpenNodeDetails(e.NodeId);
            RefreshGraphSelection();
        };
        _graph.SelectionCleared += (_, _) =>
        {
            vm.ClearCanvasSelection();
            RefreshGraphSelection();
        };

        var title = Ui.Label(text["LifeAtlas"], 25, true);
        var subtitle = Ui.Secondary(text["LifeAtlasHint"], 12); 
        var summary = Ui.Secondary(string.Empty, 11);
        summary.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.Summary));

        var refresh = Ui.Small(text["Refresh"]);
        refresh.Command = vm.LoadCommand;
        var header = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        header.Add(new VerticalStackLayout
        {
            Spacing = 3,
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

        var tabBar = BuildTabBar(text);

        var connections = BuildConnections(text);
        connections.SetBinding(IsVisibleProperty, nameof(MemoryGraphViewModel.ShowConnections));

        var timeline = BuildTimeline(text);
        timeline.SetBinding(IsVisibleProperty, nameof(MemoryGraphViewModel.ShowTimeline));

        var areas = BuildAreas(text);
        areas.SetBinding(IsVisibleProperty, nameof(MemoryGraphViewModel.ShowAreas));

        var insights = BuildInsights(text);
        insights.SetBinding(IsVisibleProperty, nameof(MemoryGraphViewModel.ShowInsights));

        var contentHost = new Grid();
        contentHost.Add(connections);
        contentHost.Add(timeline);
        contentHost.Add(areas);
        contentHost.Add(insights);

        var root = new Grid
        {
            Padding = new Thickness(18, 12, 18, 18),
            RowSpacing = 10,
            MaximumWidthRequest = 1360,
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
        root.Add(tabBar, 0, 2);
        root.Add(contentHost, 0, 3);
        Content = root;

        UpdateTabButtons();
    }

    private View BuildTabBar(LocalizationService text)
    {
        var tabs = new[]
        {
            text["AtlasMap"],
            text["AtlasTimeline"],
            text["AtlasAreas"],
            text["AtlasInsights"]
        };
        var strip = new HorizontalStackLayout
        {
            Spacing = 8,
            Padding = new Thickness(2, 1)
        };

        for (var index = 0; index < tabs.Length; index++)
        {
            var selectedIndex = index;
            var button = Ui.Small(tabs[index]);
            button.MinimumWidthRequest = DeviceInfo.Idiom == DeviceIdiom.Phone ? 112 : 136;
            button.Clicked += (_, _) => _vm.SelectedViewIndex = selectedIndex;
            _tabButtons[index] = button;
            strip.Children.Add(button);
        }

        return new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
            Content = strip
        };
    }

    private View BuildTimeline(LocalizationService text)
    {
        return new CollectionView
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

                var dot = new Border
                {
                    WidthRequest = 14,
                    HeightRequest = 14,
                    StrokeThickness = 0,
                    StrokeShape = new Ellipse(),
                    VerticalOptions = LayoutOptions.Start,
                    Margin = new Thickness(0, 20, 0, 0)
                };
                dot.SetDynamicResource(Border.BackgroundColorProperty, "PrimaryColor");

                var card = Ui.Card(new VerticalStackLayout
                {
                    Spacing = 5,
                    Children = { group, title, summary, meta, open }
                });
                card.Margin = new Thickness(0, 4, 0, 4);

                var row = new Grid
                {
                    ColumnSpacing = 10,
                    ColumnDefinitions =
                    {
                        new ColumnDefinition { Width = GridLength.Auto },
                        new ColumnDefinition { Width = GridLength.Star }
                    }
                };
                row.Add(dot, 0, 0);
                row.Add(card, 1, 0);
                return row;
            })
        };
    }

    private View BuildAreas(LocalizationService text)
    {
        return new CollectionView
        {
            ItemsSource = _vm.AreaSummaries,
            SelectionMode = SelectionMode.None,
            ItemsLayout = new GridItemsLayout(
                DeviceInfo.Idiom == DeviceIdiom.Phone ? 1 : 2,
                ItemsLayoutOrientation.Vertical)
            {
                HorizontalItemSpacing = 10,
                VerticalItemSpacing = 10
            },
            ItemTemplate = new DataTemplate(() =>
            {
                var title = Ui.Label(string.Empty, 17, true);
                title.SetBinding(Label.TextProperty, nameof(AtlasAreaSummary.Title));
                var description = Ui.Secondary(string.Empty, 12);
                description.SetBinding(Label.TextProperty, nameof(AtlasAreaSummary.Description));
                var count = Ui.Label(string.Empty, 11, true);
                count.SetBinding(
                    Label.TextProperty,
                    new Binding(nameof(AtlasAreaSummary.Count), stringFormat: text["AtlasAreaCountFormat"]));
                count.HorizontalTextAlignment = TextAlignment.Center;
                count.VerticalTextAlignment = TextAlignment.Center;

                var badge = new Border
                {
                    Content = count,
                    Padding = new Thickness(12, 6),
                    StrokeThickness = 1,
                    StrokeShape = new RoundRectangle { CornerRadius = 14 },
                    HorizontalOptions = LayoutOptions.Start
                };
                badge.SetDynamicResource(Border.BackgroundColorProperty, "CardBackground");
                badge.SetDynamicResource(Border.StrokeProperty, "PrimaryColor");

                var open = Ui.Outline(text["ExploreArea"]);
                open.Command = _vm.SelectAreaCommand;
                open.SetBinding(Button.CommandParameterProperty, ".");

                return Ui.Card(new VerticalStackLayout
                {
                    Spacing = 8,
                    Children = { title, description, badge, open }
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

        var interactionHint = Ui.Secondary(text["AtlasInteractionHintV2"], 10);
        var graphHeader = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        graphHeader.Add(interactionHint, 0, 0);
        graphHeader.Add(controls, 1, 0);

        var graphGrid = new Grid
        {
            RowSpacing = 8,
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star }
            }
        };
        graphGrid.Add(graphHeader, 0, 0);
        graphGrid.Add(_graph, 0, 1);

        var graphCard = Ui.Card(graphGrid);
        graphCard.Padding = new Thickness(10);
        graphCard.Margin = new Thickness(0);

        var surface = new Grid();
        surface.Add(graphCard);
        surface.Add(BuildDetailsDrawer(text));
        surface.Add(BuildRelationPanel(text));
        return surface;
    }

    private View BuildDetailsDrawer(LocalizationService text)
    {
        var close = Ui.Small("×");
        close.Command = _vm.CloseDetailsCommand;
        close.WidthRequest = 42;

        var drawerTitle = Ui.Secondary(text["AtlasNodeDetails"], 11);
        var drawerHeader = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        drawerHeader.Add(drawerTitle, 0, 0);
        drawerHeader.Add(close, 1, 0);

        var selectedTitle = Ui.Label(string.Empty, 20, true);
        selectedTitle.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.SelectedTitle));
        var selectedSummary = Ui.Label(string.Empty, 13);
        selectedSummary.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.SelectedSummary));
        var selectedDate = Ui.Secondary(string.Empty, 11);
        selectedDate.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.SelectedDateText));
        var selectedMetadata = Ui.Secondary(string.Empty, 11);
        selectedMetadata.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.SelectedMetadata));
        var selectedOriginalText = Ui.Label(string.Empty, 12);
        selectedOriginalText.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.SelectedOriginalText));
        var emptyRelations = Ui.Secondary(string.Empty, 12);
        emptyRelations.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.SelectedRelations));

        var relationItems = new VerticalStackLayout { Spacing = 7 };
        BindableLayout.SetItemsSource(relationItems, _vm.SelectedRelationItems);
        BindableLayout.SetItemTemplate(relationItems, new DataTemplate(() =>
        {
            var relationTitle = Ui.Label(string.Empty, 12, true);
            relationTitle.SetBinding(Label.TextProperty, nameof(AtlasRelationItem.RelationTitle));
            var otherTitle = Ui.Secondary(string.Empty, 11);
            otherTitle.SetBinding(Label.TextProperty, new MultiBinding
            {
                StringFormat = "{0} {1}",
                Bindings =
                {
                    new Binding(nameof(AtlasRelationItem.DirectionText)),
                    new Binding(nameof(AtlasRelationItem.OtherTitle))
                }
            });

            var delete = Ui.Small(text["Delete"]);
            delete.SetBinding(Button.CommandParameterProperty, ".");
            delete.Clicked += async (sender, _) =>
            {
                if (sender is not Button button ||
                    button.CommandParameter is not AtlasRelationItem item)
                {
                    return;
                }

                var confirmed = await DisplayAlert(
                    text["AtlasDeleteRelationTitle"],
                    text["AtlasDeleteRelationConfirm"],
                    text["Delete"],
                    text["Cancel"]);
                if (confirmed)
                {
                    await _vm.DeleteRelationCommand.ExecuteAsync(item);
                }
            };

            var row = new Grid
            {
                Padding = new Thickness(10, 8),
                ColumnSpacing = 8,
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Auto }
                }
            };
            row.Add(new VerticalStackLayout
            {
                Spacing = 2,
                Children = { relationTitle, otherTitle }
            }, 0, 0);
            row.Add(delete, 1, 0);

            var card = new Border
            {
                Content = row,
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 12 }
            };
            card.SetDynamicResource(Border.BackgroundColorProperty, "CardBackground");
            card.SetDynamicResource(Border.StrokeProperty, "BorderColor");
            return card;
        }));

        var createRelation = Ui.Primary(text["AtlasStartRelation"]);
        createRelation.Command = _vm.BeginRelationCommand;
        var status = Ui.Secondary(string.Empty, 11);
        status.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.StatusMessage));

        var body = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Spacing = 9,
                Children =
                {
                    drawerHeader,
                    selectedTitle,
                    selectedSummary,
                    selectedDate,
                    selectedMetadata,
                    Ui.Secondary(text["AtlasOriginalText"], 11),
                    selectedOriginalText,
                    Ui.Secondary(text["MemoryRelations"], 11),
                    emptyRelations,
                    relationItems,
                    createRelation,
                    status,
                    Ui.ErrorLabel()
                }
            }
        };

        var drawer = Ui.Card(body);
        drawer.Padding = new Thickness(18);
        drawer.Margin = new Thickness(12);
        drawer.ZIndex = 20;
        drawer.SetBinding(IsVisibleProperty, nameof(MemoryGraphViewModel.ShowDetailsDrawer));

        if (DeviceInfo.Idiom == DeviceIdiom.Phone)
        {
            drawer.HorizontalOptions = LayoutOptions.Fill;
            drawer.VerticalOptions = LayoutOptions.End;
            drawer.HeightRequest = 430;
        }
        else
        {
            drawer.WidthRequest = 410;
            drawer.HorizontalOptions = LayoutOptions.End;
            drawer.VerticalOptions = LayoutOptions.Fill;
        }

        return drawer;
    }

    private View BuildRelationPanel(LocalizationService text)
    {
        var title = Ui.Label(text["AtlasCreateRelationTitle"], 17, true);
        var instruction = Ui.Secondary(text["AtlasRelationSelectTarget"], 12);
        var target = Ui.Label(string.Empty, 13, true);
        target.SetBinding(
            Label.TextProperty,
            new Binding(nameof(MemoryGraphViewModel.RelationTargetTitle), stringFormat: text["AtlasRelationTargetFormat"]));
        target.SetBinding(IsVisibleProperty, nameof(MemoryGraphViewModel.HasRelationTarget));

        var choices = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            JustifyContent = FlexJustify.Start,
            AlignItems = FlexAlignItems.Start
        };
        foreach (var option in _vm.QuickRelationOptions)
        {
            var button = Ui.Small(option.Title);
            button.Margin = new Thickness(4);
            button.Command = _vm.CreateQuickRelationCommand;
            button.CommandParameter = option;
            button.SetBinding(IsEnabledProperty, nameof(MemoryGraphViewModel.HasRelationTarget));
            choices.Children.Add(button);
        }

        var status = Ui.Secondary(string.Empty, 11);
        status.SetBinding(Label.TextProperty, nameof(MemoryGraphViewModel.StatusMessage));
        var cancel = Ui.Outline(text["Cancel"]);
        cancel.Command = _vm.CancelRelationCommand;

        var panel = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children = { title, instruction, target, choices, status, cancel }
        });
        panel.Padding = new Thickness(16);
        panel.Margin = new Thickness(16);
        panel.MaximumWidthRequest = 720;
        panel.HorizontalOptions = LayoutOptions.Center;
        panel.VerticalOptions = LayoutOptions.End;
        panel.ZIndex = 30;
        panel.SetBinding(IsVisibleProperty, nameof(MemoryGraphViewModel.IsRelationMode));
        return panel;
    }

    private View BuildInsights(LocalizationService text)
    {
        return new CollectionView
        {
            ItemsSource = _vm.Insights,
            SelectionMode = SelectionMode.None,
            ItemTemplate = new DataTemplate(() =>
            {
                var glyph = Ui.Label("✦", 21, true);
                glyph.SetDynamicResource(Label.TextColorProperty, "PrimaryColor");
                var title = Ui.Label(string.Empty, 17, true);
                title.SetBinding(Label.TextProperty, nameof(AtlasInsightItem.Title));
                var description = Ui.Label(string.Empty, 13);
                description.SetBinding(Label.TextProperty, nameof(AtlasInsightItem.Description));
                var evidence = Ui.Secondary(string.Empty, 11);
                evidence.SetBinding(Label.TextProperty, nameof(AtlasInsightItem.Evidence));

                var heading = new HorizontalStackLayout
                {
                    Spacing = 8,
                    Children = { glyph, title }
                };
                return Ui.Card(new VerticalStackLayout
                {
                    Spacing = 7,
                    Children = { heading, description, evidence }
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
        _graph.SetData(_vm.Nodes.ToArray(), _vm.Edges.ToArray(), _vm.OrderedAreaNodeIds);
        RefreshGraphSelection();
    }

    private void RefreshGraphSelection()
    {
        _graph.SelectNode(_vm.SelectedNode?.Id);
        _graph.SetRelationTarget(_vm.IsRelationMode ? _vm.SelectedTarget?.Id : null);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MemoryGraphViewModel.SelectedNode)
            or nameof(MemoryGraphViewModel.SelectedTarget)
            or nameof(MemoryGraphViewModel.IsRelationMode))
        {
            RefreshGraphSelection();
        }

        if (e.PropertyName is nameof(MemoryGraphViewModel.SelectedViewIndex))
        {
            UpdateTabButtons();
        }
    }

    private void UpdateTabButtons()
    {
        foreach (var item in _tabButtons)
        {
            if (item.Key == _vm.SelectedViewIndex)
            {
                item.Value.SetDynamicResource(Button.BackgroundColorProperty, "PrimaryColor");
                item.Value.TextColor = Colors.White;
                item.Value.FontAttributes = FontAttributes.Bold;
            }
            else
            {
                item.Value.SetDynamicResource(Button.BackgroundColorProperty, "CardBackground");
                item.Value.SetDynamicResource(Button.TextColorProperty, "TextPrimary");
                item.Value.FontAttributes = FontAttributes.None;
            }
        }
    }
}
