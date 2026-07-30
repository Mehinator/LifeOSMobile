using LifeOS.Domain.Common;

namespace LifeOS.Domain.Entities;

public sealed class HabitCompletion : Entity
{
    private HabitCompletion(Guid id) : base(id) { }

    public HabitCompletion(Guid habitId, DateOnly completionDate, DateTimeOffset now, Guid? id = null) : base(id)
    {
        HabitId = habitId;
        CompletionDate = completionDate;
        CompletedAtUtc = now;
        SetAudit(now, now, null);
    }

    public Guid HabitId { get; private set; }
    public DateOnly CompletionDate { get; private set; }
    public DateTimeOffset CompletedAtUtc { get; private set; }

    public static HabitCompletion Rehydrate(Guid id, Guid habitId, DateOnly completionDate,
        DateTimeOffset completedAtUtc, DateTimeOffset createdAtUtc, DateTimeOffset updatedAtUtc)
    {
        var completion = new HabitCompletion(id)
        {
            HabitId = habitId,
            CompletionDate = completionDate,
            CompletedAtUtc = completedAtUtc
        };
        completion.SetAudit(createdAtUtc, updatedAtUtc, null);
        return completion;
    }
}
