using SQLite;

namespace LifeOS.Mobile.Infrastructure.Persistence;

public abstract class RecordBase
{
    [PrimaryKey] public string Id { get; set; } = string.Empty;
    public long CreatedAtUtcMs { get; set; }
    public long UpdatedAtUtcMs { get; set; }
    public long? DeletedAtUtcMs { get; set; }
}

[Table("Tasks")]
public sealed class TaskRecord : RecordBase
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    [Indexed] public int Status { get; set; }
    public int Priority { get; set; }
    [Indexed] public long? DueDateUtcMs { get; set; }
    [Indexed] public string? GoalId { get; set; }
    [Indexed] public int? LifeArea { get; set; }
    public long? CompletedAtUtcMs { get; set; }
    public int SortOrder { get; set; }
    public int EstimatedMinutes { get; set; } = 30;
    public int MinimumSessionMinutes { get; set; } = 10;
    public bool CanBeSplit { get; set; } = true;
    public int PreferredTimeOfDay { get; set; }
    public int RequiredEnergy { get; set; } = 1;
    public long? ScheduledStartUtcMs { get; set; }
}

[Table("Goals")]
public sealed class GoalRecord : RecordBase
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Importance { get; set; }
    public long? TargetDateUtcMs { get; set; }
    [Indexed] public int LifeArea { get; set; }
    [Indexed] public int Status { get; set; }
    public long? CompletedAtUtcMs { get; set; }
}

[Table("Habits")]
public sealed class HabitRecord : RecordBase
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    [Indexed] public int LifeArea { get; set; }
    public string StartDate { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int Direction { get; set; }
    public int? DailyLimitMinutes { get; set; }
}

[Table("HabitCompletions")]
public sealed class HabitCompletionRecord : RecordBase
{
    [Indexed] public string HabitId { get; set; } = string.Empty;
    [Indexed] public string CompletionDate { get; set; } = string.Empty;
    public long CompletedAtUtcMs { get; set; }
}

[Table("HabitActivities")]
public sealed class HabitActivityRecord : RecordBase
{
    [Indexed] public string HabitId { get; set; } = string.Empty;
    [Indexed] public string ActivityDate { get; set; } = string.Empty;
    [Indexed] public int Resolution { get; set; }
    public long RecordedAtUtcMs { get; set; }
}

[Table("BrainDumpEntries")]
public sealed class BrainDumpRecord : RecordBase
{
    public string RawText { get; set; } = string.Empty;
    public int? Classification { get; set; }
    public double? ClassificationConfidence { get; set; }
    [Indexed] public int ProcessingStatus { get; set; }
    public long? ProcessedAtUtcMs { get; set; }
    public string? CreatedEntityId { get; set; }
    public string? CreatedEntityType { get; set; }
    public string? AiProvider { get; set; }
    public string? FailureMessage { get; set; }
    public string? SuggestionJson { get; set; }
}

[Table("Notes")]
public sealed class NoteRecord : RecordBase
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

[Table("DailyPlans")]
public sealed class DailyPlanRecord : RecordBase
{
    [Indexed] public string PlanDate { get; set; } = string.Empty;
    public long GeneratedAtUtcMs { get; set; }
    public int GenerationSource { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
}

[Table("DailyPlanItems")]
public sealed class DailyPlanItemRecord : RecordBase
{
    [Indexed] public string DailyPlanId { get; set; } = string.Empty;
    public int ItemType { get; set; }
    public string SourceEntityId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int Rank { get; set; }
    public string Reason { get; set; } = string.Empty;
    public int PlannedMinutes { get; set; }
    public bool IsCompleted { get; set; }
}

[Table("WeeklyReviews")]
public sealed class WeeklyReviewRecord : RecordBase
{
    [Indexed] public string WeekStartDate { get; set; } = string.Empty;
    public string WeekEndDate { get; set; } = string.Empty;
    public int CompletedTaskCount { get; set; }
    public int MissedActivityCount { get; set; }
    public double HabitConsistency { get; set; }
    public string GoalProgressSummary { get; set; } = string.Empty;
    public string Observations { get; set; } = string.Empty;
    public string Recommendations { get; set; } = string.Empty;
    public int GenerationSource { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public long GeneratedAtUtcMs { get; set; }
}

[Table("LifeBalanceSnapshots")]
public sealed class LifeBalanceRecord : RecordBase
{
    [Indexed] public string SnapshotDate { get; set; } = string.Empty;
    public double? BusinessScore { get; set; }
    public double? FinancialScore { get; set; }
    public double? HealthScore { get; set; }
    public double? FamilyFriendsScore { get; set; }
    public double? LoveRomanceScore { get; set; }
    public double? PersonalDevelopmentSpiritualityScore { get; set; }
    public double? RecreationEntertainmentScore { get; set; }
    public double? LivingEnvironmentScore { get; set; }
    public double? OverallScore { get; set; }
    // Legacy 0.3.x columns retained only so existing SQLite files migrate safely.
    public double? CareerScore { get; set; }
    public double? LearningScore { get; set; }
    public double? PersonalDevelopmentScore { get; set; }
}

[Table("SchemaVersions")]
public sealed class SchemaVersionRecord
{
    [PrimaryKey] public int Version { get; set; }
    public long AppliedAtUtcMs { get; set; }
}


[Table("MemoryNodes")]
public sealed class MemoryNodeRecord : RecordBase
{
    public string Title { get; set; } = string.Empty;
    public string OriginalText { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    [Indexed] public int Kind { get; set; }
    [Indexed] public int FactStatus { get; set; }
    [Indexed] public int Scope { get; set; }
    public int Sensitivity { get; set; }
    public int Importance { get; set; }
    public double Confidence { get; set; }
    public long RecordedAtUtcMs { get; set; }
    public long? OccurredAtUtcMs { get; set; }
    public long? ValidFromUtcMs { get; set; }
    public long? ValidUntilUtcMs { get; set; }
    public long? LastConfirmedAtUtcMs { get; set; }
    [Indexed] public bool IsUserConfirmed { get; set; }
}

[Table("MemoryEdges")]
public sealed class MemoryEdgeRecord : RecordBase
{
    [Indexed] public string SourceNodeId { get; set; } = string.Empty;
    [Indexed] public string TargetNodeId { get; set; } = string.Empty;
    public int RelationType { get; set; }
    public double Strength { get; set; }
    public double Confidence { get; set; }
    [Indexed] public bool IsUserConfirmed { get; set; }
}

[Table("HabitCoachPrograms")]
public sealed class HabitCoachProgramRecord : RecordBase
{
    [Indexed] public string HabitId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string MinimumVersion { get; set; } = string.Empty;
    public int DailyMinuteBudget { get; set; }
    [Indexed] public int Status { get; set; }
    public long StartedAtUtcMs { get; set; }
    public int ExperiencePoints { get; set; }
    public int RecoveryCount { get; set; }
}

[Table("CoachMissions")]
public sealed class CoachMissionRecord : RecordBase
{
    [Indexed] public string ProgramId { get; set; } = string.Empty;
    [Indexed] public string ScheduledDate { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int EstimatedMinutes { get; set; }
    [Indexed] public int Status { get; set; }
    public int? Score { get; set; }
    public string Reflection { get; set; } = string.Empty;
    public long? CompletedAtUtcMs { get; set; }
}

[Table("DailyCheckIns")]
public sealed class DailyCheckInRecord : RecordBase
{
    [Indexed] public string Date { get; set; } = string.Empty;
    public string MorningFocus { get; set; } = string.Empty;
    public int MorningEnergy { get; set; }
    public long? MorningCompletedAtUtcMs { get; set; }
    public string EveningReflection { get; set; } = string.Empty;
    public long? EveningCompletedAtUtcMs { get; set; }
}

[Table("LocalUserProfiles")]
public sealed class LocalUserProfileRecord : RecordBase
{
    public string DisplayName { get; set; } = string.Empty;
    public int AccountType { get; set; }
    public bool OnboardingCompleted { get; set; }
}

[Table("LifeWheelAssessments")]
public sealed class LifeWheelAssessmentRecord : RecordBase
{
    [Indexed] public string AssessmentDate { get; set; } = string.Empty;
    [Indexed] public int Domain { get; set; }
    public int Satisfaction { get; set; }
    public int Importance { get; set; }
    public int Target { get; set; }
    public bool IsFocus { get; set; }
}

[Table("PerformanceSnapshots")]
public sealed class PerformanceSnapshotRecord : RecordBase
{
    [Indexed] public string SnapshotDate { get; set; } = string.Empty;
    public double TaskReliability { get; set; }
    public double HabitConsistency { get; set; }
    public double GoalMomentum { get; set; }
    public double PlanningRealism { get; set; }
    public double ReflectionRecovery { get; set; }
    public double OverallScore { get; set; }
    public int EvidenceCount { get; set; }
    public int ActiveDays { get; set; }
    public int Confidence { get; set; }
}
