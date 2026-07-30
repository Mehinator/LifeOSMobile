using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Models;

public sealed record GoalWithProgress(Goal Goal, int TaskCount, int CompletedTaskCount, decimal ProgressPercent);
public sealed record HabitDayStatus(Habit Habit, bool CompletedToday, int CurrentStreak, decimal SevenDayConsistency,
    string SevenDayHistory);
public sealed record BrainDumpProcessResult(BrainDumpEntry Entry, Guid CreatedEntityId, BrainDumpClassification Classification, string Title);
public sealed record AreaScore(LifeArea Area, decimal? Score);
