using LifeOS.Mobile.Pages;
using LifeOS.Mobile.Services;
using Microsoft.Extensions.DependencyInjection;

namespace LifeOS.Mobile;

internal static class AppRoutes
{
    public const string Dashboard = "dashboard";
    public const string AskZistara = "ask-zistara";
    public const string World = "world";
    public const string BrainDump = "brain-dump";
    public const string Tasks = "tasks";
    public const string Goals = "goals";
    public const string Habits = "habits";
    public const string HabitCoach = "habit-coach";
    public const string Memory = "memory";
    public const string LifeGraph = "life-graph";
    public const string Reports = "reports";
    public const string LifeWheel = "life-wheel";
    public const string AiProviders = "ai-providers";
    public const string Settings = "settings";
    public const string Diagnostics = "diagnostics";
    public const string Help = "help";
    public const string About = "about";
}

public sealed class AppShell : Shell
{
    private readonly Dictionary<string, FlyoutItem> _navigationItems = new(StringComparer.OrdinalIgnoreCase);

    public AppShell(IServiceProvider services, LocalizationService text, PuterAiBridgeService freeAiBridge)
    {
        Title = text["AppTitle"];
        FlowDirection = text.FlowDirection;

        FlyoutBehavior = FlyoutBehavior.Flyout;
        FlyoutWidth = 270;

        FlyoutHeader = CreateHeader(text);
        FlyoutFooter = CreateFooter(text, freeAiBridge);

        AddNavigationItem(AppRoutes.Dashboard, text["Today"], services.GetRequiredService<DashboardPage>());
        AddNavigationItem(AppRoutes.BrainDump, text["MyCaptures"], services.GetRequiredService<BrainDumpPage>());
        AddNavigationItem(AppRoutes.AskZistara, text["Zistara"], services.GetRequiredService<AskZistaraPage>());
        AddNavigationItem(AppRoutes.World, text["MyWorld"], services.GetRequiredService<WorldPage>());

        AddNavigationItem(AppRoutes.Tasks, text["Tasks"], services.GetRequiredService<TasksPage>(), false);
        AddNavigationItem(AppRoutes.Goals, text["Goals"], services.GetRequiredService<GoalsPage>(), false);
        AddNavigationItem(AppRoutes.Habits, text["Habits"], services.GetRequiredService<HabitsPage>(), false);
        AddNavigationItem(AppRoutes.HabitCoach, text["HabitCoach"], services.GetRequiredService<HabitCoachPage>(), false);
        AddNavigationItem(AppRoutes.Memory, text["Memory"], services.GetRequiredService<MemoryPage>(), false);
        AddNavigationItem(AppRoutes.LifeGraph, text["LifeGraph"], services.GetRequiredService<MemoryGraphPage>(), false);
        AddNavigationItem(AppRoutes.LifeWheel, text["LifeWheel"], services.GetRequiredService<LifeWheelPage>(), false);
        AddNavigationItem(AppRoutes.Reports, text["Reports"], services.GetRequiredService<ReportsPage>(), false);
        AddNavigationItem(AppRoutes.AiProviders, text["AiProviderCenter"], services.GetRequiredService<AiProviderCenterPage>(), false);
        AddNavigationItem(AppRoutes.Settings, text["Settings"], services.GetRequiredService<SettingsPage>(), false);
        AddNavigationItem(AppRoutes.Diagnostics, text["Diagnostics"], services.GetRequiredService<DiagnosticsPage>(), false);
        AddNavigationItem(AppRoutes.Help, text["HelpAndGuide"], services.GetRequiredService<HelpPage>(), false);
        AddNavigationItem(AppRoutes.About, text["About"], services.GetRequiredService<AboutPage>(), false);

        SetNavBarIsVisible(this, true);

        if (_navigationItems.TryGetValue(AppRoutes.Dashboard, out var today))
        {
            CurrentItem = today;
        }
    }

    public void NavigateTo(string route)
    {
        if (_navigationItems.TryGetValue(route, out var item))
        {
            CurrentItem = item;
            FlyoutIsPresented = false;
            AppDiagnostics.Write(
                DiagnosticLevel.Information,
                "Navigation",
                "RouteChanged",
                properties: new Dictionary<string, object?> { ["route"] = route });
        }
    }

    private void AddNavigationItem(string route, string title, Page page, bool visible = true)
    {
        var shellContent = new ShellContent
        {
            Route = route,
            Title = title,
            Content = page
        };

        var item = new FlyoutItem
        {
            Route = $"{route}-item",
            Title = title,
            Items = { shellContent }
        };

        Shell.SetFlyoutItemIsVisible(item, visible);
        _navigationItems.Add(route, item);
        Items.Add(item);
    }

    private static View CreateHeader(LocalizationService text)
    {
        var title = new Label
        {
            Text = text["AppTitle"],
            FontSize = 27,
            FontAttributes = FontAttributes.Bold
        };
        title.SetDynamicResource(Label.TextColorProperty, "TextPrimary");

        var subtitle = new Label
        {
            Text = text["AppSubtitle"],
            FontSize = 12,
            LineBreakMode = LineBreakMode.WordWrap
        };
        subtitle.SetDynamicResource(Label.TextColorProperty, "TextSecondary");

        var creator = new Label
        {
            Text = "Mehran Farashahi",
            FontSize = 10
        };
        creator.SetDynamicResource(Label.TextColorProperty, "TextSecondary");

        var container = new VerticalStackLayout
        {
            Padding = new Thickness(20, 24, 20, 18),
            Spacing = 4,
            Children = { title, subtitle, creator }
        };
        container.SetDynamicResource(VisualElement.BackgroundColorProperty, "CardBackground");
        return container;
    }

    private static View CreateFooter(LocalizationService text, PuterAiBridgeService freeAiBridge)
    {
        var label = new Label
        {
            Text = $"{text["PhaseOneLabel"]}\nCreated by Mehran Farashahi",
            FontSize = 10,
            Margin = new Thickness(20, 10, 20, 18)
        };
        label.SetDynamicResource(Label.TextColorProperty, "TextSecondary");
        return new Grid
        {
            Children =
            {
                label,
                new PuterAiBridgeView(freeAiBridge, compact: true)
            }
        };
    }
}
