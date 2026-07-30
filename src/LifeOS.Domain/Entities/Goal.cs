using LifeOS.Domain.Common;
using LifeOS.Domain.Enums;

namespace LifeOS.Domain.Entities;

public sealed class Goal : Entity
{
    private Goal(Guid id) : base(id) { }

    public Goal(string title, int importance, DateTimeOffset now, LifeArea lifeArea,
        DateTimeOffset? targetDateUtc = null, string? description = null, Guid? id = null) : base(id)
    {
        SetTitle(title);
        SetImportance(importance);
        LifeArea = lifeArea;
        TargetDateUtc = targetDateUtc;
        Description = Normalize(description);
        SetAudit(now, now, null);
    }

    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public int Importance { get; private set; }
    public DateTimeOffset? TargetDateUtc { get; private set; }
    public LifeArea LifeArea { get; private set; }
    public GoalStatus Status { get; private set; } = GoalStatus.Active;
    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public void Edit(string title, string? description, int importance, DateTimeOffset? targetDateUtc,
        LifeArea lifeArea, DateTimeOffset now)
    {
        SetTitle(title);
        SetImportance(importance);
        Description = Normalize(description);
        TargetDateUtc = targetDateUtc;
        LifeArea = lifeArea;
        Touch(now);
    }

    public void SetStatus(GoalStatus status, DateTimeOffset now)
    {
        Status = status;
        CompletedAtUtc = status == GoalStatus.Completed ? now : null;
        Touch(now);
    }

    private void SetTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("Goal title is required.", nameof(title));
        Title = title.Trim();
    }

    private void SetImportance(int importance)
    {
        if (importance is < 1 or > 5) throw new ArgumentOutOfRangeException(nameof(importance), "Importance must be 1..5.");
        Importance = importance;
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static Goal Rehydrate(Guid id, string title, string? description, int importance,
        DateTimeOffset? targetDateUtc, LifeArea lifeArea, GoalStatus status, DateTimeOffset? completedAtUtc,
        DateTimeOffset createdAtUtc, DateTimeOffset updatedAtUtc, DateTimeOffset? deletedAtUtc)
    {
        var goal = new Goal(id)
        {
            Title = title,
            Description = description,
            Importance = importance,
            TargetDateUtc = targetDateUtc,
            LifeArea = lifeArea,
            Status = status,
            CompletedAtUtc = completedAtUtc
        };
        goal.SetAudit(createdAtUtc, updatedAtUtc, deletedAtUtc);
        return goal;
    }
}
