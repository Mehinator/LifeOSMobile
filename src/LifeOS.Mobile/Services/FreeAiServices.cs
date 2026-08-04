using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using LifeOS.Application.Abstractions;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace LifeOS.Mobile.Services;

public enum FreeAiOperation
{
    QuickCapture = 0,
    TodayPriorities = 1,
    AskZistara = 2,
    TodaySummary = 3,
    WeeklyReview = 4,
    ConnectionTest = 5
}

public sealed record FreeAiQuotaSnapshot(
    FreeAiOperation Operation,
    int Used,
    int Limit,
    int Remaining,
    DateOnly Date);

public sealed class FreeAiQuotaService(IClock clock)
{
    private const string Prefix = "free-ai.quota.v1";

    public FreeAiQuotaSnapshot Get(FreeAiOperation operation)
    {
        var date = clock.LocalToday;
        var limit = Limit(operation);
        var used = Preferences.Default.Get(Key(operation, date), 0);
        return new FreeAiQuotaSnapshot(operation, used, limit, Math.Max(0, limit - used), date);
    }

    public bool TryConsume(FreeAiOperation operation, out FreeAiQuotaSnapshot snapshot)
    {
        snapshot = Get(operation);
        if (operation == FreeAiOperation.ConnectionTest)
        {
            return true;
        }

        if (snapshot.Remaining <= 0)
        {
            return false;
        }

        var used = snapshot.Used + 1;
        Preferences.Default.Set(Key(operation, snapshot.Date), used);
        snapshot = snapshot with { Used = used, Remaining = Math.Max(0, snapshot.Limit - used) };
        return true;
    }

    public int Remaining(FreeAiOperation operation) => Get(operation).Remaining;

    private static int Limit(FreeAiOperation operation) => operation switch
    {
        FreeAiOperation.QuickCapture => 10,
        FreeAiOperation.TodayPriorities => 2,
        FreeAiOperation.AskZistara => 3,
        FreeAiOperation.TodaySummary => 1,
        FreeAiOperation.WeeklyReview => 1,
        _ => int.MaxValue
    };

    private static string Key(FreeAiOperation operation, DateOnly date) =>
        $"{Prefix}.{date:yyyy-MM-dd}.{operation}";
}

public sealed record PuterBridgeSnapshot(
    bool BrowserReady,
    bool IsAuthenticated,
    string StatusMessage,
    string UserName);

public sealed class PuterFreeAiException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public sealed class PuterAiBridgeService : IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource<string>> _pending = new();
    private readonly SemaphoreSlim _startLock = new(1, 1);
    private readonly PuterLoopbackHost _host = new();
    private WeakReference<WebView>? _activeWebView;
    private PuterBridgeSnapshot _snapshot = new(false, false, "Free AI browser is not ready.", string.Empty);

    public PuterBridgeSnapshot Current => _snapshot;
    public event EventHandler? Changed;

    public async Task<Uri> GetBridgeUriAsync(CancellationToken ct = default)
    {
        await _startLock.WaitAsync(ct);
        try
        {
            return await _host.StartAsync(ct);
        }
        finally
        {
            _startLock.Release();
        }
    }

    public void Attach(WebView webView)
    {
        ArgumentNullException.ThrowIfNull(webView);
        _activeWebView = new WeakReference<WebView>(webView);
        webView.Navigating -= OnNavigating;
        webView.Navigated -= OnNavigated;
        webView.Navigating += OnNavigating;
        webView.Navigated += OnNavigated;
    }

    public async Task InitializeAsync(WebView webView, CancellationToken ct = default)
    {
        Attach(webView);
        var uri = await GetBridgeUriAsync(ct);
        await MainThread.InvokeOnMainThreadAsync(() => webView.Source = uri.ToString());
    }

    public async Task<string> GenerateAsync(
        string prompt,
        string model,
        CancellationToken ct = default)
    {
        if (!_snapshot.BrowserReady)
        {
            throw new PuterFreeAiException(
                "BridgeNotReady",
                "Zistara Free AI is not ready yet. The local assistant will be used.");
        }

        if (!_snapshot.IsAuthenticated)
        {
            throw new PuterFreeAiException(
                "ActivationRequired",
                "Activate Zistara Free AI once from AI settings. No API key is required.");
        }

        if (_activeWebView is null || !_activeWebView.TryGetTarget(out var webView))
        {
            throw new PuterFreeAiException(
                "BridgeUnavailable",
                "The free AI browser is not available on this page.");
        }

        var id = Guid.NewGuid().ToString("N");
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!_pending.TryAdd(id, completion))
        {
            throw new InvalidOperationException("Could not create a free AI request.");
        }

        using var registration = ct.Register(() => completion.TrySetCanceled(ct));
        try
        {
            var prompt64 = Base64UrlEncode(prompt);
            var model64 = Base64UrlEncode(string.IsNullOrWhiteSpace(model) ? "gpt-5.4-nano" : model);
            var script = $"window.zistaraAsk('{id}','{prompt64}','{model64}');";
            await MainThread.InvokeOnMainThreadAsync(() => webView.EvaluateJavaScriptAsync(script));
            return await completion.Task.WaitAsync(TimeSpan.FromSeconds(40), ct);
        }
        finally
        {
            _pending.TryRemove(id, out _);
        }
    }

    public async Task RefreshStatusAsync(CancellationToken ct = default)
    {
        if (_activeWebView is null || !_activeWebView.TryGetTarget(out var webView))
        {
            return;
        }

        await MainThread.InvokeOnMainThreadAsync(() =>
            webView.EvaluateJavaScriptAsync("window.zistaraReportStatus();"));
        ct.ThrowIfCancellationRequested();
    }

    private void OnNavigated(object? sender, WebNavigatedEventArgs e)
    {
        if (e.Result != WebNavigationResult.Success)
        {
            Update(false, false, "Free AI page could not be loaded.", string.Empty);
            return;
        }

        Update(true, _snapshot.IsAuthenticated, _snapshot.IsAuthenticated
            ? "Zistara Free AI is active."
            : "Free AI is ready for activation.", _snapshot.UserName);
    }

    private void OnNavigating(object? sender, WebNavigatingEventArgs e)
    {
        if (!e.Url.StartsWith("zistara://bridge", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        e.Cancel = true;
        if (!Uri.TryCreate(e.Url, UriKind.Absolute, out var uri))
        {
            return;
        }

        var query = ParseQuery(uri.Query);
        query.TryGetValue("type", out var type);
        query.TryGetValue("id", out var id);
        query.TryGetValue("data", out var encodedData);
        var data = Base64UrlDecode(encodedData ?? string.Empty);

        switch (type)
        {
            case "status":
            {
                var parts = data.Split('|', 3);
                var authenticated = parts.Length > 0 && parts[0] == "1";
                var userName = parts.Length > 1 ? parts[1] : string.Empty;
                var message = parts.Length > 2 ? parts[2] : string.Empty;
                Update(true, authenticated, message, userName);
                break;
            }
            case "result" when !string.IsNullOrWhiteSpace(id):
                if (_pending.TryGetValue(id, out var result))
                {
                    result.TrySetResult(data);
                }
                break;
            case "error" when !string.IsNullOrWhiteSpace(id):
                if (_pending.TryGetValue(id, out var error))
                {
                    error.TrySetException(new PuterFreeAiException("PuterError", data));
                }
                break;
        }
    }

    private void Update(bool ready, bool authenticated, string message, string userName)
    {
        _snapshot = new PuterBridgeSnapshot(
            ready,
            authenticated,
            string.IsNullOrWhiteSpace(message) ? "Zistara Free AI" : message,
            userName);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static Dictionary<string, string> ParseQuery(string query)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            result[Uri.UnescapeDataString(parts[0])] = parts.Length == 2
                ? Uri.UnescapeDataString(parts[1])
                : string.Empty;
        }
        return result;
    }

    private static string Base64UrlEncode(string value) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    private static string Base64UrlDecode(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = value.Replace('-', '+').Replace('_', '/');
        normalized += (normalized.Length % 4) switch
        {
            2 => "==",
            3 => "=",
            _ => string.Empty
        };
        try
        {
            return Encoding.UTF8.GetString(Convert.FromBase64String(normalized));
        }
        catch (FormatException)
        {
            return string.Empty;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _host.DisposeAsync();
        _startLock.Dispose();
    }

    private sealed class PuterLoopbackHost : IAsyncDisposable
    {
        private readonly SemaphoreSlim _lock = new(1, 1);
        private TcpListener? _listener;
        private CancellationTokenSource? _cts;
        private Task? _serverTask;
        private Uri? _uri;

        public async Task<Uri> StartAsync(CancellationToken ct)
        {
            if (_uri is not null)
            {
                return _uri;
            }

            await _lock.WaitAsync(ct);
            try
            {
                if (_uri is not null)
                {
                    return _uri;
                }

                _listener = StartListener();
                var port = ((IPEndPoint)_listener.LocalEndpoint).Port;
                _uri = new Uri($"http://127.0.0.1:{port}/");
                _cts = new CancellationTokenSource();
                _serverTask = RunAsync(_listener, _cts.Token);
                return _uri;
            }
            finally
            {
                _lock.Release();
            }
        }

        private static TcpListener StartListener()
        {
            for (var port = 38483; port <= 38487; port++)
            {
                try
                {
                    var preferred = new TcpListener(IPAddress.Loopback, port);
                    preferred.Start();
                    return preferred;
                }
                catch (SocketException)
                {
                }
            }

            var fallback = new TcpListener(IPAddress.Loopback, 0);
            fallback.Start();
            return fallback;
        }

        private static async Task RunAsync(TcpListener listener, CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                TcpClient client;
                try
                {
                    client = await listener.AcceptTcpClientAsync(ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }

                _ = ServeAsync(client, ct);
            }
        }

        private static async Task ServeAsync(TcpClient client, CancellationToken ct)
        {
            using (client)
            {
                await using var stream = client.GetStream();
                var buffer = new byte[8192];
                try
                {
                    _ = await stream.ReadAsync(buffer, ct);
                    var body = Encoding.UTF8.GetBytes(Html);
                    var header = Encoding.ASCII.GetBytes(
                        "HTTP/1.1 200 OK\r\n" +
                        "Content-Type: text/html; charset=utf-8\r\n" +
                        $"Content-Length: {body.Length}\r\n" +
                        "Cache-Control: no-store\r\n" +
                        "Connection: close\r\n\r\n");
                    await stream.WriteAsync(header, ct);
                    await stream.WriteAsync(body, ct);
                    await stream.FlushAsync(ct);
                }
                catch (IOException)
                {
                }
                catch (OperationCanceledException)
                {
                }
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_cts is not null)
            {
                await _cts.CancelAsync();
            }
            _listener?.Stop();
            if (_serverTask is not null)
            {
                try
                {
                    await _serverTask;
                }
                catch (OperationCanceledException)
                {
                }
            }
            _cts?.Dispose();
            _lock.Dispose();
        }
        private static readonly string Html = Encoding.UTF8.GetString(
            Convert.FromBase64String(
                "PCFkb2N0eXBlIGh0bWw+CjxodG1sIGxhbmc9ImZhIiBkaXI9InJ0bCI+CjxoZWFkPgo8bWV0YSBjaGFyc2V0PSJ1dGYtOCI+CjxtZXRhIG5hbWU9InZpZXdwb3J0IiBjb250ZW50PSJ3aWR0aD1kZXZpY2Utd2lkdGgsaW5pdGlhbC1zY2FsZT0xIj4KPHRpdGxlPlppc3RhcmEgRnJlZSBBSTwvdGl0bGU+CjxzdHlsZT4KYm9keXttYXJnaW46MDtwYWRkaW5nOjE2cHg7YmFja2dyb3VuZDojMTcxOTIzO2NvbG9yOiNmNWY2ZmE7Zm9udC1mYW1pbHk6U2Vnb2UgVUksVGFob21hLHNhbnMtc2VyaWZ9Ci5jYXJke2JvcmRlcjoxcHggc29saWQgIzM0Mzg0OTtib3JkZXItcmFkaXVzOjE2cHg7cGFkZGluZzoxNnB4O2JhY2tncm91bmQ6IzFmMjIzMH0KaDN7bWFyZ2luOjAgMCA4cHg7Zm9udC1zaXplOjE4cHh9Lm11dGVke2NvbG9yOiNhOGFkYmQ7Zm9udC1zaXplOjEycHg7bGluZS1oZWlnaHQ6MS44fQpidXR0b257d2lkdGg6MTAwJTtib3JkZXI6MDtib3JkZXItcmFkaXVzOjEycHg7cGFkZGluZzoxMnB4O21hcmdpbi10b3A6MTJweDtiYWNrZ3JvdW5kOiM2YzVjZTc7Y29sb3I6d2hpdGU7Zm9udC13ZWlnaHQ6NzAwfQoub2t7Y29sb3I6IzU1ZWZjNH0ud2Fybntjb2xvcjojZmZlYWE3fQo8L3N0eWxlPgo8c2NyaXB0IHNyYz0iaHR0cHM6Ly9qcy5wdXRlci5jb20vdjIvIj48L3NjcmlwdD4KPC9oZWFkPgo8Ym9keT4KPGRpdiBjbGFzcz0iY2FyZCI+CjxoMz5aaXN0YXJhIEZyZWUgQUk8L2gzPgo8ZGl2IGlkPSJzdGF0dXMiIGNsYXNzPSJtdXRlZCI+2K/YsSDYrdin2YQg2KLZhdin2K/Zh+KAjNiz2KfYstuM4oCmPC9kaXY+CjxidXR0b24gaWQ9ImFjdGl2YXRlIj7Zgdi52KfZhOKAjNiz2KfYstuMINix2KfbjNqv2KfZhiDYqNiv2YjZhiBBUEkgS2V5PC9idXR0b24+CjxkaXYgY2xhc3M9Im11dGVkIj7Zh9ixINqp2KfYsdio2LEg2LPZh9mF24zZhyDYsdin24zar9in2YYgUHV0ZXIg2K7ZiNiv2LQg2LHYpyDYp9iz2KrZgdin2K/ZhyDZhduM4oCM2qnZhtivLiDYp9qv2LEg2LPYsdmI24zYsyDYr9ixINiv2LPYqtix2LMg2YbYqNin2LTYr9iMINiy24zYs9iq2KfYsdinINio2Ycg2K3Yp9mE2Kog2YXYrdmE24wg2KjYsdmF24zigIzar9ix2K/Yry48L2Rpdj4KPC9kaXY+CjxzY3JpcHQ+CmNvbnN0IGVuYz1zPT57Y29uc3QgYnl0ZXM9bmV3IFRleHRFbmNvZGVyKCkuZW5jb2RlKFN0cmluZyhzPz8nJykpO2xldCBiaW49Jyc7Ynl0ZXMuZm9yRWFjaChiPT5iaW4rPVN0cmluZy5mcm9tQ2hhckNvZGUoYikpO3JldHVybiBidG9hKGJpbikucmVwbGFjZSgvPS9nLCcnKS5yZXBsYWNlKC9cKy9nLCctJykucmVwbGFjZSgvXC8vZywnXycpfTsKY29uc3QgZGVjPXM9PntzPXMucmVwbGFjZSgvLS9nLCcrJykucmVwbGFjZSgvXy9nLCcvJyk7d2hpbGUocy5sZW5ndGglNClzKz0nPSc7Y29uc3QgYmluPWF0b2Iocyk7Y29uc3QgYnl0ZXM9VWludDhBcnJheS5mcm9tKGJpbixjPT5jLmNoYXJDb2RlQXQoMCkpO3JldHVybiBuZXcgVGV4dERlY29kZXIoKS5kZWNvZGUoYnl0ZXMpfTsKY29uc3QgcmVwb3J0PSh0eXBlLGlkLGRhdGEpPT57bG9jYXRpb24uaHJlZj1gemlzdGFyYTovL2JyaWRnZT90eXBlPSR7ZW5jb2RlVVJJQ29tcG9uZW50KHR5cGUpfSZpZD0ke2VuY29kZVVSSUNvbXBvbmVudChpZHx8JycpfSZkYXRhPSR7ZW5jb2RlVVJJQ29tcG9uZW50KGVuYyhkYXRhfHwnJykpfWB9Owpjb25zdCB0ZXh0T2Y9cj0+e2lmKHR5cGVvZiByPT09J3N0cmluZycpcmV0dXJuIHI7aWYocj8ubWVzc2FnZT8uY29udGVudCl7aWYodHlwZW9mIHIubWVzc2FnZS5jb250ZW50PT09J3N0cmluZycpcmV0dXJuIHIubWVzc2FnZS5jb250ZW50O2lmKEFycmF5LmlzQXJyYXkoci5tZXNzYWdlLmNvbnRlbnQpKXJldHVybiByLm1lc3NhZ2UuY29udGVudC5tYXAoeD0+eD8udGV4dD8/eD8uY29udGVudD8/JycpLmpvaW4oJ1xuJyl9aWYodHlwZW9mIHI/LnRleHQ9PT0nc3RyaW5nJylyZXR1cm4gci50ZXh0O3JldHVybiBKU09OLnN0cmluZ2lmeShyKX07CndpbmRvdy56aXN0YXJhUmVwb3J0U3RhdHVzPWFzeW5jKCk9Pnt0cnl7Y29uc3Qgc2lnbmVkPXB1dGVyLmF1dGguaXNTaWduZWRJbigpO2xldCBuYW1lPScnO2lmKHNpZ25lZCl7dHJ5e2NvbnN0IHU9YXdhaXQgcHV0ZXIuYXV0aC5nZXRVc2VyKCk7bmFtZT11Py51c2VybmFtZXx8dT8uZW1haWx8fCcnfWNhdGNoe319ZG9jdW1lbnQuZ2V0RWxlbWVudEJ5SWQoJ3N0YXR1cycpLnRleHRDb250ZW50PXNpZ25lZD8n2YfZiNi0INix2KfbjNqv2KfZhiDZgdi52KfZhCDYp9iz2KouJzon2KjYsdin24wg2KfYs9iq2YHYp9iv2Ycg2KfYqNix24wg24zaqeKAjNio2KfYsSDZgdi52KfZhOKAjNiz2KfYstuMINix2Kcg2KjYstmGLic7cmVwb3J0KCdzdGF0dXMnLCcnLGAke3NpZ25lZD8nMSc6JzAnfXwke25hbWV9fCR7c2lnbmVkPydaaXN0YXJhIEZyZWUgQUkgaXMgYWN0aXZlLic6J0FjdGl2YXRpb24gaXMgb3B0aW9uYWw7IGxvY2FsIG1vZGUgaXMgYXZhaWxhYmxlLid9YCl9Y2F0Y2goZSl7cmVwb3J0KCdzdGF0dXMnLCcnLCcwfHxQdXRlciBpcyB1bmF2YWlsYWJsZS4gTG9jYWwgbW9kZSBpcyBhdmFpbGFibGUuJyl9fTsKd2luZG93Lnppc3RhcmFBc2s9YXN5bmMoaWQscHJvbXB0NjQsbW9kZWw2NCk9Pnt0cnl7aWYoIXB1dGVyLmF1dGguaXNTaWduZWRJbigpKXRocm93IG5ldyBFcnJvcignRnJlZSBBSSBhY3RpdmF0aW9uIGlzIHJlcXVpcmVkLicpO2NvbnN0IHJlc3BvbnNlPWF3YWl0IHB1dGVyLmFpLmNoYXQoZGVjKHByb21wdDY0KSx7bW9kZWw6ZGVjKG1vZGVsNjQpfSk7cmVwb3J0KCdyZXN1bHQnLGlkLHRleHRPZihyZXNwb25zZSkpfWNhdGNoKGUpe3JlcG9ydCgnZXJyb3InLGlkLGU/Lm1lc3NhZ2V8fFN0cmluZyhlKSl9fTsKZG9jdW1lbnQuZ2V0RWxlbWVudEJ5SWQoJ2FjdGl2YXRlJykuYWRkRXZlbnRMaXN0ZW5lcignY2xpY2snLGFzeW5jKCk9Pntjb25zdCBiPWRvY3VtZW50LmdldEVsZW1lbnRCeUlkKCdhY3RpdmF0ZScpO2IuZGlzYWJsZWQ9dHJ1ZTt0cnl7YXdhaXQgcHV0ZXIuYXV0aC5zaWduSW4oe2F0dGVtcHRfdGVtcF91c2VyX2NyZWF0aW9uOnRydWV9KTthd2FpdCB3aW5kb3cuemlzdGFyYVJlcG9ydFN0YXR1cygpfWNhdGNoKGUpe3JlcG9ydCgnc3RhdHVzJywnJyxgMHx8JHtlPy5tc2d8fGU/Lm1lc3NhZ2V8fCdBY3RpdmF0aW9uIGNhbmNlbGxlZC4nfWApfWZpbmFsbHl7Yi5kaXNhYmxlZD1mYWxzZX19KTsKd2luZG93LmFkZEV2ZW50TGlzdGVuZXIoJ2xvYWQnLCgpPT5zZXRUaW1lb3V0KHdpbmRvdy56aXN0YXJhUmVwb3J0U3RhdHVzLDUwMCkpOwo8L3NjcmlwdD4KPC9ib2R5Pgo8L2h0bWw+"));
    }
}
