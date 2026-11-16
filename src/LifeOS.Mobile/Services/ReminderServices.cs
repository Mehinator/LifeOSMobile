using LifeOS.Application.Abstractions;
using LifeOS.Application.Services;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;
using LifeOS.Mobile.Infrastructure.Persistence;

namespace LifeOS.Mobile.Services;

/// <summary>One reminder the operating system should show at <paramref name="FireAtUtc"/>.</summary>
public sealed record ReminderItem(Guid TaskId, string Title, string Body, DateTimeOffset FireAtUtc);

public enum ReminderAction { Done, Snooze, Tomorrow }

/// <summary>The part of reminders that differs per operating system.</summary>
public interface IReminderPlatform
{
    /// <summary>Replaces everything scheduled so far with <paramref name="items"/>.</summary>
    void Apply(IReadOnlyList<ReminderItem> items);

    /// <summary>Asks the user for permission to show notifications where the system requires it.</summary>
    Task EnsurePermissionAsync();
}

/// <summary>Used where reminders are not supported; does nothing.</summary>
public sealed class NoReminderPlatform : IReminderPlatform
{
    public void Apply(IReadOnlyList<ReminderItem> items) { }
    public Task EnsurePermissionAsync() => Task.CompletedTask;
}

/// <summary>
/// Wraps the task repository so every saved task, whichever screen or AI flow saved it, refreshes the reminders.
/// </summary>
public sealed class ReminderAwareTaskRepository(TaskRepository inner) : ITaskRepository
{
    public event Action? Changed;

    public Task<IReadOnlyList<TaskItem>> GetAllAsync(bool includeCompleted, CancellationToken ct) =>
        inner.GetAllAsync(includeCompleted, ct);

    public Task<IReadOnlyList<TaskItem>> GetForPeriodAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct) =>
        inner.GetForPeriodAsync(fromUtc, toUtc, ct);

    public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken ct) => inner.GetByIdAsync(id, ct);

    public async Task UpsertAsync(TaskItem item, CancellationToken ct)
    {
        await inner.UpsertAsync(item, ct);
        Changed?.Invoke();
    }
}

/// <summary>
/// Keeps the system reminders equal to the open tasks that have an exact start time in the future.
/// The task table is the only source of truth, so a full resync is always safe (app start, device restart, any edit).
/// </summary>
public sealed class ReminderService
{
    private const int MaxScheduled = 40;
    private const int SnoozeMinutes = 15;

    private readonly TaskRepository _tasks;
    private readonly TaskService _taskService;
    private readonly IReminderPlatform _platform;
    private readonly PreferencesSettings _settings;
    private readonly LocalizationService _text;
    private readonly IClock _clock;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _permissionAsked;

    public ReminderService(
        TaskRepository tasks,
        ReminderAwareTaskRepository changes,
        TaskService taskService,
        IReminderPlatform platform,
        PreferencesSettings settings,
        LocalizationService text,
        IClock clock)
    {
        _tasks = tasks;
        _taskService = taskService;
        _platform = platform;
        _settings = settings;
        _text = text;
        _clock = clock;
        changes.Changed += () => _ = SyncAsync();
    }

    public async Task SyncAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (!_settings.TaskRemindersEnabled)
            {
                _platform.Apply([]);
                return;
            }

            var now = _clock.UtcNow;
            var all = await _tasks.GetAllAsync(false, CancellationToken.None);
            var items = all
                .Where(x => x.ScheduledStartUtc > now)
                .OrderBy(x => x.ScheduledStartUtc)
                .Take(MaxScheduled)
                .Select(x => new ReminderItem(x.Id, x.Title, BodyFor(x.ScheduledStartUtc!.Value), x.ScheduledStartUtc.Value))
                .ToArray();
            _platform.Apply(items);

            if (items.Length > 0 && !_permissionAsked)
            {
                _permissionAsked = true;
                await _platform.EnsurePermissionAsync();
            }
        }
        catch (Exception ex)
        {
            AppDiagnostics.Write(DiagnosticLevel.Error, "Reminders", "SyncFailed", ex.Message, exception: ex);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Applies the button the user pressed on a reminder, without opening the app.</summary>
    public async Task HandleActionAsync(Guid taskId, ReminderAction action)
    {
        try
        {
            switch (action)
            {
                case ReminderAction.Done:
                    await _taskService.SetStatusAsync(taskId, WorkItemStatus.Completed);
                    break;
                case ReminderAction.Snooze:
                    var later = _clock.LocalNow.AddMinutes(SnoozeMinutes);
                    await _taskService.ScheduleAsync(
                        taskId,
                        DateOnly.FromDateTime(later.DateTime),
                        new TimeOnly(later.Hour, later.Minute));
                    break;
                case ReminderAction.Tomorrow:
                    var task = await _tasks.GetByIdAsync(taskId, CancellationToken.None);
                    if (task is null)
                    {
                        return;
                    }
                    TimeOnly? time = task.ScheduledStartUtc.HasValue
                        ? LocalDayTime.LocalTime(_clock, task.ScheduledStartUtc.Value)
                        : null;
                    await _taskService.ScheduleAsync(taskId, _clock.LocalToday.AddDays(1), time);
                    break;
            }
            AppDiagnostics.Write(DiagnosticLevel.Information, "Reminders", "ActionApplied", action.ToString());
        }
        catch (Exception ex)
        {
            AppDiagnostics.Write(DiagnosticLevel.Error, "Reminders", "ActionFailed", ex.Message, exception: ex);
        }
    }

    public string ActionLabel(ReminderAction action) => action switch
    {
        ReminderAction.Done => _text["ReminderDone"],
        ReminderAction.Snooze => _text["ReminderSnooze"],
        _ => _text["ReminderTomorrow"]
    };

    private string BodyFor(DateTimeOffset startUtc) =>
        string.Format(_text["ReminderBodyFormat"], LocalDayTime.LocalTime(_clock, startUtc).ToString("HH:mm"));
}
