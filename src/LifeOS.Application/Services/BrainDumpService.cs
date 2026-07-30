using LifeOS.Application.Abstractions;
using LifeOS.Application.Models;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Services;

public sealed class BrainDumpService(IBrainDumpRepository entries, ITaskRepository tasks, IGoalRepository goals,
    IHabitRepository habits, INoteRepository notes, IBrainDumpClassifier classifier, IClock clock)
{
    public Task<IReadOnlyList<BrainDumpEntry>> GetRecentAsync(int count=20,CancellationToken ct=default) =>
        entries.GetRecentAsync(Math.Clamp(count,1,100),ct);

    public async Task<BrainDumpProcessResult> ProcessAsync(string text, string language, CancellationToken ct = default)
    {
        var entry = new BrainDumpEntry(text, clock.UtcNow);
        await entries.UpsertAsync(entry, ct);
        try
        {
            var advice = await classifier.ClassifyAsync(text, language, ct);
            Guid entityId;
            switch (advice.Classification)
            {
                case BrainDumpClassification.Task:
                    var task = new TaskItem(advice.Title, advice.Priority, clock.UtcNow, lifeArea: advice.LifeArea, description: advice.Description);
                    await tasks.UpsertAsync(task, ct); entityId = task.Id; break;
                case BrainDumpClassification.Goal:
                    var goal = new Goal(advice.Title, 3, clock.UtcNow, advice.LifeArea ?? LifeArea.PersonalDevelopment, description: advice.Description);
                    await goals.UpsertAsync(goal, ct); entityId = goal.Id; break;
                case BrainDumpClassification.Habit:
                    var habit = new Habit(advice.Title, advice.LifeArea ?? LifeArea.PersonalDevelopment, clock.LocalToday, clock.UtcNow, advice.Description);
                    await habits.UpsertAsync(habit, ct); entityId = habit.Id; break;
                default:
                    var note = new NoteItem(advice.Title, text, clock.UtcNow);
                    await notes.UpsertAsync(note, ct); entityId = note.Id; break;
            }
            entry.MarkProcessed(advice.Classification, advice.Confidence, entityId, advice.Classification.ToString(), advice.Provider, clock.UtcNow);
            await entries.UpsertAsync(entry, ct);
            return new BrainDumpProcessResult(entry, entityId, advice.Classification, advice.Title);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            entry.MarkFailed(ex.Message, clock.UtcNow);
            await entries.UpsertAsync(entry, ct);
            throw;
        }
    }
}
