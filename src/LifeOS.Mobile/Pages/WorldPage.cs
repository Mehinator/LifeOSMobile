using LifeOS.Mobile.Services;
using Microsoft.Maui.Layouts;

namespace LifeOS.Mobile.Pages;

public sealed class WorldPage : ContentPage
{
    public WorldPage(LocalizationService text)
    {
        Title = text["MyWorld"];
        Ui.StylePage(this, text);

        var life = Section(
            text["LifeAndMemory"],
            text["LifeAndMemoryHint"],
            [
                Action(text["LifeGraph"], AppRoutes.LifeGraph),
                Action(text["LifeWheel"], AppRoutes.LifeWheel),
                Action(text["Memory"], AppRoutes.Memory)
            ]);

        var plans = Section(
            text["PlansAndRoutines"],
            text["PlansAndRoutinesHint"],
            [
                Action(text["Tasks"], AppRoutes.Tasks),
                Action(text["Goals"], AppRoutes.Goals),
                Action(text["Habits"], AppRoutes.Habits),
                Action(text["HabitCoach"], AppRoutes.HabitCoach)
            ]);

        var insights = Section(
            text["InsightsAndSettings"],
            text["InsightsAndSettingsHint"],
            [
                Action(text["Reports"], AppRoutes.Reports),
                Action(text["AiProviderCenter"], AppRoutes.AiProviders),
                Action(text["Settings"], AppRoutes.Settings),
                Action(text["Diagnostics"], AppRoutes.Diagnostics)
            ]);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(18, 18, 18, 30),
                Spacing = 12,
                MaximumWidthRequest = 760,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    Ui.Label(text["MyWorld"], 28, true),
                    Ui.Secondary(text["MyWorldHint"], 13),
                    life,
                    plans,
                    insights
                }
            }
        };
    }

    private static Border Section(string title, string hint, IReadOnlyList<Button> buttons)
    {
        var actions = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            JustifyContent = FlexJustify.Start
        };
        foreach (var button in buttons)
        {
            button.Margin = new Thickness(0, 0, 7, 7);
            actions.Children.Add(button);
        }

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 7,
            Children =
            {
                Ui.Label(title, 19, true),
                Ui.Secondary(hint, 12),
                actions
            }
        });
    }

    private static Button Action(string title, string route)
    {
        var button = Ui.Outline(title);
        button.Clicked += (_, _) =>
        {
            if (Shell.Current is AppShell shell)
            {
                shell.NavigateTo(route);
            }
        };
        return button;
    }
}
