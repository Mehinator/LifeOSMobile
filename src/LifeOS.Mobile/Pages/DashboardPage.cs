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

        var welcome = Ui.Label(string.Empty, 18, true);
        welcome.SetBinding(Label.TextProperty, nameof(DashboardViewModel.WelcomeMessage));
        var aiStatus = Ui.Secondary(string.Empty, 12);
        aiStatus.SetBinding(Label.TextProperty, nameof(DashboardViewModel.AiStatusText));
        var capacity = Ui.Secondary(string.Empty, 12);
        capacity.SetBinding(Label.TextProperty, nameof(DashboardViewModel.CapacityText));
        var contextCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 5,
            Children = { welcome, aiStatus, capacity }
        });

        var morningFocus = Ui.Editor(text["MorningFocus"], nameof(DashboardViewModel.MorningFocus));
        morningFocus.MinimumHeightRequest = 70;
        var energy = Ui.Picker(
            text["EnergyToday"],
            Ui.EnergyLevels(text),
            nameof(DashboardViewModel.SelectedEnergyIndex));
        var saveMorning = Ui.Primary(text["SaveMorningCheckIn"]);
        saveMorning.Command = vm.SaveMorningCommand;
        var morningStatus = Ui.Secondary(string.Empty, 11);
        morningStatus.SetBinding(Label.TextProperty, nameof(DashboardViewModel.MorningStatus));
        var morningCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Label(text["MorningCheckIn"], 18, true),
                morningFocus,
                energy,
                saveMorning,
                morningStatus
            }
        });
        morningCard.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.ShowMorningCheckIn));

        var eveningReflection = Ui.Editor(
            text["EveningReflection"],
            nameof(DashboardViewModel.EveningReflection));
        eveningReflection.MinimumHeightRequest = 70;
        var saveEvening = Ui.Primary(text["SaveEveningCheckIn"]);
        saveEvening.Command = vm.SaveEveningCommand;
        var eveningStatus = Ui.Secondary(string.Empty, 11);
        eveningStatus.SetBinding(Label.TextProperty, nameof(DashboardViewModel.EveningStatus));
        var eveningCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Label(text["EveningCheckIn"], 18, true),
                Ui.Secondary(text["UnknownNotFailure"], 11),
                eveningReflection,
                saveEvening,
                eveningStatus
            }
        });
        eveningCard.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.ShowEveningCheckIn));

        var performanceScore = Ui.Label("--", 38, true);
        performanceScore.HorizontalTextAlignment = TextAlignment.Center;
        performanceScore.SetBinding(Label.TextProperty, nameof(DashboardViewModel.PerformanceScore));
        var performanceMessage = Ui.Secondary(string.Empty, 12);
        performanceMessage.HorizontalTextAlignment = TextAlignment.Center;
        performanceMessage.SetBinding(Label.TextProperty, nameof(DashboardViewModel.PerformanceMessage));
        var performanceCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 5,
            Children = { Ui.Secondary(text["PerformanceScore"], 13), performanceScore, performanceMessage }
        });

        var balanceScore = Ui.Label("--", 32, true);
        balanceScore.SetBinding(Label.TextProperty, nameof(DashboardViewModel.BalanceScore));
        var wheelLevel = Ui.Label("--", 32, true);
        wheelLevel.SetBinding(Label.TextProperty, nameof(DashboardViewModel.WheelLevel));
        var wheelAttention = Ui.Secondary(string.Empty, 12);
        wheelAttention.SetBinding(Label.TextProperty, nameof(DashboardViewModel.WheelAttention));
        var balanceMessage = Ui.Secondary(string.Empty, 12);
        balanceMessage.SetBinding(Label.TextProperty, nameof(DashboardViewModel.BalanceMessage));
        var openWheel = Ui.Outline(text["OpenLifeWheel"]);
        openWheel.Clicked += (_, _) => Navigate(AppRoutes.LifeWheel);
        var balanceGrid = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star }
            }
        };
        balanceGrid.Add(new VerticalStackLayout { Children = { Ui.Secondary(text["LifeLevel"]), wheelLevel } }, 0, 0);
        balanceGrid.Add(new VerticalStackLayout { Children = { Ui.Secondary(text["BalanceScore"]), balanceScore } }, 1, 0);
        var balanceCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children = { Ui.Label(text["LifeWheel"], 17, true), balanceGrid, wheelAttention, balanceMessage, openWheel }
        });

        var capture = Action(text["CaptureThought"], AppRoutes.BrainDump, true);
        var ask = Action(text["AskZistara"], AppRoutes.AskZistara, false);
        var memory = Action(text["Memory"], AppRoutes.Memory, false);
        var coach = Action(text["HabitCoach"], AppRoutes.HabitCoach, false);
        var tasks = Action(text["OpenTasks"], AppRoutes.Tasks, false);
        var goals = Action(text["OpenGoals"], AppRoutes.Goals, false);
        var habits = Action(text["OpenHabits"], AppRoutes.Habits, false);

        var quickActions = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            JustifyContent = FlexJustify.Start,
            AlignItems = FlexAlignItems.Start,
            Children = { capture, ask, memory, coach, tasks, goals, habits }
        };
        foreach (var button in quickActions.Children.OfType<Button>())
        {
            button.Margin = new Thickness(0, 0, 8, 8);
            button.MinimumWidthRequest = 165;
        }

        var quickStartCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children = { Ui.Label(text["QuickStart"], 19, true), Ui.Secondary(text["QuickStartHint"], 13), quickActions }
        });

        var planSummary = Ui.Secondary(string.Empty, 13);
        planSummary.SetBinding(Label.TextProperty, nameof(DashboardViewModel.PlanSummary));
        var planSource = Ui.Secondary(string.Empty, 11);
        planSource.SetBinding(Label.TextProperty, nameof(DashboardViewModel.PlanSource));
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
            var duration = Ui.Secondary(string.Empty, 11);
            duration.SetBinding(Label.TextProperty,
                new Binding(nameof(DailyPlanItem.PlannedMinutes), stringFormat: $"{text["EstimatedMinutes"]}: {{0}}"));
            var reason = Ui.Secondary(string.Empty);
            reason.SetBinding(Label.TextProperty, nameof(DailyPlanItem.Reason));
            return Ui.Card(new VerticalStackLayout { Spacing = 4, Children = { type, title, duration, reason } });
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
            progress.SetBinding(Label.TextProperty, new Binding("ProgressPercent", stringFormat: "{0:0.#}%"));
            return Ui.Card(new VerticalStackLayout { Spacing = 4, Children = { name, progress } });
        }));
        goalsStack.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.HasGoals));
        var goalsEmpty = Ui.EmptyState(text["ActiveGoals"], text["NoGoalsYet"]);
        goalsEmpty.SetBinding(IsVisibleProperty,
            new Binding(nameof(DashboardViewModel.HasGoals), converter: new InverseBoolConverter()));

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(22, 18, 22, 28),
                Spacing = 14,
                MaximumWidthRequest = 1050,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    contextCard,
                    morningCard,
                    eveningCard,
                    quickStartCard,
                    performanceCard,
                    balanceCard,
                    Ui.Label(text["TodayPlan"], 20, true),
                    planSummary,
                    planSource,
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
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }

    private static Button Action(string title, string route, bool primary)
    {
        var button = primary ? Ui.Primary(title) : Ui.Outline(title);
        button.Clicked += (_, _) => Navigate(route);
        return button;
    }

    private static void Navigate(string route)
    {
        if (Shell.Current is AppShell shell)
        {
            shell.NavigateTo(route);
        }
    }
}
