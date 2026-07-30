using LifeOS.Domain.Entities;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;
using Microsoft.Maui.Layouts;

namespace LifeOS.Mobile.Pages;

public sealed class DashboardPage : ContentPage
{
    private readonly DashboardViewModel _vm;

    public DashboardPage(DashboardViewModel vm, LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["Dashboard"];
        Ui.StylePage(this, text);

        var balanceScore = Ui.Label("--", 38, true);
        balanceScore.HorizontalTextAlignment = TextAlignment.Center;
        balanceScore.SetBinding(Label.TextProperty, nameof(DashboardViewModel.BalanceScore));

        var balanceMessage = Ui.Secondary(string.Empty, 12);
        balanceMessage.HorizontalTextAlignment = TextAlignment.Center;
        balanceMessage.SetBinding(Label.TextProperty, nameof(DashboardViewModel.BalanceMessage));

        var balanceCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 5,
            Children =
            {
                Ui.Secondary(text["LifeBalance"], 13),
                balanceScore,
                balanceMessage
            }
        });

        var capture = Ui.Primary(text["CaptureThought"]);
        capture.Clicked += (_, _) => Navigate(AppRoutes.BrainDump);

        var tasks = Ui.Outline(text["OpenTasks"]);
        tasks.Clicked += (_, _) => Navigate(AppRoutes.Tasks);

        var goals = Ui.Outline(text["OpenGoals"]);
        goals.Clicked += (_, _) => Navigate(AppRoutes.Goals);

        var habits = Ui.Outline(text["OpenHabits"]);
        habits.Clicked += (_, _) => Navigate(AppRoutes.Habits);

        var quickActions = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            JustifyContent = FlexJustify.Start,
            AlignItems = FlexAlignItems.Start,
            Children = { capture, tasks, goals, habits }
        };
        foreach (var button in quickActions.Children.OfType<Button>())
        {
            button.Margin = new Thickness(0, 0, 8, 8);
            button.MinimumWidthRequest = 170;
        }

        var quickStartCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                Ui.Label(text["QuickStart"], 19, true),
                Ui.Secondary(text["QuickStartHint"], 13),
                quickActions
            }
        });
        quickStartCard.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.IsEmpty));

        var planSummary = Ui.Secondary(string.Empty, 13);
        planSummary.SetBinding(Label.TextProperty, nameof(DashboardViewModel.PlanSummary));

        var generate = Ui.Primary(text["GeneratePlan"]);
        generate.Command = vm.GeneratePlanCommand;
        generate.SetBinding(IsEnabledProperty, nameof(DashboardViewModel.CanGeneratePlan));

        var planStack = new VerticalStackLayout { Spacing = 8 };
        BindableLayout.SetItemsSource(planStack, vm.PlanItems);
        BindableLayout.SetItemTemplate(planStack, new DataTemplate(() =>
        {
            var type = Ui.Secondary(string.Empty);
            type.SetBinding(Label.TextProperty,
                new Binding(nameof(DailyPlanItem.ItemType), converter: new PlanItemTypeTextConverter(text)));

            var title = Ui.Label(string.Empty, 15, true);
            title.SetBinding(Label.TextProperty, nameof(DailyPlanItem.Title));

            var reason = Ui.Secondary(string.Empty);
            reason.SetBinding(Label.TextProperty, nameof(DailyPlanItem.Reason));

            return Ui.Card(new VerticalStackLayout
            {
                Spacing = 4,
                Children = { type, title, reason }
            });
        }));
        planStack.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.HasPlan));

        var planEmpty = Ui.EmptyState(text["NoPlanItems"], text["PlanNotGenerated"]);
        planEmpty.SetBinding(IsVisibleProperty,
            new Binding(nameof(DashboardViewModel.HasPlan), converter: new InverseBoolConverter()));

        var habitsStack = new VerticalStackLayout { Spacing = 8 };
        BindableLayout.SetItemsSource(habitsStack, vm.TodayHabits);
        BindableLayout.SetItemTemplate(habitsStack, new DataTemplate(() =>
        {
            var name = Ui.Label(string.Empty, 14, true);
            name.SetBinding(Label.TextProperty, "Habit.Title");

            var streak = Ui.Secondary(string.Empty);
            streak.SetBinding(Label.TextProperty,
                new Binding("CurrentStreak", stringFormat: $"{text["Streak"]}: {{0}}"));

            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Auto }
                }
            };
            row.Add(name, 0, 0);
            row.Add(streak, 1, 0);
            return Ui.Card(row);
        }));
        habitsStack.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.HasHabits));

        var habitsEmpty = Ui.EmptyState(text["TodayHabits"], text["NoHabitsYet"]);
        habitsEmpty.SetBinding(IsVisibleProperty,
            new Binding(nameof(DashboardViewModel.HasHabits), converter: new InverseBoolConverter()));

        var goalsStack = new VerticalStackLayout { Spacing = 8 };
        BindableLayout.SetItemsSource(goalsStack, vm.ActiveGoals);
        BindableLayout.SetItemTemplate(goalsStack, new DataTemplate(() =>
        {
            var name = Ui.Label(string.Empty, 14, true);
            name.SetBinding(Label.TextProperty, "Goal.Title");

            var progress = Ui.Secondary(string.Empty);
            progress.SetBinding(Label.TextProperty,
                new Binding("ProgressPercent", stringFormat: "{0:0.#}%"));

            return Ui.Card(new VerticalStackLayout
            {
                Spacing = 4,
                Children = { name, progress }
            });
        }));
        goalsStack.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.HasGoals));

        var goalsEmpty = Ui.EmptyState(text["ActiveGoals"], text["NoGoalsYet"]);
        goalsEmpty.SetBinding(IsVisibleProperty,
            new Binding(nameof(DashboardViewModel.HasGoals), converter: new InverseBoolConverter()));

        var content = new VerticalStackLayout
        {
            Padding = new Thickness(22, 18, 22, 28),
            Spacing = 14,
            MaximumWidthRequest = 1050,
            HorizontalOptions = LayoutOptions.Center,
            Children =
            {
                quickStartCard,
                balanceCard,
                Ui.Label(text["TodayPlan"], 20, true),
                planSummary,
                generate,
                planStack,
                planEmpty,
                Ui.Label(text["TodayHabits"], 20, true),
                habitsStack,
                habitsEmpty,
                Ui.Label(text["ActiveGoals"], 20, true),
                goalsStack,
                goalsEmpty,
                Ui.ErrorLabel()
            }
        };

        Content = new ScrollView { Content = content };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }

    private static void Navigate(string route)
    {
        if (Shell.Current is AppShell shell)
        {
            shell.NavigateTo(route);
        }
    }
}
