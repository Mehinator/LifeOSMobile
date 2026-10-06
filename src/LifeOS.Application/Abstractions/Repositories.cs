using LifeOS.Application.Models;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
    DateTimeOffset LocalNow { get; }
    DateOnly LocalToday { get; }
    string TimeZoneId { get; }
    DateTimeOffset ToUtcStartOfDay(DateOnly localDate);
    DateTimeOffset ToLocal(DateTimeOffset utcDateTime);
}
public interface IUserPrivacySettings { bool AiProcessingAllowed { get; set; } }
public interface IPlanningSettings { int DailyAvailableMinutes { get; set; } bool UseDailyCapacityLimit { get; set; } }
public interface ITimeZoneSettings
{
    bool UseDeviceTimeZone { get; set; }
    string TimeZoneId { get; set; }
}

public interface ITaskRepository
{
    Task<IReadOnlyList<TaskItem>> GetAllAsync(bool includeCompleted, CancellationToken ct);
    Task<IReadOnlyList<TaskItem>> GetForPeriodAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct);
    Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken ct);
    Task UpsertAsync(TaskItem item, CancellationToken ct);
}

public interface IGoalRepository
{
    Task<IReadOnlyList<Goal>> GetAllAsync(CancellationToken ct);
    Task<Goal?> GetByIdAsync(Guid id, CancellationToken ct);
    Task UpsertAsync(Goal goal, CancellationToken ct);
}

public interface IHabitRepository
{
    Task<IReadOnlyList<Habit>> GetAllAsync(bool activeOnly, CancellationToken ct);
    Task<Habit?> GetByIdAsync(Guid id, CancellationToken ct);
    Task UpsertAsync(Habit habit, CancellationToken ct);
    Task<bool> HasCompletionAsync(Guid habitId, DateOnly date, CancellationToken ct);
    Task AddCompletionAsync(HabitCompletion completion, CancellationToken ct);
    Task RemoveCompletionAsync(Guid habitId, DateOnly date, CancellationToken ct);
    Task<IReadOnlyList<HabitCompletion>> GetCompletionsAsync(Guid habitId, DateOnly from, DateOnly to, CancellationToken ct);
    Task<IReadOnlyList<HabitCompletion>> GetAllCompletionsAsync(DateOnly from, DateOnly to, CancellationToken ct);
    Task<ActivityResolution> GetResolutionAsync(Guid habitId, DateOnly date, CancellationToken ct);
    Task SetResolutionAsync(HabitActivity activity, CancellationToken ct);
    Task RemoveResolutionAsync(Guid habitId, DateOnly date, CancellationToken ct);
    Task<IReadOnlyList<HabitActivity>> GetResolutionsAsync(Guid habitId, DateOnly from, DateOnly to, CancellationToken ct);
}

public interface IBrainDumpRepository
{
    Task UpsertAsync(BrainDumpEntry entry, CancellationToken ct);
    Task<BrainDumpEntry?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<BrainDumpEntry>> GetRecentAsync(int count, CancellationToken ct);
    Task SoftDeleteAsync(Guid id, DateTimeOffset now, CancellationToken ct);
    Task SoftDeleteAllAsync(DateTimeOffset now, CancellationToken ct);
}
public interface INoteRepository { Task UpsertAsync(NoteItem note, CancellationToken ct); Task<IReadOnlyList<NoteItem>> GetAllAsync(CancellationToken ct); }
public interface IDailyPlanRepository
{
    Task ReplaceAsync(DailyPlan plan, IReadOnlyList<DailyPlanItem> items, CancellationToken ct);
    Task<(DailyPlan Plan, IReadOnlyList<DailyPlanItem> Items)?> GetByDateAsync(DateOnly date, CancellationToken ct);
    Task<IReadOnlyList<(DailyPlan Plan, IReadOnlyList<DailyPlanItem> Items)>> GetRangeAsync(DateOnly from, DateOnly to, CancellationToken ct);
}
public interface IWeeklyReviewRepository { Task UpsertAsync(WeeklyReview review, CancellationToken ct); Task<IReadOnlyList<WeeklyReview>> GetRecentAsync(int count, CancellationToken ct); }
public interface ILifeBalanceRepository { Task UpsertAsync(LifeBalanceSnapshot snapshot, CancellationToken ct); Task<LifeBalanceSnapshot?> GetLatestAsync(CancellationToken ct); }

public interface IBrainDumpClassifier { Task<ClassificationAdvice> ClassifyAsync(string text, string language, CancellationToken ct); }
public interface INarrativeCaptureInterpreter
{
    Task<NarrativeInterpretation> InterpretAsync(NarrativeCaptureContext context, string language, CancellationToken ct);
}
public interface IDailyPlanAdvisor { Task<PlanningAdvice> AdviseAsync(PlanningContext context, string language, CancellationToken ct); }
public interface IWeeklyReviewAdvisor { Task<ReviewAdvice> AdviseAsync(ReviewContext context, string language, CancellationToken ct); }

public sealed record ClassificationAdvice(BrainDumpClassification Classification, string Title, string? Description,
    TaskPriority Priority, LifeArea? LifeArea, decimal Confidence, string Provider);
public sealed record PlanningTask(Guid Id, string Title, TaskPriority Priority, DateTimeOffset? DueDateUtc,
    int GoalImportance, LifeArea? LifeArea, int LocalScore, int EstimatedMinutes, int MinimumSessionMinutes,
    bool CanBeSplit, PreferredTimeOfDay PreferredTimeOfDay, EnergyRequirement RequiredEnergy);
public sealed record PlanningGoal(Guid Id, string Title, int Importance, LifeArea LifeArea, decimal ProgressPercent);
public sealed record PlanningHabit(Guid Id, string Title, LifeArea LifeArea, int CurrentStreak, bool CompletedToday);
public sealed record PlanningContext(
    DateOnly Date,
    bool HasCapacityLimit,
    int AvailableMinutes,
    IReadOnlyList<PlanningTask> Tasks,
    IReadOnlyList<PlanningGoal> Goals,
    IReadOnlyList<PlanningHabit> Habits);
public sealed record PlanningItem(Guid SourceId, PlanItemType Type, string Title, int Rank, string Reason, int PlannedMinutes);
public sealed record PlanningAdvice(string Summary, IReadOnlyList<PlanningItem> Items, string Provider, bool IsAiGenerated);
public sealed record ReviewGoal(Guid Id, string Title, decimal ProgressPercent, decimal PreviousProgressPercent);
public sealed record ReviewHabit(Guid Id, string Title, decimal ConsistencyPercent, int CurrentStreak);
public sealed record ReviewContext(DateOnly Start, DateOnly End, int CompletedTaskCount, int MissedActivityCount,
    IReadOnlyList<ReviewGoal> Goals, IReadOnlyList<ReviewHabit> Habits);
public sealed record ReviewAdvice(string Observations, string Recommendations, string Provider, bool IsAiGenerated);


public interface IDailyCheckInRepository
{
    Task<DailyCheckIn?> GetByDateAsync(DateOnly date, CancellationToken ct);
    Task<IReadOnlyList<DailyCheckIn>> GetRangeAsync(DateOnly from, DateOnly to, CancellationToken ct);
    Task UpsertAsync(DailyCheckIn checkIn, CancellationToken ct);
}

public interface IUserProfileRepository
{
    Task<LocalUserProfile?> GetAsync(CancellationToken ct);
    Task UpsertAsync(LocalUserProfile profile, CancellationToken ct);
}

public interface ILifeWheelRepository
{
    Task<IReadOnlyList<LifeWheelAssessment>> GetLatestAsync(CancellationToken ct);
    Task<IReadOnlyList<LifeWheelAssessment>> GetHistoryAsync(int assessmentCount, CancellationToken ct);
    Task ReplaceAsync(DateOnly date, IReadOnlyList<LifeWheelAssessment> assessments, CancellationToken ct);
}

public interface IPerformanceSnapshotRepository
{
    Task<PerformanceSnapshot?> GetLatestAsync(CancellationToken ct);
    Task UpsertAsync(PerformanceSnapshot snapshot, CancellationToken ct);
}

public interface IMemoryRepository
{
    Task<IReadOnlyList<MemoryNode>> GetNodesAsync(bool includeExpired, DateTimeOffset utcNow, CancellationToken ct);
    Task<MemoryNode?> GetNodeByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlySet<Guid>> GetDeletedNodeIdsAsync(CancellationToken ct);
    Task UpsertNodeAsync(MemoryNode node, CancellationToken ct);
    Task<IReadOnlyList<MemoryEdge>> GetEdgesAsync(CancellationToken ct);
    Task<MemoryEdge?> FindEdgeAsync(
        Guid sourceNodeId,
        Guid targetNodeId,
        MemoryRelationType relationType,
        bool includeDeleted,
        CancellationToken ct);
    Task UpsertEdgeAsync(MemoryEdge edge, CancellationToken ct);
}

public interface ICoachRepository
{
    Task<IReadOnlyList<HabitCoachProgram>> GetProgramsAsync(CancellationToken ct);
    Task<HabitCoachProgram?> GetProgramByHabitIdAsync(Guid habitId, CancellationToken ct);
    Task UpsertProgramAsync(HabitCoachProgram program, CancellationToken ct);
    Task<CoachMission?> GetMissionAsync(Guid programId, DateOnly date, CancellationToken ct);
    Task<IReadOnlyList<CoachMission>> GetMissionsAsync(Guid programId, DateOnly from, DateOnly to, CancellationToken ct);
    Task UpsertMissionAsync(CoachMission mission, CancellationToken ct);
}

public interface IPersonalAssistant
{
    Task<AssistantAdvice> AskAsync(AssistantContext context, string message, string language, CancellationToken ct);
}

public sealed record AssistantMemory(
    Guid Id,
    string Title,
    string Summary,
    MemoryKind Kind,
    FactStatus FactStatus,
    bool IsUserConfirmed,
    DateTimeOffset? ValidUntilUtc);

public sealed record AssistantGoal(Guid Id, string Title, int Importance, decimal ProgressPercent, LifeArea LifeArea);
public sealed record AssistantTask(Guid Id, string Title, TaskPriority Priority, DateTimeOffset? DueDateUtc, int EstimatedMinutes);
public sealed record AssistantHabit(Guid Id, string Title, int CurrentStreak, bool CompletedToday, LifeArea LifeArea);
public sealed record AssistantLifeDomain(string Domain, int Satisfaction, int Importance, int Target, bool IsFocus);
public sealed record AssistantConversationTurn(string Role, string Text);
public sealed record AssistantContext(
    DateTimeOffset UtcNow,
    DateTimeOffset LocalNow,
    string TimeZoneId,
    int DaysSinceLastMeaningfulActivity,
    bool HasCapacityLimit,
    int DailyAvailableMinutes,
    int PlannedMinutes,
    int RemainingCapacityMinutes,
    DailyEnergyLevel? MorningEnergy,
    string MorningFocus,
    IReadOnlyList<AssistantTask> Tasks,
    IReadOnlyList<AssistantGoal> Goals,
    IReadOnlyList<AssistantHabit> Habits,
    IReadOnlyList<AssistantMemory> Memories,
    IReadOnlyList<AssistantLifeDomain> LifeWheel,
    IReadOnlyList<AssistantConversationTurn> Conversation);

public sealed record AssistantAdvice(
    string Message,
    string Provider,
    bool IsAiGenerated,
    string EvidenceSummary,
    MemoryProposal? ProposedMemory);

public sealed record MemoryProposal(
    string Title,
    string OriginalText,
    string Summary,
    MemoryKind Kind,
    MemoryScope Scope,
    FactStatus FactStatus,
    decimal Confidence,
    DateTimeOffset? ValidUntilUtc);
