using SQLite;

namespace LifeOS.Mobile.Infrastructure.Persistence;

public sealed class LifeOsDatabase : IDisposable
{
    private readonly SQLiteAsyncConnection _connection;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private bool _initialized;

    public LifeOsDatabase(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath)) throw new ArgumentException("Database path is required.", nameof(databasePath));
        _connection = new SQLiteAsyncConnection(databasePath,
            SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);
    }

    public async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        await InitializeAsync();
        return _connection;
    }

    public async Task InitializeAsync()
    {
        if (_initialized) return;
        await _initializationLock.WaitAsync();
        try
        {
            if (_initialized) return;
            await _connection.CreateTableAsync<TaskRecord>();
            await _connection.CreateTableAsync<GoalRecord>();
            await _connection.CreateTableAsync<HabitRecord>();
            await _connection.CreateTableAsync<HabitCompletionRecord>();
            await _connection.CreateTableAsync<BrainDumpRecord>();
            await _connection.CreateTableAsync<NoteRecord>();
            await _connection.CreateTableAsync<DailyPlanRecord>();
            await _connection.CreateTableAsync<DailyPlanItemRecord>();
            await _connection.CreateTableAsync<WeeklyReviewRecord>();
            await _connection.CreateTableAsync<LifeBalanceRecord>();
            await _connection.CreateTableAsync<SchemaVersionRecord>();
            await _connection.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_HabitCompletion_HabitDate ON HabitCompletions(HabitId, CompletionDate);");
            await _connection.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_DailyPlan_PlanDate ON DailyPlans(PlanDate);");
            await _connection.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_WeeklyReview_WeekStart ON WeeklyReviews(WeekStartDate);");
            await _connection.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_LifeBalance_Date ON LifeBalanceSnapshots(SnapshotDate);");
            await _connection.InsertOrReplaceAsync(new SchemaVersionRecord { Version = 2, AppliedAtUtcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() });
            _initialized = true;
        }
        finally { _initializationLock.Release(); }
    }
    public void Dispose() => _initializationLock.Dispose();
}
