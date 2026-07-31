using LifeOS.Mobile.Services;
using Microsoft.Extensions.DependencyInjection;
using MauiApplication = Microsoft.Maui.Controls.Application;

namespace LifeOS.Mobile;

public sealed class App : MauiApplication
{
    private readonly IServiceProvider _services;

    public App(
        IServiceProvider services,
        ThemeService theme,
        LifeContextService context)
    {
        _services = services;
        context.BeginSession();

        Resources = new ResourceDictionary();
        theme.ApplyResources(Resources, theme.IsDark);

        UserAppTheme = theme.IsDark
            ? AppTheme.Dark
            : AppTheme.Light;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var shell = _services.GetRequiredService<AppShell>();
        return new Window(shell);
    }

    public void ReloadShell()
    {
        var window = Windows.FirstOrDefault();
        if (window is null)
        {
            return;
        }

        window.Page = _services.GetRequiredService<AppShell>();
    }
}
