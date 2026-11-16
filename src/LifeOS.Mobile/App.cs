using LifeOS.Mobile.Infrastructure.Persistence;
using LifeOS.Mobile.Services;
using Microsoft.Extensions.DependencyInjection;
using MauiApplication = Microsoft.Maui.Controls.Application;

namespace LifeOS.Mobile;

public sealed class App : MauiApplication
{
    private readonly IServiceProvider _services;
    private readonly IDiagnosticLogger _diagnostics;

    public App(
        IServiceProvider services,
        ThemeService theme,
        LifeContextService context,
        IDiagnosticLogger diagnostics,
        LifeOsDatabase database)
    {
        _services = services;
        _diagnostics = diagnostics;
        context.BeginSession();

        Resources = new ResourceDictionary();
        theme.ApplyResources(Resources, theme.IsDark);

        UserAppTheme = theme.IsDark
            ? AppTheme.Dark
            : AppTheme.Light;

        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        _ = diagnostics.LogAsync(
            DiagnosticLevel.Information,
            "Application",
            "ApplicationStarted",
            properties: new Dictionary<string, object?>
            {
                ["theme"] = theme.IsDark ? "Dark" : "Light",
                ["timeZone"] = TimeZoneInfo.Local.Id
            });
        _ = InitializeDatabaseAsync(database);
        _ = services.GetRequiredService<ReminderService>().SyncAsync();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var shell = _services.GetRequiredService<AppShell>();
        var window = new Window(shell);
        window.Destroying += (_, _) =>
            AppDiagnostics.Write(
                DiagnosticLevel.Information,
                "Application",
                "WindowDestroying");
        return window;
    }

    public void ReloadShell()
    {
        var window = Windows.FirstOrDefault();
        if (window is null)
        {
            return;
        }

        window.Page = _services.GetRequiredService<AppShell>();
        AppDiagnostics.Write(
            DiagnosticLevel.Information,
            "Application",
            "ShellReloaded");
    }

    private async Task InitializeDatabaseAsync(LifeOsDatabase database)
    {
        var startedAt = DateTimeOffset.UtcNow;
        try
        {
            await _diagnostics.LogAsync(
                DiagnosticLevel.Information,
                "Database",
                "InitializationStarted");
            await database.InitializeAsync();
            await _diagnostics.LogAsync(
                DiagnosticLevel.Information,
                "Database",
                "InitializationCompleted",
                properties: new Dictionary<string, object?>
                {
                    ["durationMs"] = (DateTimeOffset.UtcNow - startedAt).TotalMilliseconds
                });
        }
        catch (Exception ex)
        {
            await _diagnostics.LogAsync(
                DiagnosticLevel.Critical,
                "Database",
                "InitializationFailed",
                ex.Message,
                exception: ex);
        }
    }

    private void OnUnhandledException(object sender, UnhandledExceptionEventArgs args)
    {
        var exception = args.ExceptionObject as Exception;
        _ = _diagnostics.LogAsync(
            DiagnosticLevel.Critical,
            "Application",
            "UnhandledException",
            exception?.Message,
            new Dictionary<string, object?>
            {
                ["isTerminating"] = args.IsTerminating
            },
            exception);
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs args)
    {
        _ = _diagnostics.LogAsync(
            DiagnosticLevel.Error,
            "Application",
            "UnobservedTaskException",
            args.Exception.Message,
            exception: args.Exception);
        args.SetObserved();
    }
}
