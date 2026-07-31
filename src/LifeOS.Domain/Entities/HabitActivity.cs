using LifeOS.Domain.Common;
using LifeOS.Domain.Enums;

namespace LifeOS.Domain.Entities;

/// <summary>
/// Stores an explicit answer for a habit on a specific local date.
/// No row means Unknown. Unknown is intentionally different from Skipped.
/// </summary>
public sealed class HabitActivity : Entity
{
    private HabitActivity(Guid id) : base(id) { }

    public HabitActivity(
        Guid habitId,
        DateOnly activityDate,
        ActivityResolution resolution,
        DateTimeOffset recordedAtUtc,
        Guid? id = null) : base(id)
    {
        if (habitId == Guid.Empty)
        {
            throw new ArgumentException("Habit is required.", nameof(habitId));
        }

        if (resolution == ActivityResolution.Unknown)
        {
            throw new ArgumentException("Unknown is represented by the absence of a habit activity row.", nameof(resolution));
        }

        HabitId = habitId;
        ActivityDate = activityDate;
        Resolution = resolution;
        RecordedAtUtc = recordedAtUtc;
        SetAudit(recordedAtUtc, recordedAtUtc, null);
    }

    public Guid HabitId { get; private set; }
    public DateOnly ActivityDate { get; private set; }
    public ActivityResolution Resolution { get; private set; }
    public DateTimeOffset RecordedAtUtc { get; private set; }

    public void SetResolution(ActivityResolution resolution, DateTimeOffset now)
    {
        if (resolution == ActivityResolution.Unknown)
        {
            throw new ArgumentException("Unknown is represented by deleting the habit activity row.", nameof(resolution));
        }

        Resolution = resolution;
        RecordedAtUtc = now;
        Touch(now);
    }

    public static HabitActivity Rehydrate(
        Guid id,
        Guid habitId,
        DateOnly activityDate,
        ActivityResolution resolution,
        DateTimeOffset recordedAtUtc,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc,
        DateTimeOffset? deletedAtUtc)
    {
        var activity = new HabitActivity(id)
        {
            HabitId = habitId,
            ActivityDate = activityDate,
            Resolution = resolution,
            RecordedAtUtc = recordedAtUtc
        };
        activity.SetAudit(createdAtUtc, updatedAtUtc, deletedAtUtc);
        return activity;
    }
}
