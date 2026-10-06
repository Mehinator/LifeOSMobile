using LifeOS.Application.Abstractions;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Vault;

public sealed record VaultSyncReport(
    int Exported,
    int Imported,
    int Updated,
    int Overwritten,
    int Trashed,
    IReadOnlyList<string> Problems);

/// <summary>
/// Two-way sync between the memory database and a user-chosen folder of Markdown files (an Obsidian vault works as-is).
/// The folder is the user's own storage, so it can live in any cloud-synced directory.
///
/// Rules:
///  - A file is the same memory as a node when their ids match; the newer side wins (file modified time vs. node UpdatedAt).
///  - A Markdown file without an id is a note the user wrote; it becomes a confirmed memory and gets an id.
///  - A memory deleted in the app moves its file to ".trash" instead of deleting it.
/// </summary>
public sealed class VaultSyncService(IMemoryRepository memories, IClock clock)
{
    public const string MemoriesFolder = "Memories";
    public const string TrashFolder = ".trash";

    public async Task<VaultSyncReport> SyncAsync(string vaultRoot, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(vaultRoot))
        {
            throw new ArgumentException("A vault folder is required.", nameof(vaultRoot));
        }

        var root = Path.GetFullPath(vaultRoot);
        var memoriesDir = Path.Combine(root, MemoriesFolder);
        Directory.CreateDirectory(memoriesDir);

        var now = clock.UtcNow;
        var problems = new List<string>();
        int exported = 0, imported = 0, updated = 0, overwritten = 0, trashed = 0;

        var nodes = (await memories.GetNodesAsync(true, now, ct))
            .Where(IsVaultKind)
            .ToDictionary(x => x.Id);
        var deletedIds = await memories.GetDeletedNodeIdsAsync(ct);
        var filesById = new Dictionary<Guid, string>();

        foreach (var path in Directory.EnumerateFiles(memoriesDir, "*.md", SearchOption.AllDirectories))
        {
            ct.ThrowIfCancellationRequested();
            if (IsInTrash(memoriesDir, path))
            {
                continue;
            }

            try
            {
                var text = await File.ReadAllTextAsync(path, ct);
                var document = MemoryMarkdown.Parse(text, Path.GetFileNameWithoutExtension(path));
                if (document is null)
                {
                    continue;
                }

                var fileTime = new DateTimeOffset(File.GetLastWriteTimeUtc(path), TimeSpan.Zero);

                if (document.Id is not { } id)
                {
                    var created = ToNode(document, Guid.NewGuid(), now, now, forceConfirmed: true);
                    await memories.UpsertNodeAsync(created, ct);
                    nodes[created.Id] = created;
                    filesById[created.Id] = path;
                    await WriteAtomicAsync(path, MemoryMarkdown.Serialize(created), ct);
                    imported++;
                    continue;
                }

                if (!filesById.TryAdd(id, path))
                {
                    problems.Add($"Duplicate memory id in {RelativePath(root, path)}; the first file was kept.");
                    continue;
                }

                if (deletedIds.Contains(id))
                {
                    MoveToTrash(root, path);
                    filesById.Remove(id);
                    trashed++;
                    continue;
                }

                if (!nodes.TryGetValue(id, out var node))
                {
                    // Created on another device or by another tool: bring it in with its own id.
                    var rehydrated = ToNode(document, id, document.RecordedAtUtc ?? now, now, forceConfirmed: false);
                    await memories.UpsertNodeAsync(rehydrated, ct);
                    nodes[id] = rehydrated;
                    imported++;
                    continue;
                }

                if (text.Replace("\r\n", "\n") == MemoryMarkdown.Serialize(node))
                {
                    continue;
                }

                if (fileTime > node.UpdatedAtUtc)
                {
                    ApplyDocument(node, document, now);
                    await memories.UpsertNodeAsync(node, ct);
                    updated++;
                }
                else
                {
                    await WriteAtomicAsync(path, MemoryMarkdown.Serialize(node), ct);
                    overwritten++;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                problems.Add($"{RelativePath(root, path)}: {ex.Message}");
            }
        }

        foreach (var node in nodes.Values.Where(x => !x.IsDeleted && !filesById.ContainsKey(x.Id)))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var path = UniquePath(memoriesDir, node);
                await WriteAtomicAsync(path, MemoryMarkdown.Serialize(node), ct);
                exported++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                problems.Add($"{node.Title}: {ex.Message}");
            }
        }

        return new VaultSyncReport(exported, imported, updated, overwritten, trashed, problems);
    }

    private static bool IsVaultKind(MemoryNode node) =>
        node.Kind is not (MemoryKind.LifeArea or MemoryKind.Task or MemoryKind.Goal or MemoryKind.Habit);

    // A user confirming a stored inference in the file means it is no longer a bare inference.
    private static FactStatus EffectiveFactStatus(VaultMemoryDocument document, bool confirmed) =>
        document.FactStatus == FactStatus.Inference && confirmed ? FactStatus.ConfirmedInference : document.FactStatus;

    private static MemoryNode ToNode(
        VaultMemoryDocument document,
        Guid id,
        DateTimeOffset recordedAt,
        DateTimeOffset now,
        bool forceConfirmed)
    {
        var confirmed = forceConfirmed || document.IsUserConfirmed;
        return MemoryNode.Rehydrate(
            id,
            document.Title,
            document.OriginalText,
            document.Summary,
            document.Kind,
            EffectiveFactStatus(document, confirmed),
            document.Scope,
            document.Sensitivity,
            document.Importance,
            document.Confidence,
            recordedAt,
            document.OccurredAtUtc,
            recordedAt,
            document.ValidUntilUtc,
            confirmed ? now : null,
            confirmed,
            recordedAt,
            now,
            null);
    }

    private static void ApplyDocument(MemoryNode node, VaultMemoryDocument document, DateTimeOffset now) =>
        node.Update(
            document.Title,
            document.OriginalText,
            document.Summary,
            document.Kind,
            EffectiveFactStatus(document, document.IsUserConfirmed),
            document.Scope,
            document.Sensitivity,
            document.Importance,
            document.Confidence,
            document.OccurredAtUtc,
            node.ValidFromUtc,
            document.ValidUntilUtc,
            document.IsUserConfirmed,
            now);

    private static bool IsInTrash(string memoriesDir, string path) =>
        Path.GetRelativePath(memoriesDir, path)
            .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Contains(TrashFolder);

    private static string RelativePath(string root, string path) => Path.GetRelativePath(root, path);

    private static void MoveToTrash(string root, string path)
    {
        var trashDir = Path.Combine(root, TrashFolder);
        Directory.CreateDirectory(trashDir);
        var target = Path.Combine(trashDir, Path.GetFileName(path));
        if (File.Exists(target))
        {
            target = Path.Combine(trashDir, $"{DateTime.UtcNow:yyyyMMddHHmmss}-{Path.GetFileName(path)}");
        }
        File.Move(path, target);
    }

    private static string UniquePath(string memoriesDir, MemoryNode node)
    {
        var slug = Slug(node.Title);
        var name = $"{slug}-{node.Id.ToString("N")[..8]}.md";
        return Path.Combine(memoriesDir, name);
    }

    public static string Slug(string title)
    {
        var chars = title.Trim().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray();
        var slug = string.Join('-', new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
        if (slug.Length > 40)
        {
            slug = slug[..40].TrimEnd('-');
        }
        return slug.Length == 0 ? "memory" : slug;
    }

    private static async Task WriteAtomicAsync(string path, string content, CancellationToken ct)
    {
        var temp = path + ".tmp";
        await File.WriteAllTextAsync(temp, content, new System.Text.UTF8Encoding(false), ct);
        File.Move(temp, path, overwrite: true);
    }
}
