using LifeOS.Application.Abstractions;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Services;

public sealed record LifeWheelSummary(
    IReadOnlyList<LifeWheelAssessment> Assessments,
    decimal OverallLevel,
    decimal BalanceScore,
    LifeWheelDomain? AttentionDomain,
    DateOnly? AssessmentDate);

public sealed class UserProfileService(IUserProfileRepository profiles, IClock clock)
{
    public Task<LocalUserProfile?> GetAsync(CancellationToken ct = default) => profiles.GetAsync(ct);

    public async Task<LocalUserProfile> SaveAsync(
        string displayName,
        LocalAccountType accountType,
        bool onboardingCompleted,
        CancellationToken ct = default)
    {
        var profile = await profiles.GetAsync(ct);
        if (profile is null)
        {
            profile = new LocalUserProfile(displayName, accountType, onboardingCompleted, clock.UtcNow);
        }
        else
        {
            profile.Update(displayName, accountType, onboardingCompleted, clock.UtcNow);
        }
        await profiles.UpsertAsync(profile, ct);
        return profile;
    }
}

public sealed class LifeWheelService(ILifeWheelRepository wheel, IClock clock)
{
    public async Task<LifeWheelSummary> GetLatestAsync(CancellationToken ct = default)
    {
        var assessments = await wheel.GetLatestAsync(ct);
        return BuildSummary(assessments);
    }

    public Task<IReadOnlyList<LifeWheelAssessment>> GetHistoryAsync(int assessmentCount, CancellationToken ct = default) =>
        wheel.GetHistoryAsync(assessmentCount, ct);

    public async Task<LifeWheelSummary> SaveAsync(
        IReadOnlyList<(LifeWheelDomain Domain, int Satisfaction, int Importance, int Target, bool IsFocus)> values,
        CancellationToken ct = default)
    {
        var date = clock.LocalToday;
        var assessments = values
            .GroupBy(x => x.Domain)
            .Select(x => x.First())
            .Select(x => new LifeWheelAssessment(
                date,
                x.Domain,
                x.Satisfaction,
                x.Importance,
                x.Target,
                x.IsFocus,
                clock.UtcNow))
            .OrderBy(x => x.Domain)
            .ToArray();
        await wheel.ReplaceAsync(date, assessments, ct);
        return BuildSummary(assessments);
    }

    public static IReadOnlyList<(LifeWheelDomain Domain, int Satisfaction, int Importance, int Target, bool IsFocus)> Defaults() =>
        Enum.GetValues<LifeWheelDomain>()
            .Select(x => (x, 5, 5, 7, false))
            .ToArray();

    public static LifeWheelSummary BuildSummary(IReadOnlyList<LifeWheelAssessment> assessments)
    {
        if (assessments.Count == 0)
        {
            return new LifeWheelSummary(Array.Empty<LifeWheelAssessment>(), 0m, 0m, null, null);
        }

        var weightedDenominator = assessments.Sum(x => Math.Max(1, x.Importance));
        var overall = weightedDenominator == 0
            ? 0m
            : assessments.Sum(x => x.Satisfaction * Math.Max(1, x.Importance)) * 10m / weightedDenominator;
        var mean = assessments.Average(x => x.Satisfaction);
        var variance = assessments.Average(x => Math.Pow(x.Satisfaction - mean, 2));
        var standardDeviation = (decimal)Math.Sqrt(variance);
        var balance = Math.Clamp(100m - standardDeviation * 16m, 0m, 100m);
        var attention = assessments
            .OrderByDescending(x => x.IsFocus)
            .ThenByDescending(x => Math.Max(0, x.Target - x.Satisfaction) * Math.Max(1, x.Importance))
            .FirstOrDefault();

        return new LifeWheelSummary(
            assessments.OrderBy(x => x.Domain).ToArray(),
            Math.Round(overall, 1),
            Math.Round(balance, 1),
            attention?.Domain,
            assessments.Max(x => x.AssessmentDate));
    }
}

public sealed class PerformanceScoreService(
    ITaskRepository tasks,
    IGoalRepository goals,
    IHabitRepository habits,
    IDailyPlanRepository plans,
    IDailyCheckInRepository checkIns,
    IPerformanceSnapshotRepository snapshots,
    IClock clock)
{
    private const int EvaluationDays = 28;

    public async Task<PerformanceSnapshot> CalculateAsync(CancellationToken ct = default)
    {
        var end = clock.LocalToday;
        var start = end.AddDays(-(EvaluationDays - 1));
        var fromUtc = clock.ToUtcStartOfDay(start);
        var toUtc = clock.ToUtcStartOfDay(end.AddDays(1));
        var allTasks = await tasks.GetAllAsync(true, ct);
        var periodTasks = allTasks.Where(x =>
            !x.IsDeleted &&
            ((x.CreatedAtUtc >= fromUtc && x.CreatedAtUtc < toUtc) ||
             (x.CompletedAtUtc.HasValue && x.CompletedAtUtc.Value >= fromUtc && x.CompletedAtUtc.Value < toUtc) ||
             (x.DueDateUtc.HasValue && x.DueDateUtc.Value >= fromUtc && x.DueDateUtc.Value < toUtc)))
            .ToArray();

        var completedTasks = periodTasks.Where(x => x.Status == WorkItemStatus.Completed).ToArray();
        var completionRate = periodTasks.Length == 0 ? 0m : completedTasks.Length * 100m / periodTasks.Length;
        var dueTasks = periodTasks.Where(x => x.DueDateUtc.HasValue && x.DueDateUtc.Value < toUtc).ToArray();
        var onTimeCount = dueTasks.Count(x => x.CompletedAtUtc.HasValue && x.CompletedAtUtc.Value <= x.DueDateUtc!.Value);
        var onTimeRate = dueTasks.Length == 0 ? completionRate : onTimeCount * 100m / dueTasks.Length;
        var taskReliability = Math.Round(
            Math.Min(1m, completionRate / 85m) * 60m +
            Math.Min(1m, onTimeRate / 80m) * 40m,
            1);

        var habitList = await habits.GetAllAsync(true, ct);
        var habitActivities = new List<HabitActivity>();
        foreach (var habit in habitList)
        {
            habitActivities.AddRange(await habits.GetResolutionsAsync(habit.Id, start, end, ct));
        }
        var resolvedActivities = habitActivities.Where(x => x.Resolution != ActivityResolution.Unknown).ToArray();
        var habitRate = resolvedActivities.Length == 0
            ? 0m
            : resolvedActivities.Count(x => x.Resolution == ActivityResolution.Completed) * 100m / resolvedActivities.Length;
        var habitConsistency = Math.Round(Math.Min(1m, habitRate / 80m) * 100m, 1);

        var goalList = await goals.GetAllAsync(ct);
        var goalScores = new List<decimal>();
        foreach (var goal in goalList.Where(x => !x.IsDeleted && x.Status != GoalStatus.Paused))
        {
            if (goal.Status == GoalStatus.Completed)
            {
                goalScores.Add(100m);
                continue;
            }

            var linked = allTasks.Where(x => x.GoalId == goal.Id && !x.IsDeleted).ToArray();
            var actualProgress = linked.Length == 0
                ? 0m
                : linked.Count(x => x.Status == WorkItemStatus.Completed) * 100m / linked.Length;

            if (goal.TargetDateUtc.HasValue && goal.TargetDateUtc.Value > goal.CreatedAtUtc)
            {
                var totalDays = Math.Max(1d, (goal.TargetDateUtc.Value - goal.CreatedAtUtc).TotalDays);
                var elapsedDays = Math.Clamp((clock.UtcNow - goal.CreatedAtUtc).TotalDays, 0d, totalDays);
                var expectedProgress = Math.Max(10m, (decimal)(elapsedDays / totalDays * 100d));
                goalScores.Add(Math.Min(100m, actualProgress / expectedProgress * 100m));
            }
            else
            {
                var recentCompleted = linked.Count(x => x.CompletedAtUtc.HasValue && x.CompletedAtUtc.Value >= fromUtc && x.CompletedAtUtc.Value < toUtc);
                goalScores.Add(Math.Min(100m, recentCompleted / 2m * 100m));
            }
        }
        var goalMomentum = goalScores.Count == 0 ? 0m : Math.Round(goalScores.Average(), 1);

        var planRange = await plans.GetRangeAsync(start, end, ct);
        var planItems = planRange.SelectMany(x => x.Items).ToArray();
        var planCompletionRate = planItems.Length == 0
            ? 0m
            : planItems.Count(x => x.IsCompleted) * 100m / planItems.Length;
        var planningRealism = Math.Round(Math.Min(1m, planCompletionRate / 80m) * 100m, 1);

        var checkInRange = await checkIns.GetRangeAsync(start, end, ct);
        var reflectiveDays = checkInRange.Count(x => x.HasEveningCheckIn);
        var reflectionRecovery = Math.Round(Math.Min(1m, reflectiveDays / 12m) * 100m, 1);

        var activeDates = new HashSet<DateOnly>();
        foreach (var task in completedTasks.Where(x => x.CompletedAtUtc.HasValue))
        {
            activeDates.Add(DateOnly.FromDateTime(clock.ToLocal(task.CompletedAtUtc!.Value).DateTime));
        }
        foreach (var activity in resolvedActivities)
        {
            activeDates.Add(activity.ActivityDate);
        }
        foreach (var plan in planRange)
        {
            activeDates.Add(plan.Plan.PlanDate);
        }
        foreach (var checkIn in checkInRange.Where(x => x.HasMorningCheckIn || x.HasEveningCheckIn))
        {
            activeDates.Add(checkIn.Date);
        }

        var evidenceCount = periodTasks.Length + resolvedActivities.Length + planItems.Length + checkInRange.Count;
        var activeDays = activeDates.Count;
        var categoryCount = new[]
        {
            periodTasks.Length > 0,
            resolvedActivities.Length > 0,
            goalScores.Count > 0,
            planItems.Length > 0,
            checkInRange.Count > 0
        }.Count(x => x);
        var confidence = (evidenceCount < 10 && activeDays < 5) || categoryCount < 2
            ? ScoreConfidence.Insufficient
            : (evidenceCount < 20 && activeDays < 10) || categoryCount < 3
                ? ScoreConfidence.Low
                : (evidenceCount < 50 && activeDays < 20) || categoryCount < 4
                    ? ScoreConfidence.Medium
                    : ScoreConfidence.High;

        var snapshot = new PerformanceSnapshot(
            end,
            taskReliability,
            habitConsistency,
            goalMomentum,
            planningRealism,
            reflectionRecovery,
            evidenceCount,
            activeDays,
            confidence,
            clock.UtcNow);
        await snapshots.UpsertAsync(snapshot, ct);
        return snapshot;
    }
}
