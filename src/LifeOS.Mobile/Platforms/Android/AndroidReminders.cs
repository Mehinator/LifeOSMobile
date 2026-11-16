using Android.App;
using Android.Content;
using Android.OS;
using LifeOS.Mobile.Services;
using Microsoft.Extensions.DependencyInjection;

namespace LifeOS.Mobile;

/// <summary>
/// Schedules one alarm per reminder with AlarmManager. The alarm wakes <see cref="ReminderReceiver"/>, which shows
/// the notification, so reminders arrive even when the app is closed.
/// </summary>
public sealed class AndroidReminderPlatform : IReminderPlatform
{
    private const string ScheduledIdsKey = "reminders.scheduled-ids";
    internal const string ChannelId = "task_reminders";

    public void Apply(IReadOnlyList<ReminderItem> items)
    {
        var context = Android.App.Application.Context;
        if (context.GetSystemService(Context.AlarmService) is not AlarmManager alarms)
        {
            return;
        }

        // Cancel what was scheduled before, so a finished, deleted, or re-timed task never fires a stale alarm.
        foreach (var old in Preferences.Default.Get(ScheduledIdsKey, string.Empty)
                     .Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Guid.TryParse(old, out var id))
            {
                var pending = FirePendingIntent(context, id, null, null, PendingIntentFlags.NoCreate);
                if (pending is not null)
                {
                    alarms.Cancel(pending);
                    pending.Cancel();
                }
            }
        }

        var exact = !OperatingSystem.IsAndroidVersionAtLeast(31) || alarms.CanScheduleExactAlarms();
        foreach (var item in items)
        {
            var pending = FirePendingIntent(context, item.TaskId, item.Title, item.Body, PendingIntentFlags.UpdateCurrent)!;
            var at = item.FireAtUtc.ToUnixTimeMilliseconds();
            if (exact)
            {
                alarms.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, at, pending);
            }
            else
            {
                alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, at, pending);
            }
        }

        Preferences.Default.Set(ScheduledIdsKey, string.Join(',', items.Select(x => x.TaskId.ToString("D"))));
    }

    public async Task EnsurePermissionAsync()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(33) || Platform.CurrentActivity is null)
        {
            return;
        }

        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (await Permissions.CheckStatusAsync<Permissions.PostNotifications>() != PermissionStatus.Granted)
            {
                await Permissions.RequestAsync<Permissions.PostNotifications>();
            }
        });
    }

    internal static int NotificationId(Guid taskId) => taskId.GetHashCode() & 0x7FFFFFFF;

    private static PendingIntent? FirePendingIntent(
        Context context, Guid taskId, string? title, string? body, PendingIntentFlags flags)
    {
        var intent = new Intent(context, typeof(ReminderReceiver));
        intent.SetAction(ReminderReceiver.FireAction);
        intent.PutExtra(ReminderReceiver.TaskIdExtra, taskId.ToString("D"));
        intent.PutExtra(ReminderReceiver.TitleExtra, title);
        intent.PutExtra(ReminderReceiver.BodyExtra, body);
        return PendingIntent.GetBroadcast(context, NotificationId(taskId), intent, flags | PendingIntentFlags.Immutable);
    }
}

[BroadcastReceiver(Enabled = true, Exported = false)]
public sealed class ReminderReceiver : BroadcastReceiver
{
    public const string FireAction = "com.mehranfarashahi.zistara.REMINDER_FIRE";
    public const string ButtonAction = "com.mehranfarashahi.zistara.REMINDER_BUTTON";
    public const string TaskIdExtra = "taskId";
    public const string TitleExtra = "title";
    public const string BodyExtra = "body";
    public const string ChoiceExtra = "choice";

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null || !Guid.TryParse(intent.GetStringExtra(TaskIdExtra), out var taskId))
        {
            return;
        }

        var reminders = IPlatformApplication.Current?.Services.GetService<ReminderService>();
        if (reminders is null)
        {
            return;
        }

        if (intent.Action == FireAction)
        {
            Show(context, reminders, taskId, intent.GetStringExtra(TitleExtra) ?? string.Empty, intent.GetStringExtra(BodyExtra));
            return;
        }

        if (intent.Action == ButtonAction)
        {
            (context.GetSystemService(Context.NotificationService) as NotificationManager)
                ?.Cancel(AndroidReminderPlatform.NotificationId(taskId));

            // Saving to the database outlives OnReceive, so keep the receiver alive until it is done.
            var choice = (ReminderAction)intent.GetIntExtra(ChoiceExtra, 0);
            var pendingResult = GoAsync();
            _ = Task.Run(async () =>
            {
                try
                {
                    await reminders.HandleActionAsync(taskId, choice);
                }
                finally
                {
                    pendingResult?.Finish();
                }
            });
        }
    }

    private static void Show(Context context, ReminderService reminders, Guid taskId, string title, string? body)
    {
        if (context.GetSystemService(Context.NotificationService) is not NotificationManager manager)
        {
            return;
        }

        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            manager.CreateNotificationChannel(new NotificationChannel(
                AndroidReminderPlatform.ChannelId, "Zistara", NotificationImportance.High));
        }

        var id = AndroidReminderPlatform.NotificationId(taskId);
        var open = context.PackageManager?.GetLaunchIntentForPackage(context.PackageName!);
        var builder = OperatingSystem.IsAndroidVersionAtLeast(26)
            ? new Notification.Builder(context, AndroidReminderPlatform.ChannelId)
            : new Notification.Builder(context);
        builder
            .SetSmallIcon(context.ApplicationInfo!.Icon)
            .SetContentTitle(title)
            .SetContentText(body)
            .SetAutoCancel(true)
            .SetWhen(Java.Lang.JavaSystem.CurrentTimeMillis())
            .SetShowWhen(true);
        if (open is not null)
        {
            builder.SetContentIntent(PendingIntent.GetActivity(
                context, id, open, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable));
        }

        foreach (var choice in new[] { ReminderAction.Done, ReminderAction.Snooze, ReminderAction.Tomorrow })
        {
            var intent = new Intent(context, typeof(ReminderReceiver));
            intent.SetAction(ButtonAction);
            intent.PutExtra(TaskIdExtra, taskId.ToString("D"));
            intent.PutExtra(ChoiceExtra, (int)choice);
            // Each button needs its own request code, otherwise Android reuses one PendingIntent for all three.
            var pending = PendingIntent.GetBroadcast(
                context,
                unchecked(id * 4 + (int)choice + 1),
                intent,
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);
            builder.AddAction(new Notification.Action.Builder(null, reminders.ActionLabel(choice), pending).Build());
        }

        manager.Notify(id, builder.Build());
    }
}

/// <summary>Android forgets every alarm on restart and on app update, so schedule them again.</summary>
[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter([Intent.ActionBootCompleted, Intent.ActionMyPackageReplaced])]
public sealed class ReminderBootReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        var reminders = IPlatformApplication.Current?.Services.GetService<ReminderService>();
        if (reminders is null)
        {
            return;
        }

        var pendingResult = GoAsync();
        _ = Task.Run(async () =>
        {
            try
            {
                await reminders.SyncAsync();
            }
            finally
            {
                pendingResult?.Finish();
            }
        });
    }
}
