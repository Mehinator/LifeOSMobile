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
            .Where(x => includeCompleted || x.Status != WorkItemStatus.Completed)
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
        var dateText = date.ToString("yyyy-MM-dd");
        return await connection.Table<HabitCompletionRecord>()
            .Where(x => x.HabitId == habitId.ToString("D") && x.CompletionDate == dateText)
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
}

public sealed class BrainDumpRepository(LifeOsDatabase database) : IBrainDumpRepository
{
    public async Task UpsertAsync(BrainDumpEntry entry, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        await connection.InsertOrReplaceAsync(entry.ToRecord());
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
        var row = await connection.Table<DailyPlanRecord>()
            .Where(x => x.PlanDate == date.ToString("yyyy-MM-dd"))
            .FirstOrDefaultAsync();
        if (row is null) return null;

        var items = await connection.Table<DailyPlanItemRecord>()
            .Where(x => x.DailyPlanId == row.Id)
            .OrderBy(x => x.Rank)
            .ToListAsync();
        return (row.ToDomain(), items.Select(x => x.ToDomain()).ToArray());
    }
}

public sealed class WeeklyReviewRepository(LifeOsDatabase database) : IWeeklyReviewRepository
{
    public async Task UpsertAsync(WeeklyReview review, CancellationToken ct)
    {
        var connection = await database.GetConnectionAsync();
        ct.ThrowIfCancellationRequested();
        var old = await connection.Table<WeeklyReviewRecord>()
            .Where(x => x.WeekStartDate == review.WeekStartDate.ToString("yyyy-MM-dd"))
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
        var old = await connection.Table<LifeBalanceRecord>()
            .Where(x => x.SnapshotDate == snapshot.SnapshotDate.ToString("yyyy-MM-dd"))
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
