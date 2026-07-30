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
        CancellationToken ct = default)
    {
        var item = new TaskItem(title, priority, clock.UtcNow, dueDateUtc, goalId, area, description);
        if (status != WorkItemStatus.Pending) item.SetStatus(status, clock.UtcNow);
        await tasks.UpsertAsync(item, ct);
        return item;
    }

    public async Task UpdateAsync(Guid id, string title, string? description, TaskPriority priority,
        DateTimeOffset? dueDateUtc, Guid? goalId, LifeArea? area, WorkItemStatus status,
        CancellationToken ct = default)
    {
        var item = await tasks.GetByIdAsync(id, ct) ?? throw new KeyNotFoundException("Task not found.");
        item.Edit(title, description, priority, dueDateUtc, goalId, area, clock.UtcNow);
        item.SetStatus(status, clock.UtcNow);
        await tasks.UpsertAsync(item, ct);
    }

    public async Task SetStatusAsync(Guid id, WorkItemStatus status, CancellationToken ct = default)
    {
        var item = await tasks.GetByIdAsync(id, ct) ?? throw new KeyNotFoundException("Task not found.");
        item.SetStatus(status, clock.UtcNow);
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
    public async Task<Habit> CreateAsync(string title, LifeArea area, string? description, CancellationToken ct = default)
    {
        var habit = new Habit(title, area, clock.LocalToday, clock.UtcNow, description);
        await habits.UpsertAsync(habit, ct);
        return habit;
    }

    public async Task UpdateAsync(Guid id, string title, LifeArea area, bool isActive, string? description,
        CancellationToken ct = default)
    {
        var habit = await habits.GetByIdAsync(id, ct) ?? throw new KeyNotFoundException("Habit not found.");
        habit.Edit(title, description, area, isActive, clock.UtcNow);
        await habits.UpsertAsync(habit, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var habit = await habits.GetByIdAsync(id, ct) ?? throw new KeyNotFoundException("Habit not found.");
        habit.SoftDelete(clock.UtcNow);
        await habits.UpsertAsync(habit, ct);
    }

    public async Task ToggleTodayAsync(Guid habitId, CancellationToken ct = default)
    {
        if (await habits.HasCompletionAsync(habitId, clock.LocalToday, ct))
            await habits.RemoveCompletionAsync(habitId, clock.LocalToday, ct);
        else
            await habits.AddCompletionAsync(new HabitCompletion(habitId, clock.LocalToday, clock.UtcNow), ct);
    }

    public async Task<IReadOnlyList<HabitDayStatus>> GetTodayAsync(CancellationToken ct = default)
    {
        var all = await habits.GetAllAsync(true, ct);
        var from = clock.LocalToday.AddDays(-60);
        var result = new List<HabitDayStatus>();
        foreach (var habit in all)
        {
            var history = await habits.GetCompletionsAsync(habit.Id, from, clock.LocalToday, ct);
            var dates = history.Select(x => x.CompletionDate).ToHashSet();
            var recentDays = Enumerable.Range(0, 7).Select(i => clock.LocalToday.AddDays(i - 6)).ToArray();
            var eligibleDays = recentDays.Where(day => day >= habit.StartDate).ToArray();
            var historyText = string.Join(" ", recentDays.Select(day =>
                day < habit.StartDate ? "−" : dates.Contains(day) ? "✓" : "·"));
            var consistency = eligibleDays.Length == 0
                ? 0m
                : Math.Round(eligibleDays.Count(dates.Contains) * 100m / eligibleDays.Length, 1);
            result.Add(new HabitDayStatus(habit, dates.Contains(clock.LocalToday),
                CalculateStreak(dates, clock.LocalToday), consistency, historyText));
        }
        return result;
    }

    public static int CalculateStreak(IReadOnlySet<DateOnly> completedDates, DateOnly today)
    {
        var cursor = completedDates.Contains(today) ? today : today.AddDays(-1);
        var streak = 0;
        while (completedDates.Contains(cursor)) { streak++; cursor = cursor.AddDays(-1); }
        return streak;
    }
}
