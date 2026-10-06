using LifeOS.Application.Abstractions;
using LifeOS.Application.Models;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Services;

public sealed class TaskService(ITaskRepository tasks, IClock clock)
{
    public Task<IReadOnlyList<TaskItem>> GetAllAsync(bool includeCompleted, CancellationToken ct = default) => tasks.GetAllAsync(includeCompleted, ct);

    public async Task<TaskItem> CreateAsync(string title, TaskPriority priority, DateTimeOffset? dueDateUtc,
        Guid? goalId, LifeArea? area, string? description, WorkItemStatus status = WorkItemStatus.Pending,
        int estimatedMinutes = 30, bool canBeSplit = true, int minimumSessionMinutes = 10,
        PreferredTimeOfDay preferredTimeOfDay = PreferredTimeOfDay.Any,
        EnergyRequirement requiredEnergy = EnergyRequirement.Medium,
        CancellationToken ct = default)
    {
        var item = new TaskItem(title, priority, clock.UtcNow, dueDateUtc, goalId, area, description,
            estimatedMinutes: estimatedMinutes, canBeSplit: canBeSplit,
            minimumSessionMinutes: minimumSessionMinutes, preferredTimeOfDay: preferredTimeOfDay,
            requiredEnergy: requiredEnergy);
        if (status != WorkItemStatus.Pending) item.SetStatus(status, clock.UtcNow);
        await tasks.UpsertAsync(item, ct);
        return item;
    }

    public async Task UpdateAsync(Guid id, string title, string? description, TaskPriority priority,
        DateTimeOffset? dueDateUtc, Guid? goalId, LifeArea? area, WorkItemStatus status,
        int estimatedMinutes = 30, bool canBeSplit = true, int minimumSessionMinutes = 10,
        PreferredTimeOfDay preferredTimeOfDay = PreferredTimeOfDay.Any,
        EnergyRequirement requiredEnergy = EnergyRequirement.Medium,
        CancellationToken ct = default)
    {
        var item = await tasks.GetByIdAsync(id, ct) ?? throw new KeyNotFoundException("Task not found.");
        item.Edit(title, description, priority, dueDateUtc, goalId, area, clock.UtcNow,
            estimatedMinutes, canBeSplit, minimumSessionMinutes, preferredTimeOfDay, requiredEnergy);
        item.SetStatus(status, clock.UtcNow);
        await tasks.UpsertAsync(item, ct);
    }

    public async Task SetStatusAsync(Guid id, WorkItemStatus status, CancellationToken ct = default)
    {
        var item = await tasks.GetByIdAsync(id, ct) ?? throw new KeyNotFoundException("Task not found.");
        item.SetStatus(status, clock.UtcNow);
        await tasks.UpsertAsync(item, ct);
    }

    /// <summary>Creates a task for a specific local day, optionally at an exact local time.</summary>
    public async Task<TaskItem> CreatePlannedAsync(
        string title,
        DateOnly day,
        TimeOnly? time,
        CancellationToken ct = default)
    {
        var due = LocalDayTime.EndOfDay(clock, day);
        var item = new TaskItem(title, TaskPriority.Medium, clock.UtcNow, due);
        if (time.HasValue)
        {
            item.Reschedule(due, LocalDayTime.ToUtc(clock, day, time.Value), clock.UtcNow);
        }
        await tasks.UpsertAsync(item, ct);
        return item;
    }

    /// <summary>
    /// Moves a task to a local day and, optionally, an exact time. A null day removes both the date and the time.
    /// </summary>
    public async Task ScheduleAsync(Guid id, DateOnly? day, TimeOnly? time, CancellationToken ct = default)
    {
        var item = await tasks.GetByIdAsync(id, ct) ?? throw new KeyNotFoundException("Task not found.");
        if (day is null)
        {
            item.Reschedule(null, null, clock.UtcNow);
        }
        else
        {
            item.Reschedule(
                LocalDayTime.EndOfDay(clock, day.Value),
                time.HasValue ? LocalDayTime.ToUtc(clock, day.Value, time.Value) : null,
                clock.UtcNow);
        }
        await tasks.UpsertAsync(item, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var item = await tasks.GetByIdAsync(id, ct) ?? throw new KeyNotFoundException("Task not found.");
        item.SoftDelete(clock.UtcNow);
        await tasks.UpsertAsync(item, ct);
    }
}

public sealed class GoalService(IGoalRepository goals, ITaskRepository tasks, IClock clock)
{
    public async Task<Goal> CreateAsync(string title, int importance, LifeArea area, DateTimeOffset? target,
        string? description, CancellationToken ct = default)
    {
        var goal = new Goal(title, importance, clock.UtcNow, area, target, description);
        await goals.UpsertAsync(goal, ct);
        return goal;
    }

    public async Task UpdateAsync(Guid id, string title, int importance, LifeArea area, DateTimeOffset? target,
        string? description, CancellationToken ct = default)
    {
        var goal = await goals.GetByIdAsync(id, ct) ?? throw new KeyNotFoundException("Goal not found.");
        goal.Edit(title, description, importance, target, area, clock.UtcNow);
        await goals.UpsertAsync(goal, ct);
    }

    public async Task SetStatusAsync(Guid id, GoalStatus status, CancellationToken ct = default)
    {
        var goal = await goals.GetByIdAsync(id, ct) ?? throw new KeyNotFoundException("Goal not found.");
        goal.SetStatus(status, clock.UtcNow);
        await goals.UpsertAsync(goal, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var goal = await goals.GetByIdAsync(id, ct) ?? throw new KeyNotFoundException("Goal not found.");
        goal.SoftDelete(clock.UtcNow);
        await goals.UpsertAsync(goal, ct);
    }

    public async Task<IReadOnlyList<GoalWithProgress>> GetAllWithProgressAsync(CancellationToken ct = default)
    {
        var allGoals = await goals.GetAllAsync(ct);
        var allTasks = await tasks.GetAllAsync(true, ct);
        return allGoals.Select(goal =>
        {
            var linked = allTasks.Where(x => x.GoalId == goal.Id && !x.IsDeleted).ToArray();
            var completed = linked.Count(x => x.Status == WorkItemStatus.Completed);
            var progress = goal.Status == GoalStatus.Completed ? 100m : linked.Length == 0 ? 0m : Math.Round(completed * 100m / linked.Length, 1);
            return new GoalWithProgress(goal, linked.Length, completed, progress);
        }).ToArray();
    }
}

public sealed class HabitService(IHabitRepository habits, IClock clock)
{
    public async Task<Habit> CreateAsync(
        string title,
        LifeArea area,
        string? description,
        HabitDirection direction = HabitDirection.Build,
        int? dailyLimitMinutes = null,
        CancellationToken ct = default)
    {
        var habit = new Habit(title, area, clock.LocalToday, clock.UtcNow, description, direction, dailyLimitMinutes);
        await habits.UpsertAsync(habit, ct);
        return habit;
    }

    public async Task UpdateAsync(
        Guid id,
        string title,
        LifeArea area,
        bool isActive,
        string? description,
        HabitDirection direction,
        int? dailyLimitMinutes,
        CancellationToken ct = default)
    {
        var habit = await habits.GetByIdAsync(id, ct) ?? throw new KeyNotFoundException("Habit not found.");
        habit.Edit(title, description, area, isActive, direction, dailyLimitMinutes, clock.UtcNow);
        await habits.UpsertAsync(habit, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var habit = await habits.GetByIdAsync(id, ct) ?? throw new KeyNotFoundException("Habit not found.");
        habit.SoftDelete(clock.UtcNow);
        await habits.UpsertAsync(habit, ct);
    }

    /// <summary>
    /// Convenience action used by the main button: Unknown/Skipped -> Completed, Completed -> Unknown.
    /// Unknown removes the explicit answer and must not be interpreted as failure.
    /// </summary>
    public async Task ToggleTodayAsync(Guid habitId, CancellationToken ct = default)
    {
        var current = await habits.GetResolutionAsync(habitId, clock.LocalToday, ct);
        await SetTodayResolutionAsync(
            habitId,
            current == ActivityResolution.Completed ? ActivityResolution.Unknown : ActivityResolution.Completed,
            ct);
    }

    public Task SkipTodayAsync(Guid habitId, CancellationToken ct = default) =>
        SetTodayResolutionAsync(habitId, ActivityResolution.Skipped, ct);

    public async Task SetTodayResolutionAsync(
        Guid habitId,
        ActivityResolution resolution,
        CancellationToken ct = default)
    {
        _ = await habits.GetByIdAsync(habitId, ct) ?? throw new KeyNotFoundException("Habit not found.");

        if (resolution == ActivityResolution.Unknown)
        {
            await habits.RemoveResolutionAsync(habitId, clock.LocalToday, ct);
            if (await habits.HasCompletionAsync(habitId, clock.LocalToday, ct))
            {
                await habits.RemoveCompletionAsync(habitId, clock.LocalToday, ct);
            }
            return;
        }

        var activity = new HabitActivity(habitId, clock.LocalToday, resolution, clock.UtcNow);
        await habits.SetResolutionAsync(activity, ct);

        if (resolution == ActivityResolution.Completed)
        {
            if (!await habits.HasCompletionAsync(habitId, clock.LocalToday, ct))
            {
                await habits.AddCompletionAsync(new HabitCompletion(habitId, clock.LocalToday, clock.UtcNow), ct);
            }
        }
        else if (await habits.HasCompletionAsync(habitId, clock.LocalToday, ct))
        {
            await habits.RemoveCompletionAsync(habitId, clock.LocalToday, ct);
        }
    }

    public async Task<IReadOnlyList<HabitDayStatus>> GetTodayAsync(CancellationToken ct = default)
    {
        var all = await habits.GetAllAsync(true, ct);
        var historyFrom = clock.LocalToday.AddDays(-60);
        var result = new List<HabitDayStatus>();
        foreach (var habit in all)
        {
            var activities = await habits.GetResolutionsAsync(habit.Id, historyFrom, clock.LocalToday, ct);
            var resolutions = activities.ToDictionary(x => x.ActivityDate, x => x.Resolution);
            var recentDays = Enumerable.Range(0, 7).Select(i => clock.LocalToday.AddDays(i - 6)).ToArray();
            var eligibleDays = recentDays.Where(day => day >= habit.StartDate).ToArray();
            var resolvedDays = eligibleDays
                .Where(day => resolutions.TryGetValue(day, out var resolution) && resolution != ActivityResolution.Unknown)
                .ToArray();
            decimal? consistency = resolvedDays.Length == 0
                ? null
                : Math.Round(
                    resolvedDays.Count(day => resolutions[day] == ActivityResolution.Completed) * 100m / resolvedDays.Length,
                    1);

            var historyText = string.Join(" ", recentDays.Select(day =>
            {
                if (day < habit.StartDate)
                {
                    return "−";
                }

                return resolutions.TryGetValue(day, out var resolution)
                    ? resolution switch
                    {
                        ActivityResolution.Completed => "✓",
                        ActivityResolution.Skipped => "×",
                        _ => "·"
                    }
                    : "·";
            }));

            var todayResolution = resolutions.TryGetValue(clock.LocalToday, out var todayValue)
                ? todayValue
                : ActivityResolution.Unknown;
            result.Add(new HabitDayStatus(
                habit,
                todayResolution,
                CalculateResolvedStreak(resolutions, clock.LocalToday, habit.StartDate),
                consistency,
                historyText));
        }
        return result;
    }

    /// <summary>
    /// Counts consecutive explicit completions. Unknown dates pause the streak; an explicit Skip ends it.
    /// </summary>
    public static int CalculateResolvedStreak(
        IReadOnlyDictionary<DateOnly, ActivityResolution> resolutions,
        DateOnly today,
        DateOnly firstTrackedDate)
    {
        var streak = 0;
        for (var cursor = today; cursor >= firstTrackedDate; cursor = cursor.AddDays(-1))
        {
            if (!resolutions.TryGetValue(cursor, out var resolution) || resolution == ActivityResolution.Unknown)
            {
                continue;
            }

            if (resolution == ActivityResolution.Skipped)
            {
                break;
            }

            streak++;
        }
        return streak;
    }

    // Compatibility helper for existing callers that only have completion dates.
    public static int CalculateStreak(IReadOnlySet<DateOnly> completedDates, DateOnly today)
    {
        var cursor = completedDates.Contains(today) ? today : today.AddDays(-1);
        var streak = 0;
        while (completedDates.Contains(cursor))
        {
            streak++;
            cursor = cursor.AddDays(-1);
        }
        return streak;
    }
}
