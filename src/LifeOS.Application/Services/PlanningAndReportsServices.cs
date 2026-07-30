using LifeOS.Application.Abstractions;
using LifeOS.Application.Models;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Services;

public sealed class DailyPlannerService(ITaskRepository tasks, IGoalRepository goals, IHabitRepository habits,
    IDailyPlanRepository plans, IDailyPlanAdvisor advisor, IClock clock)
{
    public async Task<(DailyPlan Plan, IReadOnlyList<DailyPlanItem> Items)> GenerateAsync(string language, CancellationToken ct = default)
    {
        var today = clock.LocalToday;
        var taskItems = await tasks.GetAllAsync(false, ct);
        var goalItems = await goals.GetAllAsync(ct);
        var goalImportance = goalItems.ToDictionary(x => x.Id, x => x.Importance);
        var goalAreas = goalItems.ToDictionary(x => x.Id, x => x.LifeArea);
        var candidates = taskItems.Where(x => x.Status != WorkItemStatus.Completed)
            .Select(x => new PlanningTask(x.Id, x.Title, x.Priority, x.DueDateUtc,
                x.GoalId.HasValue && goalImportance.TryGetValue(x.GoalId.Value, out var importance) ? importance : 0,
                x.LifeArea ?? (x.GoalId.HasValue && goalAreas.TryGetValue(x.GoalId.Value, out var goalArea) ? goalArea : null),
                CalculateLocalScore(x, goalImportance, clock.UtcNow)))
            .OrderByDescending(x => x.LocalScore).Take(12).ToArray();

        var habitItems = await habits.GetAllAsync(true, ct);
        var planningHabits = new List<PlanningHabit>();
        foreach (var habit in habitItems)
        {
            var history = await habits.GetCompletionsAsync(habit.Id, today.AddDays(-60), today, ct);
            var dates = history.Select(x => x.CompletionDate).ToHashSet();
            planningHabits.Add(new PlanningHabit(habit.Id, habit.Title, habit.LifeArea,
                HabitService.CalculateStreak(dates, today), dates.Contains(today)));
        }

        var advice = await advisor.AdviseAsync(new PlanningContext(today, candidates, planningHabits), language, ct);
        var source = advice.IsAiGenerated ? PlanGenerationSource.ArtificialIntelligence : PlanGenerationSource.Local;
        var plan = new DailyPlan(today, advice.Summary, source, clock.UtcNow);
        var items = advice.Items.OrderBy(x => x.Rank).Select(x =>
            new DailyPlanItem(plan.Id, x.Type, x.SourceId, x.Title, x.Rank, x.Reason, clock.UtcNow)).ToArray();
        await plans.ReplaceAsync(plan, items, ct);
        return (plan, items);
    }

    public static int CalculateLocalScore(TaskItem item, IReadOnlyDictionary<Guid, int> goalImportance, DateTimeOffset now)
    {
        var priority = ((int)item.Priority + 1) * 20;
        var goal = item.GoalId.HasValue && goalImportance.TryGetValue(item.GoalId.Value, out var importance) ? importance * 5 : 0;
        var due = 0;
        if (item.DueDateUtc.HasValue)
        {
            var days = (item.DueDateUtc.Value.Date - now.Date).TotalDays;
            due = days < 0 ? 40 : days <= 1 ? 32 : days <= 3 ? 22 : days <= 7 ? 12 : 4;
        }
        var inactiveDays = Math.Clamp((int)(now - item.UpdatedAtUtc).TotalDays, 0, 5);
        return priority + goal + due + inactiveDays;
    }
}

public sealed class WeeklyReviewService(ITaskRepository tasks, IGoalRepository goals, IHabitRepository habits,
    IWeeklyReviewRepository reviews, IWeeklyReviewAdvisor advisor, IClock clock)
{
    public async Task<WeeklyReview?> GetLatestAsync(CancellationToken ct = default) =>
        (await reviews.GetRecentAsync(1, ct)).FirstOrDefault();

    public async Task<WeeklyReview> GenerateAsync(string language, CancellationToken ct = default)
    {
        var end = clock.LocalToday;
        var start = end.AddDays(-6);
        var fromUtc = clock.ToUtcStartOfDay(start);
        var toUtc = clock.ToUtcStartOfDay(end.AddDays(1));
        var periodTasks = await tasks.GetForPeriodAsync(fromUtc, toUtc, ct);
        var completed = periodTasks.Count(x => x.CompletedAtUtc.HasValue &&
            x.CompletedAtUtc.Value >= fromUtc && x.CompletedAtUtc.Value < toUtc);
        var overdueTasks = periodTasks.Count(x =>
            x.Status != WorkItemStatus.Completed && x.DueDateUtc.HasValue &&
            x.DueDateUtc.Value < clock.UtcNow);

        var allTasks = await tasks.GetAllAsync(true, ct);
        var goalMetrics = (await goals.GetAllAsync(ct)).Select(goal =>
        {
            var linked = allTasks.Where(x => x.GoalId == goal.Id && !x.IsDeleted).ToArray();
            var progress = goal.Status == GoalStatus.Completed
                ? 100m
                : linked.Length == 0
                    ? 0m
                    : Math.Round(linked.Count(x => x.Status == WorkItemStatus.Completed) * 100m / linked.Length, 1);
            // Phase 1 does not persist historical goal snapshots yet. Equal values prevent false deltas.
            return new ReviewGoal(goal.Id, goal.Title, progress, progress);
        }).ToArray();

        var habitList = await habits.GetAllAsync(true, ct);
        var habitMetrics = new List<ReviewHabit>();
        var missedHabitActivities = 0;
        foreach (var habit in habitList)
        {
            var completions = await habits.GetCompletionsAsync(habit.Id, start, end, ct);
            var dates = completions.Select(x => x.CompletionDate).ToHashSet();
            var firstTrackedDay = habit.StartDate > start ? habit.StartDate : start;
            var possibleDays = Math.Max(0, end.DayNumber - firstTrackedDay.DayNumber + 1);
            var completedDays = dates.Count(date => date >= firstTrackedDay && date <= end);
            var habitConsistencyPercent = possibleDays == 0
                ? 0m
                : Math.Round(completedDays * 100m / possibleDays, 1);
            missedHabitActivities += Math.Max(0, possibleDays - completedDays);
            habitMetrics.Add(new ReviewHabit(habit.Id, habit.Title, habitConsistencyPercent,
                HabitService.CalculateStreak(dates, end)));
        }

        var overallHabitConsistency = habitMetrics.Count == 0
            ? 0m
            : Math.Round(habitMetrics.Average(x => x.ConsistencyPercent), 1);
        var missedActivities = overdueTasks + missedHabitActivities;
        var goalProgressSummary = BuildGoalProgressSummary(goalMetrics, language);
        var context = new ReviewContext(start, end, completed, missedActivities, goalMetrics, habitMetrics);
        var advice = await advisor.AdviseAsync(context, language, ct);
        var review = new WeeklyReview(start, end, completed, missedActivities, overallHabitConsistency,
            goalProgressSummary, advice.Observations, advice.Recommendations,
            advice.IsAiGenerated ? PlanGenerationSource.ArtificialIntelligence : PlanGenerationSource.Local,
            clock.UtcNow);
        await reviews.UpsertAsync(review, ct);
        return review;
    }

    private static string BuildGoalProgressSummary(IReadOnlyList<ReviewGoal> goals, string language)
    {
        if (goals.Count == 0)
            return language.StartsWith("fa", StringComparison.OrdinalIgnoreCase)
                ? "در این هفته هدف فعالی ثبت نشده است."
                : "No active goal data is available for this week.";

        return string.Join(" • ", goals
            .OrderByDescending(x => x.ProgressPercent)
            .Take(5)
            .Select(x => $"{x.Title}: {x.ProgressPercent:0.#}%"));
    }
}

public sealed class LifeBalanceService(ITaskRepository tasks, IGoalRepository goals, IHabitRepository habits,
    ILifeBalanceRepository snapshots, IClock clock)
{
    public async Task<LifeBalanceSnapshot> CalculateAsync(CancellationToken ct = default)
    {
        var fromDate = clock.LocalToday.AddDays(-6);
        var fromUtc = clock.ToUtcStartOfDay(fromDate);
        var toUtc = clock.ToUtcStartOfDay(clock.LocalToday.AddDays(1));
        var allTasks = await tasks.GetAllAsync(true, ct);
        var allGoals = await goals.GetAllAsync(ct);
        var allHabits = await habits.GetAllAsync(true, ct);
        var allCompletions = await habits.GetAllCompletionsAsync(fromDate, clock.LocalToday, ct);
        var goalAreas = allGoals.ToDictionary(x => x.Id, x => x.LifeArea);

        LifeArea? EffectiveTaskArea(TaskItem task) =>
            task.LifeArea ?? (task.GoalId.HasValue && goalAreas.TryGetValue(task.GoalId.Value, out var goalArea)
                ? goalArea
                : null);

        decimal? Score(LifeArea area)
        {
            var periodTasks = allTasks.Where(x => EffectiveTaskArea(x) == area && !x.IsDeleted &&
                ((x.CreatedAtUtc >= fromUtc && x.CreatedAtUtc < toUtc) ||
                 (x.CompletedAtUtc.HasValue && x.CompletedAtUtc.Value >= fromUtc && x.CompletedAtUtc.Value < toUtc) ||
                 (x.DueDateUtc.HasValue && x.DueDateUtc.Value >= fromUtc && x.DueDateUtc.Value < toUtc))).ToArray();
            var areaGoals = allGoals.Where(x => x.LifeArea == area && !x.IsDeleted).ToArray();
            var areaHabits = allHabits.Where(x => x.LifeArea == area && !x.IsDeleted).ToArray();

            var weightedTotal = 0m;
            var availableWeight = 0m;

            if (periodTasks.Length > 0)
            {
                var taskRate = periodTasks.Count(x => x.Status == WorkItemStatus.Completed) * 100m / periodTasks.Length;
                weightedTotal += taskRate * .40m;
                availableWeight += .40m;
            }

            if (areaGoals.Length > 0)
            {
                var goalRate = areaGoals.Average(g =>
                {
                    if (g.Status == GoalStatus.Completed) return 100m;
                    var linked = allTasks.Where(x => x.GoalId == g.Id && !x.IsDeleted).ToArray();
                    return linked.Length == 0 ? 0m : linked.Count(x => x.Status == WorkItemStatus.Completed) * 100m / linked.Length;
                });
                weightedTotal += goalRate * .35m;
                availableWeight += .35m;
            }

            if (areaHabits.Length > 0)
            {
                var possibleHabitDays = areaHabits.Sum(habit =>
                {
                    var firstTrackedDay = habit.StartDate > fromDate ? habit.StartDate : fromDate;
                    return Math.Max(0, clock.LocalToday.DayNumber - firstTrackedDay.DayNumber + 1);
                });
                var habitIds = areaHabits.Select(x => x.Id).ToHashSet();
                var completedHabitDays = allCompletions.Count(x => habitIds.Contains(x.HabitId));
                var habitRate = possibleHabitDays == 0 ? 0m : completedHabitDays * 100m / possibleHabitDays;
                weightedTotal += Math.Clamp(habitRate, 0m, 100m) * .25m;
                availableWeight += .25m;
            }

            return availableWeight == 0m ? null : Math.Round(weightedTotal / availableWeight, 1);
        }

        var snapshot = new LifeBalanceSnapshot(clock.LocalToday, Score(LifeArea.Career), Score(LifeArea.Health),
            Score(LifeArea.Learning), Score(LifeArea.PersonalDevelopment), clock.UtcNow);
        await snapshots.UpsertAsync(snapshot, ct);
        return snapshot;
    }
}
