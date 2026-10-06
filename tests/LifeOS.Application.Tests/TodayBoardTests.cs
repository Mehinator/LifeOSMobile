using LifeOS.Application.Abstractions;
using LifeOS.Application.Services;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;
using Xunit;

namespace LifeOS.Application.Tests;

public sealed class TodayBoardTests
{
    // Fixed offset +03:30 with no daylight saving, like Iran today.
    private static readonly TimeZoneInfo Tehran =
        TimeZoneInfo.CreateCustomTimeZone("test-tehran", TimeSpan.FromHours(3.5), "Tehran", "Tehran");

    // 2026-10-06 12:00 local = 08:30 UTC.
    private static readonly DateTimeOffset Now = new(2026, 10, 6, 8, 30, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 10, 6);

    private static TestClock NewClock() => new(Now, Tehran);

    private static TaskItem NewTask(
        string title,
        DateOnly? day = null,
        TimeOnly? time = null,
        TaskPriority priority = TaskPriority.Medium,
        TestClock? clock = null)
    {
        clock ??= NewClock();
        var due = day.HasValue ? LocalDayTime.EndOfDay(clock, day.Value) : (DateTimeOffset?)null;
        var item = new TaskItem(title, priority, Now.AddDays(-3), due);
        if (day.HasValue && time.HasValue)
        {
            item.Reschedule(due, LocalDayTime.ToUtc(clock, day.Value, time.Value), Now.AddDays(-3));
        }
        return item;
    }

    [Fact]
    public void Tasks_are_split_into_today_tomorrow_later_and_done_today()
    {
        var clock = NewClock();
        var doneToday = NewTask("done today", Today);
        doneToday.SetStatus(WorkItemStatus.Completed, Now);

        var board = TodayBoardBuilder.Build(new[]
        {
            NewTask("a", Today),
            NewTask("b", Today.AddDays(1)),
            NewTask("c", Today.AddDays(5)),
            NewTask("d"),
            doneToday
        }, clock);

        Assert.Equal(new[] { "a" }, board.Today.Select(x => x.Task.Title));
        Assert.Equal(new[] { "b" }, board.Tomorrow.Select(x => x.Task.Title));
        Assert.Equal(new[] { "c", "d" }, board.Later.Select(x => x.Task.Title));
        Assert.Equal(new[] { "done today" }, board.DoneToday.Select(x => x.Task.Title));
        Assert.Equal(2, board.TodayTotal);
        Assert.Equal(1, board.TodayDone);
    }

    [Fact]
    public void Timed_tasks_come_first_in_clock_order_then_carried_over_then_by_priority()
    {
        var clock = NewClock();
        var board = TodayBoardBuilder.Build(new[]
        {
            NewTask("untimed low", Today, priority: TaskPriority.Low),
            NewTask("untimed high", Today, priority: TaskPriority.High),
            NewTask("carried", Today.AddDays(-2)),
            NewTask("evening", Today, new TimeOnly(19, 0)),
            NewTask("morning", Today, new TimeOnly(9, 0))
        }, clock);

        Assert.Equal(
            new[] { "morning", "evening", "carried", "untimed high", "untimed low" },
            board.Today.Select(x => x.Task.Title));
    }

    [Fact]
    public void Unfinished_work_from_earlier_days_stays_in_today_and_loses_its_old_time()
    {
        var clock = NewClock();
        var board = TodayBoardBuilder.Build(
            new[] { NewTask("yesterday call", Today.AddDays(-1), new TimeOnly(9, 0)) }, clock);

        var item = Assert.Single(board.Today);
        Assert.True(item.IsCarriedOver);
        Assert.Null(item.Time);
    }

    [Fact]
    public void Time_is_read_back_in_the_local_time_zone()
    {
        var clock = NewClock();
        var board = TodayBoardBuilder.Build(new[] { NewTask("meeting", Today, new TimeOnly(9, 0)) }, clock);

        var item = Assert.Single(board.Today);
        Assert.Equal(new TimeOnly(9, 0), item.Time);
        Assert.Equal(Today, item.Day);
    }

    [Fact]
    public void Old_completed_cancelled_and_deleted_tasks_are_not_shown()
    {
        var clock = NewClock();
        var doneYesterday = NewTask("done yesterday", Today);
        doneYesterday.SetStatus(WorkItemStatus.Completed, Now.AddDays(-1));
        var cancelled = NewTask("cancelled", Today);
        cancelled.SetStatus(WorkItemStatus.Canceled, Now);
        var deleted = NewTask("deleted", Today);
        deleted.SoftDelete(Now);

        var board = TodayBoardBuilder.Build(new[] { doneYesterday, cancelled, deleted }, clock);

        Assert.Empty(board.Today);
        Assert.Empty(board.Tomorrow);
        Assert.Empty(board.Later);
        Assert.Empty(board.DoneToday);
    }

    [Fact]
    public void Local_time_conversion_stays_correct_across_a_daylight_saving_change()
    {
        var zone = FindZone("Eastern Standard Time", "America/New_York");
        if (zone is null)
        {
            return;
        }

        var clock = new TestClock(new DateTimeOffset(2026, 3, 8, 12, 0, 0, TimeSpan.Zero), zone);
        var utc = LocalDayTime.ToUtc(clock, new DateOnly(2026, 3, 8), new TimeOnly(9, 0));

        // US clocks jump forward at 02:00 on this day, so 09:00 local is already UTC-4.
        Assert.Equal(new DateTimeOffset(2026, 3, 8, 13, 0, 0, TimeSpan.Zero), utc);
        Assert.Equal(new TimeOnly(9, 0), LocalDayTime.LocalTime(clock, utc));
    }

    [Fact]
    public async Task Creating_a_planned_task_stores_the_end_of_day_and_the_exact_start()
    {
        var clock = NewClock();
        var repo = new FakeTaskRepository();
        var service = new TaskService(repo, clock);

        var item = await service.CreatePlannedAsync("call doctor", Today.AddDays(1), new TimeOnly(9, 30));

        var stored = repo.Items[item.Id];
        Assert.Equal(Today.AddDays(1), LocalDayTime.LocalDate(clock, stored.DueDateUtc!.Value));
        Assert.Equal(new TimeOnly(9, 30), LocalDayTime.LocalTime(clock, stored.ScheduledStartUtc!.Value));
    }

    [Fact]
    public async Task Scheduling_without_a_time_clears_the_time_and_without_a_day_clears_both()
    {
        var clock = NewClock();
        var repo = new FakeTaskRepository();
        var service = new TaskService(repo, clock);
        var item = await service.CreatePlannedAsync("gym", Today, new TimeOnly(18, 0));

        await service.ScheduleAsync(item.Id, Today.AddDays(1), null);
        Assert.NotNull(repo.Items[item.Id].DueDateUtc);
        Assert.Null(repo.Items[item.Id].ScheduledStartUtc);

        await service.ScheduleAsync(item.Id, Today, new TimeOnly(7, 15));
        Assert.Equal(new TimeOnly(7, 15), LocalDayTime.LocalTime(clock, repo.Items[item.Id].ScheduledStartUtc!.Value));

        await service.ScheduleAsync(item.Id, null, null);
        Assert.Null(repo.Items[item.Id].DueDateUtc);
        Assert.Null(repo.Items[item.Id].ScheduledStartUtc);
    }

    [Fact]
    public void Removing_the_due_date_through_edit_also_removes_the_start_time()
    {
        var clock = NewClock();
        var item = NewTask("walk", Today, new TimeOnly(8, 0));

        item.Edit("walk", null, TaskPriority.Medium, null, null, null, Now);

        Assert.Null(item.ScheduledStartUtc);
    }

    [Fact]
    public void Persian_date_matches_the_official_calendar_for_known_days()
    {
        // 1 Farvardin 1405 (Nowruz) fell on 21 March 2026; 1 Mehr 1405 on 23 September 2026.
        Assert.Equal("شنبه ۱ فروردین ۱۴۰۵", PersianDateFormatter.Format(new DateOnly(2026, 3, 21)));
        Assert.Equal("۱ مهر ۱۴۰۵", PersianDateFormatter.Format(new DateOnly(2026, 9, 23), includeWeekday: false));
        Assert.Equal("سه‌شنبه ۱۴ مهر ۱۴۰۵", PersianDateFormatter.Format(new DateOnly(2026, 10, 6)));
    }

    private static TimeZoneInfo? FindZone(params string[] ids)
    {
        foreach (var id in ids)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
        }
        return null;
    }

    internal sealed class TestClock(DateTimeOffset utcNow, TimeZoneInfo zone) : IClock
    {
        public DateTimeOffset UtcNow => utcNow;
        public DateTimeOffset LocalNow => TimeZoneInfo.ConvertTime(utcNow, zone);
        public DateOnly LocalToday => DateOnly.FromDateTime(LocalNow.DateTime);
        public string TimeZoneId => zone.Id;

        public DateTimeOffset ToUtcStartOfDay(DateOnly localDate)
        {
            var local = DateTime.SpecifyKind(localDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
            return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, zone), TimeSpan.Zero);
        }

        public DateTimeOffset ToLocal(DateTimeOffset utcDateTime) =>
            TimeZoneInfo.ConvertTime(utcDateTime.ToUniversalTime(), zone);
    }

    private sealed class FakeTaskRepository : ITaskRepository
    {
        public Dictionary<Guid, TaskItem> Items { get; } = new();

        public Task<IReadOnlyList<TaskItem>> GetAllAsync(bool includeCompleted, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<TaskItem>>(Items.Values.ToArray());

        public Task<IReadOnlyList<TaskItem>> GetForPeriodAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<TaskItem>>(Items.Values.ToArray());

        public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Items.TryGetValue(id, out var item) ? item : null);

        public Task UpsertAsync(TaskItem item, CancellationToken ct)
        {
            Items[item.Id] = item;
            return Task.CompletedTask;
        }
    }
}
