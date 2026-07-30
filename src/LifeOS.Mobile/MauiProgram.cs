using Microsoft.Extensions.DependencyInjection;
using LifeOS.Application.Abstractions;
using LifeOS.Application.Services;
using LifeOS.Mobile.Infrastructure.Persistence;
using LifeOS.Mobile.Infrastructure.Services;
using LifeOS.Mobile.Pages;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder=MauiApp.CreateBuilder().UseMauiApp<App>();
        builder.Services.AddSingleton<PreferencesSettings>();
        builder.Services.AddSingleton<IUserPrivacySettings>(sp=>sp.GetRequiredService<PreferencesSettings>());
        builder.Services.AddSingleton<LocalizationService>();
        builder.Services.AddSingleton<ThemeService>();
        builder.Services.AddSingleton<IClock,SystemClock>();
        builder.Services.AddSingleton(new LifeOsDatabase(Path.Combine(FileSystem.AppDataDirectory,"lifeos-phase1.db3")));
        builder.Services.AddSingleton<ITaskRepository,TaskRepository>();
        builder.Services.AddSingleton<IGoalRepository,GoalRepository>();
        builder.Services.AddSingleton<IHabitRepository,HabitRepository>();
        builder.Services.AddSingleton<IBrainDumpRepository,BrainDumpRepository>();
        builder.Services.AddSingleton<INoteRepository,NoteRepository>();
        builder.Services.AddSingleton<IDailyPlanRepository,DailyPlanRepository>();
        builder.Services.AddSingleton<IWeeklyReviewRepository,WeeklyReviewRepository>();
        builder.Services.AddSingleton<ILifeBalanceRepository,LifeBalanceRepository>();
        builder.Services.AddSingleton(_=>new HttpClient{BaseAddress=new Uri(ApiDefaults.BaseUrl),Timeout=TimeSpan.FromSeconds(8)});
        builder.Services.AddSingleton<ResilientAiClient>();
        builder.Services.AddSingleton<IBrainDumpClassifier>(sp=>sp.GetRequiredService<ResilientAiClient>());
        builder.Services.AddSingleton<IDailyPlanAdvisor>(sp=>sp.GetRequiredService<ResilientAiClient>());
        builder.Services.AddSingleton<IWeeklyReviewAdvisor>(sp=>sp.GetRequiredService<ResilientAiClient>());
        builder.Services.AddSingleton<TaskService>();
        builder.Services.AddSingleton<GoalService>();
        builder.Services.AddSingleton<HabitService>();
        builder.Services.AddSingleton<BrainDumpService>();
        builder.Services.AddSingleton<DailyPlannerService>();
        builder.Services.AddSingleton<WeeklyReviewService>();
        builder.Services.AddSingleton<LifeBalanceService>();
        builder.Services.AddTransient<DashboardViewModel>();builder.Services.AddTransient<BrainDumpViewModel>();builder.Services.AddTransient<TasksViewModel>();
        builder.Services.AddTransient<GoalsViewModel>();builder.Services.AddTransient<HabitsViewModel>();builder.Services.AddTransient<ReportsViewModel>();builder.Services.AddTransient<SettingsViewModel>();
        builder.Services.AddTransient<DashboardPage>();builder.Services.AddTransient<BrainDumpPage>();builder.Services.AddTransient<TasksPage>();
        builder.Services.AddTransient<GoalsPage>();builder.Services.AddTransient<HabitsPage>();builder.Services.AddTransient<ReportsPage>();builder.Services.AddTransient<SettingsPage>();
        builder.Services.AddTransient<AppShell>();
        return builder.Build();
    }
}
