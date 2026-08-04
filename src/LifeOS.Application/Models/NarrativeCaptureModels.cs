using LifeOS.Domain.Enums;

namespace LifeOS.Application.Models;

public enum NarrativeTargetKind
{
    Task = 0,
    Habit = 1,
    Activity = 2,
    Note = 3
}

public enum NarrativeEventState
{
    Completed = 0,
    Blocked = 1,
    Pending = 2,
    Deferred = 3,
    Canceled = 4,
    Observed = 5
}

public sealed record NarrativeCandidateTask(
    Guid Id,
    string Title,
    string? Description,
    WorkItemStatus Status,
    DateTimeOffset? DueDateUtc,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc);

public sealed record NarrativeCandidateHabit(
    Guid Id,
    string Title,
    ActivityResolution TodayResolution,
    int CompletedDaysInRecentWindow);

public sealed record NarrativeRecentCapture(
    Guid Id,
    string RawText,
    DateTimeOffset CreatedAtUtc);

public sealed record NarrativeCaptureContext(
    string Text,
    DateTimeOffset LocalNow,
    DateOnly LocalToday,
    IReadOnlyList<NarrativeCandidateTask> Tasks,
    IReadOnlyList<NarrativeCandidateHabit> Habits,
    IReadOnlyList<NarrativeRecentCapture> RecentCaptures);

public sealed record NarrativeEventAdvice(
    string Title,
    string Details,
    string SourceEvidence,
    NarrativeTargetKind TargetKind,
    NarrativeEventState State,
    Guid? MatchedEntityId,
    int? DateOffsetDays,
    decimal Confidence);

public sealed record NarrativeInterpretation(
    IReadOnlyList<NarrativeEventAdvice> Events,
    string Provider,
    bool IsAiGenerated);

public enum NarrativeReceiptAction
{
    CompletedTask = 0,
    CompletedHabit = 1,
    BlockedTask = 2,
    PendingTask = 3,
    DeferredTask = 4,
    LoggedActivity = 5,
    DuplicateIgnored = 6,
    UpdatedExisting = 7,
    CanceledTask = 8,
    KeptAsCapture = 9,
    SkippedHabit = 10
}

public enum NarrativeEntityKind
{
    None = 0,
    Task = 1,
    Habit = 2
}

public sealed record NarrativeReceiptItem(
    Guid Id,
    NarrativeReceiptAction Action,
    string Title,
    string Detail,
    string SourceEvidence,
    NarrativeEntityKind EntityKind,
    Guid? EntityId,
    bool WasCreated,
    bool CanReschedule,
    bool CanUndo,
    WorkItemStatus? PreviousTaskStatus,
    string? PreviousTaskTitle,
    string? PreviousTaskDescription,
    DateTimeOffset? PreviousDueDateUtc,
    ActivityResolution? PreviousHabitResolution);

public sealed record NarrativeCaptureReceipt(
    Guid EntryId,
    string Summary,
    string Provider,
    bool IsAiGenerated,
    DateTimeOffset AppliedAtUtc,
    bool IsUndone,
    IReadOnlyList<NarrativeReceiptItem> Items);

public sealed record NarrativeCaptureResult(
    Guid EntryId,
    NarrativeCaptureReceipt Receipt);

public sealed record CaptureHistoryItem(
    Guid EntryId,
    string RawText,
    DateTimeOffset CreatedAtUtc,
    BrainDumpProcessingStatus ProcessingStatus,
    string Provider,
    NarrativeCaptureReceipt? Receipt);
