using LifeOS.Application.Abstractions;
using LifeOS.Application.Services;
using LifeOS.Mobile.Infrastructure.Persistence;
using LifeOS.Mobile.Infrastructure.Services;
using LifeOS.Mobile.Pages;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace LifeOS.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder().UseMauiApp<App>().ConfigureFonts(fonts =>
        {
            fonts.AddFont("Vazirmatn-Regular.ttf", Fonts.Regular);
            fonts.AddFont("Vazirmatn-SemiBold.ttf", Fonts.SemiBold);
            fonts.AddFont("Vazirmatn-Bold.ttf", Fonts.Bold);
        });

        builder.Services.AddSingleton<PreferencesSettings>();
        builder.Services.AddSingleton<IUserPrivacySettings>(sp => sp.GetRequiredService<PreferencesSettings>());
        builder.Services.AddSingleton<IPlanningSettings>(sp => sp.GetRequiredService<PreferencesSettings>());
        builder.Services.AddSingleton<ITimeZoneSettings>(sp => sp.GetRequiredService<PreferencesSettings>());
        builder.Services.AddSingleton<LocalizationService>();
        builder.Services.AddSingleton<ThemeService>();
        builder.Services.AddSingleton<IDiagnosticLogger, DiagnosticLogger>();
        builder.Services.AddSingleton<IClock, SystemClock>();
        builder.Services.AddSingleton<LifeContextService>();
        builder.Services.AddSingleton<TodayPriorityStore>();
        builder.Services.AddSingleton<GrowthFeedbackService>();
        builder.Services.AddSingleton<ISpeechToTextService, SpeechToTextService>();
        builder.Services.AddSingleton<LifeGraphCaptureService>();
        builder.Services.AddSingleton<LifeAtlasSyncService>();

        builder.Services.AddSingleton(new LifeOsDatabase(ResolveDatabasePath()));
        builder.Services.AddSingleton<TaskRepository>();
        builder.Services.AddSingleton<ReminderAwareTaskRepository>();
        builder.Services.AddSingleton<ITaskRepository>(sp => sp.GetRequiredService<ReminderAwareTaskRepository>());
#if ANDROID
        builder.Services.AddSingleton<IReminderPlatform, AndroidReminderPlatform>();
#elif WINDOWS
        builder.Services.AddSingleton<IReminderPlatform, WindowsReminderPlatform>();
#else
        builder.Services.AddSingleton<IReminderPlatform, NoReminderPlatform>();
#endif
        builder.Services.AddSingleton<ReminderService>();
        builder.Services.AddSingleton<IGoalRepository, GoalRepository>();
        builder.Services.AddSingleton<IHabitRepository, HabitRepository>();
        builder.Services.AddSingleton<IBrainDumpRepository, BrainDumpRepository>();
        builder.Services.AddSingleton<INoteRepository, NoteRepository>();
        builder.Services.AddSingleton<IDailyPlanRepository, DailyPlanRepository>();
        builder.Services.AddSingleton<IWeeklyReviewRepository, WeeklyReviewRepository>();
        builder.Services.AddSingleton<ILifeBalanceRepository, LifeBalanceRepository>();
        builder.Services.AddSingleton<IMemoryRepository, MemoryRepository>();
        builder.Services.AddSingleton<ICoachRepository, CoachRepository>();
        builder.Services.AddSingleton<IDailyCheckInRepository, DailyCheckInRepository>();
        builder.Services.AddSingleton<IUserProfileRepository, UserProfileRepository>();
        builder.Services.AddSingleton<ILifeWheelRepository, LifeWheelRepository>();
        builder.Services.AddSingleton<IPerformanceSnapshotRepository, PerformanceSnapshotRepository>();

        builder.Services.AddSingleton(_ => new HttpClient(new SocketsHttpHandler
        {
            ConnectTimeout = TimeSpan.FromSeconds(10)
        })
        {
            // Per-request limits live in DeviceAiClient; this is only the outer safety net.
            Timeout = TimeSpan.FromSeconds(120)
        });
        builder.Services.AddSingleton<IAiProviderStore, AiProviderStore>();
        builder.Services.AddSingleton<DeviceAiClient>();
        builder.Services.AddSingleton<IBrainDumpClassifier>(sp => sp.GetRequiredService<DeviceAiClient>());
        builder.Services.AddSingleton<INarrativeCaptureInterpreter>(sp => sp.GetRequiredService<DeviceAiClient>());
        builder.Services.AddSingleton<IDailyPlanAdvisor>(sp => sp.GetRequiredService<DeviceAiClient>());
        builder.Services.AddSingleton<IWeeklyReviewAdvisor>(sp => sp.GetRequiredService<DeviceAiClient>());
        builder.Services.AddSingleton<IPersonalAssistant>(sp => sp.GetRequiredService<DeviceAiClient>());
        builder.Services.AddSingleton<IAiRuntimeStatus>(sp => sp.GetRequiredService<DeviceAiClient>());

        builder.Services.AddSingleton<TaskService>();
        builder.Services.AddSingleton<GoalService>();
        builder.Services.AddSingleton<HabitService>();
        builder.Services.AddSingleton<BrainDumpService>();
        builder.Services.AddSingleton<NarrativeCaptureService>();
        builder.Services.AddSingleton<DailyPlannerService>();
        builder.Services.AddSingleton<WeeklyReviewService>();
        builder.Services.AddSingleton<LifeBalanceService>();
        builder.Services.AddSingleton<MemoryService>();
        builder.Services.AddSingleton<HabitCoachService>();
        builder.Services.AddSingleton<DailyLifecycleService>();
        builder.Services.AddSingleton<PersonalAssistantContextBuilder>();
        builder.Services.AddSingleton<UserProfileService>();
        builder.Services.AddSingleton<LifeWheelService>();
        builder.Services.AddSingleton<PerformanceScoreService>();
        builder.Services.AddSingleton<ReportingInsightsService>();

        builder.Services.AddTransient<DashboardViewModel>();
        builder.Services.AddTransient<BrainDumpViewModel>();
        builder.Services.AddTransient<TasksViewModel>();
        builder.Services.AddTransient<GoalsViewModel>();
        builder.Services.AddTransient<HabitsViewModel>();
        builder.Services.AddTransient<ReportsViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();
        builder.Services.AddTransient<AiProviderCenterViewModel>();
        builder.Services.AddTransient<MemoryViewModel>();
        builder.Services.AddTransient<MemoryGraphViewModel>();
        builder.Services.AddTransient<AskZistaraViewModel>();
        builder.Services.AddTransient<HabitCoachViewModel>();
        builder.Services.AddTransient<DiagnosticsViewModel>();
        builder.Services.AddTransient<LifeWheelViewModel>();

        builder.Services.AddTransient<DashboardPage>();
        builder.Services.AddTransient<WorldPage>();
        builder.Services.AddTransient<BrainDumpPage>();
        builder.Services.AddTransient<TasksPage>();
        builder.Services.AddTransient<GoalsPage>();
        builder.Services.AddTransient<HabitsPage>();
        builder.Services.AddTransient<ReportsPage>();
        builder.Services.AddTransient<SettingsPage>();
        builder.Services.AddTransient<AiProviderCenterPage>();
        builder.Services.AddTransient<MemoryPage>();
        builder.Services.AddTransient<MemoryGraphPage>();
        builder.Services.AddTransient<AskZistaraPage>();
        builder.Services.AddTransient<HabitCoachPage>();
        builder.Services.AddTransient<DiagnosticsPage>();
        builder.Services.AddTransient<HelpPage>();
        builder.Services.AddTransient<AboutPage>();
        builder.Services.AddTransient<LifeWheelPage>();
        builder.Services.AddTransient<AppShell>();

        var app = builder.Build();
        AppDiagnostics.Configure(app.Services.GetRequiredService<IDiagnosticLogger>());
        return app;
    }

    private static string ResolveDatabasePath()
    {
        var current = Path.Combine(FileSystem.AppDataDirectory, "zistara-alpha1.db3");
        var legacy = Path.Combine(FileSystem.AppDataDirectory, "lifeos-phase1.db3");
        if (!File.Exists(current) && File.Exists(legacy))
        {
            File.Copy(legacy, current, false);
        }
        return current;
    }
}
