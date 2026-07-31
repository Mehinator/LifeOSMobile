using LifeOS.Domain.Common;
using LifeOS.Domain.Enums;

namespace LifeOS.Domain.Entities;

public sealed class TaskItem : Entity
{
    private TaskItem(Guid id) : base(id) { }

    public TaskItem(
        string title,
        TaskPriority priority,
        DateTimeOffset now,
        DateTimeOffset? dueDateUtc = null,
        Guid? goalId = null,
        LifeArea? lifeArea = null,
        string? description = null,
        Guid? id = null,
        int estimatedMinutes = 30,
        bool canBeSplit = true,
        int minimumSessionMinutes = 10,
        PreferredTimeOfDay preferredTimeOfDay = PreferredTimeOfDay.Any,
        EnergyRequirement requiredEnergy = EnergyRequirement.Medium) : base(id)
    {
        SetTitle(title, now);
        Priority = priority;
        DueDateUtc = dueDateUtc;
        GoalId = goalId;
        LifeArea = lifeArea;
        Description = Normalize(description);
        SetPlanningMetadata(estimatedMinutes, canBeSplit, minimumSessionMinutes, preferredTimeOfDay, requiredEnergy);
        SetAudit(now, now, null);
    }

    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public WorkItemStatus Status { get; private set; } = WorkItemStatus.Pending;
    public TaskPriority Priority { get; private set; }
    public DateTimeOffset? DueDateUtc { get; private set; }
    public Guid? GoalId { get; private set; }
    public LifeArea? LifeArea { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public int SortOrder { get; private set; }
    public int EstimatedMinutes { get; private set; } = 30;
    public int MinimumSessionMinutes { get; private set; } = 10;
    public bool CanBeSplit { get; private set; } = true;
    public PreferredTimeOfDay PreferredTimeOfDay { get; private set; }
    public EnergyRequirement RequiredEnergy { get; private set; } = EnergyRequirement.Medium;

    public void Edit(
        string title,
        string? description,
        TaskPriority priority,
        DateTimeOffset? dueDateUtc,
        Guid? goalId,
        LifeArea? lifeArea,
        DateTimeOffset now,
        int? estimatedMinutes = null,
        bool? canBeSplit = null,
        int? minimumSessionMinutes = null,
        PreferredTimeOfDay? preferredTimeOfDay = null,
        EnergyRequirement? requiredEnergy = null)
    {
        SetTitle(title, now);
        Description = Normalize(description);
        Priority = priority;
        DueDateUtc = dueDateUtc;
        GoalId = goalId;
        LifeArea = lifeArea;
        SetPlanningMetadata(
            estimatedMinutes ?? EstimatedMinutes,
            canBeSplit ?? CanBeSplit,
            minimumSessionMinutes ?? MinimumSessionMinutes,
            preferredTimeOfDay ?? PreferredTimeOfDay,
            requiredEnergy ?? RequiredEnergy);
        Touch(now);
    }

    public void SetStatus(WorkItemStatus status, DateTimeOffset now)
    {
        Status = status;
        CompletedAtUtc = status == WorkItemStatus.Completed ? now : null;
        Touch(now);
    }

    public void SetSortOrder(int sortOrder, DateTimeOffset now)
    {
        SortOrder = sortOrder;
        Touch(now);
    }

    private void SetPlanningMetadata(
        int estimatedMinutes,
        bool canBeSplit,
        int minimumSessionMinutes,
        PreferredTimeOfDay preferredTimeOfDay,
        EnergyRequirement requiredEnergy)
    {
        EstimatedMinutes = Math.Clamp(estimatedMinutes, 1, 1440);
        CanBeSplit = canBeSplit;
        MinimumSessionMinutes = Math.Clamp(minimumSessionMinutes, 1, EstimatedMinutes);
        PreferredTimeOfDay = preferredTimeOfDay;
        RequiredEnergy = requiredEnergy;
    }

    private void SetTitle(string title, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Task title is required.", nameof(title));
        }

        Title = title.Trim();
        Touch(now);
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static TaskItem Rehydrate(
        Guid id,
        string title,
        string? description,
        WorkItemStatus status,
        TaskPriority priority,
        DateTimeOffset? dueDateUtc,
        Guid? goalId,
        LifeArea? lifeArea,
        DateTimeOffset? completedAtUtc,
        int sortOrder,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc,
        DateTimeOffset? deletedAtUtc,
        int estimatedMinutes = 30,
        bool canBeSplit = true,
        int minimumSessionMinutes = 10,
        PreferredTimeOfDay preferredTimeOfDay = PreferredTimeOfDay.Any,
        EnergyRequirement requiredEnergy = EnergyRequirement.Medium)
    {
        var item = new TaskItem(id)
        {
            Title = title,
            Description = description,
            Status = status,
            Priority = priority,
            DueDateUtc = dueDateUtc,
            GoalId = goalId,
            LifeArea = lifeArea,
            CompletedAtUtc = completedAtUtc,
            SortOrder = sortOrder,
            EstimatedMinutes = Math.Clamp(estimatedMinutes, 1, 1440),
            CanBeSplit = canBeSplit,
            MinimumSessionMinutes = Math.Clamp(minimumSessionMinutes, 1, Math.Max(1, estimatedMinutes)),
            PreferredTimeOfDay = preferredTimeOfDay,
            RequiredEnergy = requiredEnergy
        };
        item.SetAudit(createdAtUtc, updatedAtUtc, deletedAtUtc);
        return item;
    }
}
