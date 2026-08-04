using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class ReportsPage : ContentPage
{
    private readonly ReportsViewModel _vm;

    public ReportsPage(ReportsViewModel vm, LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["Reports"];
        Ui.StylePage(this, text);

        Label Bound(string property, double size = 18)
        {
            var label = Ui.Label("--", size, true);
            label.SetBinding(Label.TextProperty, property);
            return label;
        }

        var periodPicker = Ui.Picker(
            text["ReportPeriodSummary"],
            [text["DailyReport"], text["WeeklyReport"], text["MonthlyReport"]],
            nameof(ReportsViewModel.SelectedPeriodIndex));
        var range = Ui.Secondary(string.Empty, 12);
        range.SetBinding(Label.TextProperty, nameof(ReportsViewModel.PeriodRange));

        var generate = Ui.Primary(text["GenerateReview"]);
        generate.Command = vm.GenerateReviewCommand;
        generate.SetBinding(IsVisibleProperty, nameof(ReportsViewModel.ShowWeeklyGenerate));
        generate.SetBinding(IsEnabledProperty, new Binding(nameof(ReportsViewModel.IsBusy), converter: new InverseBoolConverter()));
        var busy = new ActivityIndicator();
        busy.SetDynamicResource(ActivityIndicator.ColorProperty, "PrimaryColor");
        busy.SetBinding(ActivityIndicator.IsRunningProperty, nameof(ReportsViewModel.IsBusy));
        busy.SetBinding(ActivityIndicator.IsVisibleProperty, nameof(ReportsViewModel.IsBusy));

        var generationStatus = Ui.Secondary(string.Empty, 12);
        generationStatus.SetBinding(Label.TextProperty, nameof(ReportsViewModel.GenerationStatus));
        var readiness = Ui.Secondary(string.Empty, 13);
        readiness.SetBinding(Label.TextProperty, nameof(ReportsViewModel.ReadinessMessage));
        var confidence = Ui.Secondary(string.Empty, 12);
        confidence.SetBinding(Label.TextProperty, nameof(ReportsViewModel.ScoreConfidence));
        var evidence = Ui.Secondary(string.Empty, 12);
        evidence.SetBinding(Label.TextProperty, nameof(ReportsViewModel.ScoreEvidence));

        var performanceGrid = new Grid
        {
            ColumnSpacing = 8,
            RowSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star }
            }
        };
        performanceGrid.Add(ScoreCard(text["TaskReliability"], Bound(nameof(ReportsViewModel.TaskReliability))), 0, 0);
        performanceGrid.Add(ScoreCard(text["HabitScore"], Bound(nameof(ReportsViewModel.HabitScore))), 1, 0);
        performanceGrid.Add(ScoreCard(text["GoalMomentum"], Bound(nameof(ReportsViewModel.GoalMomentum))), 0, 1);
        performanceGrid.Add(ScoreCard(text["PlanningRealism"], Bound(nameof(ReportsViewModel.PlanningRealism))), 1, 1);
        performanceGrid.Add(ScoreCard(text["ReflectionRecovery"], Bound(nameof(ReportsViewModel.ReflectionRecovery))), 0, 2);

        var openWheel = Ui.Outline(text["OpenLifeWheel"]);
        openWheel.Clicked += (_, _) => Navigate(AppRoutes.LifeWheel);
        var wheelGrid = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star }
            }
        };
        wheelGrid.Add(Metric(text["LifeLevel"], Bound(nameof(ReportsViewModel.LifeWheelLevel))), 0, 0);
        wheelGrid.Add(Metric(text["BalanceScore"], Bound(nameof(ReportsViewModel.LifeWheelBalance))), 1, 0);
        wheelGrid.Add(Metric(text["NeedsAttention"], Bound(nameof(ReportsViewModel.LifeWheelAttention), 14)), 2, 0);

        var observations = Ui.Label(string.Empty);
        observations.SetBinding(Label.TextProperty, nameof(ReportsViewModel.Observations));
        var recommendations = Ui.Label(string.Empty);
        recommendations.SetBinding(Label.TextProperty, nameof(ReportsViewModel.Recommendations));
        var reviewSource = Ui.Secondary(string.Empty, 11);
        reviewSource.SetBinding(Label.TextProperty, nameof(ReportsViewModel.ReviewSource));

        var periodMetrics = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star }
            }
        };
        periodMetrics.Add(Metric(text["CompletedTasks"], Bound(nameof(ReportsViewModel.CompletedTasks))), 0, 0);
        periodMetrics.Add(Metric(text["MissedActivities"], Bound(nameof(ReportsViewModel.MissedActivities))), 1, 0);
        periodMetrics.Add(Metric(text["Consistency"], Bound(nameof(ReportsViewModel.HabitConsistency))), 2, 0);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(18, 12, 18, 30),
                Spacing = 12,
                MaximumWidthRequest = 980,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    Ui.Card(new VerticalStackLayout
                    {
                        Spacing = 6,
                        Children =
                        {
                            Ui.Label(text["PerformanceScore"], 20, true),
                            Bound(nameof(ReportsViewModel.PerformanceScore), 38),
                            readiness,
                            confidence,
                            evidence,
                            Ui.Secondary(text["PerformanceFormulaHint"], 11)
                        }
                    }),
                    performanceGrid,
                    Ui.Label(text["LifeWheel"], 22, true),
                    Ui.Card(new VerticalStackLayout { Spacing = 8, Children = { wheelGrid, openWheel } }),
                    Ui.Label(text["ReportPeriodSummary"], 22, true),
                    Ui.Card(new VerticalStackLayout { Spacing = 8, Children = { periodPicker, range, periodMetrics } }),
                    generate,
                    busy,
                    generationStatus,
                    reviewSource,
                    Ui.Label(text["GoalProgress"], 18, true),
                    Ui.Card(Bound(nameof(ReportsViewModel.GoalProgressSummary), 14)),
                    Ui.Label(text["Observations"], 18, true),
                    Ui.Card(observations),
                    BuildDailySuggestions(text, recommendations),
                    Ui.ErrorLabel()
                }
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }

    private static Border ScoreCard(string title, View value) =>
        Ui.Card(new VerticalStackLayout { Children = { Ui.Secondary(title), value } });

    private static VerticalStackLayout Metric(string title, View value) =>
        new() { Children = { Ui.Secondary(title), value } };

    private View BuildDailySuggestions(LocalizationService text, View recommendations)
    {
        var section = new VerticalStackLayout
        {
            Spacing = 6,
            Children =
            {
                Ui.Label(text["DailySuggestions"], 18, true),
                Ui.Card(recommendations)
            }
        };
        section.SetBinding(IsVisibleProperty, nameof(ReportsViewModel.ShowDailySuggestions));
        return section;
    }

    private static void Navigate(string route)
    {
        if (Shell.Current is AppShell shell)
        {
            shell.NavigateTo(route);
        }
    }
}
