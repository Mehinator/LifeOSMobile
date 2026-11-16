using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.Pages;

/// <summary>The "More" tab: everything that is not needed every day, as plain rows that say what they are.</summary>
public sealed class WorldPage : ContentPage
{
    public WorldPage(LocalizationService text)
    {
        Title = text["MoreTitle"];
        Ui.StylePage(this, text);

        Content = Ui.Column(
            Ui.PageTitle(text["MoreTitle"]),
            Ui.SectionTitle(text["MoreGroupPlan"]),
            Group(text,
                (text["Goals"], text["MoreGoalsDesc"], AppRoutes.Goals),
                (text["LifeWheel"], text["MoreWheelDesc"], AppRoutes.LifeWheel),
                (text["Reports"], text["MoreReportsDesc"], AppRoutes.Reports),
                (text["HabitCoach"], text["MoreCoachDesc"], AppRoutes.HabitCoach)),
            Ui.SectionTitle(text["MoreGroupMemory"]),
            Group(text,
                (text["MyCaptures"], text["MoreCapturesDesc"], AppRoutes.BrainDump),
                (text["Memory"], text["MoreMemoryDesc"], AppRoutes.Memory),
                (text["LifeGraph"], text["MoreAtlasDesc"], AppRoutes.LifeGraph)),
            Ui.SectionTitle(text["MoreGroupApp"]),
            Group(text,
                (text["Settings"], text["MoreSettingsDesc"], AppRoutes.Settings),
                (text["MoreAiTitle"], text["MoreAiDesc"], AppRoutes.AiProviders),
                (text["HelpAndGuide"], text["MoreHelpDesc"], AppRoutes.Help)));
    }

    private static Border Group(LocalizationService text, params (string Title, string Description, string Route)[] rows)
    {
        var stack = new VerticalStackLayout { Spacing = 0 };
        for (var i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            if (i > 0)
            {
                stack.Children.Add(Ui.Hairline());
            }
            stack.Children.Add(Ui.NavRow(row.Title, row.Description, () => Open(row.Route), text.IsPersian));
        }

        var card = Ui.Card(stack);
        card.Padding = 0;
        return card;
    }

    private static void Open(string route)
    {
        if (Shell.Current is AppShell shell)
        {
            shell.NavigateTo(route);
        }
    }
}
