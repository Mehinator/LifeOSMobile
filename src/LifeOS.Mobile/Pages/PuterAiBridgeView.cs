using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.Pages;

public sealed class PuterAiBridgeView : ContentView
{
    private readonly PuterAiBridgeService _bridge;
    private readonly WebView _webView;

    public PuterAiBridgeView(
        PuterAiBridgeService bridge,
        bool compact = false)
    {
        _bridge = bridge;
        _webView = new WebView
        {
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
            HeightRequest = compact ? 2 : 250,
            WidthRequest = compact ? 2 : -1,
            Opacity = compact ? 0.01 : 1,
            InputTransparent = compact
        };
        Content = _webView;
        if (compact)
        {
            HeightRequest = 2;
            WidthRequest = 2;
            HorizontalOptions = LayoutOptions.Start;
            VerticalOptions = LayoutOptions.Start;
        }
    }

    protected override async void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        if (Handler is null)
        {
            return;
        }

        try
        {
            await _bridge.InitializeAsync(_webView);
        }
        catch (Exception ex)
        {
            AppDiagnostics.Write(
                DiagnosticLevel.Warning,
                "AI",
                "FreeAiBridgeInitializationFailed",
                ex.Message,
                exception: ex);
        }
    }
}
