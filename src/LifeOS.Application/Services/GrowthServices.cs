using LifeOS.Application.Abstractions;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Services;

public sealed class MemoryService(IMemoryRepository memories, IClock clock)
{
    public Task<IReadOnlyList<MemoryNode>> GetAllAsync(bool includeExpired = false, CancellationToken ct = default) =>
        memories.GetNodesAsync(includeExpired, clock.UtcNow, ct);

    public Task<IReadOnlyList<MemoryEdge>> GetEdgesAsync(CancellationToken ct = default) =>
        memories.GetEdgesAsync(ct);

    public async Task<MemoryNode> CreateExplicitAsync(
        string title,
        string originalText,
        string summary,
        MemoryKind kind,
        MemoryScope scope,
        MemorySensitivity sensitivity,
        int importance,
        DateTimeOffset? occurredAtUtc,
        DateTimeOffset? validUntilUtc,
        CancellationToken ct = default)
    {
        var node = new MemoryNode(
            title,
            originalText,
            summary,
            kind,
            FactStatus.ExplicitFact,
            scope,
            sensitivity,
            importance,
            1m,
            clock.UtcNow,
            occurredAtUtc,
            clock.UtcNow,
            validUntilUtc,
            true);
        await memories.UpsertNodeAsync(node, ct);
        return node;
    }

    public async Task<MemoryNode> SaveProposalAsync(MemoryProposal proposal, CancellationToken ct = default)
    {
        var confirmedStatus = proposal.FactStatus == FactStatus.Inference
            ? FactStatus.ConfirmedInference
            : proposal.FactStatus;
        var node = new MemoryNode(
            proposal.Title,
            proposal.OriginalText,
            proposal.Summary,
            proposal.Kind,
            confirmedStatus,
            proposal.Scope,
            MemorySensitivity.Private,
            3,
            proposal.Confidence,
            clock.UtcNow,
            null,
            clock.UtcNow,
            proposal.ValidUntilUtc,
            true);
        await memories.UpsertNodeAsync(node, ct);
        return node;
    }

    public async Task ConfirmAsync(Guid id, CancellationToken ct = default)
    {
        var node = await memories.GetNodeByIdAsync(id, ct) ?? throw new KeyNotFoundException("Memory not found.");
        node.Confirm(clock.UtcNow);
        await memories.UpsertNodeAsync(node, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var node = await memories.GetNodeByIdAsync(id, ct) ?? throw new KeyNotFoundException("Memory not found.");
        node.SoftDelete(clock.UtcNow);
        await memories.UpsertNodeAsync(node, ct);
    }

    public async Task<MemoryNode> FindOrCreateExplicitAsync(
        string title,
        string originalText,
        string summary,
        MemoryKind kind,
        MemoryScope scope = MemoryScope.LongTerm,
        MemorySensitivity sensitivity = MemorySensitivity.Private,
        int importance = 3,
        DateTimeOffset? occurredAtUtc = null,
        CancellationToken ct = default)
    {
        var existing = (await GetAllAsync(true, ct)).FirstOrDefault(x =>
            x.Kind == kind &&
            string.Equals(x.Title.Trim(), title.Trim(), StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            return existing;
        }

        return await CreateExplicitAsync(
            title,
            originalText,
            summary,
            kind,
            scope,
            sensitivity,
            importance,
            occurredAtUtc,
            null,
            ct);
    }

    public async Task<MemoryEdge?> LinkIfMissingAsync(
        Guid sourceNodeId,
        Guid targetNodeId,
        MemoryRelationType relationType,
        CancellationToken ct = default)
    {
        var existing = await memories.FindEdgeAsync(
            sourceNodeId,
            targetNodeId,
            relationType,
            includeDeleted: true,
            ct);

        // A deleted edge is a user tombstone. Automatic sync must not recreate it.
        if (existing is not null)
        {
            return existing.IsDeleted ? null : existing;
        }

        return await LinkAsync(sourceNodeId, targetNodeId, relationType, ct);
    }

    public async Task<MemoryEdge> LinkOrRestoreAsync(
        Guid sourceNodeId,
        Guid targetNodeId,
        MemoryRelationType relationType,
        CancellationToken ct = default)
    {
        var existing = await memories.FindEdgeAsync(
            sourceNodeId,
            targetNodeId,
            relationType,
            includeDeleted: true,
            ct);

        if (existing is null)
        {
            return await LinkAsync(sourceNodeId, targetNodeId, relationType, ct);
        }

        if (existing.IsDeleted)
        {
            existing.Restore(clock.UtcNow);
            await memories.UpsertEdgeAsync(existing, ct);
        }

        return existing;
    }

    public async Task DeleteEdgeAsync(Guid edgeId, CancellationToken ct = default)
    {
        var edge = (await memories.GetEdgesAsync(ct)).FirstOrDefault(x => x.Id == edgeId)
                   ?? throw new KeyNotFoundException("Memory relationship not found.");
        edge.SoftDelete(clock.UtcNow);
        await memories.UpsertEdgeAsync(edge, ct);
    }

    public async Task<MemoryEdge> LinkAsync(
        Guid sourceNodeId,
        Guid targetNodeId,
        MemoryRelationType relationType,
        CancellationToken ct = default)
    {
        _ = await memories.GetNodeByIdAsync(sourceNodeId, ct) ?? throw new KeyNotFoundException("Source memory not found.");
        _ = await memories.GetNodeByIdAsync(targetNodeId, ct) ?? throw new KeyNotFoundException("Target memory not found.");
        var edge = new MemoryEdge(sourceNodeId, targetNodeId, relationType, 1m, 1m, true, clock.UtcNow);
        await memories.UpsertEdgeAsync(edge, ct);
        return edge;
    }
}

public sealed record HabitCoachDashboard(
    HabitCoachProgram Program,
    Habit Habit,
    CoachMission TodayMission,
    decimal SevenDayConsistency,
    int CompletedMissionCount,
    int CurrentLevel)
{
    public bool IsMissionPending => TodayMission.Status == CoachMissionStatus.Pending;
    public bool IsMissionCompleted => TodayMission.Status == CoachMissionStatus.Completed;
}

public sealed class HabitCoachService(
    ICoachRepository coaches,
    IHabitRepository habits,
    IClock clock)
{
    public async Task<HabitCoachProgram> StartAsync(
        Guid habitId,
        string minimumVersion,
        int dailyMinuteBudget,
        CancellationToken ct = default)
    {
        var existing = await coaches.GetProgramByHabitIdAsync(habitId, ct);
        if (existing is not null)
        {
            return existing;
        }

        var habit = await habits.GetByIdAsync(habitId, ct) ?? throw new KeyNotFoundException("Habit not found.");
        var program = new HabitCoachProgram(
            habit.Id,
            $"{habit.Title} coach",
            minimumVersion,
            dailyMinuteBudget,
            clock.UtcNow);
        await coaches.UpsertProgramAsync(program, ct);
        return program;
    }

    public async Task<IReadOnlyList<HabitCoachDashboard>> GetDashboardsAsync(CancellationToken ct = default)
    {
        var programs = await coaches.GetProgramsAsync(ct);
        var result = new List<HabitCoachDashboard>();
        foreach (var program in programs.Where(x => x.Status == CoachProgramStatus.Active))
        {
            var habit = await habits.GetByIdAsync(program.HabitId, ct);
            if (habit is null)
            {
                continue;
            }

            var mission = await GetOrCreateTodayMissionAsync(program, habit, ct);
            var recent = await coaches.GetMissionsAsync(program.Id, clock.LocalToday.AddDays(-6), clock.LocalToday, ct);
            var completed = recent.Count(x => x.Status == CoachMissionStatus.Completed);
            var resolved = recent.Count(x => x.Status is CoachMissionStatus.Completed or CoachMissionStatus.Skipped);
            var consistency = resolved == 0 ? 0m : Math.Round(completed * 100m / resolved, 1);
            var level = 1 + program.ExperiencePoints / 100;
            result.Add(new HabitCoachDashboard(program, habit, mission, consistency, completed, level));
        }

        return result;
    }

    public async Task CompleteTodayAsync(Guid programId, string reflection, CancellationToken ct = default)
    {
        var program = (await coaches.GetProgramsAsync(ct)).FirstOrDefault(x => x.Id == programId)
            ?? throw new KeyNotFoundException("Coach program not found.");
        var habit = await habits.GetByIdAsync(program.HabitId, ct) ?? throw new KeyNotFoundException("Habit not found.");
        var mission = await GetOrCreateTodayMissionAsync(program, habit, ct);
        if (mission.Status == CoachMissionStatus.Completed)
        {
            return;
        }

        var previousMissions = await coaches.GetMissionsAsync(program.Id, clock.LocalToday.AddDays(-7), clock.LocalToday.AddDays(-1), ct);
        if (previousMissions.Any(x => x.Status == CoachMissionStatus.Skipped))
        {
            program.RegisterRecovery(clock.UtcNow);
        }

        mission.Complete(100, reflection, clock.UtcNow);
        program.AddExperience(20, clock.UtcNow);
        if (!await habits.HasCompletionAsync(habit.Id, clock.LocalToday, ct))
        {
            await habits.AddCompletionAsync(new HabitCompletion(habit.Id, clock.LocalToday, clock.UtcNow), ct);
        }
        await habits.SetResolutionAsync(
            new HabitActivity(habit.Id, clock.LocalToday, ActivityResolution.Completed, clock.UtcNow),
            ct);

        await coaches.UpsertMissionAsync(mission, ct);
        await coaches.UpsertProgramAsync(program, ct);
    }

    public async Task SkipTodayAsync(Guid programId, string reflection, CancellationToken ct = default)
    {
        var program = (await coaches.GetProgramsAsync(ct)).FirstOrDefault(x => x.Id == programId)
            ?? throw new KeyNotFoundException("Coach program not found.");
        var habit = await habits.GetByIdAsync(program.HabitId, ct) ?? throw new KeyNotFoundException("Habit not found.");
        var mission = await GetOrCreateTodayMissionAsync(program, habit, ct);
        if (mission.Status is CoachMissionStatus.Completed or CoachMissionStatus.Skipped)
        {
            return;
        }
        mission.Skip(reflection, clock.UtcNow);
        if (await habits.HasCompletionAsync(habit.Id, clock.LocalToday, ct))
        {
            await habits.RemoveCompletionAsync(habit.Id, clock.LocalToday, ct);
        }
        await habits.SetResolutionAsync(
            new HabitActivity(habit.Id, clock.LocalToday, ActivityResolution.Skipped, clock.UtcNow),
            ct);
        await coaches.UpsertMissionAsync(mission, ct);
    }

    private async Task<CoachMission> GetOrCreateTodayMissionAsync(
        HabitCoachProgram program,
        Habit habit,
        CancellationToken ct)
    {
        var existing = await coaches.GetMissionAsync(program.Id, clock.LocalToday, ct);
        if (existing is not null)
        {
            return existing;
        }

        var mission = new CoachMission(
            program.Id,
            clock.LocalToday,
            habit.Title,
            program.MinimumVersion,
            program.DailyMinuteBudget,
            clock.UtcNow);
        await coaches.UpsertMissionAsync(mission, ct);
        return mission;
    }
}

public sealed class DailyLifecycleService(IDailyCheckInRepository checkIns, IClock clock)
{
    public async Task<DailyCheckIn> GetTodayAsync(CancellationToken ct = default) =>
        await checkIns.GetByDateAsync(clock.LocalToday, ct)
        ?? new DailyCheckIn(clock.LocalToday, clock.UtcNow);

    public async Task<DailyCheckIn> SaveMorningAsync(
        string focus,
        DailyEnergyLevel energy,
        CancellationToken ct = default)
    {
        var checkIn = await GetTodayAsync(ct);
        checkIn.SetMorning(focus, energy, clock.UtcNow);
        await checkIns.UpsertAsync(checkIn, ct);
        return checkIn;
    }

    public async Task<DailyCheckIn> SaveEveningAsync(
        string reflection,
        CancellationToken ct = default)
    {
        var checkIn = await GetTodayAsync(ct);
        checkIn.SetEvening(reflection, clock.UtcNow);
        await checkIns.UpsertAsync(checkIn, ct);
        return checkIn;
    }
}
