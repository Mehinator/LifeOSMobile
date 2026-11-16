using LifeOS.Mobile.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;

namespace LifeOS.Mobile;

/// <summary>
/// Shows a Windows toast when a task's start time arrives. The app is not packaged, so Windows cannot keep a
/// schedule for it; the reminder is shown by a timer and therefore only while Zistara is running.
/// </summary>
public sealed class WindowsReminderPlatform(IServiceProvider services) : IReminderPlatform
{
    private readonly object _sync = new();
    private readonly List<Timer> _timers = [];
    private bool _registered;

    public void Apply(IReadOnlyList<ReminderItem> items)
    {
        lock (_sync)
        {
            foreach (var timer in _timers)
            {
                timer.Dispose();
            }
            _timers.Clear();

            foreach (var item in items)
            {
                var due = item.FireAtUtc - DateTimeOffset.UtcNow;
                // A Timer cannot wait longer than about 49 days; anything that far away is picked up by a later sync.
                if (due > TimeSpan.FromDays(40))
                {
                    continue;
                }
                _timers.Add(new Timer(_ => Show(item), null, due < TimeSpan.Zero ? TimeSpan.Zero : due, Timeout.InfiniteTimeSpan));
            }
        }
    }

    public Task EnsurePermissionAsync() => Task.CompletedTask;

    private void Show(ReminderItem item)
    {
        try
        {
            EnsureRegistered();
            var reminders = services.GetRequiredService<ReminderService>();
            var builder = new AppNotificationBuilder().AddText(item.Title).AddText(item.Body);
            foreach (var choice in new[] { ReminderAction.Done, ReminderAction.Snooze, ReminderAction.Tomorrow })
            {
                builder.AddButton(new AppNotificationButton(reminders.ActionLabel(choice))
                    .AddArgument("task", item.TaskId.ToString("D"))
                    .AddArgument("choice", choice.ToString()));
            }
            AppNotificationManager.Default.Show(builder.BuildNotification());
            AppDiagnostics.Write(DiagnosticLevel.Information, "Reminders", "ReminderShown");
        }
        catch (Exception ex)
        {
            AppDiagnostics.Write(DiagnosticLevel.Error, "Reminders", "ShowFailed", ex.Message, exception: ex);
        }
    }

    private void EnsureRegistered()
    {
        if (_registered)
        {
            return;
        }

        AppNotificationManager.Default.NotificationInvoked += OnInvoked;
        AppNotificationManager.Default.Register();
        _registered = true;
    }

    private void OnInvoked(AppNotificationManager sender, AppNotificationActivatedEventArgs args)
    {
        if (args.Arguments.TryGetValue("task", out var task) && Guid.TryParse(task, out var taskId) &&
            args.Arguments.TryGetValue("choice", out var choice) && Enum.TryParse<ReminderAction>(choice, out var action))
        {
            _ = services.GetRequiredService<ReminderService>().HandleActionAsync(taskId, action);
        }
    }
}
