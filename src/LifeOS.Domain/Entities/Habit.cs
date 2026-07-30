using LifeOS.Domain.Common;
using LifeOS.Domain.Enums;

namespace LifeOS.Domain.Entities;

public sealed class Habit : Entity
{
    private Habit(Guid id) : base(id) { }

    public Habit(string title, LifeArea lifeArea, DateOnly startDate, DateTimeOffset now,
        string? description = null, Guid? id = null) : base(id)
    {
        SetTitle(title);
        LifeArea = lifeArea;
        StartDate = startDate;
        Description = Normalize(description);
        SetAudit(now, now, null);
    }

    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public LifeArea LifeArea { get; private set; }
    public DateOnly StartDate { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void Edit(string title, string? description, LifeArea lifeArea, bool isActive, DateTimeOffset now)
    {
        SetTitle(title);
        Description = Normalize(description);
        LifeArea = lifeArea;
        IsActive = isActive;
        Touch(now);
    }

    private void SetTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("Habit title is required.", nameof(title));
        Title = title.Trim();
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static Habit Rehydrate(Guid id, string title, string? description, LifeArea lifeArea,
        DateOnly startDate, bool isActive, DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc, DateTimeOffset? deletedAtUtc)
    {
        var habit = new Habit(id)
        {
            Title = title,
            Description = description,
            LifeArea = lifeArea,
            StartDate = startDate,
            IsActive = isActive
        };
        habit.SetAudit(createdAtUtc, updatedAtUtc, deletedAtUtc);
        return habit;
    }
}
