using System.Text.Json;
using System.Text.RegularExpressions;
using LifeOS.Application.Abstractions;
using LifeOS.Application.Models;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Services;

public sealed class NarrativeCaptureService(
    IBrainDumpRepository entries,
    ITaskRepository tasks,
    IHabitRepository habits,
    INarrativeCaptureInterpreter interpreter,
    IClock clock)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly TimeSpan ExactDuplicateWindow = TimeSpan.FromMinutes(15);
    private readonly SemaphoreSlim _analysisGate = new(1, 1);

    public async Task<BrainDumpEntry> CaptureAsync(string text, CancellationToken ct = default)
    {
        var entry = new BrainDumpEntry(text, clock.UtcNow);
        await entries.UpsertAsync(entry, ct);
        return entry;
    }

    public async Task<NarrativeCaptureResult> CaptureAndApplyAsync(
        string text,
        string language,
        CancellationToken ct = default)
    {
        var entry = await CaptureAsync(text, ct);
        return await AnalyzeAndApplyAsync(entry.Id, language, ct);
    }

    public async Task<NarrativeCaptureResult> AnalyzeAndApplyAsync(
        Guid entryId,
        string language,
        CancellationToken ct = default)
    {
        await _analysisGate.WaitAsync(ct);
        try
        {
            return await AnalyzeAndApplyCoreAsync(entryId, language, ct);
        }
        finally
        {
            _analysisGate.Release();
        }
    }

    private async Task<NarrativeCaptureResult> AnalyzeAndApplyCoreAsync(
        Guid entryId,
        string language,
        CancellationToken ct)
    {
        var entry = await entries.GetByIdAsync(entryId, ct)
            ?? throw new KeyNotFoundException("Capture not found.");

        var recentEntries = await entries.GetRecentAsync(50, ct);
        var exactDuplicate = recentEntries.FirstOrDefault(x =>
            x.Id != entry.Id &&
            x.CreatedAtUtc >= entry.CreatedAtUtc.Subtract(ExactDuplicateWindow) &&
            NarrativeText.Normalize(x.RawText) == NarrativeText.Normalize(entry.RawText));

        if (exactDuplicate is not null)
        {
            var duplicateReceipt = new NarrativeCaptureReceipt(
                entry.Id,
                IsPersian(language)
                    ? "این نوشته چند لحظه قبل ثبت شده بود؛ مورد تازه‌ای ساخته نشد."
                    : "This capture was already recorded a few moments ago; no new item was created.",
                "Local duplicate guard",
                false,
                clock.UtcNow,
                false,
                [new NarrativeReceiptItem(
                    Guid.NewGuid(),
                    NarrativeReceiptAction.DuplicateIgnored,
                    NarrativeText.BuildReminderTitle(entry.RawText),
                    IsPersian(language) ? "ثبت تکراری نادیده گرفته شد." : "Duplicate capture ignored.",
                    entry.RawText,
                    NarrativeEntityKind.None,
                    null,
                    false,
                    false,
                    false,
                    null,
                    null,
                    null,
                    null,
                    null)]);

            await SaveReceiptAsync(entry, duplicateReceipt, BrainDumpClassification.Note, 1m, ct);
            return new NarrativeCaptureResult(entry.Id, duplicateReceipt);
        }

        var allTasks = await tasks.GetAllAsync(true, ct);
        var activeHabits = await habits.GetAllAsync(true, ct);
        var habitCandidates = new List<NarrativeCandidateHabit>(activeHabits.Count);
        foreach (var habit in activeHabits)
        {
            var recent = await habits.GetResolutionsAsync(
                habit.Id,
                clock.LocalToday.AddDays(-30),
                clock.LocalToday,
                ct);
            habitCandidates.Add(new NarrativeCandidateHabit(
                habit.Id,
                habit.Title,
                await habits.GetResolutionAsync(habit.Id, clock.LocalToday, ct),
                recent.Count(x => x.Resolution == ActivityResolution.Completed)));
        }

        var context = new NarrativeCaptureContext(
            entry.RawText,
            clock.LocalNow,
            clock.LocalToday,
            allTasks
                .Where(x => !x.IsDeleted && x.Status != WorkItemStatus.Canceled)
                .OrderByDescending(x => x.UpdatedAtUtc)
                .Take(80)
                .Select(x => new NarrativeCandidateTask(
                    x.Id,
                    x.Title,
                    x.Description,
                    x.Status,
                    x.DueDateUtc,
                    x.CreatedAtUtc,
                    x.CompletedAtUtc))
                .ToArray(),
            habitCandidates,
            recentEntries
                .Where(x => x.Id != entry.Id)
                .Take(20)
                .Select(x => new NarrativeRecentCapture(x.Id, x.RawText, x.CreatedAtUtc))
                .ToArray());

        NarrativeInterpretation interpretation;
        try
        {
            interpretation = await interpreter.InterpretAsync(context, language, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            entry.MarkFailed(ex.Message, clock.UtcNow);
            await entries.UpsertAsync(entry, ct);
            throw;
        }

        var receiptItems = new List<NarrativeReceiptItem>();
        var seenEvents = new HashSet<string>(StringComparer.Ordinal);
        var mutableTasks = allTasks.ToList();
        var mutableHabits = activeHabits.ToList();

        foreach (var rawEvent in interpretation.Events)
        {
            ct.ThrowIfCancellationRequested();

            var hasExactEvidence = NarrativeText.HasExactEvidence(entry.RawText, rawEvent.SourceEvidence);
            var evidence = NarrativeText.ResolveEvidence(entry.RawText, rawEvent.SourceEvidence);
            var title = NarrativeText.SafeReminderTitle(entry.RawText, evidence, rawEvent.Title);
            var eventKey = $"{NarrativeText.Normalize(title)}|{rawEvent.State}|{rawEvent.TargetKind}";
            if (!seenEvents.Add(eventKey))
            {
                receiptItems.Add(DuplicateItem(title, evidence, language));
                continue;
            }

            var normalizedEvent = rawEvent with
            {
                Title = title,
                SourceEvidence = evidence,
                Details = NarrativeText.CleanDetails(rawEvent.Details, evidence)
            };

            var evidenceRejected = interpretation.IsAiGenerated && !hasExactEvidence;
            var stateRejected = interpretation.IsAiGenerated &&
                !NarrativeText.IsStateSupported(normalizedEvent.SourceEvidence, normalizedEvent.State);
            var habitRejected = interpretation.IsAiGenerated &&
                normalizedEvent.TargetKind == NarrativeTargetKind.Habit &&
                !NarrativeText.IsHabitSupported(normalizedEvent.SourceEvidence);

            if (evidenceRejected || stateRejected || habitRejected || normalizedEvent.Confidence < 0.65m)
            {
                receiptItems.Add(new NarrativeReceiptItem(
                    Guid.NewGuid(),
                    NarrativeReceiptAction.KeptAsCapture,
                    normalizedEvent.Title,
                    IsPersian(language)
                        ? "این برداشت شواهد کافی برای تغییر خودکار برنامه نداشت؛ فقط در ثبت‌های من نگه داشته شد."
                        : "This interpretation did not have enough evidence to change the program automatically; it remains in My Captures.",
                    normalizedEvent.SourceEvidence,
                    NarrativeEntityKind.None,
                    null,
                    false,
                    false,
                    false,
                    null,
                    null,
                    null,
                    null,
                    null));
                continue;
            }

            var applied = await ApplyEventAsync(
                normalizedEvent,
                mutableTasks,
                mutableHabits,
                language,
                ct);
            receiptItems.Add(applied);

            if (applied.EntityKind == NarrativeEntityKind.Task && applied.EntityId.HasValue)
            {
                var refreshed = await tasks.GetByIdAsync(applied.EntityId.Value, ct);
                if (refreshed is not null)
                {
                    mutableTasks.RemoveAll(x => x.Id == refreshed.Id);
                    mutableTasks.Add(refreshed);
                }
            }
            else if (applied.EntityKind == NarrativeEntityKind.Habit && applied.EntityId.HasValue)
            {
                var refreshed = await habits.GetByIdAsync(applied.EntityId.Value, ct);
                if (refreshed is not null)
                {
                    mutableHabits.RemoveAll(x => x.Id == refreshed.Id);
                    mutableHabits.Add(refreshed);
                }
            }
        }

        if (receiptItems.Count == 0)
        {
            receiptItems.Add(new NarrativeReceiptItem(
                Guid.NewGuid(),
                NarrativeReceiptAction.KeptAsCapture,
                NarrativeText.BuildReminderTitle(entry.RawText),
                IsPersian(language)
                    ? "نوشته ذخیره شد، اما اقدام قابل‌اعتمادی برای تغییر برنامه پیدا نشد."
                    : "The capture was saved, but no reliable program change was found.",
                entry.RawText,
                NarrativeEntityKind.None,
                null,
                false,
                false,
                false,
                null,
                null,
                null,
                null,
                null));
        }

        var receipt = new NarrativeCaptureReceipt(
            entry.Id,
            BuildSummary(receiptItems, language),
            string.IsNullOrWhiteSpace(interpretation.Provider) ? "Local rules" : interpretation.Provider,
            interpretation.IsAiGenerated,
            clock.UtcNow,
            false,
            receiptItems);

        var classification = SelectClassification(receiptItems);
        var confidence = interpretation.Events.Count == 0
            ? 0m
            : Math.Clamp(interpretation.Events.Average(x => x.Confidence), 0m, 1m);
        await SaveReceiptAsync(entry, receipt, classification, confidence, ct);
        return new NarrativeCaptureResult(entry.Id, receipt);
    }

    public async Task<IReadOnlyList<CaptureHistoryItem>> GetHistoryAsync(
        int count = 30,
        CancellationToken ct = default)
    {
        var recent = await entries.GetRecentAsync(Math.Clamp(count * 2, 1, 100), ct);
        return recent
            .Select(x => new CaptureHistoryItem(
                x.Id,
                x.RawText,
                x.CreatedAtUtc,
                x.ProcessingStatus,
                x.AiProvider ?? string.Empty,
                TryReadReceipt(x.SuggestionJson)))
            .Where(x => x.Receipt is null ||
                (x.Receipt.Items ?? Array.Empty<NarrativeReceiptItem>())
                    .Any(item => item.Action != NarrativeReceiptAction.DuplicateIgnored))
            .Take(Math.Clamp(count, 1, 100))
            .ToArray();
    }

    public async Task<NarrativeCaptureReceipt?> GetReceiptAsync(Guid entryId, CancellationToken ct = default)
    {
        var entry = await entries.GetByIdAsync(entryId, ct);
        return entry is null ? null : TryReadReceipt(entry.SuggestionJson);
    }

    public async Task<NarrativeCaptureReceipt> RescheduleTomorrowAsync(
        Guid entryId,
        Guid receiptItemId,
        string language,
        CancellationToken ct = default)
    {
        var (entry, receipt, item) = await GetReceiptItemAsync(entryId, receiptItemId, ct);
        if (item.EntityKind != NarrativeEntityKind.Task || !item.EntityId.HasValue)
        {
            throw new InvalidOperationException("Only a task can be rescheduled.");
        }

        var task = await tasks.GetByIdAsync(item.EntityId.Value, ct)
            ?? throw new KeyNotFoundException("Task not found.");
        var target = clock.LocalToday.AddDays(1);
        var due = EndOfLocalDayUtc(target);
        task.Edit(
            task.Title,
            task.Description,
            task.Priority,
            due,
            task.GoalId,
            task.LifeArea,
            clock.UtcNow,
            task.EstimatedMinutes,
            task.CanBeSplit,
            task.MinimumSessionMinutes,
            task.PreferredTimeOfDay,
            task.RequiredEnergy);
        task.SetStatus(WorkItemStatus.Deferred, clock.UtcNow);
        await tasks.UpsertAsync(task, ct);

        var updatedItem = item with
        {
            Action = NarrativeReceiptAction.DeferredTask,
            Detail = IsPersian(language) ? "برای فردا نگه داشته شد." : "Rescheduled for tomorrow.",
            CanReschedule = false
        };
        var updatedReceipt = ReplaceItem(receipt, updatedItem);
        await UpdateReceiptAsync(entry, updatedReceipt, ct);
        return updatedReceipt;
    }

    public async Task<NarrativeCaptureReceipt> CancelItemAsync(
        Guid entryId,
        Guid receiptItemId,
        string language,
        CancellationToken ct = default)
    {
        var (entry, receipt, item) = await GetReceiptItemAsync(entryId, receiptItemId, ct);
        if (item.EntityKind != NarrativeEntityKind.Task || !item.EntityId.HasValue)
        {
            throw new InvalidOperationException("Only a task can be canceled.");
        }

        var task = await tasks.GetByIdAsync(item.EntityId.Value, ct)
            ?? throw new KeyNotFoundException("Task not found.");
        task.SetStatus(WorkItemStatus.Canceled, clock.UtcNow);
        await tasks.UpsertAsync(task, ct);

        var updatedItem = item with
        {
            Action = NarrativeReceiptAction.CanceledTask,
            Detail = IsPersian(language) ? "دیگر لازم نیست؛ لغو شد." : "No longer needed; canceled.",
            CanReschedule = false
        };
        var updatedReceipt = ReplaceItem(receipt, updatedItem);
        await UpdateReceiptAsync(entry, updatedReceipt, ct);
        return updatedReceipt;
    }

    public async Task<NarrativeCaptureReceipt> UndoAsync(
        Guid entryId,
        string language,
        CancellationToken ct = default)
    {
        var entry = await entries.GetByIdAsync(entryId, ct)
            ?? throw new KeyNotFoundException("Capture not found.");
        var receipt = TryReadReceipt(entry.SuggestionJson)
            ?? throw new InvalidOperationException("No applied receipt was found.");
        if (receipt.IsUndone)
        {
            return receipt;
        }

        foreach (var item in receipt.Items.Reverse())
        {
            ct.ThrowIfCancellationRequested();
            if (!item.CanUndo || !item.EntityId.HasValue)
            {
                continue;
            }

            if (item.EntityKind == NarrativeEntityKind.Task)
            {
                var task = await tasks.GetByIdAsync(item.EntityId.Value, ct);
                if (task is null)
                {
                    continue;
                }

                if (item.WasCreated)
                {
                    task.SoftDelete(clock.UtcNow);
                    await tasks.UpsertAsync(task, ct);
                    continue;
                }

                task.Edit(
                    item.PreviousTaskTitle ?? task.Title,
                    item.PreviousTaskDescription,
                    task.Priority,
                    item.PreviousDueDateUtc,
                    task.GoalId,
                    task.LifeArea,
                    clock.UtcNow,
                    task.EstimatedMinutes,
                    task.CanBeSplit,
                    task.MinimumSessionMinutes,
                    task.PreferredTimeOfDay,
                    task.RequiredEnergy);
                task.SetStatus(item.PreviousTaskStatus ?? WorkItemStatus.Pending, clock.UtcNow);
                await tasks.UpsertAsync(task, ct);
            }
            else if (item.EntityKind == NarrativeEntityKind.Habit)
            {
                var habit = await habits.GetByIdAsync(item.EntityId.Value, ct);
                if (habit is null)
                {
                    continue;
                }

                if (item.WasCreated)
                {
                    habit.SoftDelete(clock.UtcNow);
                    await habits.UpsertAsync(habit, ct);
                    continue;
                }

                await SetHabitResolutionAsync(
                    habit.Id,
                    item.PreviousHabitResolution ?? ActivityResolution.Unknown,
                    ct);
            }
        }

        var undone = receipt with
        {
            IsUndone = true,
            Summary = IsPersian(language)
                ? "تغییرهای این ثبت برگردانده شدند. متن اصلی همچنان در ثبت‌های من باقی است."
                : "The changes from this capture were undone. The original capture remains in My Captures."
        };
        await UpdateReceiptAsync(entry, undone, ct);
        return undone;
    }

    public Task DeleteCaptureAsync(Guid entryId, CancellationToken ct = default) =>
        entries.SoftDeleteAsync(entryId, clock.UtcNow, ct);

    public Task ClearCapturesAsync(CancellationToken ct = default) =>
        entries.SoftDeleteAllAsync(clock.UtcNow, ct);

    public static NarrativeCaptureReceipt? TryReadReceipt(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            var receipt = JsonSerializer.Deserialize<NarrativeCaptureReceipt>(json, JsonOptions);
            return receipt is null
                ? null
                : receipt with { Items = receipt.Items ?? Array.Empty<NarrativeReceiptItem>() };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task<NarrativeReceiptItem> ApplyEventAsync(
        NarrativeEventAdvice advice,
        IReadOnlyList<TaskItem> allTasks,
        IReadOnlyList<Habit> allHabits,
        string language,
        CancellationToken ct)
    {
        var taskMatch = FindTaskMatch(advice, allTasks);
        var habitMatch = FindHabitMatch(advice, allHabits);

        if (advice.MatchedEntityId.HasValue)
        {
            var proposedTask = allTasks.FirstOrDefault(x => x.Id == advice.MatchedEntityId.Value);
            if (proposedTask is not null && MatchScore(advice, proposedTask.Title) >= 0.42d)
            {
                taskMatch = proposedTask;
            }

            var proposedHabit = allHabits.FirstOrDefault(x => x.Id == advice.MatchedEntityId.Value);
            if (proposedHabit is not null && MatchScore(advice, proposedHabit.Title) >= 0.42d)
            {
                habitMatch = proposedHabit;
            }
        }

        var taskScore = taskMatch is null ? 0d : NarrativeText.Similarity(advice.Title, taskMatch.Title);
        var habitScore = habitMatch is null ? 0d : NarrativeText.Similarity(advice.Title, habitMatch.Title);
        var useHabit = habitMatch is not null &&
            (advice.TargetKind == NarrativeTargetKind.Habit || habitScore > taskScore + 0.08d);

        if (useHabit)
        {
            return await ApplyToHabitAsync(advice, habitMatch!, language, ct);
        }

        if (taskMatch is not null)
        {
            return await ApplyToTaskAsync(advice, taskMatch, language, ct);
        }

        if (advice.TargetKind == NarrativeTargetKind.Habit)
        {
            return await CreateHabitAsync(advice, language, ct);
        }

        if (advice.TargetKind is NarrativeTargetKind.Activity or NarrativeTargetKind.Note)
        {
            return new NarrativeReceiptItem(
                Guid.NewGuid(),
                NarrativeReceiptAction.LoggedActivity,
                advice.Title,
                advice.State == NarrativeEventState.Completed
                    ? (IsPersian(language) ? "به‌عنوان فعالیت انجام‌شده در روایت امروز ثبت شد." : "Logged as a completed activity in today's narrative.")
                    : (IsPersian(language) ? "در روایت امروز نگه داشته شد." : "Kept in today's narrative."),
                advice.SourceEvidence,
                NarrativeEntityKind.None,
                null,
                false,
                false,
                false,
                null,
                null,
                null,
                null,
                null);
        }

        return await CreateTaskAsync(advice, language, ct);
    }

    private async Task<NarrativeReceiptItem> ApplyToTaskAsync(
        NarrativeEventAdvice advice,
        TaskItem task,
        string language,
        CancellationToken ct)
    {
        var completedDate = task.CompletedAtUtc.HasValue
            ? DateOnly.FromDateTime(clock.ToLocal(task.CompletedAtUtc.Value).DateTime)
            : (DateOnly?)null;

        if (task.Status == WorkItemStatus.Completed && completedDate == clock.LocalToday &&
            advice.State == NarrativeEventState.Completed)
        {
            return DuplicateItem(task.Title, advice.SourceEvidence, language, NarrativeEntityKind.Task, task.Id);
        }

        if (task.Status == WorkItemStatus.Completed && completedDate != clock.LocalToday)
        {
            return await CreateTaskAsync(advice, language, ct);
        }

        var previousStatus = task.Status;
        var previousTitle = task.Title;
        var previousDescription = task.Description;
        var previousDue = task.DueDateUtc;
        var detailsChanged = false;
        var mergedDetails = NarrativeText.MergeDetails(task.Description, advice.Details);
        if (!string.Equals(mergedDetails, task.Description, StringComparison.Ordinal))
        {
            task.Edit(
                task.Title,
                mergedDetails,
                task.Priority,
                task.DueDateUtc,
                task.GoalId,
                task.LifeArea,
                clock.UtcNow,
                task.EstimatedMinutes,
                task.CanBeSplit,
                task.MinimumSessionMinutes,
                task.PreferredTimeOfDay,
                task.RequiredEnergy);
            detailsChanged = true;
        }

        var action = NarrativeReceiptAction.UpdatedExisting;
        var canReschedule = false;
        var detail = detailsChanged
            ? (IsPersian(language) ? "جزئیات به مورد قبلی اضافه شد." : "New details were merged into the existing item.")
            : (IsPersian(language) ? "همان مورد قبلی پیدا شد." : "Matched the existing item.");

        switch (advice.State)
        {
            case NarrativeEventState.Completed:
                task.SetStatus(WorkItemStatus.Completed, clock.UtcNow);
                action = NarrativeReceiptAction.CompletedTask;
                detail = IsPersian(language) ? "کار موجود انجام‌شده علامت خورد." : "Existing task marked completed.";
                break;
            case NarrativeEventState.Blocked:
                task.SetStatus(WorkItemStatus.Blocked, clock.UtcNow);
                action = NarrativeReceiptAction.BlockedTask;
                canReschedule = true;
                detail = IsPersian(language)
                    ? BuildBlockedDetail(advice.Details, true)
                    : BuildBlockedDetail(advice.Details, false);
                break;
            case NarrativeEventState.Deferred:
                task.Edit(
                    task.Title,
                    mergedDetails,
                    task.Priority,
                    ResolveDueDate(advice),
                    task.GoalId,
                    task.LifeArea,
                    clock.UtcNow,
                    task.EstimatedMinutes,
                    task.CanBeSplit,
                    task.MinimumSessionMinutes,
                    task.PreferredTimeOfDay,
                    task.RequiredEnergy);
                task.SetStatus(WorkItemStatus.Deferred, clock.UtcNow);
                action = NarrativeReceiptAction.DeferredTask;
                detail = IsPersian(language) ? "برای زمان بعد نگه داشته شد." : "Kept for a later time.";
                break;
            case NarrativeEventState.Canceled:
                task.SetStatus(WorkItemStatus.Canceled, clock.UtcNow);
                action = NarrativeReceiptAction.CanceledTask;
                detail = IsPersian(language) ? "کار لغو شد." : "Task canceled.";
                break;
            case NarrativeEventState.Pending:
                if (task.Status is WorkItemStatus.Blocked or WorkItemStatus.Deferred)
                {
                    task.SetStatus(WorkItemStatus.Pending, clock.UtcNow);
                }
                action = NarrativeReceiptAction.PendingTask;
                detail = IsPersian(language) ? "همان کار باز باقی ماند." : "The same task remains open.";
                break;
            case NarrativeEventState.Observed:
                break;
        }

        await tasks.UpsertAsync(task, ct);
        return new NarrativeReceiptItem(
            Guid.NewGuid(),
            action,
            task.Title,
            detail,
            advice.SourceEvidence,
            NarrativeEntityKind.Task,
            task.Id,
            false,
            canReschedule,
            true,
            previousStatus,
            previousTitle,
            previousDescription,
            previousDue,
            null);
    }

    private async Task<NarrativeReceiptItem> ApplyToHabitAsync(
        NarrativeEventAdvice advice,
        Habit habit,
        string language,
        CancellationToken ct)
    {
        var previous = await habits.GetResolutionAsync(habit.Id, clock.LocalToday, ct);
        var desired = advice.State switch
        {
            NarrativeEventState.Completed => ActivityResolution.Completed,
            NarrativeEventState.Blocked or NarrativeEventState.Canceled => ActivityResolution.Skipped,
            _ => previous
        };

        if (desired == previous)
        {
            return DuplicateItem(habit.Title, advice.SourceEvidence, language, NarrativeEntityKind.Habit, habit.Id);
        }

        await SetHabitResolutionAsync(habit.Id, desired, ct);
        var completed = desired == ActivityResolution.Completed;
        return new NarrativeReceiptItem(
            Guid.NewGuid(),
            completed ? NarrativeReceiptAction.CompletedHabit : NarrativeReceiptAction.SkippedHabit,
            habit.Title,
            completed
                ? (IsPersian(language) ? "عادت امروز انجام‌شده ثبت شد." : "Today's habit was marked completed.")
                : (IsPersian(language) ? BuildBlockedDetail(advice.Details, true) : BuildBlockedDetail(advice.Details, false)),
            advice.SourceEvidence,
            NarrativeEntityKind.Habit,
            habit.Id,
            false,
            false,
            true,
            null,
            null,
            null,
            null,
            previous);
    }

    private async Task<NarrativeReceiptItem> CreateTaskAsync(
        NarrativeEventAdvice advice,
        string language,
        CancellationToken ct)
    {
        var due = ResolveDueDate(advice);
        var task = new TaskItem(
            advice.Title,
            TaskPriority.Medium,
            clock.UtcNow,
            due,
            description: string.IsNullOrWhiteSpace(advice.Details) ? advice.SourceEvidence : advice.Details,
            estimatedMinutes: 30,
            canBeSplit: true,
            minimumSessionMinutes: 10);

        var status = advice.State switch
        {
            NarrativeEventState.Completed => WorkItemStatus.Completed,
            NarrativeEventState.Blocked => WorkItemStatus.Blocked,
            NarrativeEventState.Deferred => WorkItemStatus.Deferred,
            NarrativeEventState.Canceled => WorkItemStatus.Canceled,
            _ => WorkItemStatus.Pending
        };
        if (status != WorkItemStatus.Pending)
        {
            task.SetStatus(status, clock.UtcNow);
        }
        await tasks.UpsertAsync(task, ct);

        var action = status switch
        {
            WorkItemStatus.Completed => NarrativeReceiptAction.CompletedTask,
            WorkItemStatus.Blocked => NarrativeReceiptAction.BlockedTask,
            WorkItemStatus.Deferred => NarrativeReceiptAction.DeferredTask,
            WorkItemStatus.Canceled => NarrativeReceiptAction.CanceledTask,
            _ => NarrativeReceiptAction.PendingTask
        };
        var detail = status switch
        {
            WorkItemStatus.Completed => IsPersian(language) ? "به‌عنوان کار انجام‌شده ثبت شد." : "Recorded as a completed task.",
            WorkItemStatus.Blocked => IsPersian(language) ? BuildBlockedDetail(advice.Details, true) : BuildBlockedDetail(advice.Details, false),
            WorkItemStatus.Deferred => IsPersian(language) ? "برای زمان بعد ثبت شد." : "Recorded for a later time.",
            WorkItemStatus.Canceled => IsPersian(language) ? "به‌عنوان کار لغوشده ثبت شد." : "Recorded as a canceled task.",
            _ => IsPersian(language) ? "به کارهای باز اضافه شد." : "Added to open tasks."
        };

        return new NarrativeReceiptItem(
            Guid.NewGuid(),
            action,
            task.Title,
            detail,
            advice.SourceEvidence,
            NarrativeEntityKind.Task,
            task.Id,
            true,
            status == WorkItemStatus.Blocked,
            true,
            null,
            null,
            null,
            null,
            null);
    }

    private async Task<NarrativeReceiptItem> CreateHabitAsync(
        NarrativeEventAdvice advice,
        string language,
        CancellationToken ct)
    {
        var habit = new Habit(
            advice.Title,
            LifeArea.PersonalDevelopmentSpirituality,
            clock.LocalToday,
            clock.UtcNow,
            advice.Details);
        await habits.UpsertAsync(habit, ct);

        var resolution = advice.State switch
        {
            NarrativeEventState.Completed => ActivityResolution.Completed,
            NarrativeEventState.Blocked or NarrativeEventState.Canceled => ActivityResolution.Skipped,
            _ => ActivityResolution.Unknown
        };
        if (resolution != ActivityResolution.Unknown)
        {
            await SetHabitResolutionAsync(habit.Id, resolution, ct);
        }

        return new NarrativeReceiptItem(
            Guid.NewGuid(),
            resolution == ActivityResolution.Completed
                ? NarrativeReceiptAction.CompletedHabit
                : resolution == ActivityResolution.Skipped
                    ? NarrativeReceiptAction.SkippedHabit
                    : NarrativeReceiptAction.UpdatedExisting,
            habit.Title,
            resolution == ActivityResolution.Completed
                ? (IsPersian(language) ? "عادت ساخته شد و امروز انجام‌شده ثبت شد." : "Habit created and marked completed for today.")
                : resolution == ActivityResolution.Skipped
                    ? (IsPersian(language) ? BuildBlockedDetail(advice.Details, true) : BuildBlockedDetail(advice.Details, false))
                    : (IsPersian(language) ? "به عادت‌ها اضافه شد." : "Added to habits."),
            advice.SourceEvidence,
            NarrativeEntityKind.Habit,
            habit.Id,
            true,
            false,
            true,
            null,
            null,
            null,
            null,
            ActivityResolution.Unknown);
    }

    private static double MatchScore(NarrativeEventAdvice advice, string candidateTitle) =>
        Math.Max(
            NarrativeText.Similarity(advice.Title, candidateTitle),
            NarrativeText.Similarity(advice.SourceEvidence, candidateTitle));

    private TaskItem? FindTaskMatch(NarrativeEventAdvice advice, IReadOnlyList<TaskItem> allTasks)
    {
        var candidates = allTasks
            .Where(x => !x.IsDeleted && x.Status != WorkItemStatus.Canceled)
            .Select(x => new
            {
                Item = x,
                Score = MatchScore(advice, x.Title)
            })
            .Where(x => x.Score >= 0.48d)
            .OrderByDescending(x => x.Item.Status != WorkItemStatus.Completed)
            .ThenByDescending(x => x.Score)
            .ThenByDescending(x => x.Item.UpdatedAtUtc)
            .ToArray();

        return candidates.FirstOrDefault()?.Item;
    }

    private static Habit? FindHabitMatch(NarrativeEventAdvice advice, IReadOnlyList<Habit> allHabits) =>
        allHabits
            .Where(x => !x.IsDeleted && x.IsActive)
            .Select(x => new
            {
                Item = x,
                Score = MatchScore(advice, x.Title)
            })
            .Where(x => x.Score >= 0.46d)
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Item.UpdatedAtUtc)
            .FirstOrDefault()?.Item;

    private async Task SetHabitResolutionAsync(
        Guid habitId,
        ActivityResolution resolution,
        CancellationToken ct)
    {
        if (resolution == ActivityResolution.Unknown)
        {
            await habits.RemoveResolutionAsync(habitId, clock.LocalToday, ct);
            if (await habits.HasCompletionAsync(habitId, clock.LocalToday, ct))
            {
                await habits.RemoveCompletionAsync(habitId, clock.LocalToday, ct);
            }
            return;
        }

        await habits.SetResolutionAsync(
            new HabitActivity(habitId, clock.LocalToday, resolution, clock.UtcNow),
            ct);
        if (resolution == ActivityResolution.Completed)
        {
            if (!await habits.HasCompletionAsync(habitId, clock.LocalToday, ct))
            {
                await habits.AddCompletionAsync(
                    new HabitCompletion(habitId, clock.LocalToday, clock.UtcNow),
                    ct);
            }
        }
        else if (await habits.HasCompletionAsync(habitId, clock.LocalToday, ct))
        {
            await habits.RemoveCompletionAsync(habitId, clock.LocalToday, ct);
        }
    }

    private async Task SaveReceiptAsync(
        BrainDumpEntry entry,
        NarrativeCaptureReceipt receipt,
        BrainDumpClassification classification,
        decimal confidence,
        CancellationToken ct)
    {
        entry.MarkNarrativeProcessed(
            classification,
            confidence,
            receipt.Provider,
            JsonSerializer.Serialize(receipt, JsonOptions),
            clock.UtcNow);
        await entries.UpsertAsync(entry, ct);
    }

    private async Task UpdateReceiptAsync(
        BrainDumpEntry entry,
        NarrativeCaptureReceipt receipt,
        CancellationToken ct)
    {
        entry.UpdateNarrativeReceipt(JsonSerializer.Serialize(receipt, JsonOptions), clock.UtcNow);
        await entries.UpsertAsync(entry, ct);
    }

    private async Task<(BrainDumpEntry Entry, NarrativeCaptureReceipt Receipt, NarrativeReceiptItem Item)> GetReceiptItemAsync(
        Guid entryId,
        Guid receiptItemId,
        CancellationToken ct)
    {
        var entry = await entries.GetByIdAsync(entryId, ct)
            ?? throw new KeyNotFoundException("Capture not found.");
        var receipt = TryReadReceipt(entry.SuggestionJson)
            ?? throw new InvalidOperationException("No applied receipt was found.");
        var item = receipt.Items.FirstOrDefault(x => x.Id == receiptItemId)
            ?? throw new KeyNotFoundException("Receipt item not found.");
        return (entry, receipt, item);
    }

    private static NarrativeCaptureReceipt ReplaceItem(
        NarrativeCaptureReceipt receipt,
        NarrativeReceiptItem updatedItem) =>
        receipt with
        {
            Items = receipt.Items
                .Select(x => x.Id == updatedItem.Id ? updatedItem : x)
                .ToArray()
        };

    private DateTimeOffset? ResolveDueDate(NarrativeEventAdvice advice)
    {
        var offset = advice.DateOffsetDays ?? NarrativeText.InferDateOffset(advice.SourceEvidence);
        if (!offset.HasValue)
        {
            return advice.State is NarrativeEventState.Pending or NarrativeEventState.Blocked
                ? EndOfLocalDayUtc(clock.LocalToday)
                : null;
        }

        return EndOfLocalDayUtc(clock.LocalToday.AddDays(Math.Clamp(offset.Value, -30, 365)));
    }

    private DateTimeOffset EndOfLocalDayUtc(DateOnly localDate) =>
        clock.ToUtcStartOfDay(localDate.AddDays(1)).AddTicks(-1);

    private static NarrativeReceiptItem DuplicateItem(
        string title,
        string evidence,
        string language,
        NarrativeEntityKind entityKind = NarrativeEntityKind.None,
        Guid? entityId = null) =>
        new(
            Guid.NewGuid(),
            NarrativeReceiptAction.DuplicateIgnored,
            title,
            IsPersian(language)
                ? "همان مورد قبلاً ثبت یا اعمال شده بود؛ مورد تکراری ساخته نشد."
                : "The same item was already recorded or applied; no duplicate was created.",
            evidence,
            entityKind,
            entityId,
            false,
            false,
            false,
            null,
            null,
            null,
            null,
            null);

    private static string BuildSummary(IReadOnlyList<NarrativeReceiptItem> items, string language)
    {
        var changed = items.Count(x => x.Action is not NarrativeReceiptAction.DuplicateIgnored and not NarrativeReceiptAction.KeptAsCapture);
        var duplicates = items.Count(x => x.Action == NarrativeReceiptAction.DuplicateIgnored);
        if (IsPersian(language))
        {
            return changed == 0
                ? duplicates > 0
                    ? "این ثبت تکراری بود و برنامه دوباره تغییر نکرد."
                    : "نوشته ذخیره شد و تغییری در برنامه لازم نبود."
                : $"زیستارا {changed} تغییر را از نوشته‌ات فهمید و اعمال کرد.";
        }

        return changed == 0
            ? duplicates > 0
                ? "This was a duplicate capture, so the program was not changed again."
                : "The capture was saved and no program change was needed."
            : $"Zistara understood and applied {changed} change(s) from your capture.";
    }

    private static BrainDumpClassification SelectClassification(IReadOnlyList<NarrativeReceiptItem> items)
    {
        if (items.Any(x => x.EntityKind == NarrativeEntityKind.Habit))
        {
            return BrainDumpClassification.Habit;
        }
        if (items.Any(x => x.EntityKind == NarrativeEntityKind.Task))
        {
            return BrainDumpClassification.Task;
        }
        return BrainDumpClassification.Note;
    }

    private static string BuildBlockedDetail(string details, bool persian)
    {
        if (string.IsNullOrWhiteSpace(details))
        {
            return persian
                ? "انجام نشد. می‌توانی آن را برای فردا نگه داری یا لغو کنی."
                : "Not completed. You can keep it for tomorrow or cancel it.";
        }
        return persian
            ? $"انجام نشد: {details}"
            : $"Not completed: {details}";
    }

    private static bool IsPersian(string language) =>
        language.StartsWith("fa", StringComparison.OrdinalIgnoreCase);
}

public static class NarrativeText
{
    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "من", "ما", "امروز", "فردا", "امشب", "الان", "بعد", "بعدا", "بعداً", "از", "این", "اون", "آن",
        "که", "و", "یا", "ولی", "اما", "هم", "را", "رو", "به", "با", "برای", "توی", "تو", "در", "یک",
        "میخوام", "میخواهم", "میخواستم", "میخاستم", "می‌خوام", "می‌خواهم", "می‌خواستم", "باید", "یادم",
        "نره", "کردم", "کنم", "بکنم", "شد", "بود", "بودم", "است", "هست", "رفتم", "برم", "رفته", "رفتن",
        "i", "we", "today", "tomorrow", "tonight", "now", "then", "after", "and", "or", "but", "the", "a",
        "to", "for", "with", "in", "on", "want", "wanted", "need", "should", "did", "done", "went", "go"
    };

    private static readonly HashSet<string> SafeGeneratedWords = new(StringComparer.Ordinal)
    {
        "تماس", "ارسال", "پرداخت", "تکمیل", "مطالعه", "پیگیری", "آماده", "آماده‌سازی", "بررسی", "ثبت", "خرید",
        "گرفتن", "وقت", "کار", "روی", "پروژه", "رفتن", "به", "محل", "خوردن", "تمرین", "جلسه", "گزارش",
        "call", "send", "pay", "finish", "complete", "study", "follow", "prepare", "review", "buy", "work", "project", "go"
    };

    public static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = value
            .Trim()
            .ToLowerInvariant()
            .Replace('ي', 'ی')
            .Replace('ى', 'ی')
            .Replace('ك', 'ک')
            .Replace('ۀ', 'ه')
            .Replace('ة', 'ه')
            .Replace('\u200c', ' ');
        normalized = NonWordRegex.Replace(normalized, " ");
        return WhiteSpaceRegex.Replace(normalized, " ").Trim();
    }

    public static double Similarity(string left, string right)
    {
        var leftText = Normalize(left);
        var rightText = Normalize(right);
        if (leftText.Length == 0 || rightText.Length == 0)
        {
            return 0d;
        }
        if (leftText == rightText)
        {
            return 1d;
        }
        if (leftText.Contains(rightText, StringComparison.Ordinal) || rightText.Contains(leftText, StringComparison.Ordinal))
        {
            return 0.92d;
        }

        var leftTokens = SignificantTokens(leftText);
        var rightTokens = SignificantTokens(rightText);
        if (leftTokens.Count == 0 || rightTokens.Count == 0)
        {
            return 0d;
        }

        var intersection = leftTokens.Intersect(rightTokens, StringComparer.Ordinal).Count();
        var union = leftTokens.Union(rightTokens, StringComparer.Ordinal).Count();
        var jaccard = union == 0 ? 0d : intersection / (double)union;
        var coverage = intersection / (double)Math.Min(leftTokens.Count, rightTokens.Count);
        return Math.Max(jaccard, coverage * 0.9d);
    }

    public static bool HasExactEvidence(string original, string proposed)
    {
        if (string.IsNullOrWhiteSpace(original) || string.IsNullOrWhiteSpace(proposed))
        {
            return false;
        }

        var cleaned = proposed.Trim().Trim('"', '\'', '«', '»');
        if (cleaned.Length < 2)
        {
            return false;
        }

        if (original.Contains(cleaned, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var normalizedOriginal = Normalize(original);
        var normalizedEvidence = Normalize(cleaned);
        return normalizedEvidence.Length >= 2 &&
            normalizedOriginal.Contains(normalizedEvidence, StringComparison.Ordinal);
    }

    public static bool IsStateSupported(string evidence, NarrativeEventState state)
    {
        var normalized = Normalize(evidence);
        if (normalized.Length == 0)
        {
            return false;
        }

        return state switch
        {
            NarrativeEventState.Completed => ContainsAny(normalized,
                "انجام دادم", "انجام شد", "کردم", "رفتم", "گرفتم", "خریدم", "خوردم", "تمام کردم", "تموم کردم",
                "did", "done", "finished", "went", "completed", "bought", "called"),
            NarrativeEventState.Blocked => ContainsAny(normalized,
                "نتونستم", "نتوانستم", "نشد", "بسته بود", "امکانش نبود", "گیر کردم", "blocked", "could not", "couldn't", "closed", "failed"),
            NarrativeEventState.Deferred => ContainsAny(normalized,
                "موکول", "بعدا", "بعداً", "زمان دیگه", "روز دیگه", "defer", "later", "another day"),
            NarrativeEventState.Canceled => ContainsAny(normalized,
                "لغو", "کنسل", "دیگه نمیخوام", "دیگر نمیخواهم", "cancel", "no longer"),
            NarrativeEventState.Pending => ContainsAny(normalized,
                "میخوام", "می خواهم", "میخواهم", "میخام", "می خوام", "باید", "قرار", "فردا", "امشب", "بعد", "ساعت",
                "i want", "i need", "i will", "should", "tomorrow", "tonight", "later", "plan", "schedule"),
            NarrativeEventState.Observed => true,
            _ => false
        };
    }

    public static bool IsHabitSupported(string evidence)
    {
        var normalized = Normalize(evidence);
        return ContainsAny(normalized,
            "هر روز", "هر شب", "هر صبح", "هر هفته", "روزانه", "شبانه", "هفتگی", "عادت", "روتین",
            "every day", "every night", "every morning", "every week", "daily", "weekly", "habit", "routine");
    }

    private static bool ContainsAny(string text, params string[] values) =>
        values.Any(value => text.Contains(value, StringComparison.Ordinal));

    public static string ResolveEvidence(string original, string proposed)
    {
        if (string.IsNullOrWhiteSpace(proposed))
        {
            return original.Trim();
        }

        var cleaned = proposed.Trim().Trim('"', '\'', '«', '»');
        if (original.Contains(cleaned, StringComparison.OrdinalIgnoreCase))
        {
            return cleaned;
        }

        var normalizedOriginal = Normalize(original);
        var normalizedEvidence = Normalize(cleaned);
        return normalizedEvidence.Length > 0 && normalizedOriginal.Contains(normalizedEvidence, StringComparison.Ordinal)
            ? cleaned
            : original.Trim();
    }

    public static string SafeReminderTitle(string original, string evidence, string proposed)
    {
        var title = WhiteSpaceRegex.Replace((proposed ?? string.Empty).Trim(), " ")
            .Trim('.', ',', '،', ';', '؛', ':', '-', '–');
        if (title.Length is > 0 and <= 70 && IsSafeTitle(original, evidence, title))
        {
            return LimitWords(title, 7);
        }

        return BuildReminderTitle(evidence.Length > 0 ? evidence : original);
    }

    public static string BuildReminderTitle(string value)
    {
        var normalized = Normalize(value);
        if (normalized.Length == 0)
        {
            return "ثبت جدید";
        }

        if ((normalized.Contains("تماس", StringComparison.Ordinal) || normalized.Contains("زنگ", StringComparison.Ordinal)) &&
            normalized.Contains("دکتر", StringComparison.Ordinal))
        {
            return "تماس با دکتر";
        }

        var callMatch = CallObjectRegex.Match(normalized);
        if (callMatch.Success)
        {
            var target = CleanObject(callMatch.Groups["target"].Value);
            if (target.Length > 0)
            {
                return LimitWords($"تماس با {target}", 5);
            }
        }

        var projectMatch = ProjectRegex.Match(normalized);
        if (projectMatch.Success)
        {
            var project = CleanObject(projectMatch.Groups["project"].Value);
            return LimitWords($"کار روی پروژه {project}", 6);
        }

        if (normalized.Contains("بستنی", StringComparison.Ordinal))
        {
            return "بستنی خوردن";
        }
        if (normalized.Contains("شهربازی", StringComparison.Ordinal))
        {
            return "رفتن به شهربازی";
        }
        if (normalized.Contains("سر کار", StringComparison.Ordinal) || normalized.Contains("محل کار", StringComparison.Ordinal))
        {
            return "رفتن به محل کار";
        }

        var reportMatch = ReportRegex.Match(normalized);
        if (reportMatch.Success)
        {
            return LimitWords($"ارسال {CleanObject(reportMatch.Groups["report"].Value)}", 6);
        }

        var tokens = SignificantTokens(normalized)
            .Where(x => !IsVerbNoise(x))
            .Take(5)
            .ToArray();
        return tokens.Length == 0
            ? LimitWords(normalized, 5)
            : string.Join(' ', tokens);
    }

    public static string CleanDetails(string details, string evidence)
    {
        var value = string.IsNullOrWhiteSpace(details) ? string.Empty : details.Trim();
        if (value.Length == 0 || Normalize(value) == Normalize(evidence))
        {
            return string.Empty;
        }
        return value.Length <= 300 ? value : value[..300];
    }

    public static string? MergeDetails(string? current, string incoming)
    {
        var cleanIncoming = string.IsNullOrWhiteSpace(incoming) ? string.Empty : incoming.Trim();
        if (cleanIncoming.Length == 0)
        {
            return current;
        }
        if (!string.IsNullOrWhiteSpace(current) &&
            Normalize(current).Contains(Normalize(cleanIncoming), StringComparison.Ordinal))
        {
            return current;
        }
        if (string.IsNullOrWhiteSpace(current))
        {
            return cleanIncoming;
        }
        return $"{current.Trim()}\n{cleanIncoming}";
    }

    public static int? InferDateOffset(string value)
    {
        var normalized = Normalize(value);
        if (normalized.Contains("فردا", StringComparison.Ordinal) || normalized.Contains("tomorrow", StringComparison.Ordinal))
        {
            return 1;
        }
        if (normalized.Contains("امروز", StringComparison.Ordinal) ||
            normalized.Contains("امشب", StringComparison.Ordinal) ||
            normalized.Contains("today", StringComparison.Ordinal) ||
            normalized.Contains("tonight", StringComparison.Ordinal))
        {
            return 0;
        }
        return null;
    }

    private static bool IsSafeTitle(string original, string evidence, string title)
    {
        var source = SignificantTokens($"{original} {evidence}");
        var titleTokens = SignificantTokens(title);
        if (titleTokens.Count == 0)
        {
            return false;
        }

        foreach (var token in titleTokens)
        {
            if (source.Contains(token) || SafeGeneratedWords.Contains(token) || token.All(char.IsDigit))
            {
                continue;
            }

            var hasNearSource = source.Any(sourceToken =>
                sourceToken.StartsWith(token, StringComparison.Ordinal) ||
                token.StartsWith(sourceToken, StringComparison.Ordinal));
            if (!hasNearSource)
            {
                return false;
            }
        }
        return true;
    }

    private static HashSet<string> SignificantTokens(string value) =>
        Normalize(value)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(CanonicalToken)
            .Where(x => x.Length > 1 && !StopWords.Contains(x))
            .ToHashSet(StringComparer.Ordinal);

    private static string CanonicalToken(string token) => token switch
    {
        "زنگ" or "زنگزدن" or "زنگبزنم" => "تماس",
        "کارکردن" or "کارکنم" => "کار",
        "پروژه‌ی" => "پروژه",
        "دکترر" => "دکتر",
        "سرکار" => "کار",
        _ => token
    };

    private static string CleanObject(string value)
    {
        var tokens = Normalize(value)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(x => !StopWords.Contains(x))
            .Take(3)
            .ToArray();
        return string.Join(' ', tokens);
    }

    private static bool IsVerbNoise(string token) => token is
        "میخوام" or "میخواهم" or "میخواستم" or "کنم" or "کردم" or "بکنم" or "برم" or "رفتم" or "بخورم" or
        "want" or "wanted" or "do" or "did" or "go" or "went";

    private static string LimitWords(string value, int maxWords)
    {
        var words = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length <= maxWords ? value.Trim() : string.Join(' ', words.Take(maxWords));
    }

    private static readonly Regex NonWordRegex = new(
        @"[^\p{L}\p{Nd}]+",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex WhiteSpaceRegex = new(
        @"\s+",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex CallObjectRegex = new(
        @"(?:به|با)\s+(?<target>[\p{L}\p{Nd} ]{1,35}?)\s+(?:زنگ|تماس)",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex ProjectRegex = new(
        @"پروژه\s+(?<project>[\p{L}\p{Nd}_\- ]{1,35}?)(?:\s+کار|$)",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex ReportRegex = new(
        @"(?<report>گزارش(?:\s+[\p{L}\p{Nd}_\-]+){0,3})",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);
}
