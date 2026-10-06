using LifeOS.Application.Abstractions;
using LifeOS.Application.Vault;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;
using Xunit;

namespace LifeOS.Application.Tests;

public sealed class MemoryVaultTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 10, 6, 12, 0, 0, TimeSpan.Zero);
    private readonly string _root = Path.Combine(Path.GetTempPath(), "zistara-vault-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, true);
        }
    }

    private static MemoryNode Node(
        string title,
        string text,
        string? summary = null,
        MemoryKind kind = MemoryKind.Preference,
        FactStatus fact = FactStatus.ExplicitFact,
        MemorySensitivity sensitivity = MemorySensitivity.Private,
        int importance = 3,
        bool confirmed = true,
        DateTimeOffset? updated = null)
    {
        var recorded = Now.AddDays(-10);
        return MemoryNode.Rehydrate(
            Guid.NewGuid(), title, text, summary ?? title, kind, fact, MemoryScope.LongTerm, sensitivity,
            importance, 1m, recorded, null, recorded, null, confirmed ? recorded : null, confirmed,
            recorded, updated ?? Now.AddDays(-5), null);
    }

    [Fact]
    public void Markdown_round_trips_persian_text_and_special_characters()
    {
        var node = Node("ترجیح: قهوه \"تلخ\"", "صبح‌ها قهوه تلخ می‌خورم.\n\nخط دوم: با دو نقطه", "قهوه تلخ");

        var parsed = MemoryMarkdown.Parse(MemoryMarkdown.Serialize(node), "x");

        Assert.NotNull(parsed);
        Assert.Equal(node.Id, parsed.Id);
        Assert.Equal(node.Title, parsed.Title);
        Assert.Equal(node.OriginalText, parsed.OriginalText);
        Assert.Equal("قهوه تلخ", parsed.Summary);
        Assert.Equal(MemoryKind.Preference, parsed.Kind);
        Assert.True(parsed.IsUserConfirmed);
    }

    [Fact]
    public void Plain_obsidian_note_becomes_a_confirmed_explicit_memory()
    {
        var parsed = MemoryMarkdown.Parse("# Reading list\n\nFinish Deep Work this month.", "fallback");

        Assert.NotNull(parsed);
        Assert.Null(parsed.Id);
        Assert.Equal("Reading list", parsed.Title);
        Assert.Equal("Finish Deep Work this month.", parsed.OriginalText);
        Assert.Equal(FactStatus.ExplicitFact, parsed.FactStatus);
        Assert.True(parsed.IsUserConfirmed);
    }

    [Fact]
    public void Retrieval_finds_relevant_persian_memory_despite_suffixes_and_zwnj()
    {
        var coffee = Node("قهوه", "صبح‌ها قهوه تلخ دوست دارم", importance: 2);
        var gym = Node("باشگاه", "سه روز در هفته باشگاه می‌روم", importance: 5);
        var sleep = Node("خواب", "ساعت ۱۱ شب می‌خوابم", importance: 4);

        var result = MemoryRetrieval.Rank(new[] { gym, sleep, coffee }, "امروز چه قهوه‌ای بخورم؟", Now);

        Assert.Equal(coffee.Id, result[0].Node.Id);
        Assert.False(result[0].IsFallback);
    }

    [Fact]
    public void Retrieval_never_returns_unconfirmed_inferences_or_sensitive_memories()
    {
        var inference = Node("Moving abroad", "Wants to migrate", fact: FactStatus.Inference, confirmed: false);
        var sensitive = Node("Therapy notes", "migrate anxiety details", sensitivity: MemorySensitivity.Sensitive);
        var ok = Node("Relocation plan", "Considering a move next year");

        var result = MemoryRetrieval.Rank(new[] { inference, sensitive, ok }, "migrate move abroad", Now);

        Assert.DoesNotContain(result, x => x.Node.Id == inference.Id);
        Assert.DoesNotContain(result, x => x.Node.Id == sensitive.Id);
        Assert.Contains(result, x => x.Node.Id == ok.Id);
    }

    [Fact]
    public void Retrieval_falls_back_to_important_memories_when_nothing_matches()
    {
        var top = Node("Allergy", "Allergic to peanuts", importance: 5);
        var low = Node("Color", "Likes blue", importance: 1);

        var result = MemoryRetrieval.Rank(new[] { low, top }, "zzzz qqqq", Now, new RetrievalOptions(FallbackTake: 1));

        var only = Assert.Single(result);
        Assert.Equal(top.Id, only.Node.Id);
        Assert.True(only.IsFallback);
    }

    [Fact]
    public async Task Sync_exports_new_memories_as_markdown_files()
    {
        var repo = new FakeMemoryRepository();
        var node = Node("Coffee", "Black, no sugar");
        repo.Nodes[node.Id] = node;

        var report = await new VaultSyncService(repo, new FixedClock(Now)).SyncAsync(_root);

        Assert.Equal(1, report.Exported);
        var file = Assert.Single(Directory.GetFiles(Path.Combine(_root, "Memories"), "*.md"));
        Assert.Contains(node.Id.ToString("D"), await File.ReadAllTextAsync(file));

        var second = await new VaultSyncService(repo, new FixedClock(Now)).SyncAsync(_root);
        Assert.Equal(0, second.Exported + second.Imported + second.Updated + second.Overwritten);
    }

    [Fact]
    public async Task Sync_imports_a_newer_file_edit_into_the_memory()
    {
        var repo = new FakeMemoryRepository();
        var node = Node("Coffee", "Black, no sugar");
        repo.Nodes[node.Id] = node;
        var service = new VaultSyncService(repo, new FixedClock(Now));
        await service.SyncAsync(_root);

        var file = Directory.GetFiles(Path.Combine(_root, "Memories"), "*.md").Single();
        var edited = (await File.ReadAllTextAsync(file)).Replace("Black, no sugar", "Black, one sugar");
        await File.WriteAllTextAsync(file, edited);
        File.SetLastWriteTimeUtc(file, Now.UtcDateTime.AddHours(1));

        var report = await service.SyncAsync(_root);

        Assert.Equal(1, report.Updated);
        Assert.Equal("Black, one sugar", repo.Nodes[node.Id].OriginalText);
    }

    [Fact]
    public async Task Sync_overwrites_an_older_file_with_the_newer_app_version()
    {
        var repo = new FakeMemoryRepository();
        var node = Node("Coffee", "Black, no sugar");
        repo.Nodes[node.Id] = node;
        var service = new VaultSyncService(repo, new FixedClock(Now));
        await service.SyncAsync(_root);

        var file = Directory.GetFiles(Path.Combine(_root, "Memories"), "*.md").Single();
        File.SetLastWriteTimeUtc(file, Now.UtcDateTime.AddDays(-30));
        repo.Nodes[node.Id].Update("Coffee", "Oat milk latte", "Coffee", MemoryKind.Preference, FactStatus.ExplicitFact,
            MemoryScope.LongTerm, MemorySensitivity.Private, 3, 1m, null, null, null, true, Now);

        var report = await service.SyncAsync(_root);

        Assert.Equal(1, report.Overwritten);
        Assert.Contains("Oat milk latte", await File.ReadAllTextAsync(file));
    }

    [Fact]
    public async Task Sync_turns_a_note_without_id_into_a_confirmed_memory_and_stamps_the_file()
    {
        var repo = new FakeMemoryRepository();
        var dir = Path.Combine(_root, "Memories");
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, "ideas.md");
        await File.WriteAllTextAsync(file, "# Startup ideas\n\nA habit app that remembers.");

        var report = await new VaultSyncService(repo, new FixedClock(Now)).SyncAsync(_root);

        Assert.Equal(1, report.Imported);
        var node = Assert.Single(repo.Nodes.Values);
        Assert.True(node.IsUserConfirmed);
        Assert.Equal(FactStatus.ExplicitFact, node.FactStatus);
        Assert.Contains(node.Id.ToString("D"), await File.ReadAllTextAsync(file));
    }

    [Fact]
    public async Task Sync_moves_the_file_of_a_deleted_memory_to_trash_instead_of_deleting_it()
    {
        var repo = new FakeMemoryRepository();
        var node = Node("Coffee", "Black");
        repo.Nodes[node.Id] = node;
        var service = new VaultSyncService(repo, new FixedClock(Now));
        await service.SyncAsync(_root);

        node.SoftDelete(Now);
        var report = await service.SyncAsync(_root);

        Assert.Equal(1, report.Trashed);
        Assert.Empty(Directory.GetFiles(Path.Combine(_root, "Memories"), "*.md"));
        Assert.Single(Directory.GetFiles(Path.Combine(_root, ".trash"), "*.md"));
        Assert.True(repo.Nodes[node.Id].IsDeleted);
    }

    [Fact]
    public async Task Sync_does_not_export_mirrored_task_goal_and_habit_nodes()
    {
        var repo = new FakeMemoryRepository();
        var task = Node("Buy milk", "task mirror", kind: MemoryKind.Task);
        repo.Nodes[task.Id] = task;

        var report = await new VaultSyncService(repo, new FixedClock(Now)).SyncAsync(_root);

        Assert.Equal(0, report.Exported);
    }

    private sealed class FixedClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow => now;
        public DateTimeOffset LocalNow => now;
        public DateOnly LocalToday => DateOnly.FromDateTime(now.UtcDateTime);
        public string TimeZoneId => "UTC";
        public DateTimeOffset ToUtcStartOfDay(DateOnly localDate) => new(localDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        public DateTimeOffset ToLocal(DateTimeOffset utcDateTime) => utcDateTime;
    }

    private sealed class FakeMemoryRepository : IMemoryRepository
    {
        public Dictionary<Guid, MemoryNode> Nodes { get; } = new();

        public Task<IReadOnlyList<MemoryNode>> GetNodesAsync(bool includeExpired, DateTimeOffset utcNow, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<MemoryNode>>(Nodes.Values.Where(x => !x.IsDeleted).ToArray());

        public Task<MemoryNode?> GetNodeByIdAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Nodes.TryGetValue(id, out var n) && !n.IsDeleted ? n : null);

        public Task<IReadOnlySet<Guid>> GetDeletedNodeIdsAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlySet<Guid>>(Nodes.Values.Where(x => x.IsDeleted).Select(x => x.Id).ToHashSet());

        public Task UpsertNodeAsync(MemoryNode node, CancellationToken ct)
        {
            Nodes[node.Id] = node;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<MemoryEdge>> GetEdgesAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<MemoryEdge>>(Array.Empty<MemoryEdge>());

        public Task<MemoryEdge?> FindEdgeAsync(Guid s, Guid t, MemoryRelationType r, bool d, CancellationToken ct) =>
            Task.FromResult<MemoryEdge?>(null);

        public Task UpsertEdgeAsync(MemoryEdge edge, CancellationToken ct) => Task.CompletedTask;
    }
}
