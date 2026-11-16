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

/// <summary>
/// Five tabs for what is used every day (Today, Tasks, Habits, Zistara, More). Every other screen opens on top of
/// the current tab with a normal back button.
/// </summary>
public sealed class AppShell : Shell
{
    private static readonly IReadOnlyDictionary<string, Type> SecondaryPages = new Dictionary<string, Type>
    {
        [AppRoutes.BrainDump] = typeof(BrainDumpPage),
        [AppRoutes.Goals] = typeof(GoalsPage),
        [AppRoutes.HabitCoach] = typeof(HabitCoachPage),
        [AppRoutes.Memory] = typeof(MemoryPage),
        [AppRoutes.LifeGraph] = typeof(MemoryGraphPage),
        [AppRoutes.LifeWheel] = typeof(LifeWheelPage),
        [AppRoutes.Reports] = typeof(ReportsPage),
        [AppRoutes.AiProviders] = typeof(AiProviderCenterPage),
        [AppRoutes.Settings] = typeof(SettingsPage),
        [AppRoutes.Diagnostics] = typeof(DiagnosticsPage),
        [AppRoutes.Help] = typeof(HelpPage),
        [AppRoutes.About] = typeof(AboutPage)
    };

    private readonly IServiceProvider _services;
    private readonly LocalizationService _text;
    private readonly Dictionary<string, Tab> _tabs = new(StringComparer.OrdinalIgnoreCase);
    private readonly TabBar _bar = new();

    public AppShell(IServiceProvider services, LocalizationService text)
    {
        _services = services;
        _text = text;
        Title = text["AppTitle"];
        FlowDirection = text.FlowDirection;
        FlyoutBehavior = FlyoutBehavior.Disabled;

        this.SetDynamicResource(BackgroundColorProperty, "PageBackground");
        this.SetDynamicResource(Shell.BackgroundColorProperty, "PageBackground");
        this.SetDynamicResource(Shell.TitleColorProperty, "TextPrimary");
        this.SetDynamicResource(Shell.ForegroundColorProperty, "TextPrimary");
        this.SetDynamicResource(Shell.TabBarBackgroundColorProperty, "CardBackground");
        this.SetDynamicResource(Shell.TabBarForegroundColorProperty, "PrimaryColor");
        this.SetDynamicResource(Shell.TabBarTitleColorProperty, "PrimaryColor");
        this.SetDynamicResource(Shell.TabBarUnselectedColorProperty, "TextSecondary");

        AddTab(AppRoutes.Dashboard, text["Today"], "tab_today.png", services.GetRequiredService<DashboardPage>());
        AddTab(AppRoutes.Tasks, text["Tasks"], "tab_tasks.png", services.GetRequiredService<TasksPage>());
        AddTab(AppRoutes.Habits, text["Habits"], "tab_habits.png", services.GetRequiredService<HabitsPage>());
        AddTab(AppRoutes.AskZistara, text["Zistara"], "tab_zistara.png", services.GetRequiredService<AskZistaraPage>());
        AddTab(AppRoutes.World, text["TabMore"], "tab_more.png", services.GetRequiredService<WorldPage>());
        Items.Add(_bar);
    }

    public async void NavigateTo(string route)
    {
        try
        {
            if (_tabs.TryGetValue(route, out var tab))
            {
                await Navigation.PopToRootAsync(false);
                _bar.CurrentItem = tab;
            }
            else if (SecondaryPages.TryGetValue(route, out var pageType))
            {
                var page = (Page)_services.GetRequiredService(pageType);
                AddBackBar(page);
                await Navigation.PushAsync(page);
            }
            else
            {
                return;
            }

            AppDiagnostics.Write(
                DiagnosticLevel.Information,
                "Navigation",
                "RouteChanged",
                properties: new Dictionary<string, object?> { ["route"] = route });
        }
        catch (Exception ex)
        {
            AppDiagnostics.Write(DiagnosticLevel.Error, "Navigation", "RouteFailed", ex.Message, exception: ex);
        }
    }

    /// <summary>
    /// Puts a clear "Back" button and the page title at the top of a pushed page. The system back arrow on Windows
    /// sits in the window title bar where it is easy to miss, so the page carries its own.
    /// </summary>
    private void AddBackBar(Page page)
    {
        SetNavBarIsVisible(page, false);
        if (page is not ContentPage { Content: { } original } content)
        {
            return;
        }

        var back = Ui.Small(_text.IsPersian ? $"→  {_text["BackButton"]}" : $"←  {_text["BackButton"]}");
        back.FontFamily = Fonts.SemiBold;
        back.Clicked += async (_, _) => await Navigation.PopAsync();
        var title = Ui.Label(page.Title ?? string.Empty, 20, true);
        title.VerticalOptions = LayoutOptions.Center;

        var bar = new Grid
        {
            Padding = new Thickness(16, 12, 16, 4),
            ColumnSpacing = 12,
            MaximumWidthRequest = Ui.ContentWidth,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Star }
            }
        };
        bar.Add(back, 0, 0);
        bar.Add(title, 1, 0);

        content.Content = null;
        var layout = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star }
            }
        };
        layout.Add(bar, 0, 0);
        layout.Add(original, 0, 1);
        content.Content = layout;
    }

    private void AddTab(string route, string title, string icon, Page page)
    {
        // The tab pages draw their own large title, so the system bar would only repeat it.
        SetNavBarIsVisible(page, false);
        var tab = new Tab
        {
            Route = $"{route}-tab",
            Title = title,
            Items = { new ShellContent { Route = route, Title = title, Content = page } }
        };
#if ANDROID
        // Android tints tab icons with the tab colors. Windows would draw them black on a dark theme, so it gets text only.
        tab.Icon = icon;
#endif
        _tabs.Add(route, tab);
        _bar.Items.Add(tab);
    }
}
