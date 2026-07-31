using LifeOS.Domain.Common;
using LifeOS.Domain.Enums;

namespace LifeOS.Domain.Entities;

public sealed class HabitCoachProgram : Entity
{
    private HabitCoachProgram(Guid id) : base(id) { }

    public HabitCoachProgram(
        Guid habitId,
        string title,
        string minimumVersion,
        int dailyMinuteBudget,
        DateTimeOffset now,
        Guid? id = null) : base(id)
    {
        if (habitId == Guid.Empty)
        {
            throw new ArgumentException("Habit is required.", nameof(habitId));
        }

        HabitId = habitId;
        Title = string.IsNullOrWhiteSpace(title) ? "Habit coaching" : title.Trim();
        MinimumVersion = string.IsNullOrWhiteSpace(minimumVersion) ? "Do the smallest useful version." : minimumVersion.Trim();
        DailyMinuteBudget = Math.Clamp(dailyMinuteBudget, 1, 180);
        Status = CoachProgramStatus.Active;
        StartedAtUtc = now;
        SetAudit(now, now, null);
    }

    public Guid HabitId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string MinimumVersion { get; private set; } = string.Empty;
    public int DailyMinuteBudget { get; private set; }
    public CoachProgramStatus Status { get; private set; }
    public DateTimeOffset StartedAtUtc { get; private set; }
    public int ExperiencePoints { get; private set; }
    public int RecoveryCount { get; private set; }

    public void AddExperience(int points, DateTimeOffset now)
    {
        ExperiencePoints = Math.Max(0, ExperiencePoints + Math.Max(0, points));
        Touch(now);
    }

    public void RegisterRecovery(DateTimeOffset now)
    {
        RecoveryCount++;
        Touch(now);
    }

    public void SetStatus(CoachProgramStatus status, DateTimeOffset now)
    {
        Status = status;
        Touch(now);
    }

    public static HabitCoachProgram Rehydrate(
        Guid id,
        Guid habitId,
        string title,
        string minimumVersion,
        int dailyMinuteBudget,
        CoachProgramStatus status,
        DateTimeOffset startedAtUtc,
        int experiencePoints,
        int recoveryCount,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc,
        DateTimeOffset? deletedAtUtc)
    {
        var program = new HabitCoachProgram(id)
        {
            HabitId = habitId,
            Title = title,
            MinimumVersion = minimumVersion,
            DailyMinuteBudget = dailyMinuteBudget,
            Status = status,
            StartedAtUtc = startedAtUtc,
            ExperiencePoints = experiencePoints,
            RecoveryCount = recoveryCount
        };
        program.SetAudit(createdAtUtc, updatedAtUtc, deletedAtUtc);
        return program;
    }
}

public sealed class CoachMission : Entity
{
    private CoachMission(Guid id) : base(id) { }

    public CoachMission(
        Guid programId,
        DateOnly scheduledDate,
        string title,
        string description,
        int estimatedMinutes,
        DateTimeOffset now,
        Guid? id = null) : base(id)
    {
        if (programId == Guid.Empty)
        {
            throw new ArgumentException("Coach program is required.", nameof(programId));
        }

        ProgramId = programId;
        ScheduledDate = scheduledDate;
        Title = string.IsNullOrWhiteSpace(title) ? "Daily mission" : title.Trim();
        Description = description?.Trim() ?? string.Empty;
        EstimatedMinutes = Math.Clamp(estimatedMinutes, 1, 180);
        Status = CoachMissionStatus.Pending;
        SetAudit(now, now, null);
    }

    public Guid ProgramId { get; private set; }
    public DateOnly ScheduledDate { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public int EstimatedMinutes { get; private set; }
    public CoachMissionStatus Status { get; private set; }
    public int? Score { get; private set; }
    public string Reflection { get; private set; } = string.Empty;
    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public void Complete(int score, string reflection, DateTimeOffset now)
    {
        Status = CoachMissionStatus.Completed;
        Score = Math.Clamp(score, 0, 100);
        Reflection = reflection?.Trim() ?? string.Empty;
        CompletedAtUtc = now;
        Touch(now);
    }

    public void Skip(string reflection, DateTimeOffset now)
    {
        Status = CoachMissionStatus.Skipped;
        Score = null;
        Reflection = reflection?.Trim() ?? string.Empty;
        CompletedAtUtc = now;
        Touch(now);
    }

    public static CoachMission Rehydrate(
        Guid id,
        Guid programId,
        DateOnly scheduledDate,
        string title,
        string description,
        int estimatedMinutes,
        CoachMissionStatus status,
        int? score,
        string reflection,
        DateTimeOffset? completedAtUtc,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc,
        DateTimeOffset? deletedAtUtc)
    {
        var mission = new CoachMission(id)
        {
            ProgramId = programId,
            ScheduledDate = scheduledDate,
            Title = title,
            Description = description,
            EstimatedMinutes = estimatedMinutes,
            Status = status,
            Score = score,
            Reflection = reflection,
            CompletedAtUtc = completedAtUtc
        };
        mission.SetAudit(createdAtUtc, updatedAtUtc, deletedAtUtc);
        return mission;
    }
}
