using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;
using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.ViewModels;

public abstract partial class BaseViewModel : ObservableObject
{
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string? _errorMessage;

    protected async Task RunAsync(
        Func<Task> action,
        [CallerMemberName] string operation = "UnknownOperation")
    {
        if (IsBusy)
        {
            AppDiagnostics.Write(
                DiagnosticLevel.Trace,
                "ViewModel",
                "CommandSkippedWhileBusy",
                properties: new Dictionary<string, object?>
                {
                    ["viewModel"] = GetType().Name,
                    ["operation"] = operation
                });
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        var startedAt = DateTimeOffset.UtcNow;
        AppDiagnostics.Write(
            DiagnosticLevel.Trace,
            "ViewModel",
            "CommandStarted",
            properties: new Dictionary<string, object?>
            {
                ["viewModel"] = GetType().Name,
                ["operation"] = operation
            });

        try
        {
            await action();
            AppDiagnostics.Write(
                DiagnosticLevel.Information,
                "ViewModel",
                "CommandCompleted",
                properties: new Dictionary<string, object?>
                {
                    ["viewModel"] = GetType().Name,
                    ["operation"] = operation,
                    ["durationMs"] = (DateTimeOffset.UtcNow - startedAt).TotalMilliseconds
                });
        }
        catch (Exception ex)
        {
            ErrorMessage = FriendlyError(ex);
            AppDiagnostics.Write(
                DiagnosticLevel.Error,
                "ViewModel",
                "CommandFailed",
                ErrorMessage,
                new Dictionary<string, object?>
                {
                    ["viewModel"] = GetType().Name,
                    ["operation"] = operation,
                    ["durationMs"] = (DateTimeOffset.UtcNow - startedAt).TotalMilliseconds
                },
                ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string FriendlyError(Exception exception)
    {
        var message = exception.Message?.Trim();
        if (string.IsNullOrWhiteSpace(message))
        {
            return "An unexpected error occurred.";
        }

        if (message.Contains("<!DOCTYPE", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("<html", StringComparison.OrdinalIgnoreCase))
        {
            return "The remote service returned an unreadable response. Enable diagnostics for technical details.";
        }

        return message.Length <= 500 ? message : message[..500] + "…";
    }
}
