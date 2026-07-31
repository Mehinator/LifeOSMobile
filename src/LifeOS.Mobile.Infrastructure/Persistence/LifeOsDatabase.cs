using SQLite;

namespace LifeOS.Mobile.Infrastructure.Persistence;

public sealed class LifeOsDatabase : IDisposable
{
    private const int CurrentSchemaVersion = 7;
    private readonly SQLiteAsyncConnection _connection;
    private readonly string _databasePath;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private bool _initialized;

    public LifeOsDatabase(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
        {
            throw new ArgumentException("Database path is required.", nameof(databasePath));
        }

        _databasePath = databasePath;
        _connection = new SQLiteAsyncConnection(
            databasePath,
            SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);
    }

    public async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        await InitializeAsync();
        return _connection;
    }

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        await _initializationLock.WaitAsync();
        try
        {
            if (_initialized)
            {
                return;
            }

            await CreateTablesAsync();
            await MigrateExistingDatabaseAsync();
            await CreateIndexesAsync();
            await _connection.InsertOrReplaceAsync(new SchemaVersionRecord
            {
                Version = CurrentSchemaVersion,
                AppliedAtUtcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            });
            _initialized = true;
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    private async Task CreateTablesAsync()
    {
        await _connection.CreateTableAsync<TaskRecord>();
        await _connection.CreateTableAsync<GoalRecord>();
        await _connection.CreateTableAsync<HabitRecord>();
        await _connection.CreateTableAsync<HabitCompletionRecord>();
        await _connection.CreateTableAsync<HabitActivityRecord>();
        await _connection.CreateTableAsync<BrainDumpRecord>();
        await _connection.CreateTableAsync<NoteRecord>();
        await _connection.CreateTableAsync<DailyPlanRecord>();
        await _connection.CreateTableAsync<DailyPlanItemRecord>();
        await _connection.CreateTableAsync<WeeklyReviewRecord>();
        await _connection.CreateTableAsync<LifeBalanceRecord>();
        await _connection.CreateTableAsync<MemoryNodeRecord>();
        await _connection.CreateTableAsync<MemoryEdgeRecord>();
        await _connection.CreateTableAsync<HabitCoachProgramRecord>();
        await _connection.CreateTableAsync<CoachMissionRecord>();
        await _connection.CreateTableAsync<DailyCheckInRecord>();
        await _connection.CreateTableAsync<LocalUserProfileRecord>();
        await _connection.CreateTableAsync<LifeWheelAssessmentRecord>();
        await _connection.CreateTableAsync<PerformanceSnapshotRecord>();
        await _connection.CreateTableAsync<SchemaVersionRecord>();
    }

    private async Task MigrateExistingDatabaseAsync()
    {
        // sqlite-net does not add columns when CreateTableAsync is called for an existing table.
        // These idempotent migrations preserve data created by LifeOS 0.2.x.
        await AddColumnIfMissingAsync("Tasks", "EstimatedMinutes", "INTEGER NOT NULL DEFAULT 30");
        await AddColumnIfMissingAsync("Tasks", "MinimumSessionMinutes", "INTEGER NOT NULL DEFAULT 10");
        await AddColumnIfMissingAsync("Tasks", "CanBeSplit", "INTEGER NOT NULL DEFAULT 1");
        await AddColumnIfMissingAsync("Tasks", "PreferredTimeOfDay", "INTEGER NOT NULL DEFAULT 0");
        await AddColumnIfMissingAsync("Tasks", "RequiredEnergy", "INTEGER NOT NULL DEFAULT 1");
        await AddColumnIfMissingAsync("DailyPlans", "ProviderName", "TEXT NOT NULL DEFAULT ''");
        await AddColumnIfMissingAsync("DailyPlanItems", "PlannedMinutes", "INTEGER NOT NULL DEFAULT 0");
        await AddColumnIfMissingAsync("WeeklyReviews", "ProviderName", "TEXT NOT NULL DEFAULT ''");

        await _connection.ExecuteAsync(
            "INSERT OR IGNORE INTO HabitActivities " +
            "(Id, CreatedAtUtcMs, UpdatedAtUtcMs, DeletedAtUtcMs, HabitId, ActivityDate, Resolution, RecordedAtUtcMs) " +
            "SELECT Id, CreatedAtUtcMs, UpdatedAtUtcMs, DeletedAtUtcMs, HabitId, CompletionDate, 1, CompletedAtUtcMs " +
            "FROM HabitCompletions WHERE DeletedAtUtcMs IS NULL;");

        await _connection.ExecuteAsync(
            "UPDATE DailyPlanItems " +
            "SET PlannedMinutes = CASE WHEN ItemType = 2 THEN 10 ELSE 30 END " +
            "WHERE PlannedMinutes <= 0;");
    }

    private async Task AddColumnIfMissingAsync(string tableName, string columnName, string definition)
    {
        var columns = await _connection.QueryAsync<TableColumnInfo>($"PRAGMA table_info([{tableName}]);");
        if (columns.Any(x => string.Equals(x.Name, columnName, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        await _connection.ExecuteAsync($"ALTER TABLE [{tableName}] ADD COLUMN [{columnName}] {definition};");
    }

    private async Task CreateIndexesAsync()
    {
        await _connection.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_HabitCompletion_HabitDate ON HabitCompletions(HabitId, CompletionDate);");
        await _connection.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_HabitActivity_HabitDate ON HabitActivities(HabitId, ActivityDate);");
        await _connection.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_DailyPlan_PlanDate ON DailyPlans(PlanDate);");
        await _connection.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_WeeklyReview_WeekStart ON WeeklyReviews(WeekStartDate);");
        await _connection.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_LifeBalance_Date ON LifeBalanceSnapshots(SnapshotDate);");
        await _connection.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_MemoryEdge_NodesRelation ON MemoryEdges(SourceNodeId, TargetNodeId, RelationType);");
        await _connection.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_HabitCoachProgram_Habit ON HabitCoachPrograms(HabitId);");
        await _connection.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_CoachMission_ProgramDate ON CoachMissions(ProgramId, ScheduledDate);");
        await _connection.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_DailyCheckIn_Date ON DailyCheckIns(Date);");
        await _connection.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_LifeWheel_DateDomain ON LifeWheelAssessments(AssessmentDate, Domain);");
        await _connection.ExecuteAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_PerformanceSnapshot_Date ON PerformanceSnapshots(SnapshotDate);");
    }


    public string DatabasePath => _databasePath;

    public async Task<IReadOnlyDictionary<string, int>> GetTableCountsAsync()
    {
        var connection = await GetConnectionAsync();
        var names = new[]
        {
            "Tasks", "Goals", "Habits", "HabitActivities", "DailyPlans", "DailyPlanItems",
            "WeeklyReviews", "LifeBalanceSnapshots", "MemoryNodes", "MemoryEdges",
            "HabitCoachPrograms", "CoachMissions", "DailyCheckIns", "LocalUserProfiles",
            "LifeWheelAssessments", "PerformanceSnapshots"
        };
        var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in names)
        {
            var count = await connection.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM [{name}] WHERE DeletedAtUtcMs IS NULL;");
            result[name] = count;
        }
        return result;
    }

    public async Task<string> CreateBackupAsync()
    {
        await InitializeAsync();
        var backupDirectory = Path.Combine(Path.GetDirectoryName(_databasePath) ?? AppContext.BaseDirectory, "backups");
        Directory.CreateDirectory(backupDirectory);
        var backupPath = Path.Combine(backupDirectory, $"zistara-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.db3");
        await _connection.ExecuteAsync("PRAGMA wal_checkpoint(FULL);");
        File.Copy(_databasePath, backupPath, true);
        return backupPath;
    }

    public void Dispose() => _initializationLock.Dispose();

    private sealed class TableColumnInfo
    {
        [Column("name")]
        public string Name { get; set; } = string.Empty;
    }
}
