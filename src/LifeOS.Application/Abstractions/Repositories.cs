using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
    DateOnly LocalToday { get; }
    DateTimeOffset ToUtcStartOfDay(DateOnly localDate);
}
public interface IUserPrivacySettings { bool AiProcessingAllowed { get; set; } }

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
}

public interface IBrainDumpRepository { Task UpsertAsync(BrainDumpEntry entry, CancellationToken ct); Task<IReadOnlyList<BrainDumpEntry>> GetRecentAsync(int count, CancellationToken ct); }
public interface INoteRepository { Task UpsertAsync(NoteItem note, CancellationToken ct); Task<IReadOnlyList<NoteItem>> GetAllAsync(CancellationToken ct); }
public interface IDailyPlanRepository { Task ReplaceAsync(DailyPlan plan, IReadOnlyList<DailyPlanItem> items, CancellationToken ct); Task<(DailyPlan Plan, IReadOnlyList<DailyPlanItem> Items)?> GetByDateAsync(DateOnly date, CancellationToken ct); }
public interface IWeeklyReviewRepository { Task UpsertAsync(WeeklyReview review, CancellationToken ct); Task<IReadOnlyList<WeeklyReview>> GetRecentAsync(int count, CancellationToken ct); }
public interface ILifeBalanceRepository { Task UpsertAsync(LifeBalanceSnapshot snapshot, CancellationToken ct); Task<LifeBalanceSnapshot?> GetLatestAsync(CancellationToken ct); }

public interface IBrainDumpClassifier { Task<ClassificationAdvice> ClassifyAsync(string text, string language, CancellationToken ct); }
public interface IDailyPlanAdvisor { Task<PlanningAdvice> AdviseAsync(PlanningContext context, string language, CancellationToken ct); }
public interface IWeeklyReviewAdvisor { Task<ReviewAdvice> AdviseAsync(ReviewContext context, string language, CancellationToken ct); }

public sealed record ClassificationAdvice(BrainDumpClassification Classification, string Title, string? Description,
    TaskPriority Priority, LifeArea? LifeArea, decimal Confidence, string Provider);
public sealed record PlanningTask(Guid Id, string Title, TaskPriority Priority, DateTimeOffset? DueDateUtc,
    int GoalImportance, LifeArea? LifeArea, int LocalScore);
public sealed record PlanningHabit(Guid Id, string Title, LifeArea LifeArea, int CurrentStreak, bool CompletedToday);
public sealed record PlanningContext(DateOnly Date, IReadOnlyList<PlanningTask> Tasks, IReadOnlyList<PlanningHabit> Habits);
public sealed record PlanningItem(Guid SourceId, PlanItemType Type, string Title, int Rank, string Reason);
public sealed record PlanningAdvice(string Summary, IReadOnlyList<PlanningItem> Items, string Provider, bool IsAiGenerated);
public sealed record ReviewGoal(Guid Id, string Title, decimal ProgressPercent, decimal PreviousProgressPercent);
public sealed record ReviewHabit(Guid Id, string Title, decimal ConsistencyPercent, int CurrentStreak);
public sealed record ReviewContext(DateOnly Start, DateOnly End, int CompletedTaskCount, int MissedActivityCount,
    IReadOnlyList<ReviewGoal> Goals, IReadOnlyList<ReviewHabit> Habits);
public sealed record ReviewAdvice(string Observations, string Recommendations, string Provider, bool IsAiGenerated);
