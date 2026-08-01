using LifeOS.Domain.Common;
using LifeOS.Domain.Enums;

namespace LifeOS.Domain.Entities;

public sealed class LocalUserProfile : Entity
{
    private LocalUserProfile(Guid id) : base(id) { }

    public LocalUserProfile(
        string displayName,
        LocalAccountType accountType,
        bool onboardingCompleted,
        DateTimeOffset now,
        Guid? id = null) : base(id)
    {
        Update(displayName, accountType, onboardingCompleted, now);
        SetAudit(now, now, null);
    }

    public string DisplayName { get; private set; } = string.Empty;
    public LocalAccountType AccountType { get; private set; }
    public bool OnboardingCompleted { get; private set; }

    public void Update(string displayName, LocalAccountType accountType, bool onboardingCompleted, DateTimeOffset now)
    {
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? "Zistara user" : displayName.Trim();
        AccountType = accountType;
        OnboardingCompleted = onboardingCompleted;
        Touch(now);
    }

    public static LocalUserProfile Rehydrate(
        Guid id,
        string displayName,
        LocalAccountType accountType,
        bool onboardingCompleted,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc)
    {
        var profile = new LocalUserProfile(id)
        {
            DisplayName = displayName,
            AccountType = accountType,
            OnboardingCompleted = onboardingCompleted
        };
        profile.SetAudit(createdAtUtc, updatedAtUtc, null);
        return profile;
    }
}

public sealed class LifeWheelAssessment : Entity
{
    private LifeWheelAssessment(Guid id) : base(id) { }

    public LifeWheelAssessment(
        DateOnly assessmentDate,
        LifeWheelDomain domain,
        int satisfaction,
        int importance,
        int target,
        bool isFocus,
        DateTimeOffset now,
        Guid? id = null) : base(id)
    {
        AssessmentDate = assessmentDate;
        Domain = domain;
        Satisfaction = Math.Clamp(satisfaction, 0, 10);
        Importance = Math.Clamp(importance, 0, 10);
        Target = Math.Clamp(Math.Max(target, Satisfaction), 0, 10);
        IsFocus = isFocus;
        SetAudit(now, now, null);
    }

    public DateOnly AssessmentDate { get; private set; }
    public LifeWheelDomain Domain { get; private set; }
    public int Satisfaction { get; private set; }
    public int Importance { get; private set; }
    public int Target { get; private set; }
    public bool IsFocus { get; private set; }

    public static LifeWheelAssessment Rehydrate(
        Guid id,
        DateOnly assessmentDate,
        LifeWheelDomain domain,
        int satisfaction,
        int importance,
        int target,
        bool isFocus,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc)
    {
        var assessment = new LifeWheelAssessment(id)
        {
            AssessmentDate = assessmentDate,
            Domain = domain,
            Satisfaction = satisfaction,
            Importance = importance,
            Target = Math.Clamp(Math.Max(target, satisfaction), 0, 10),
            IsFocus = isFocus
        };
        assessment.SetAudit(createdAtUtc, updatedAtUtc, null);
        return assessment;
    }
}

public sealed class PerformanceSnapshot : Entity
{
    private PerformanceSnapshot(Guid id) : base(id) { }

    public PerformanceSnapshot(
        DateOnly snapshotDate,
        decimal taskReliability,
        decimal habitConsistency,
        decimal goalMomentum,
        decimal planningRealism,
        decimal reflectionRecovery,
        int evidenceCount,
        int activeDays,
        ScoreConfidence confidence,
        DateTimeOffset now,
        Guid? id = null) : base(id)
    {
        SnapshotDate = snapshotDate;
        TaskReliability = Clamp(taskReliability);
        HabitConsistency = Clamp(habitConsistency);
        GoalMomentum = Clamp(goalMomentum);
        PlanningRealism = Clamp(planningRealism);
        ReflectionRecovery = Clamp(reflectionRecovery);
        OverallScore = Math.Round(
            TaskReliability * .30m +
            HabitConsistency * .25m +
            GoalMomentum * .20m +
            PlanningRealism * .15m +
            ReflectionRecovery * .10m,
            1);
        EvidenceCount = Math.Max(0, evidenceCount);
        ActiveDays = Math.Max(0, activeDays);
        Confidence = confidence;
        SetAudit(now, now, null);
    }

    public DateOnly SnapshotDate { get; private set; }
    public decimal TaskReliability { get; private set; }
    public decimal HabitConsistency { get; private set; }
    public decimal GoalMomentum { get; private set; }
    public decimal PlanningRealism { get; private set; }
    public decimal ReflectionRecovery { get; private set; }
    public decimal OverallScore { get; private set; }
    public int EvidenceCount { get; private set; }
    public int ActiveDays { get; private set; }
    public ScoreConfidence Confidence { get; private set; }

    private static decimal Clamp(decimal value) => Math.Round(Math.Clamp(value, 0m, 100m), 1);

    public static PerformanceSnapshot Rehydrate(
        Guid id,
        DateOnly snapshotDate,
        decimal taskReliability,
        decimal habitConsistency,
        decimal goalMomentum,
        decimal planningRealism,
        decimal reflectionRecovery,
        decimal overallScore,
        int evidenceCount,
        int activeDays,
        ScoreConfidence confidence,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc)
    {
        var snapshot = new PerformanceSnapshot(id)
        {
            SnapshotDate = snapshotDate,
            TaskReliability = taskReliability,
            HabitConsistency = habitConsistency,
            GoalMomentum = goalMomentum,
            PlanningRealism = planningRealism,
            ReflectionRecovery = reflectionRecovery,
            OverallScore = overallScore,
            EvidenceCount = evidenceCount,
            ActiveDays = activeDays,
            Confidence = confidence
        };
        snapshot.SetAudit(createdAtUtc, updatedAtUtc, null);
        return snapshot;
    }
}
