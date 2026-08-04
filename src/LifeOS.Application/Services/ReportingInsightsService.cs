using LifeOS.Application.Abstractions;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Services;

public sealed record PeriodReportSnapshot(
    ReportPeriod Period,
    DateOnly StartDate,
    DateOnly EndDate,
    int CompletedTaskCount,
    int OverdueTaskCount,
    int ResolvedHabitCount,
    decimal? HabitSuccessPercent,
    string GoalProgressSummary,
    IReadOnlyList<string> Suggestions,
    string Observation);

public sealed class ReportingInsightsService(
    ITaskRepository tasks,
    IGoalRepository goals,
    IHabitRepository habits,
    IDailyCheckInRepository checkIns,
    ILifeWheelRepository lifeWheel,
    IClock clock)
{
    public async Task<PeriodReportSnapshot> BuildAsync(
        ReportPeriod period,
        string language,
        CancellationToken ct = default)
    {
        var fa = language.StartsWith("fa", StringComparison.OrdinalIgnoreCase);
        var end = clock.LocalToday;
        var start = period switch
        {
            ReportPeriod.Daily => end,
            ReportPeriod.Weekly => end.AddDays(-6),
            _ => end.AddDays(-29)
        };
        var fromUtc = clock.ToUtcStartOfDay(start);
        var toUtc = clock.ToUtcStartOfDay(end.AddDays(1));

        var allTasks = await tasks.GetAllAsync(true, ct);
        var completed = allTasks.Count(x =>
            !x.IsDeleted &&
            x.CompletedAtUtc.HasValue &&
            x.CompletedAtUtc.Value >= fromUtc &&
            x.CompletedAtUtc.Value < toUtc);
        var overdue = allTasks.Count(x =>
            !x.IsDeleted &&
            x.Status is not WorkItemStatus.Completed and not WorkItemStatus.Canceled &&
            x.DueDateUtc.HasValue &&
            x.DueDateUtc.Value < toUtc);

        var habitItems = await habits.GetAllAsync(true, ct);
        var resolved = new List<ActivityResolution>();
        foreach (var habit in habitItems)
        {
            var values = await habits.GetResolutionsAsync(habit.Id, start, end, ct);
            resolved.AddRange(values
                .Where(x => x.Resolution != ActivityResolution.Unknown)
                .Select(x => x.Resolution));
        }
        decimal? habitSuccess = resolved.Count == 0
            ? null
            : Math.Round(resolved.Count(x => x == ActivityResolution.Completed) * 100m / resolved.Count, 1);

        var goalItems = await goals.GetAllAsync(ct);
        var goalParts = new List<string>();
        foreach (var goal in goalItems.Where(x => !x.IsDeleted && x.Status != GoalStatus.Paused))
        {
            var linked = allTasks.Where(x => x.GoalId == goal.Id && !x.IsDeleted && x.Status != WorkItemStatus.Canceled).ToArray();
            var progress = goal.Status == GoalStatus.Completed
                ? 100m
                : linked.Length == 0
                    ? 0m
                    : Math.Round(linked.Count(x => x.Status == WorkItemStatus.Completed) * 100m / linked.Length, 1);
            goalParts.Add($"{goal.Title}: {progress:0.#}%");
        }
        var goalSummary = goalParts.Count == 0
            ? (fa ? "هدف فعالی برای این بازه ثبت نشده است." : "No active goal is recorded for this period.")
            : string.Join(" • ", goalParts.Take(5));

        var checkInRange = await checkIns.GetRangeAsync(start, end, ct);
        var latestWheel = await lifeWheel.GetLatestAsync(ct);
        var attention = latestWheel
            .OrderByDescending(x => x.IsFocus)
            .ThenByDescending(x => Math.Max(0, x.Target - x.Satisfaction) * Math.Max(1, x.Importance))
            .FirstOrDefault();
        var openTasks = allTasks.Where(x => !x.IsDeleted && x.Status is not WorkItemStatus.Completed and not WorkItemStatus.Canceled).ToArray();
        var suggestions = BuildSuggestions(
            period,
            fa,
            openTasks.Length,
            habitItems.Count,
            resolved.Count,
            checkInRange.Any(x => x.MorningEnergy == DailyEnergyLevel.Low),
            attention?.Domain);

        var observation = period switch
        {
            ReportPeriod.Daily => fa
                ? $"امروز {completed} کار تکمیل شد، {resolved.Count} وضعیت عادت ثبت شد و {overdue} کار عقب‌افتاده باقی مانده است."
                : $"Today you completed {completed} tasks, recorded {resolved.Count} habit outcomes, and have {overdue} overdue tasks.",
            ReportPeriod.Weekly => fa
                ? $"در هفت روز اخیر {completed} کار تکمیل و {resolved.Count} نتیجه عادت ثبت شده است."
                : $"In the last seven days, {completed} tasks were completed and {resolved.Count} habit outcomes were recorded.",
            _ => fa
                ? $"در سی روز اخیر {completed} کار تکمیل و {resolved.Count} نتیجه عادت ثبت شده است."
                : $"In the last thirty days, {completed} tasks were completed and {resolved.Count} habit outcomes were recorded."
        };

        return new PeriodReportSnapshot(
            period,
            start,
            end,
            completed,
            overdue,
            resolved.Count,
            habitSuccess,
            goalSummary,
            suggestions,
            observation);
    }

    private static IReadOnlyList<string> BuildSuggestions(
        ReportPeriod period,
        bool fa,
        int openTaskCount,
        int habitCount,
        int resolvedHabitCount,
        bool lowEnergy,
        LifeArea? attentionArea)
    {
        var suggestions = new List<string>();
        if (period == ReportPeriod.Daily)
        {
            if (lowEnergy)
            {
                suggestions.Add(fa
                    ? "امروز انرژی پایین ثبت شده؛ برنامه باقی‌مانده را سبک‌تر کن و یک بازه بازیابی در نظر بگیر."
                    : "Low energy was recorded today; lighten the remaining plan and include a recovery window.");
            }
            if (openTaskCount > 0)
            {
                suggestions.Add(fa
                    ? "قبل از افزودن کار تازه، یک کار باز مهم را کامل کن."
                    : "Complete one important open task before adding more work.");
            }
            if (habitCount > 0 && resolvedHabitCount == 0)
            {
                suggestions.Add(fa
                    ? "وضعیت حداقل یک عادت را امروز ثبت کن؛ نامشخص به معنی شکست نیست."
                    : "Record at least one habit outcome today; Unknown is not treated as failure.");
            }
            if (attentionArea.HasValue)
            {
                suggestions.Add(fa
                    ? "برای حوزه نیازمند توجه در چرخ زندگی، فقط یک اقدام کوچک و قابل‌انجام انتخاب کن."
                    : "Choose one small feasible action for the Life Wheel area that needs attention.");
            }
            if (suggestions.Count == 0)
            {
                suggestions.Add(fa
                    ? "امروز یک نتیجه واقعی ثبت کن تا پیشنهاد فردا بر پایه شواهد باشد."
                    : "Record one real outcome today so tomorrow's suggestion can use evidence.");
            }
        }

        return suggestions.Take(3).ToArray();
    }
}
