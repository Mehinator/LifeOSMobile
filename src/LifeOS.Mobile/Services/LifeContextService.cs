using LifeOS.Application.Abstractions;
using LifeOS.Application.Services;
using LifeOS.Domain.Enums;
using Microsoft.Maui.Storage;

namespace LifeOS.Mobile.Services;

public sealed record LifeContextSnapshot(
    DateTimeOffset UtcNow,
    DateTimeOffset LocalNow,
    string TimeZoneId,
    int DaysSinceLastVisit,
    int DaysSinceLastMeaningfulActivity,
    string DayPart);

public sealed class LifeContextService(IClock clock)
{
    private const string LastOpenedKey = "context.last-opened-utc";
    private const string LastMeaningfulKey = "context.last-meaningful-utc";
    private DateTimeOffset? _previousOpenedAtUtc;

    public LifeContextSnapshot BeginSession()
    {
        _previousOpenedAtUtc = Read(LastOpenedKey);
        var now = clock.UtcNow;
        Preferences.Default.Set(LastOpenedKey, now.ToString("O"));
        return GetSnapshot();
    }

    public void MarkMeaningfulActivity()
    {
        Preferences.Default.Set(LastMeaningfulKey, clock.UtcNow.ToString("O"));
    }

    public LifeContextSnapshot GetSnapshot()
    {
        var utcNow = clock.UtcNow;
        var localNow = clock.LocalNow;
        var previousOpened = _previousOpenedAtUtc ?? Read(LastOpenedKey);
        var lastMeaningful = Read(LastMeaningfulKey);
        return new LifeContextSnapshot(
            utcNow,
            localNow,
            clock.TimeZoneId,
            DaysBetween(previousOpened, utcNow, clock.TimeZoneId),
            DaysBetween(lastMeaningful, utcNow, clock.TimeZoneId),
            DayPart(localNow.Hour));
    }

    public string BuildWelcomeMessage(bool persian)
    {
        var snapshot = GetSnapshot();
        if (snapshot.DaysSinceLastVisit >= 2)
        {
            return persian
                ? $"خوش برگشتی؛ {snapshot.DaysSinceLastVisit} روز از آخرین حضورت گذشته است. وضعیت فعالیت‌های ثبت‌نشده را شکست فرض نمی‌کنیم."
                : $"Welcome back. It has been {snapshot.DaysSinceLastVisit} days since your last visit. Unrecorded activity is not treated as failure.";
        }

        return persian
            ? $"{TranslateDayPart(snapshot.DayPart)} بخیر — زمان محلی دستگاه {snapshot.LocalNow:HH:mm}"
            : $"Good {snapshot.DayPart.ToLowerInvariant()} — device local time {snapshot.LocalNow:HH:mm}";
    }

    private static string TranslateDayPart(string value) => value switch
    {
        "Morning" => "صبح",
        "Afternoon" => "بعدازظهر",
        _ => "شب"
    };

    private static string DayPart(int hour) => hour switch
    {
        >= 5 and < 12 => "Morning",
        >= 12 and < 18 => "Afternoon",
        _ => "Evening"
    };

    private static int DaysBetween(DateTimeOffset? value, DateTimeOffset now, string timeZoneId)
    {
        if (!value.HasValue)
        {
            return 0;
        }

        TimeZoneInfo zone;
        try
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            zone = TimeZoneInfo.Local;
        }
        catch (InvalidTimeZoneException)
        {
            zone = TimeZoneInfo.Local;
        }

        var currentDate = TimeZoneInfo.ConvertTime(now, zone).Date;
        var previousDate = TimeZoneInfo.ConvertTime(value.Value, zone).Date;
        return Math.Max(0, (currentDate - previousDate).Days);
    }

    private static DateTimeOffset? Read(string key) =>
        DateTimeOffset.TryParse(Preferences.Default.Get(key, string.Empty), out var value) ? value : null;
}

public sealed class PersonalAssistantContextBuilder(
    TaskService tasks,
    GoalService goals,
    HabitService habits,
    MemoryService memories,
    DailyLifecycleService lifecycle,
    IDailyPlanRepository plans,
    IPlanningSettings planningSettings,
    LifeContextService context,
    LifeWheelService lifeWheel)
{
    public async Task<AssistantContext> BuildAsync(CancellationToken ct = default)
    {
        var snapshot = context.GetSnapshot();
        var taskItems = (await tasks.GetAllAsync(false, ct))
            .Where(x => x.Status is not WorkItemStatus.Completed and not WorkItemStatus.Canceled)
            .OrderByDescending(x => x.Priority)
            .Take(20)
            .Select(x => new AssistantTask(x.Id, x.Title, x.Priority, x.DueDateUtc, x.EstimatedMinutes))
            .ToArray();

        var goalItems = (await goals.GetAllWithProgressAsync(ct))
            .Where(x => x.Goal.Status == GoalStatus.Active)
            .Take(12)
            .Select(x => new AssistantGoal(
                x.Goal.Id,
                x.Goal.Title,
                x.Goal.Importance,
                x.ProgressPercent,
                x.Goal.LifeArea))
            .ToArray();

        var habitItems = (await habits.GetTodayAsync(ct))
            .Take(15)
            .Select(x => new AssistantHabit(
                x.Habit.Id,
                x.Habit.Title,
                x.CurrentStreak,
                x.CompletedToday,
                x.Habit.LifeArea))
            .ToArray();

        var memoryItems = (await memories.GetAllAsync(false, ct))
            .Where(x => x.Kind is not (MemoryKind.LifeArea or MemoryKind.Task or MemoryKind.Goal or MemoryKind.Habit))
            .Where(x => x.IsUserConfirmed || x.FactStatus == FactStatus.ObservedPattern)
            .OrderByDescending(x => x.Importance)
            .ThenByDescending(x => x.UpdatedAtUtc)
            .Take(30)
            .Select(x => new AssistantMemory(
                x.Id,
                x.Title,
                x.Summary,
                x.Kind,
                x.FactStatus,
                x.IsUserConfirmed,
                x.ValidUntilUtc))
            .ToArray();

        var today = DateOnly.FromDateTime(snapshot.LocalNow.DateTime);
        var plan = await plans.GetByDateAsync(today, ct);
        var plannedMinutes = plan?.Items.Sum(x => x.PlannedMinutes) ?? 0;
        var hasCapacityLimit = planningSettings.UseDailyCapacityLimit;
        var dailyCapacity = hasCapacityLimit
            ? Math.Clamp(planningSettings.DailyAvailableMinutes, 15, 720)
            : 0;
        var checkIn = await lifecycle.GetTodayAsync(ct);
        var wheelSummary = await lifeWheel.GetLatestAsync(ct);
        var wheelItems = wheelSummary.Assessments
            .Select(x => new AssistantLifeDomain(
                x.Domain.ToString(),
                x.Satisfaction,
                x.Importance,
                x.Target,
                x.IsFocus))
            .ToArray();

        return new AssistantContext(
            snapshot.UtcNow,
            snapshot.LocalNow,
            snapshot.TimeZoneId,
            snapshot.DaysSinceLastMeaningfulActivity,
            hasCapacityLimit,
            dailyCapacity,
            plannedMinutes,
            Math.Max(0, dailyCapacity - plannedMinutes),
            checkIn.HasMorningCheckIn ? checkIn.MorningEnergy : null,
            checkIn.MorningFocus,
            taskItems,
            goalItems,
            habitItems,
            memoryItems,
            wheelItems,
            Array.Empty<AssistantConversationTurn>());
    }
}
