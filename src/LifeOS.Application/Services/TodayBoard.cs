using LifeOS.Application.Abstractions;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Services;

/// <summary>Conversions between a local calendar day plus wall-clock time and the UTC instants stored in the database.</summary>
public static class LocalDayTime
{
    /// <summary>The UTC instant at which the local wall clock of <paramref name="day"/> shows <paramref name="time"/>.</summary>
    public static DateTimeOffset ToUtc(IClock clock, DateOnly day, TimeOnly time)
    {
        var wanted = day.ToDateTime(time);
        var guess = clock.ToUtcStartOfDay(day) + time.ToTimeSpan();

        // If a daylight-saving change fell between local midnight and the wanted time, the guess is off by the
        // size of the change; correct it using what the clock reports for the guess.
        var actual = clock.ToLocal(guess).DateTime;
        return guess + (wanted - actual);
    }

    /// <summary>The last instant of the local calendar day. This is how a task's due date is stored.</summary>
    public static DateTimeOffset EndOfDay(IClock clock, DateOnly day) =>
        clock.ToUtcStartOfDay(day.AddDays(1)).AddTicks(-1);

    public static DateOnly LocalDate(IClock clock, DateTimeOffset utc) =>
        DateOnly.FromDateTime(clock.ToLocal(utc).DateTime);

    public static TimeOnly LocalTime(IClock clock, DateTimeOffset utc) =>
        TimeOnly.FromDateTime(clock.ToLocal(utc).DateTime);
}

/// <param name="Day">The local day the task belongs to, or null when it has no date.</param>
/// <param name="Time">The start time on that day. Null when untimed, or when the task is carried over from an earlier day.</param>
public sealed record BoardTask(TaskItem Task, DateOnly? Day, TimeOnly? Time, bool IsCarriedOver);

public sealed record TodayBoard(
    IReadOnlyList<BoardTask> Today,
    IReadOnlyList<BoardTask> Tomorrow,
    IReadOnlyList<BoardTask> Later,
    IReadOnlyList<BoardTask> DoneToday)
{
    public int TodayTotal => Today.Count + DoneToday.Count;
    public int TodayDone => DoneToday.Count;
}

/// <summary>
/// Splits tasks into the lists a person actually plans with: today, tomorrow, and everything else.
/// Unfinished tasks from earlier days stay in Today so nothing silently disappears.
/// </summary>
public static class TodayBoardBuilder
{
    public static TodayBoard Build(IEnumerable<TaskItem> tasks, IClock clock)
    {
        var today = clock.LocalToday;
        var tomorrow = today.AddDays(1);
        var todayList = new List<BoardTask>();
        var tomorrowList = new List<BoardTask>();
        var laterList = new List<BoardTask>();
        var doneList = new List<(BoardTask Item, DateTimeOffset CompletedAt)>();

        foreach (var task in tasks)
        {
            if (task.IsDeleted || task.Status == WorkItemStatus.Canceled)
            {
                continue;
            }

            if (task.Status == WorkItemStatus.Completed)
            {
                if (task.CompletedAtUtc is { } completedAt &&
                    LocalDayTime.LocalDate(clock, completedAt) == today)
                {
                    doneList.Add((new BoardTask(task, today, null, false), completedAt));
                }
                continue;
            }

            var (day, time) = Anchor(task, clock);
            if (day is null)
            {
                laterList.Add(new BoardTask(task, null, null, false));
            }
            else if (day.Value <= today)
            {
                var carried = day.Value < today;
                todayList.Add(new BoardTask(task, day, carried ? null : time, carried));
            }
            else if (day.Value == tomorrow)
            {
                tomorrowList.Add(new BoardTask(task, day, time, false));
            }
            else
            {
                laterList.Add(new BoardTask(task, day, time, false));
            }
        }

        return new TodayBoard(
            OrderForDay(todayList),
            OrderForDay(tomorrowList),
            laterList
                .OrderBy(x => x.Day.HasValue ? 0 : 1)
                .ThenBy(x => x.Day)
                .ThenByDescending(x => x.Task.Priority)
                .ThenBy(x => x.Task.SortOrder)
                .ThenBy(x => x.Task.CreatedAtUtc)
                .ToArray(),
            doneList.OrderByDescending(x => x.CompletedAt).Select(x => x.Item).ToArray());
    }

    private static (DateOnly? Day, TimeOnly? Time) Anchor(TaskItem task, IClock clock)
    {
        if (task.ScheduledStartUtc is { } start)
        {
            return (LocalDayTime.LocalDate(clock, start), LocalDayTime.LocalTime(clock, start));
        }

        return task.DueDateUtc is { } due
            ? (LocalDayTime.LocalDate(clock, due), null)
            : (null, null);
    }

    // Timed tasks first by clock time, then carried-over work (oldest first), then the rest by priority.
    private static IReadOnlyList<BoardTask> OrderForDay(IEnumerable<BoardTask> items) =>
        items
            .OrderBy(x => x.Time.HasValue ? 0 : 1)
            .ThenBy(x => x.Time)
            .ThenBy(x => x.IsCarriedOver ? 0 : 1)
            .ThenBy(x => x.IsCarriedOver ? x.Day : null)
            .ThenByDescending(x => x.Task.Priority)
            .ThenBy(x => x.Task.SortOrder)
            .ThenBy(x => x.Task.CreatedAtUtc)
            .ToArray();
}
