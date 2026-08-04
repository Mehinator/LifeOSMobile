using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Models;

public sealed record GoalWithProgress(Goal Goal, int TaskCount, int CompletedTaskCount, decimal ProgressPercent);
public sealed record HabitDayStatus(
    Habit Habit,
    ActivityResolution TodayResolution,
    int CurrentStreak,
    decimal? SevenDayConsistency,
    string SevenDayHistory)
{
    public bool CompletedToday => TodayResolution == ActivityResolution.Completed;
    public bool SkippedToday => TodayResolution == ActivityResolution.Skipped;
    public bool IsUnknownToday => TodayResolution == ActivityResolution.Unknown;
}
public sealed record BrainDumpProcessResult(BrainDumpEntry Entry, Guid CreatedEntityId, BrainDumpClassification Classification, string Title);
public sealed record QuickCaptureSuggestion(
    Guid EntryId,
    string OriginalText,
    BrainDumpClassification Classification,
    string Title,
    string? Description,
    TaskPriority Priority,
    LifeArea? LifeArea,
    decimal Confidence,
    string Provider);
public sealed record QuickCaptureAcceptResult(
    BrainDumpEntry Entry,
    Guid CreatedEntityId,
    BrainDumpClassification Classification,
    string Title);
public sealed record AreaScore(LifeArea Area, decimal? Score);
