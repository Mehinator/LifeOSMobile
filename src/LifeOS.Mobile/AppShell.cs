using LifeOS.Mobile.Pages;
using LifeOS.Mobile.Services;
using Microsoft.Extensions.DependencyInjection;

namespace LifeOS.Mobile;

internal static class AppRoutes
{
    public const string Dashboard = "dashboard";
    public const string AskZistara = "ask-zistara";
    public const string BrainDump = "brain-dump";
    public const string Tasks = "tasks";
    public const string Goals = "goals";
    public const string Habits = "habits";
    public const string HabitCoach = "habit-coach";
    public const string Memory = "memory";
    public const string LifeGraph = "life-graph";
    public const string Reports = "reports";
    public const string AiProviders = "ai-providers";
    public const string Settings = "settings";
    public const string About = "about";
}

public sealed class AppShell : Shell
{
    private readonly Dictionary<string, FlyoutItem> _navigationItems = new(StringComparer.OrdinalIgnoreCase);

    public AppShell(IServiceProvider services, LocalizationService text)
    {
        Title = text["AppTitle"];
        FlowDirection = text.FlowDirection;

#if WINDOWS
        FlyoutBehavior = FlyoutBehavior.Locked;
        FlyoutWidth = 270;
#else
        FlyoutBehavior = FlyoutBehavior.Flyout;
#endif

        FlyoutHeader = CreateHeader(text);
        FlyoutFooter = CreateFooter(text);

        AddNavigationItem(AppRoutes.Dashboard, text["Dashboard"], services.GetRequiredService<DashboardPage>());
        AddNavigationItem(AppRoutes.AskZistara, text["AskZistara"], services.GetRequiredService<AskZistaraPage>());
        AddNavigationItem(AppRoutes.BrainDump, text["BrainDump"], services.GetRequiredService<BrainDumpPage>());
        AddNavigationItem(AppRoutes.Tasks, text["Tasks"], services.GetRequiredService<TasksPage>());
        AddNavigationItem(AppRoutes.Goals, text["Goals"], services.GetRequiredService<GoalsPage>());
        AddNavigationItem(AppRoutes.Habits, text["Habits"], services.GetRequiredService<HabitsPage>());
        AddNavigationItem(AppRoutes.HabitCoach, text["HabitCoach"], services.GetRequiredService<HabitCoachPage>());
        AddNavigationItem(AppRoutes.Memory, text["Memory"], services.GetRequiredService<MemoryPage>());
        AddNavigationItem(AppRoutes.LifeGraph, text["LifeGraph"], services.GetRequiredService<MemoryGraphPage>());
        AddNavigationItem(AppRoutes.Reports, text["Reports"], services.GetRequiredService<ReportsPage>());
        AddNavigationItem(AppRoutes.AiProviders, text["AiProviderCenter"], services.GetRequiredService<AiProviderCenterPage>());
        AddNavigationItem(AppRoutes.Settings, text["Settings"], services.GetRequiredService<SettingsPage>());
        AddNavigationItem(AppRoutes.About, text["About"], services.GetRequiredService<AboutPage>());

        SetNavBarIsVisible(this, true);
    }

    public void NavigateTo(string route)
    {
        if (_navigationItems.TryGetValue(route, out var item))
        {
            CurrentItem = item;
            FlyoutIsPresented = false;
        }
    }

    private void AddNavigationItem(string route, string title, Page page)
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

    private static View CreateFooter(LocalizationService text)
    {
        var label = new Label
        {
            Text = $"{text["PhaseOneLabel"]}\nCreated by Mehran Farashahi",
            FontSize = 10,
            Margin = new Thickness(20, 10, 20, 18)
        };
        label.SetDynamicResource(Label.TextColorProperty, "TextSecondary");
        return label;
    }
}
