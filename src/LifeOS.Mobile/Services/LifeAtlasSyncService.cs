using LifeOS.Application.Services;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Mobile.Services;

/// <summary>
/// Mirrors durable Zistara data into the Life Atlas. The source records remain
/// authoritative; graph nodes make their relationships explorable.
/// </summary>
public sealed class LifeAtlasSyncService(
    TaskService tasks,
    GoalService goals,
    HabitService habits,
    MemoryService memories,
    LocalizationService text)
{
    public async Task SyncAsync(CancellationToken ct = default)
    {
        var me = await memories.FindOrCreateExplicitAsync(
            text.IsPersian ? "من" : "Me",
            text.IsPersian ? "پروفایل محلی کاربر" : "Local user profile",
            text.IsPersian ? "کاربر این دستگاه" : "The user of this device",
            MemoryKind.Person,
            importance: 5,
            ct: ct);

        var areaNodes = new Dictionary<LifeArea, MemoryNode>();
        foreach (var area in LifeAreaCatalog.All)
        {
            areaNodes[area] = await memories.FindOrCreateExplicitAsync(
                LifeAreaCatalog.Title(text, area),
                LifeAreaCatalog.Title(text, area),
                LifeAreaCatalog.Description(text, area),
                MemoryKind.LifeArea,
                importance: 5,
                ct: ct);
        }

        var goalNodes = new Dictionary<Guid, MemoryNode>();
        foreach (var item in await goals.GetAllWithProgressAsync(ct))
        {
            var goal = item.Goal;
            var node = await memories.FindOrCreateExplicitAsync(
                goal.Title,
                goal.Description ?? goal.Title,
                BuildGoalSummary(goal, item.ProgressPercent),
                MemoryKind.Goal,
                importance: goal.Importance,
                ct: ct);
            goalNodes[goal.Id] = node;
            await memories.LinkIfMissingAsync(me.Id, node.Id, MemoryRelationType.Pursues, ct);
            await memories.LinkIfMissingAsync(node.Id, areaNodes[goal.LifeArea].Id, MemoryRelationType.BelongsToArea, ct);
        }

        foreach (var task in await tasks.GetAllAsync(true, ct))
        {
            var node = await memories.FindOrCreateExplicitAsync(
                task.Title,
                task.Description ?? task.Title,
                BuildTaskSummary(task),
                MemoryKind.Task,
                importance: Math.Clamp((int)task.Priority + 1, 1, 5),
                occurredAtUtc: task.CompletedAtUtc,
                ct: ct);
            await memories.LinkIfMissingAsync(me.Id, node.Id, MemoryRelationType.Plans, ct);
            if (task.LifeArea.HasValue)
            {
                await memories.LinkIfMissingAsync(node.Id, areaNodes[task.LifeArea.Value].Id, MemoryRelationType.BelongsToArea, ct);
            }
            if (task.GoalId.HasValue && goalNodes.TryGetValue(task.GoalId.Value, out var goalNode))
            {
                await memories.LinkIfMissingAsync(node.Id, goalNode.Id, MemoryRelationType.PartOf, ct);
            }
        }

        foreach (var status in await habits.GetTodayAsync(ct))
        {
            var habit = status.Habit;
            var node = await memories.FindOrCreateExplicitAsync(
                habit.Title,
                habit.Description ?? habit.Title,
                BuildHabitSummary(habit),
                MemoryKind.Habit,
                importance: 3,
                ct: ct);
            await memories.LinkIfMissingAsync(me.Id, node.Id, MemoryRelationType.HasHabit, ct);
            await memories.LinkIfMissingAsync(node.Id, areaNodes[habit.LifeArea].Id, MemoryRelationType.BelongsToArea, ct);
        }
    }

    private string BuildTaskSummary(TaskItem task)
    {
        var status = task.Status switch
        {
            WorkItemStatus.Completed => text.IsPersian ? "انجام‌شده" : "Completed",
            WorkItemStatus.InProgress => text.IsPersian ? "در حال انجام" : "In progress",
            WorkItemStatus.Blocked => text.IsPersian ? "به مانع خورده" : "Blocked",
            WorkItemStatus.Deferred => text.IsPersian ? "موکول‌شده" : "Deferred",
            WorkItemStatus.Canceled => text.IsPersian ? "لغوشده" : "Canceled",
            _ => text.IsPersian ? "باز" : "Open"
        };
        return text.IsPersian
            ? $"کار {status} در حوزه {(task.LifeArea.HasValue ? LifeAreaCatalog.Title(text, task.LifeArea.Value) : "بدون حوزه")}."
            : $"{status} task in {(task.LifeArea.HasValue ? LifeAreaCatalog.Title(text, task.LifeArea.Value) : "no area")}.";
    }

    private string BuildGoalSummary(Goal goal, decimal progress) => text.IsPersian
        ? $"هدف در حوزه {LifeAreaCatalog.Title(text, goal.LifeArea)} با پیشرفت فعلی {progress:0.#} درصد."
        : $"Goal in {LifeAreaCatalog.Title(text, goal.LifeArea)} with {progress:0.#}% current progress.";

    private string BuildHabitSummary(Habit habit)
    {
        var direction = habit.Direction switch
        {
            HabitDirection.Build => text["HabitBuild"],
            HabitDirection.Maintain => text["HabitMaintain"],
            HabitDirection.Reduce => text["HabitReduce"],
            HabitDirection.Quit => text["HabitQuit"],
            _ => habit.Direction.ToString()
        };
        var limit = habit.Direction == HabitDirection.Reduce && habit.DailyLimitMinutes.HasValue
            ? (text.IsPersian ? $"، سقف روزانه {habit.DailyLimitMinutes} دقیقه" : $", daily limit {habit.DailyLimitMinutes} minutes")
            : string.Empty;
        return text.IsPersian
            ? $"عادت از نوع {direction} در حوزه {LifeAreaCatalog.Title(text, habit.LifeArea)}{limit}."
            : $"{direction} habit in {LifeAreaCatalog.Title(text, habit.LifeArea)}{limit}.";
    }
}
