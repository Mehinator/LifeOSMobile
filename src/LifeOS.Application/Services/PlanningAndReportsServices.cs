using LifeOS.Application.Abstractions;
using LifeOS.Application.Models;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Services;

public sealed class DailyPlannerService(
    ITaskRepository tasks,
    IGoalRepository goals,
    IHabitRepository habits,
    IDailyPlanRepository plans,
    IDailyPlanAdvisor advisor,
    IClock clock,
    IPlanningSettings planningSettings,
    ICoachRepository coaches)
{
    public async Task<(DailyPlan Plan, IReadOnlyList<DailyPlanItem> Items)> GenerateAsync(
        string language,
        CancellationToken ct = default)
    {
        var today = clock.LocalToday;
        var taskItems = await tasks.GetAllAsync(false, ct);
        var goalItems = await goals.GetAllAsync(ct);
        var allTasks = await tasks.GetAllAsync(true, ct);
        var goalImportance = goalItems.ToDictionary(x => x.Id, x => x.Importance);
        var goalAreas = goalItems.ToDictionary(x => x.Id, x => x.LifeArea);

        var candidates = taskItems
            .Where(x => x.Status is not WorkItemStatus.Completed and not WorkItemStatus.Canceled)
            .Select(x => new PlanningTask(
                x.Id,
                x.Title,
                x.Priority,
                x.DueDateUtc,
                x.GoalId.HasValue && goalImportance.TryGetValue(x.GoalId.Value, out var importance) ? importance : 0,
                x.LifeArea ?? (x.GoalId.HasValue && goalAreas.TryGetValue(x.GoalId.Value, out var goalArea) ? goalArea : null),
                CalculateLocalScore(x, goalImportance, clock.UtcNow),
                x.EstimatedMinutes,
                x.MinimumSessionMinutes,
                x.CanBeSplit,
                x.PreferredTimeOfDay,
                x.RequiredEnergy))
            .OrderByDescending(x => x.LocalScore)
            .Take(20)
            .ToArray();

        var planningGoals = goalItems
            .Where(x => x.Status == GoalStatus.Active)
            .Select(goal =>
            {
                var linked = allTasks.Where(x => x.GoalId == goal.Id && !x.IsDeleted && x.Status != WorkItemStatus.Canceled).ToArray();
                var progress = linked.Length == 0
                    ? 0m
                    : Math.Round(linked.Count(x => x.Status == WorkItemStatus.Completed) * 100m / linked.Length, 1);
                return new PlanningGoal(goal.Id, goal.Title, goal.Importance, goal.LifeArea, progress);
            })
            .OrderByDescending(x => x.Importance)
            .Take(10)
            .ToArray();

        var habitItems = await habits.GetAllAsync(true, ct);
        var planningHabits = new List<PlanningHabit>();
        foreach (var habit in habitItems)
        {
            var history = await habits.GetResolutionsAsync(habit.Id, today.AddDays(-60), today, ct);
            var resolutions = history.ToDictionary(x => x.ActivityDate, x => x.Resolution);
            planningHabits.Add(new PlanningHabit(
                habit.Id,
                habit.Title,
                habit.LifeArea,
                HabitService.CalculateResolvedStreak(resolutions, today, habit.StartDate),
                resolutions.TryGetValue(today, out var todayResolution) &&
                todayResolution == ActivityResolution.Completed));
        }

        var hasCapacityLimit = planningSettings.UseDailyCapacityLimit;
        var availableMinutes = hasCapacityLimit
            ? Math.Clamp(planningSettings.DailyAvailableMinutes, 15, 720)
            : 0;
        var context = new PlanningContext(today, hasCapacityLimit, availableMinutes, candidates, planningGoals, planningHabits);
        var advice = await advisor.AdviseAsync(context, language, ct);
        var capacitySafeItems = EnforceCapacity(advice.Items, context, language).ToList();
        await AppendCoachMissionsAsync(capacitySafeItems, planningHabits, hasCapacityLimit, availableMinutes, language, ct);
        var usedMinutes = capacitySafeItems.Sum(x => x.PlannedMinutes);
        var summary = BuildSummary(advice.Summary, usedMinutes, hasCapacityLimit, availableMinutes, language);

        var source = advice.IsAiGenerated ? PlanGenerationSource.ArtificialIntelligence : PlanGenerationSource.Local;
        var plan = new DailyPlan(today, summary, source, clock.UtcNow, advice.Provider);
        var items = capacitySafeItems
            .OrderBy(x => x.Rank)
            .Select(x => new DailyPlanItem(
                plan.Id,
                x.Type,
                x.SourceId,
                x.Title,
                x.Rank,
                x.Reason,
                clock.UtcNow,
                x.PlannedMinutes))
            .ToArray();
        await plans.ReplaceAsync(plan, items, ct);
        return (plan, items);
    }

    public static int CalculateLocalScore(
        TaskItem item,
        IReadOnlyDictionary<Guid, int> goalImportance,
        DateTimeOffset now)
    {
        var priority = ((int)item.Priority + 1) * 20;
        var goal = item.GoalId.HasValue && goalImportance.TryGetValue(item.GoalId.Value, out var importance)
            ? importance * 5
            : 0;
        var due = 0;
        if (item.DueDateUtc.HasValue)
        {
            var days = (item.DueDateUtc.Value.Date - now.Date).TotalDays;
            due = days < 0 ? 40 : days <= 1 ? 32 : days <= 3 ? 22 : days <= 7 ? 12 : 4;
        }

        var inactiveDays = Math.Clamp((int)(now - item.UpdatedAtUtc).TotalDays, 0, 5);
        return priority + goal + due + inactiveDays;
    }

    private static IReadOnlyList<PlanningItem> EnforceCapacity(
        IReadOnlyList<PlanningItem> proposed,
        PlanningContext context,
        string language)
    {
        var fa = language.StartsWith("fa", StringComparison.OrdinalIgnoreCase);
        var tasksById = context.Tasks.ToDictionary(x => x.Id);
        var goalsById = context.Goals.ToDictionary(x => x.Id);
        var habitsById = context.Habits.ToDictionary(x => x.Id);
        var result = new List<PlanningItem>();
        var seen = new HashSet<Guid>();
        var remaining = context.HasCapacityLimit ? context.AvailableMinutes : int.MaxValue;

        foreach (var item in proposed.OrderBy(x => x.Rank))
        {
            if (remaining <= 0 || item.SourceId == Guid.Empty || !seen.Add(item.SourceId))
            {
                continue;
            }

            if (tasksById.TryGetValue(item.SourceId, out var task))
            {
                var desired = item.PlannedMinutes > 0 ? item.PlannedMinutes : task.EstimatedMinutes;
                var planned = Math.Min(desired, task.EstimatedMinutes);
                if (planned > remaining)
                {
                    if (!task.CanBeSplit || remaining < task.MinimumSessionMinutes)
                    {
                        continue;
                    }
                    planned = remaining;
                }

                planned = Math.Max(task.MinimumSessionMinutes, planned);
                if (planned > remaining)
                {
                    continue;
                }

                result.Add(item with
                {
                    Rank = result.Count + 1,
                    Title = task.Title,
                    PlannedMinutes = planned
                });
                remaining -= planned;
                continue;
            }

            if (goalsById.TryGetValue(item.SourceId, out var goal))
            {
                var planned = Math.Min(item.PlannedMinutes > 0 ? item.PlannedMinutes : 20, remaining);
                if (planned < 10)
                {
                    continue;
                }
                result.Add(new PlanningItem(
                    goal.Id,
                    PlanItemType.GoalStep,
                    goal.Title,
                    result.Count + 1,
                    string.IsNullOrWhiteSpace(item.Reason)
                        ? (fa ? "یک گام کوچک برای جلو بردن هدف فعال" : "A small next step for an active goal")
                        : item.Reason,
                    planned));
                remaining -= planned;
                continue;
            }

            if (habitsById.TryGetValue(item.SourceId, out var habit) && !habit.CompletedToday)
            {
                var planned = Math.Min(item.PlannedMinutes > 0 ? item.PlannedMinutes : 10, remaining);
                if (planned < 5)
                {
                    continue;
                }
                result.Add(new PlanningItem(
                    habit.Id,
                    PlanItemType.SuggestedHabit,
                    habit.Title,
                    result.Count + 1,
                    string.IsNullOrWhiteSpace(item.Reason)
                        ? (fa ? "برای حفظ پیوستگی عادت" : "To protect habit consistency")
                        : item.Reason,
                    planned));
                remaining -= planned;
            }
        }

        if (result.Count == 0 && context.Goals.Count > 0 && (!context.HasCapacityLimit || context.AvailableMinutes >= 10))
        {
            var goal = context.Goals.OrderByDescending(x => x.Importance).First();
            var planned = context.HasCapacityLimit ? Math.Min(20, context.AvailableMinutes) : 20;
            result.Add(new PlanningItem(
                goal.Id,
                PlanItemType.GoalStep,
                goal.Title,
                1,
                fa
                    ? "برای این هدف هنوز کار مشخصی ثبت نشده؛ امروز یک گام کوچک تعریف کن."
                    : "No concrete task exists for this goal yet; define one small next step today.",
                planned));
        }

        return result;
    }


    private async Task AppendCoachMissionsAsync(
        IList<PlanningItem> items,
        IReadOnlyList<PlanningHabit> habits,
        bool hasCapacityLimit,
        int availableMinutes,
        string language,
        CancellationToken ct)
    {
        var remaining = hasCapacityLimit ? availableMinutes - items.Sum(x => x.PlannedMinutes) : int.MaxValue;
        if (remaining <= 0)
        {
            return;
        }

        var fa = language.StartsWith("fa", StringComparison.OrdinalIgnoreCase);
        var habitById = habits.ToDictionary(x => x.Id);
        var programs = await coaches.GetProgramsAsync(ct);
        foreach (var program in programs.Where(x => x.Status == CoachProgramStatus.Active))
        {
            if (remaining <= 0 || !habitById.TryGetValue(program.HabitId, out var habit) || habit.CompletedToday)
            {
                continue;
            }

            var mission = await coaches.GetMissionAsync(program.Id, clock.LocalToday, ct);
            if (mission is null)
            {
                mission = new CoachMission(
                    program.Id,
                    clock.LocalToday,
                    habit.Title,
                    program.MinimumVersion,
                    program.DailyMinuteBudget,
                    clock.UtcNow);
                await coaches.UpsertMissionAsync(mission, ct);
            }

            if (mission.Status != CoachMissionStatus.Pending)
            {
                continue;
            }

            // A coached habit should appear once. Replace a generic habit suggestion with the coach mission.
            var genericHabitItem = items.FirstOrDefault(x =>
                x.Type == PlanItemType.SuggestedHabit && x.SourceId == habit.Id);
            if (genericHabitItem is not null)
            {
                items.Remove(genericHabitItem);
                remaining += genericHabitItem.PlannedMinutes;
                for (var index = 0; index < items.Count; index++)
                {
                    items[index] = items[index] with { Rank = index + 1 };
                }
            }

            var planned = Math.Min(mission.EstimatedMinutes, remaining);
            if (planned < 1)
            {
                continue;
            }

            items.Add(new PlanningItem(
                mission.Id,
                PlanItemType.CoachMission,
                mission.Title,
                items.Count + 1,
                hasCapacityLimit
                    ? (fa ? "مأموریت امروز مربی عادت، متناسب با ظرفیت باقی‌مانده" : "Today's habit-coach mission, fitted to remaining capacity")
                    : (fa ? "مأموریت امروز مربی عادت" : "Today's habit-coach mission"),
                planned));
            remaining -= planned;
        }
    }

    private static string BuildSummary(
        string original,
        int usedMinutes,
        bool hasCapacityLimit,
        int availableMinutes,
        string language)
    {
        if (!hasCapacityLimit)
        {
            return string.IsNullOrWhiteSpace(original)
                ? (language.StartsWith("fa", StringComparison.OrdinalIgnoreCase)
                    ? "برنامه امروز بدون سقف زمانی ثابت ساخته شد."
                    : "Today's plan was created without a fixed time cap.")
                : original.Trim();
        }

        var capacity = language.StartsWith("fa", StringComparison.OrdinalIgnoreCase)
            ? $"زمان برنامه‌ریزی‌شده: {usedMinutes} از {availableMinutes} دقیقه."
            : $"Planned time: {usedMinutes} of {availableMinutes} minutes.";
        return string.IsNullOrWhiteSpace(original) ? capacity : $"{original.Trim()} {capacity}";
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
            x.Status is not WorkItemStatus.Completed and not WorkItemStatus.Canceled && x.DueDateUtc.HasValue &&
            x.DueDateUtc.Value < clock.UtcNow);

        var allTasks = await tasks.GetAllAsync(true, ct);
        var goalMetrics = (await goals.GetAllAsync(ct)).Select(goal =>
        {
            var linked = allTasks.Where(x => x.GoalId == goal.Id && !x.IsDeleted && x.Status != WorkItemStatus.Canceled).ToArray();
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
        var consistencyWithEvidence = new List<decimal>();
        var missedHabitActivities = 0;
        foreach (var habit in habitList)
        {
            var activities = await habits.GetResolutionsAsync(habit.Id, start, end, ct);
            var resolutions = activities.ToDictionary(x => x.ActivityDate, x => x.Resolution);
            var resolved = resolutions.Values.Count(x => x != ActivityResolution.Unknown);
            var completedHabitDays = resolutions.Values.Count(x => x == ActivityResolution.Completed);
            var skipped = resolutions.Values.Count(x => x == ActivityResolution.Skipped);
            var habitConsistencyPercent = resolved == 0
                ? 0m
                : Math.Round(completedHabitDays * 100m / resolved, 1);
            missedHabitActivities += skipped;
            if (resolved > 0)
            {
                consistencyWithEvidence.Add(habitConsistencyPercent);
            }
            habitMetrics.Add(new ReviewHabit(
                habit.Id,
                habit.Title,
                habitConsistencyPercent,
                HabitService.CalculateResolvedStreak(resolutions, end, habit.StartDate)));
        }

        var overallHabitConsistency = consistencyWithEvidence.Count == 0
            ? 0m
            : Math.Round(consistencyWithEvidence.Average(), 1);
        var missedActivities = overdueTasks + missedHabitActivities;
        var goalProgressSummary = BuildGoalProgressSummary(goalMetrics, language);
        var context = new ReviewContext(start, end, completed, missedActivities, goalMetrics, habitMetrics);
        var advice = await advisor.AdviseAsync(context, language, ct);
        var review = new WeeklyReview(start, end, completed, missedActivities, overallHabitConsistency,
            goalProgressSummary, advice.Observations, advice.Recommendations,
            advice.IsAiGenerated ? PlanGenerationSource.ArtificialIntelligence : PlanGenerationSource.Local,
            clock.UtcNow,
            providerName: advice.Provider);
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
        var habitActivities = new Dictionary<Guid, IReadOnlyList<HabitActivity>>();
        foreach (var habit in allHabits)
        {
            habitActivities[habit.Id] = await habits.GetResolutionsAsync(
                habit.Id,
                fromDate,
                clock.LocalToday,
                ct);
        }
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
                var resolvedActivities = areaHabits
                    .SelectMany(habit => habitActivities.TryGetValue(habit.Id, out var values)
                        ? values
                        : Array.Empty<HabitActivity>())
                    .Where(x => x.Resolution != ActivityResolution.Unknown)
                    .ToArray();
                if (resolvedActivities.Length > 0)
                {
                    var completedHabitDays = resolvedActivities.Count(x =>
                        x.Resolution == ActivityResolution.Completed);
                    var habitRate = completedHabitDays * 100m / resolvedActivities.Length;
                    weightedTotal += Math.Clamp(habitRate, 0m, 100m) * .25m;
                    availableWeight += .25m;
                }
            }

            return availableWeight == 0m ? null : Math.Round(weightedTotal / availableWeight, 1);
        }

        var snapshot = new LifeBalanceSnapshot(
            clock.LocalToday,
            Score(LifeArea.Business),
            Score(LifeArea.Financial),
            Score(LifeArea.Health),
            Score(LifeArea.FamilyFriends),
            Score(LifeArea.LoveRomance),
            Score(LifeArea.PersonalDevelopmentSpirituality),
            Score(LifeArea.RecreationEntertainment),
            Score(LifeArea.LivingEnvironment),
            clock.UtcNow);
        await snapshots.UpsertAsync(snapshot, ct);
        return snapshot;
    }
}
