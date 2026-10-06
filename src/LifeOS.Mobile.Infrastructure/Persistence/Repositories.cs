using LifeOS.Application.Abstractions;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Mobile.Infrastructure.Persistence;

public sealed class TaskRepository(LifeOsDatabase database) : ITaskRepository
{
    public async Task<IReadOnlyList<TaskItem>> GetAllAsync(bool includeCompleted, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();

        var rows = await connection.QueryAsync<TaskRecord>(
            "SELECT * FROM Tasks WHERE DeletedAtUtcMs IS NULL ORDER BY SortOrder, CreatedAtUtcMs DESC");

        return rows
            .Select(x => x.ToDomain())
            .Where(x => includeCompleted || (x.Status != WorkItemStatus.Completed && x.Status != WorkItemStatus.Canceled))
            .ToArray();
    }

    public async Task<IReadOnlyList<TaskItem>> GetForPeriodAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken ct)
    {
        var all = await GetAllAsync(true, ct);
        return all.Where(x =>
            (x.CreatedAtUtc >= fromUtc && x.CreatedAtUtc < toUtc) ||
            (x.CompletedAtUtc.HasValue && x.CompletedAtUtc.Value >= fromUtc && x.CompletedAtUtc.Value < toUtc) ||
            (x.DueDateUtc.HasValue && x.DueDateUtc.Value >= fromUtc && x.DueDateUtc.Value < toUtc)).ToArray();
    }

    public async Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var row = await connection.FindAsync<TaskRecord>(id.ToString("D"));
        return row is null || row.DeletedAtUtcMs.HasValue ? null : row.ToDomain();
    }

    public async Task UpsertAsync(TaskItem item, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        await connection.InsertOrReplaceAsync(item.ToRecord());
    }
}

public sealed class GoalRepository(LifeOsDatabase database) : IGoalRepository
{
    public async Task<IReadOnlyList<Goal>> GetAllAsync(CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var rows = await connection.Table<GoalRecord>()
            .Where(x => x.DeletedAtUtcMs == null)
            .OrderByDescending(x => x.Importance)
            .ToListAsync();
        return rows.Select(x => x.ToDomain()).ToArray();
    }

    public async Task<Goal?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var row = await connection.FindAsync<GoalRecord>(id.ToString("D"));
        return row is null || row.DeletedAtUtcMs.HasValue ? null : row.ToDomain();
    }

    public async Task UpsertAsync(Goal goal, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        await connection.InsertOrReplaceAsync(goal.ToRecord());
    }
}

public sealed class HabitRepository(LifeOsDatabase database) : IHabitRepository
{
    public async Task<IReadOnlyList<Habit>> GetAllAsync(bool activeOnly, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var rows = await connection.Table<HabitRecord>()
            .Where(x => x.DeletedAtUtcMs == null)
            .ToListAsync();
        return rows.Select(x => x.ToDomain()).Where(x => !activeOnly || x.IsActive).ToArray();
    }

    public async Task<Habit?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var row = await connection.FindAsync<HabitRecord>(id.ToString("D"));
        return row is null || row.DeletedAtUtcMs.HasValue ? null : row.ToDomain();
    }

    public async Task UpsertAsync(Habit habit, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        await connection.InsertOrReplaceAsync(habit.ToRecord());
    }

    public async Task<bool> HasCompletionAsync(Guid habitId, DateOnly date, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var habitIdText = habitId.ToString("D");
        var dateText = date.ToString("yyyy-MM-dd");
        return await connection.Table<HabitCompletionRecord>()
            .Where(x => x.HabitId == habitIdText && x.CompletionDate == dateText)
            .CountAsync() > 0;
    }

    public async Task AddCompletionAsync(HabitCompletion completion, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        await connection.InsertAsync(completion.ToRecord());
    }

    public async Task RemoveCompletionAsync(Guid habitId, DateOnly date, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        await connection.ExecuteAsync(
            "DELETE FROM HabitCompletions WHERE HabitId = ? AND CompletionDate = ?",
            habitId.ToString("D"),
            date.ToString("yyyy-MM-dd"));
    }

    public async Task<IReadOnlyList<HabitCompletion>> GetCompletionsAsync(
        Guid habitId,
        DateOnly from,
        DateOnly to,
        CancellationToken ct)
    {
        var all = await GetAllCompletionsAsync(from, to, ct);
        return all.Where(x => x.HabitId == habitId).ToArray();
    }

    public async Task<IReadOnlyList<HabitCompletion>> GetAllCompletionsAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var rows = await connection.QueryAsync<HabitCompletionRecord>(
            "SELECT * FROM HabitCompletions WHERE CompletionDate >= ? AND CompletionDate <= ?",
            from.ToString("yyyy-MM-dd"),
            to.ToString("yyyy-MM-dd"));
        return rows.Select(x => x.ToDomain()).ToArray();
    }

    public async Task<ActivityResolution> GetResolutionAsync(Guid habitId, DateOnly date, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var habitIdText = habitId.ToString("D");
        var dateText = date.ToString("yyyy-MM-dd");
        var row = await connection.Table<HabitActivityRecord>()
            .Where(x => x.HabitId == habitIdText && x.ActivityDate == dateText && x.DeletedAtUtcMs == null)
            .FirstOrDefaultAsync();
        if (row is not null)
        {
            return (ActivityResolution)row.Resolution;
        }

        // Legacy completion rows are treated as explicit Completed answers.
        return await HasCompletionAsync(habitId, date, ct)
            ? ActivityResolution.Completed
            : ActivityResolution.Unknown;
    }

    public async Task SetResolutionAsync(HabitActivity activity, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var habitIdText = activity.HabitId.ToString("D");
        var activityDateText = activity.ActivityDate.ToString("yyyy-MM-dd");
        var old = await connection.Table<HabitActivityRecord>()
            .Where(x => x.HabitId == habitIdText &&
                        x.ActivityDate == activityDateText)
            .FirstOrDefaultAsync();
        if (old is not null && old.Id != activity.Id.ToString("D"))
        {
            await connection.DeleteAsync(old);
        }
        await connection.InsertOrReplaceAsync(activity.ToRecord());
    }

    public async Task RemoveResolutionAsync(Guid habitId, DateOnly date, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        await connection.ExecuteAsync(
            "DELETE FROM HabitActivities WHERE HabitId = ? AND ActivityDate = ?",
            habitId.ToString("D"),
            date.ToString("yyyy-MM-dd"));
    }

    public async Task<IReadOnlyList<HabitActivity>> GetResolutionsAsync(
        Guid habitId,
        DateOnly from,
        DateOnly to,
        CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var rows = await connection.QueryAsync<HabitActivityRecord>(
            "SELECT * FROM HabitActivities WHERE HabitId = ? AND ActivityDate >= ? AND ActivityDate <= ? AND DeletedAtUtcMs IS NULL",
            habitId.ToString("D"),
            from.ToString("yyyy-MM-dd"),
            to.ToString("yyyy-MM-dd"));
        var result = rows.Select(x => x.ToDomain()).ToDictionary(x => x.ActivityDate);

        // Import legacy completions into the read model without mutating the database.
        var completions = await GetCompletionsAsync(habitId, from, to, ct);
        foreach (var completion in completions)
        {
            if (!result.ContainsKey(completion.CompletionDate))
            {
                result[completion.CompletionDate] = new HabitActivity(
                    habitId,
                    completion.CompletionDate,
                    ActivityResolution.Completed,
                    completion.CompletedAtUtc);
            }
        }

        return result.Values.OrderBy(x => x.ActivityDate).ToArray();
    }
}

public sealed class BrainDumpRepository(LifeOsDatabase database) : IBrainDumpRepository
{
    public async Task UpsertAsync(BrainDumpEntry entry, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        await connection.InsertOrReplaceAsync(entry.ToRecord());
    }

    public async Task<BrainDumpEntry?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var row = await connection.FindAsync<BrainDumpRecord>(id.ToString("D"));
        return row?.ToDomain();
    }

    public async Task<IReadOnlyList<BrainDumpEntry>> GetRecentAsync(int count, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var rows = await connection.Table<BrainDumpRecord>()
            .Where(x => x.DeletedAtUtcMs == null)
            .OrderByDescending(x => x.CreatedAtUtcMs)
            .Take(count)
            .ToListAsync();
        return rows.Select(x => x.ToDomain()).ToArray();
    }

    public async Task SoftDeleteAsync(Guid id, DateTimeOffset now, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var row = await connection.FindAsync<BrainDumpRecord>(id.ToString("D"));
        if (row is null || row.DeletedAtUtcMs.HasValue)
        {
            return;
        }

        row.DeletedAtUtcMs = now.ToUnixTimeMilliseconds();
        row.UpdatedAtUtcMs = now.ToUnixTimeMilliseconds();
        await connection.UpdateAsync(row);
    }

    public async Task SoftDeleteAllAsync(DateTimeOffset now, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var rows = await connection.Table<BrainDumpRecord>()
            .Where(x => x.DeletedAtUtcMs == null)
            .ToListAsync();
        var timestamp = now.ToUnixTimeMilliseconds();
        foreach (var row in rows)
        {
            ct.ThrowIfCancellationRequested();
            row.DeletedAtUtcMs = timestamp;
            row.UpdatedAtUtcMs = timestamp;
            await connection.UpdateAsync(row);
        }
    }
}

public sealed class NoteRepository(LifeOsDatabase database) : INoteRepository
{
    public async Task UpsertAsync(NoteItem note, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        await connection.InsertOrReplaceAsync(note.ToRecord());
    }

    public async Task<IReadOnlyList<NoteItem>> GetAllAsync(CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var rows = await connection.Table<NoteRecord>()
            .Where(x => x.DeletedAtUtcMs == null)
            .OrderByDescending(x => x.UpdatedAtUtcMs)
            .ToListAsync();
        return rows.Select(x => x.ToDomain()).ToArray();
    }
}

public sealed class DailyPlanRepository(LifeOsDatabase database) : IDailyPlanRepository
{
    public async Task ReplaceAsync(DailyPlan plan, IReadOnlyList<DailyPlanItem> items, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var dateText = plan.PlanDate.ToString("yyyy-MM-dd");
        var existing = await connection.Table<DailyPlanRecord>()
            .Where(x => x.PlanDate == dateText)
            .FirstOrDefaultAsync();

        if (existing is not null)
        {
            await connection.ExecuteAsync("DELETE FROM DailyPlanItems WHERE DailyPlanId = ?", existing.Id);
            await connection.DeleteAsync(existing);
        }

        await connection.InsertAsync(plan.ToRecord());
        foreach (var item in items)
        {
            ct.ThrowIfCancellationRequested();
            await connection.InsertAsync(item.ToRecord());
        }
    }

    public async Task<(DailyPlan Plan, IReadOnlyList<DailyPlanItem> Items)?> GetByDateAsync(
        DateOnly date,
        CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var dateText = date.ToString("yyyy-MM-dd");
        var row = await connection.Table<DailyPlanRecord>()
            .Where(x => x.PlanDate == dateText)
            .FirstOrDefaultAsync();
        if (row is null) return null;

        var items = await connection.Table<DailyPlanItemRecord>()
            .Where(x => x.DailyPlanId == row.Id)
            .OrderBy(x => x.Rank)
            .ToListAsync();
        return (row.ToDomain(), items.Select(x => x.ToDomain()).ToArray());
    }

    public async Task<IReadOnlyList<(DailyPlan Plan, IReadOnlyList<DailyPlanItem> Items)>> GetRangeAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var fromText = from.ToString("yyyy-MM-dd");
        var toText = to.ToString("yyyy-MM-dd");
        var allPlanRows = await connection.Table<DailyPlanRecord>()
            .OrderBy(x => x.PlanDate)
            .ToListAsync();
        var planRows = allPlanRows
            .Where(x => string.CompareOrdinal(x.PlanDate, fromText) >= 0 && string.CompareOrdinal(x.PlanDate, toText) <= 0)
            .ToArray();
        var result = new List<(DailyPlan Plan, IReadOnlyList<DailyPlanItem> Items)>();
        foreach (var planRow in planRows)
        {
            var itemRows = await connection.Table<DailyPlanItemRecord>()
                .Where(x => x.DailyPlanId == planRow.Id)
                .OrderBy(x => x.Rank)
                .ToListAsync();
            result.Add((planRow.ToDomain(), itemRows.Select(x => x.ToDomain()).ToArray()));
        }
        return result;
    }
}

public sealed class WeeklyReviewRepository(LifeOsDatabase database) : IWeeklyReviewRepository
{
    public async Task UpsertAsync(WeeklyReview review, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var weekStartDateText = review.WeekStartDate.ToString("yyyy-MM-dd");
        var old = await connection.Table<WeeklyReviewRecord>()
            .Where(x => x.WeekStartDate == weekStartDateText)
            .FirstOrDefaultAsync();
        if (old is not null) await connection.DeleteAsync(old);
        await connection.InsertAsync(review.ToRecord());
    }

    public async Task<IReadOnlyList<WeeklyReview>> GetRecentAsync(int count, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var rows = await connection.Table<WeeklyReviewRecord>()
            .OrderByDescending(x => x.WeekStartDate)
            .Take(count)
            .ToListAsync();
        return rows.Select(x => x.ToDomain()).ToArray();
    }
}

public sealed class LifeBalanceRepository(LifeOsDatabase database) : ILifeBalanceRepository
{
    public async Task UpsertAsync(LifeBalanceSnapshot snapshot, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var snapshotDateText = snapshot.SnapshotDate.ToString("yyyy-MM-dd");
        var old = await connection.Table<LifeBalanceRecord>()
            .Where(x => x.SnapshotDate == snapshotDateText)
            .FirstOrDefaultAsync();
        if (old is not null) await connection.DeleteAsync(old);
        await connection.InsertAsync(snapshot.ToRecord());
    }

    public async Task<LifeBalanceSnapshot?> GetLatestAsync(CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var row = await connection.Table<LifeBalanceRecord>()
            .OrderByDescending(x => x.SnapshotDate)
            .FirstOrDefaultAsync();
        return row?.ToDomain();
    }
}

public sealed class MemoryRepository(LifeOsDatabase database) : IMemoryRepository
{
    public async Task<IReadOnlyList<MemoryNode>> GetNodesAsync(
        bool includeExpired,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var rows = await connection.Table<MemoryNodeRecord>()
            .Where(x => x.DeletedAtUtcMs == null)
            .OrderByDescending(x => x.UpdatedAtUtcMs)
            .ToListAsync();
        var nodes = rows.Select(x => x.ToDomain());
        return (includeExpired ? nodes : nodes.Where(x => x.IsActiveAt(utcNow))).ToArray();
    }

    public async Task<MemoryNode?> GetNodeByIdAsync(Guid id, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var row = await connection.FindAsync<MemoryNodeRecord>(id.ToString("D"));
        return row is null || row.DeletedAtUtcMs.HasValue ? null : row.ToDomain();
    }

    public async Task<IReadOnlySet<Guid>> GetDeletedNodeIdsAsync(CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var rows = await connection.Table<MemoryNodeRecord>()
            .Where(x => x.DeletedAtUtcMs != null)
            .ToListAsync();
        return rows
            .Select(x => Guid.TryParse(x.Id, out var id) ? id : Guid.Empty)
            .Where(x => x != Guid.Empty)
            .ToHashSet();
    }

    public async Task UpsertNodeAsync(MemoryNode node, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        await connection.InsertOrReplaceAsync(node.ToRecord());
    }

    public async Task<IReadOnlyList<MemoryEdge>> GetEdgesAsync(CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var rows = await connection.Table<MemoryEdgeRecord>()
            .Where(x => x.DeletedAtUtcMs == null)
            .ToListAsync();
        return rows.Select(x => x.ToDomain()).ToArray();
    }

    public async Task<MemoryEdge?> FindEdgeAsync(
        Guid sourceNodeId,
        Guid targetNodeId,
        MemoryRelationType relationType,
        bool includeDeleted,
        CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var sourceId = sourceNodeId.ToString("D");
        var targetId = targetNodeId.ToString("D");
        var relationValue = (int)relationType;
        var query = connection.Table<MemoryEdgeRecord>()
            .Where(x =>
                x.SourceNodeId == sourceId &&
                x.TargetNodeId == targetId &&
                x.RelationType == relationValue);
        if (!includeDeleted)
        {
            query = query.Where(x => x.DeletedAtUtcMs == null);
        }

        var row = await query.FirstOrDefaultAsync();
        return row?.ToDomain();
    }

    public async Task UpsertEdgeAsync(MemoryEdge edge, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        await connection.InsertOrReplaceAsync(edge.ToRecord());
    }
}

public sealed class CoachRepository(LifeOsDatabase database) : ICoachRepository
{
    public async Task<IReadOnlyList<HabitCoachProgram>> GetProgramsAsync(CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var rows = await connection.Table<HabitCoachProgramRecord>()
            .Where(x => x.DeletedAtUtcMs == null)
            .OrderByDescending(x => x.StartedAtUtcMs)
            .ToListAsync();
        return rows.Select(x => x.ToDomain()).ToArray();
    }

    public async Task<HabitCoachProgram?> GetProgramByHabitIdAsync(Guid habitId, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var habitIdText = habitId.ToString("D");
        var row = await connection.Table<HabitCoachProgramRecord>()
            .Where(x => x.HabitId == habitIdText && x.DeletedAtUtcMs == null)
            .FirstOrDefaultAsync();
        return row?.ToDomain();
    }

    public async Task UpsertProgramAsync(HabitCoachProgram program, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        await connection.InsertOrReplaceAsync(program.ToRecord());
    }

    public async Task<CoachMission?> GetMissionAsync(Guid programId, DateOnly date, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var programIdText = programId.ToString("D");
        var scheduledDateText = date.ToString("yyyy-MM-dd");
        var row = await connection.Table<CoachMissionRecord>()
            .Where(x => x.ProgramId == programIdText &&
                        x.ScheduledDate == scheduledDateText &&
                        x.DeletedAtUtcMs == null)
            .FirstOrDefaultAsync();
        return row?.ToDomain();
    }

    public async Task<IReadOnlyList<CoachMission>> GetMissionsAsync(
        Guid programId,
        DateOnly from,
        DateOnly to,
        CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var rows = await connection.QueryAsync<CoachMissionRecord>(
            "SELECT * FROM CoachMissions WHERE ProgramId = ? AND ScheduledDate >= ? AND ScheduledDate <= ? AND DeletedAtUtcMs IS NULL ORDER BY ScheduledDate",
            programId.ToString("D"), from.ToString("yyyy-MM-dd"), to.ToString("yyyy-MM-dd"));
        return rows.Select(x => x.ToDomain()).ToArray();
    }

    public async Task UpsertMissionAsync(CoachMission mission, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        await connection.InsertOrReplaceAsync(mission.ToRecord());
    }
}

public sealed class DailyCheckInRepository(LifeOsDatabase database) : IDailyCheckInRepository
{
    public async Task<DailyCheckIn?> GetByDateAsync(DateOnly date, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var dateText = date.ToString("yyyy-MM-dd");
        var row = await connection.Table<DailyCheckInRecord>()
            .Where(x => x.Date == dateText && x.DeletedAtUtcMs == null)
            .FirstOrDefaultAsync();
        return row?.ToDomain();
    }

    public async Task<IReadOnlyList<DailyCheckIn>> GetRangeAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var fromText = from.ToString("yyyy-MM-dd");
        var toText = to.ToString("yyyy-MM-dd");
        var allRows = await connection.Table<DailyCheckInRecord>()
            .Where(x => x.DeletedAtUtcMs == null)
            .OrderBy(x => x.Date)
            .ToListAsync();
        return allRows
            .Where(x => string.CompareOrdinal(x.Date, fromText) >= 0 && string.CompareOrdinal(x.Date, toText) <= 0)
            .Select(x => x.ToDomain())
            .ToArray();
    }

    public async Task UpsertAsync(DailyCheckIn checkIn, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        await connection.InsertOrReplaceAsync(checkIn.ToRecord());
    }
}

public sealed class UserProfileRepository(LifeOsDatabase database) : IUserProfileRepository
{
    public async Task<LocalUserProfile?> GetAsync(CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var row = await connection.Table<LocalUserProfileRecord>()
            .Where(x => x.DeletedAtUtcMs == null)
            .OrderByDescending(x => x.UpdatedAtUtcMs)
            .FirstOrDefaultAsync();
        return row?.ToDomain();
    }

    public async Task UpsertAsync(LocalUserProfile profile, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        await connection.InsertOrReplaceAsync(profile.ToRecord());
    }
}

public sealed class LifeWheelRepository(LifeOsDatabase database) : ILifeWheelRepository
{
    public async Task<IReadOnlyList<LifeWheelAssessment>> GetLatestAsync(CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var latestRow = await connection.Table<LifeWheelAssessmentRecord>()
            .Where(x => x.DeletedAtUtcMs == null)
            .OrderByDescending(x => x.AssessmentDate)
            .FirstOrDefaultAsync();
        var latestDate = latestRow?.AssessmentDate ?? string.Empty;
        if (string.IsNullOrWhiteSpace(latestDate))
        {
            return Array.Empty<LifeWheelAssessment>();
        }
        var rows = await connection.Table<LifeWheelAssessmentRecord>()
            .Where(x => x.AssessmentDate == latestDate && x.DeletedAtUtcMs == null)
            .OrderBy(x => x.Domain)
            .ToListAsync();
        return rows.Select(x => x.ToDomain()).ToArray();
    }

    public async Task<IReadOnlyList<LifeWheelAssessment>> GetHistoryAsync(int assessmentCount, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var rows = await connection.Table<LifeWheelAssessmentRecord>()
            .Where(x => x.DeletedAtUtcMs == null)
            .OrderByDescending(x => x.AssessmentDate)
            .ToListAsync();
        var dates = rows.Select(x => x.AssessmentDate).Distinct().Take(Math.Clamp(assessmentCount, 1, 24)).ToHashSet();
        return rows.Where(x => dates.Contains(x.AssessmentDate)).Select(x => x.ToDomain()).ToArray();
    }

    public async Task ReplaceAsync(DateOnly date, IReadOnlyList<LifeWheelAssessment> assessments, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var dateText = date.ToString("yyyy-MM-dd");
        await connection.ExecuteAsync("DELETE FROM LifeWheelAssessments WHERE AssessmentDate = ?", dateText);
        foreach (var assessment in assessments)
        {
            ct.ThrowIfCancellationRequested();
            await connection.InsertAsync(assessment.ToRecord());
        }
    }
}

public sealed class PerformanceSnapshotRepository(LifeOsDatabase database) : IPerformanceSnapshotRepository
{
    public async Task<PerformanceSnapshot?> GetLatestAsync(CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var row = await connection.Table<PerformanceSnapshotRecord>()
            .Where(x => x.DeletedAtUtcMs == null)
            .OrderByDescending(x => x.SnapshotDate)
            .FirstOrDefaultAsync();
        return row?.ToDomain();
    }

    public async Task UpsertAsync(PerformanceSnapshot snapshot, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var dateText = snapshot.SnapshotDate.ToString("yyyy-MM-dd");
        var old = await connection.Table<PerformanceSnapshotRecord>()
            .Where(x => x.SnapshotDate == dateText)
            .FirstOrDefaultAsync();
        if (old is not null)
        {
            await connection.DeleteAsync(old);
        }
        await connection.InsertAsync(snapshot.ToRecord());
    }
}
