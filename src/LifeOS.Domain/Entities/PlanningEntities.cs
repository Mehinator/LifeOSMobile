using LifeOS.Domain.Common;
using LifeOS.Domain.Enums;

namespace LifeOS.Domain.Entities;

public sealed class DailyPlan : Entity
{
    private DailyPlan(Guid id) : base(id) { }
    public DailyPlan(DateOnly planDate, string summary, PlanGenerationSource source, DateTimeOffset now, string providerName = "", Guid? id = null) : base(id)
    {
        PlanDate = planDate;
        Summary = summary.Trim();
        GenerationSource = source;
        ProviderName = providerName?.Trim() ?? string.Empty;
        GeneratedAtUtc = now;
        SetAudit(now, now, null);
    }
    public DateOnly PlanDate { get; private set; }
    public DateTimeOffset GeneratedAtUtc { get; private set; }
    public PlanGenerationSource GenerationSource { get; private set; }
    public string ProviderName { get; private set; } = string.Empty;
    public string Summary { get; private set; } = string.Empty;
    public static DailyPlan Rehydrate(Guid id, DateOnly date, DateTimeOffset generatedAt, PlanGenerationSource source,
        string providerName, string summary, DateTimeOffset created, DateTimeOffset updated)
    {
        var x = new DailyPlan(id)
        {
            PlanDate = date,
            GeneratedAtUtc = generatedAt,
            GenerationSource = source,
            ProviderName = providerName ?? string.Empty,
            Summary = summary
        };
        x.SetAudit(created, updated, null);
        return x;
    }
}

public sealed class DailyPlanItem : Entity
{
    private DailyPlanItem(Guid id) : base(id) { }
    public DailyPlanItem(Guid dailyPlanId, PlanItemType itemType, Guid sourceEntityId, string title,
        int rank, string reason, DateTimeOffset now, int plannedMinutes = 0, Guid? id = null) : base(id)
    {
        DailyPlanId = dailyPlanId; ItemType = itemType; SourceEntityId = sourceEntityId;
        Title = title.Trim(); Rank = rank; Reason = reason.Trim(); PlannedMinutes = Math.Max(0, plannedMinutes);
        SetAudit(now, now, null);
    }
    public Guid DailyPlanId { get; private set; }
    public PlanItemType ItemType { get; private set; }
    public Guid SourceEntityId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public int Rank { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public int PlannedMinutes { get; private set; }
    public bool IsCompleted { get; private set; }
    public void SetCompleted(bool value, DateTimeOffset now) { IsCompleted = value; Touch(now); }
    public static DailyPlanItem Rehydrate(Guid id, Guid planId, PlanItemType type, Guid sourceId, string title,
        int rank, string reason, bool completed, int plannedMinutes, DateTimeOffset created, DateTimeOffset updated)
    {
        var x = new DailyPlanItem(id)
        {
            DailyPlanId = planId, ItemType = type, SourceEntityId = sourceId, Title = title, Rank = rank,
            Reason = reason, IsCompleted = completed, PlannedMinutes = Math.Max(0, plannedMinutes)
        };
        x.SetAudit(created, updated, null);
        return x;
    }
}

public sealed class WeeklyReview : Entity
{
    private WeeklyReview(Guid id) : base(id) { }

    public WeeklyReview(DateOnly start, DateOnly end, int completedTasks, int missedActivities,
        decimal habitConsistency, string goalProgressSummary, string observations, string recommendations,
        PlanGenerationSource source, DateTimeOffset now, Guid? id = null, string providerName = "") : base(id)
    {
        WeekStartDate = start;
        WeekEndDate = end;
        CompletedTaskCount = Math.Max(0, completedTasks);
        MissedActivityCount = Math.Max(0, missedActivities);
        HabitConsistency = Math.Clamp(habitConsistency, 0m, 100m);
        GoalProgressSummary = goalProgressSummary.Trim();
        Observations = observations.Trim();
        Recommendations = recommendations.Trim();
        GenerationSource = source;
        ProviderName = providerName?.Trim() ?? string.Empty;
        GeneratedAtUtc = now;
        SetAudit(now, now, null);
    }

    public DateOnly WeekStartDate { get; private set; }
    public DateOnly WeekEndDate { get; private set; }
    public int CompletedTaskCount { get; private set; }
    public int MissedActivityCount { get; private set; }
    public decimal HabitConsistency { get; private set; }
    public string GoalProgressSummary { get; private set; } = string.Empty;
    public string Observations { get; private set; } = string.Empty;
    public string Recommendations { get; private set; } = string.Empty;
    public PlanGenerationSource GenerationSource { get; private set; }
    public string ProviderName { get; private set; } = string.Empty;
    public DateTimeOffset GeneratedAtUtc { get; private set; }

    public static WeeklyReview Rehydrate(Guid id, DateOnly start, DateOnly end, int completed,
        int missedActivities, decimal consistency, string goalProgressSummary, string observations,
        string recommendations, PlanGenerationSource source, string providerName, DateTimeOffset generated,
        DateTimeOffset created, DateTimeOffset updated)
    {
        var review = new WeeklyReview(id)
        {
            WeekStartDate = start,
            WeekEndDate = end,
            CompletedTaskCount = completed,
            MissedActivityCount = missedActivities,
            HabitConsistency = consistency,
            GoalProgressSummary = goalProgressSummary,
            Observations = observations,
            Recommendations = recommendations,
            GenerationSource = source,
            ProviderName = providerName ?? string.Empty,
            GeneratedAtUtc = generated
        };
        review.SetAudit(created, updated, null);
        return review;
    }
}

public sealed class LifeBalanceSnapshot : Entity
{
    private LifeBalanceSnapshot(Guid id) : base(id) { }

    public LifeBalanceSnapshot(
        DateOnly date,
        decimal? business,
        decimal? financial,
        decimal? health,
        decimal? familyFriends,
        decimal? loveRomance,
        decimal? personalDevelopmentSpirituality,
        decimal? recreationEntertainment,
        decimal? livingEnvironment,
        DateTimeOffset now,
        Guid? id = null) : base(id)
    {
        SnapshotDate = date;
        BusinessScore = Normalize(business);
        FinancialScore = Normalize(financial);
        HealthScore = Normalize(health);
        FamilyFriendsScore = Normalize(familyFriends);
        LoveRomanceScore = Normalize(loveRomance);
        PersonalDevelopmentSpiritualityScore = Normalize(personalDevelopmentSpirituality);
        RecreationEntertainmentScore = Normalize(recreationEntertainment);
        LivingEnvironmentScore = Normalize(livingEnvironment);
        var scores = Scores().Where(x => x.HasValue).Select(x => x!.Value).ToArray();
        OverallScore = scores.Length == 0 ? null : Math.Round(scores.Average(), 1);
        SetAudit(now, now, null);
    }

    public DateOnly SnapshotDate { get; private set; }
    public decimal? BusinessScore { get; private set; }
    public decimal? FinancialScore { get; private set; }
    public decimal? HealthScore { get; private set; }
    public decimal? FamilyFriendsScore { get; private set; }
    public decimal? LoveRomanceScore { get; private set; }
    public decimal? PersonalDevelopmentSpiritualityScore { get; private set; }
    public decimal? RecreationEntertainmentScore { get; private set; }
    public decimal? LivingEnvironmentScore { get; private set; }
    public decimal? OverallScore { get; private set; }

    public decimal? GetScore(LifeArea area) => area switch
    {
        LifeArea.Business => BusinessScore,
        LifeArea.Financial => FinancialScore,
        LifeArea.Health => HealthScore,
        LifeArea.FamilyFriends => FamilyFriendsScore,
        LifeArea.LoveRomance => LoveRomanceScore,
        LifeArea.PersonalDevelopmentSpirituality => PersonalDevelopmentSpiritualityScore,
        LifeArea.RecreationEntertainment => RecreationEntertainmentScore,
        LifeArea.LivingEnvironment => LivingEnvironmentScore,
        _ => null
    };

    private IEnumerable<decimal?> Scores()
    {
        yield return BusinessScore;
        yield return FinancialScore;
        yield return HealthScore;
        yield return FamilyFriendsScore;
        yield return LoveRomanceScore;
        yield return PersonalDevelopmentSpiritualityScore;
        yield return RecreationEntertainmentScore;
        yield return LivingEnvironmentScore;
    }

    private static decimal? Normalize(decimal? score) => score.HasValue ? Math.Clamp(score.Value, 0m, 100m) : null;

    public static LifeBalanceSnapshot Rehydrate(
        Guid id,
        DateOnly date,
        decimal? business,
        decimal? financial,
        decimal? health,
        decimal? familyFriends,
        decimal? loveRomance,
        decimal? personalDevelopmentSpirituality,
        decimal? recreationEntertainment,
        decimal? livingEnvironment,
        decimal? overall,
        DateTimeOffset created,
        DateTimeOffset updated)
    {
        var snapshot = new LifeBalanceSnapshot(id)
        {
            SnapshotDate = date,
            BusinessScore = business,
            FinancialScore = financial,
            HealthScore = health,
            FamilyFriendsScore = familyFriends,
            LoveRomanceScore = loveRomance,
            PersonalDevelopmentSpiritualityScore = personalDevelopmentSpirituality,
            RecreationEntertainmentScore = recreationEntertainment,
            LivingEnvironmentScore = livingEnvironment,
            OverallScore = overall
        };
        snapshot.SetAudit(created, updated, null);
        return snapshot;
    }
}
