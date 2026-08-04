using System.Text.Json;
using LifeOS.Application.Abstractions;
using LifeOS.Application.Models;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Services;

public sealed class BrainDumpService(
    IBrainDumpRepository entries,
    ITaskRepository tasks,
    IGoalRepository goals,
    IHabitRepository habits,
    INoteRepository notes,
    MemoryService memories,
    IBrainDumpClassifier classifier,
    IClock clock)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public Task<IReadOnlyList<BrainDumpEntry>> GetRecentAsync(
        int count = 20,
        CancellationToken ct = default) =>
        entries.GetRecentAsync(Math.Clamp(count, 1, 100), ct);

    public Task<BrainDumpEntry?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        entries.GetByIdAsync(id, ct);

    public async Task<IReadOnlyList<QuickCaptureSuggestion>> GetPendingSuggestionsAsync(
        int count = 5,
        CancellationToken ct = default)
    {
        var recent = await entries.GetRecentAsync(Math.Clamp(count * 3, 5, 50), ct);
        return recent
            .Where(x => x.ProcessingStatus == BrainDumpProcessingStatus.Suggested)
            .Take(count)
            .Select(ReadSuggestion)
            .ToArray();
    }

    public async Task<BrainDumpEntry> CaptureAsync(string text, CancellationToken ct = default)
    {
        var entry = new BrainDumpEntry(text, clock.UtcNow);
        await entries.UpsertAsync(entry, ct);
        return entry;
    }

    public async Task<QuickCaptureSuggestion?> AnalyzeAsync(
        Guid entryId,
        string language,
        CancellationToken ct = default)
    {
        var entry = await entries.GetByIdAsync(entryId, ct)
            ?? throw new KeyNotFoundException("Capture not found.");

        try
        {
            var advice = await classifier.ClassifyAsync(entry.RawText, language, ct);
            var normalized = NormalizeSuggestion(entry, advice);
            entry.MarkSuggested(
                normalized.Classification,
                normalized.Confidence,
                normalized.Provider,
                JsonSerializer.Serialize(normalized, JsonOptions),
                clock.UtcNow);
            await entries.UpsertAsync(entry, ct);
            return normalized;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The raw capture is already durable. AI failure must never lose it.
            entry.MarkFailed(ex.Message, clock.UtcNow);
            await entries.UpsertAsync(entry, ct);
            return null;
        }
    }

    public async Task<QuickCaptureAcceptResult> AcceptSuggestionAsync(
        Guid entryId,
        BrainDumpClassification? selectedClassification = null,
        CancellationToken ct = default)
    {
        var entry = await entries.GetByIdAsync(entryId, ct)
            ?? throw new KeyNotFoundException("Capture not found.");
        var suggestion = ReadSuggestion(entry);
        var classification = selectedClassification ?? suggestion.Classification;
        var entityId = await CreateEntityAsync(entry.RawText, suggestion, classification, ct);

        entry.MarkProcessed(
            classification,
            suggestion.Confidence,
            entityId,
            classification.ToString(),
            suggestion.Provider,
            clock.UtcNow);
        await entries.UpsertAsync(entry, ct);
        return new QuickCaptureAcceptResult(entry, entityId, classification, suggestion.Title);
    }

    public async Task IgnoreSuggestionAsync(Guid entryId, CancellationToken ct = default)
    {
        var entry = await entries.GetByIdAsync(entryId, ct)
            ?? throw new KeyNotFoundException("Capture not found.");
        entry.MarkIgnored(clock.UtcNow);
        await entries.UpsertAsync(entry, ct);
    }

    // Backward-compatible path used by the full Brain Dump page.
    public async Task<BrainDumpProcessResult> ProcessAsync(
        string text,
        string language,
        CancellationToken ct = default)
    {
        var entry = await CaptureAsync(text, ct);
        var suggestion = await AnalyzeAsync(entry.Id, language, ct)
            ?? new QuickCaptureSuggestion(
                entry.Id,
                entry.RawText,
                BrainDumpClassification.Note,
                ShortTitle(entry.RawText),
                null,
                TaskPriority.Medium,
                null,
                0m,
                "Local rules");
        var accepted = await AcceptSuggestionAsync(entry.Id, suggestion.Classification, ct);
        return new BrainDumpProcessResult(
            accepted.Entry,
            accepted.CreatedEntityId,
            accepted.Classification,
            accepted.Title);
    }

    private async Task<Guid> CreateEntityAsync(
        string originalText,
        QuickCaptureSuggestion suggestion,
        BrainDumpClassification classification,
        CancellationToken ct)
    {
        switch (classification)
        {
            case BrainDumpClassification.Task:
            {
                var task = new TaskItem(
                    suggestion.Title,
                    suggestion.Priority,
                    clock.UtcNow,
                    lifeArea: suggestion.LifeArea,
                    description: suggestion.Description);
                await tasks.UpsertAsync(task, ct);
                return task.Id;
            }
            case BrainDumpClassification.Goal:
            {
                var goal = new Goal(
                    suggestion.Title,
                    3,
                    clock.UtcNow,
                    suggestion.LifeArea ?? LifeArea.PersonalDevelopmentSpirituality,
                    description: suggestion.Description);
                await goals.UpsertAsync(goal, ct);
                return goal.Id;
            }
            case BrainDumpClassification.Habit:
            {
                var habit = new Habit(
                    suggestion.Title,
                    suggestion.LifeArea ?? LifeArea.PersonalDevelopmentSpirituality,
                    clock.LocalToday,
                    clock.UtcNow,
                    suggestion.Description);
                await habits.UpsertAsync(habit, ct);
                return habit.Id;
            }
            case BrainDumpClassification.Memory:
            {
                var memory = await memories.CreateExplicitAsync(
                    suggestion.Title,
                    originalText,
                    suggestion.Description ?? suggestion.Title,
                    MemoryKind.Memory,
                    MemoryScope.LongTerm,
                    MemorySensitivity.Private,
                    3,
                    null,
                    null,
                    ct);
                return memory.Id;
            }
            case BrainDumpClassification.Concern:
            {
                var concern = new NoteItem(
                    suggestion.Title,
                    originalText,
                    clock.UtcNow);
                await notes.UpsertAsync(concern, ct);
                return concern.Id;
            }
            default:
            {
                var note = new NoteItem(
                    suggestion.Title,
                    originalText,
                    clock.UtcNow);
                await notes.UpsertAsync(note, ct);
                return note.Id;
            }
        }
    }

    private static QuickCaptureSuggestion NormalizeSuggestion(
        BrainDumpEntry entry,
        ClassificationAdvice advice) =>
        new(
            entry.Id,
            entry.RawText,
            advice.Classification,
            string.IsNullOrWhiteSpace(advice.Title) ? ShortTitle(entry.RawText) : advice.Title.Trim(),
            string.IsNullOrWhiteSpace(advice.Description) ? null : advice.Description.Trim(),
            advice.Priority,
            advice.LifeArea,
            Math.Clamp(advice.Confidence, 0m, 1m),
            string.IsNullOrWhiteSpace(advice.Provider) ? "Local rules" : advice.Provider.Trim());

    private static QuickCaptureSuggestion ReadSuggestion(BrainDumpEntry entry)
    {
        if (!string.IsNullOrWhiteSpace(entry.SuggestionJson))
        {
            try
            {
                var value = JsonSerializer.Deserialize<QuickCaptureSuggestion>(entry.SuggestionJson, JsonOptions);
                if (value is not null)
                {
                    return value;
                }
            }
            catch (JsonException)
            {
            }
        }

        return new QuickCaptureSuggestion(
            entry.Id,
            entry.RawText,
            entry.Classification ?? BrainDumpClassification.Note,
            ShortTitle(entry.RawText),
            null,
            TaskPriority.Medium,
            null,
            entry.ClassificationConfidence ?? 0m,
            entry.AiProvider ?? "Local rules");
    }

    private static string ShortTitle(string text) =>
        text.Length <= 80 ? text : $"{text[..77]}...";
}
