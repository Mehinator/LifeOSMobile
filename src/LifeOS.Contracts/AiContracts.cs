namespace LifeOS.Contracts;

public sealed record BrainDumpClassificationRequest(string Text, string Language);
public sealed record BrainDumpClassificationResponse(string Type, string Title, string? Description,
    string Priority, string? LifeArea, decimal Confidence, string Provider);

public sealed record PlannerTaskCandidate(Guid Id, string Title, string Priority, DateTimeOffset? DueDateUtc,
    int GoalImportance, string? LifeArea, int LocalScore);
public sealed record PlannerHabitCandidate(Guid Id, string Title, string LifeArea, int CurrentStreak, bool CompletedToday);
public sealed record DailyPlanRequest(DateOnly Date, string Language, IReadOnlyList<PlannerTaskCandidate> Tasks,
    IReadOnlyList<PlannerHabitCandidate> Habits);
public sealed record DailyPlanSuggestion(Guid SourceId, string ItemType, string Title, int Rank, string Reason);
public sealed record DailyPlanResponse(string Summary, IReadOnlyList<DailyPlanSuggestion> Items, string Provider);

public sealed record GoalReviewMetric(Guid Id, string Title, decimal ProgressPercent, decimal PreviousProgressPercent);
public sealed record HabitReviewMetric(Guid Id, string Title, decimal ConsistencyPercent, int CurrentStreak);
public sealed record WeeklyReviewRequest(DateOnly WeekStart, DateOnly WeekEnd, string Language,
    int CompletedTaskCount, int MissedActivityCount, IReadOnlyList<GoalReviewMetric> Goals,
    IReadOnlyList<HabitReviewMetric> Habits);
public sealed record WeeklyReviewResponse(string Observations, string Recommendations, string Provider);
