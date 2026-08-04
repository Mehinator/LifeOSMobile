using System.Collections.Specialized;
using System.ComponentModel;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class LifeWheelPage : ContentPage
{
    private readonly LifeWheelViewModel _vm;
    private readonly LifeWheelCanvas _canvas = new();

    public LifeWheelPage(LifeWheelViewModel vm, LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["LifeWheel"];
        Ui.StylePage(this, text);

        var name = Ui.Entry(text["DisplayName"], nameof(LifeWheelViewModel.DisplayName));
        var save = Ui.Primary(text["SaveLifeWheel"]);
        save.Clicked += async (_, _) =>
        {
            await vm.SaveCommand.ExecuteAsync(null);
            if (string.IsNullOrWhiteSpace(vm.ErrorMessage) && Shell.Current is AppShell shell)
            {
                shell.NavigateTo(AppRoutes.Dashboard);
            }
        };

        var overall = Bound(nameof(LifeWheelViewModel.OverallLevel), 30);
        var balance = Bound(nameof(LifeWheelViewModel.BalanceScore), 30);
        var attention = Bound(nameof(LifeWheelViewModel.AttentionDomain), 16);

        var summary = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star }
            }
        };
        summary.Add(Ui.Card(new VerticalStackLayout { Children = { Ui.Secondary(text["LifeLevel"]), overall } }), 0, 0);
        summary.Add(Ui.Card(new VerticalStackLayout { Children = { Ui.Secondary(text["BalanceScore"]), balance } }), 1, 0);
        summary.Add(Ui.Card(new VerticalStackLayout { Children = { Ui.Secondary(text["NeedsAttention"]), attention } }), 2, 0);

        var list = new VerticalStackLayout { Spacing = 8 };
        BindableLayout.SetItemsSource(list, vm.Domains);
        BindableLayout.SetItemTemplate(list, new DataTemplate(() => DomainEditor(text)));

        vm.Domains.CollectionChanged += OnDomainsChanged;
        vm.PropertyChanged += OnViewModelPropertyChanged;

        var status = Ui.Secondary(string.Empty, 12);
        status.SetBinding(Label.TextProperty, nameof(LifeWheelViewModel.StatusMessage));

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(18, 12, 18, 32),
                Spacing = 12,
                MaximumWidthRequest = 1050,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    Ui.Card(new VerticalStackLayout
                    {
                        Spacing = 8,
                        Children =
                        {
                            Ui.Label(text["LifeWheelIntro"], 18, true),
                            Ui.Secondary(text["LifeWheelQuestionsHint"], 12),
                            Ui.Secondary(text["LifeAreaFixedNote"], 11),
                            name
                        }
                    }),
                    summary,
                    Ui.Card(new VerticalStackLayout
                    {
                        Spacing = 6,
                        Children =
                        {
                            Ui.Secondary(text["LifeWheelLegend"], 11),
                            _canvas
                        }
                    }),
                    Ui.Label(text["LifeWheelAssessment"], 20, true),
                    list,
                    save,
                    status,
                    Ui.ErrorLabel()
                }
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
        RefreshCanvas();
    }

    private View DomainEditor(LocalizationService text)
    {
        var title = Ui.Label(string.Empty, 16, true);
        title.SetBinding(Label.TextProperty, nameof(LifeAreaInput.Title));

        var description = Ui.Secondary(string.Empty, 11);
        description.SetBinding(Label.TextProperty, nameof(LifeAreaInput.Description));

        var satisfaction = SliderRow(text["CurrentSatisfaction"], nameof(LifeAreaInput.Satisfaction));
        var importance = SliderRow(text["ThreeMonthImportance"], nameof(LifeAreaInput.Importance));
        var target = SliderRow(text["DesiredLevel"], nameof(LifeAreaInput.Target));
        var focus = new Switch();
        focus.SetBinding(Switch.IsToggledProperty, nameof(LifeAreaInput.IsFocus), BindingMode.TwoWay);

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children = { title, description, satisfaction, importance, target, Ui.SettingRow(text["FocusArea"], focus) }
        });
    }

    private static Grid SliderRow(string title, string binding)
    {
        var label = Ui.Secondary(title, 12);
        var value = Ui.Label("0", 13, true);
        value.SetBinding(Label.TextProperty, binding);
        var slider = new Slider { Minimum = 0, Maximum = 10 };
        slider.SetDynamicResource(Slider.MinimumTrackColorProperty, "PrimaryColor");
        slider.SetBinding(Slider.ValueProperty, new Binding(binding, BindingMode.TwoWay, converter: new IntDoubleConverter()));

        var grid = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = new GridLength(150) },
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = new GridLength(30) }
            }
        };
        grid.Add(label, 0, 0);
        grid.Add(slider, 1, 0);
        grid.Add(value, 2, 0);
        return grid;
    }

    private static Label Bound(string property, double size)
    {
        var label = Ui.Label("--", size, true);
        label.SetBinding(Label.TextProperty, property);
        return label;
    }

    private void OnDomainsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null)
        {
            foreach (LifeAreaInput item in e.NewItems)
            {
                item.PropertyChanged += OnDomainChanged;
            }
        }
        RefreshCanvas();
    }

    private void OnDomainChanged(object? sender, PropertyChangedEventArgs e) => RefreshCanvas();

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LifeWheelViewModel.HasAssessment))
        {
            RefreshCanvas();
        }
    }

    private void RefreshCanvas() => _canvas.SetData(_vm.Domains.ToArray());
}
