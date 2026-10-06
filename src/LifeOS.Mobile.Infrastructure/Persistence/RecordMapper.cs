using System.Globalization;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Mobile.Infrastructure.Persistence;

internal static class RecordMapper
{
    private static long Ms(DateTimeOffset value) => value.ToUnixTimeMilliseconds();
    private static long? Ms(DateTimeOffset? value) => value?.ToUnixTimeMilliseconds();
    private static DateTimeOffset Dt(long value) => DateTimeOffset.FromUnixTimeMilliseconds(value);
    private static DateTimeOffset? Dt(long? value) => value.HasValue ? Dt(value.Value) : null;
    private static string Date(DateOnly value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static DateOnly Date(string value) => DateOnly.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static TaskRecord ToRecord(this TaskItem x) => new()
    {
        Id=x.Id.ToString("D"), Title=x.Title, Description=x.Description, Status=(int)x.Status, Priority=(int)x.Priority,
        DueDateUtcMs=Ms(x.DueDateUtc), GoalId=x.GoalId?.ToString("D"), LifeArea=x.LifeArea.HasValue?(int)x.LifeArea.Value:null,
        CompletedAtUtcMs=Ms(x.CompletedAtUtc), SortOrder=x.SortOrder,
        EstimatedMinutes=x.EstimatedMinutes, MinimumSessionMinutes=x.MinimumSessionMinutes, CanBeSplit=x.CanBeSplit,
        PreferredTimeOfDay=(int)x.PreferredTimeOfDay, RequiredEnergy=(int)x.RequiredEnergy,
        ScheduledStartUtcMs=Ms(x.ScheduledStartUtc),
        CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc), DeletedAtUtcMs=Ms(x.DeletedAtUtc)
    };
    public static TaskItem ToDomain(this TaskRecord x)
    {
        var isLegacyPlanningRow = x.EstimatedMinutes <= 0;
        var estimatedMinutes = isLegacyPlanningRow ? 30 : x.EstimatedMinutes;
        return TaskItem.Rehydrate(
            Guid.Parse(x.Id),
            x.Title,
            x.Description,
            (WorkItemStatus)x.Status,
            (TaskPriority)x.Priority,
            Dt(x.DueDateUtcMs),
            ParseGuid(x.GoalId),
            x.LifeArea.HasValue ? (LifeArea)x.LifeArea.Value : null,
            Dt(x.CompletedAtUtcMs),
            x.SortOrder,
            Dt(x.CreatedAtUtcMs),
            Dt(x.UpdatedAtUtcMs),
            Dt(x.DeletedAtUtcMs),
            estimatedMinutes,
            isLegacyPlanningRow || x.CanBeSplit,
            x.MinimumSessionMinutes <= 0 ? 10 : x.MinimumSessionMinutes,
            (PreferredTimeOfDay)x.PreferredTimeOfDay,
            isLegacyPlanningRow ? EnergyRequirement.Medium : (EnergyRequirement)x.RequiredEnergy,
            Dt(x.ScheduledStartUtcMs));
    }

    public static GoalRecord ToRecord(this Goal x) => new()
    {
        Id=x.Id.ToString("D"), Title=x.Title, Description=x.Description, Importance=x.Importance,
        TargetDateUtcMs=Ms(x.TargetDateUtc), LifeArea=(int)x.LifeArea, Status=(int)x.Status,
        CompletedAtUtcMs=Ms(x.CompletedAtUtc), CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc), DeletedAtUtcMs=Ms(x.DeletedAtUtc)
    };
    public static Goal ToDomain(this GoalRecord x) => Goal.Rehydrate(Guid.Parse(x.Id), x.Title, x.Description, x.Importance,
        Dt(x.TargetDateUtcMs), (LifeArea)x.LifeArea, (GoalStatus)x.Status, Dt(x.CompletedAtUtcMs), Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs), Dt(x.DeletedAtUtcMs));

    public static HabitRecord ToRecord(this Habit x) => new()
    {
        Id=x.Id.ToString("D"), Title=x.Title, Description=x.Description, LifeArea=(int)x.LifeArea,
        StartDate=Date(x.StartDate), IsActive=x.IsActive, Direction=(int)x.Direction, DailyLimitMinutes=x.DailyLimitMinutes, CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc), DeletedAtUtcMs=Ms(x.DeletedAtUtc)
    };
    public static Habit ToDomain(this HabitRecord x) => Habit.Rehydrate(Guid.Parse(x.Id), x.Title, x.Description,
        (LifeArea)x.LifeArea, Date(x.StartDate), x.IsActive, (HabitDirection)x.Direction, x.DailyLimitMinutes, Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs), Dt(x.DeletedAtUtcMs));

    public static HabitCompletionRecord ToRecord(this HabitCompletion x) => new()
    {
        Id=x.Id.ToString("D"), HabitId=x.HabitId.ToString("D"), CompletionDate=Date(x.CompletionDate),
        CompletedAtUtcMs=Ms(x.CompletedAtUtc), CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc)
    };
    public static HabitCompletion ToDomain(this HabitCompletionRecord x) => HabitCompletion.Rehydrate(Guid.Parse(x.Id),
        Guid.Parse(x.HabitId), Date(x.CompletionDate), Dt(x.CompletedAtUtcMs), Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs));

    public static HabitActivityRecord ToRecord(this HabitActivity x) => new()
    {
        Id=x.Id.ToString("D"), HabitId=x.HabitId.ToString("D"), ActivityDate=Date(x.ActivityDate),
        Resolution=(int)x.Resolution, RecordedAtUtcMs=Ms(x.RecordedAtUtc),
        CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc), DeletedAtUtcMs=Ms(x.DeletedAtUtc)
    };
    public static HabitActivity ToDomain(this HabitActivityRecord x) => HabitActivity.Rehydrate(
        Guid.Parse(x.Id), Guid.Parse(x.HabitId), Date(x.ActivityDate), (ActivityResolution)x.Resolution,
        Dt(x.RecordedAtUtcMs), Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs), Dt(x.DeletedAtUtcMs));

    public static BrainDumpRecord ToRecord(this BrainDumpEntry x) => new()
    {
        Id=x.Id.ToString("D"), RawText=x.RawText, Classification=x.Classification.HasValue?(int)x.Classification.Value:null,
        ClassificationConfidence=x.ClassificationConfidence.HasValue?(double)x.ClassificationConfidence.Value:null,
        ProcessingStatus=(int)x.ProcessingStatus, ProcessedAtUtcMs=Ms(x.ProcessedAtUtc), CreatedEntityId=x.CreatedEntityId?.ToString("D"),
        CreatedEntityType=x.CreatedEntityType, AiProvider=x.AiProvider, FailureMessage=x.FailureMessage, SuggestionJson=x.SuggestionJson,
        CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc), DeletedAtUtcMs=Ms(x.DeletedAtUtc)
    };
    public static BrainDumpEntry ToDomain(this BrainDumpRecord x) => BrainDumpEntry.Rehydrate(Guid.Parse(x.Id), x.RawText,
        x.Classification.HasValue?(BrainDumpClassification)x.Classification.Value:null, x.ClassificationConfidence.HasValue?(decimal)x.ClassificationConfidence.Value:null,
        (BrainDumpProcessingStatus)x.ProcessingStatus, Dt(x.ProcessedAtUtcMs), ParseGuid(x.CreatedEntityId), x.CreatedEntityType,
        x.AiProvider, x.FailureMessage, x.SuggestionJson, Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs), Dt(x.DeletedAtUtcMs));

    public static NoteRecord ToRecord(this NoteItem x) => new() { Id=x.Id.ToString("D"), Title=x.Title, Content=x.Content,
        CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc), DeletedAtUtcMs=Ms(x.DeletedAtUtc) };
    public static NoteItem ToDomain(this NoteRecord x) => NoteItem.Rehydrate(Guid.Parse(x.Id), x.Title, x.Content,
        Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs), Dt(x.DeletedAtUtcMs));

    public static DailyPlanRecord ToRecord(this DailyPlan x) => new() { Id=x.Id.ToString("D"), PlanDate=Date(x.PlanDate),
        GeneratedAtUtcMs=Ms(x.GeneratedAtUtc), GenerationSource=(int)x.GenerationSource, ProviderName=x.ProviderName, Summary=x.Summary,
        CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc) };
    public static DailyPlan ToDomain(this DailyPlanRecord x) => DailyPlan.Rehydrate(Guid.Parse(x.Id), Date(x.PlanDate),
        Dt(x.GeneratedAtUtcMs), (PlanGenerationSource)x.GenerationSource, x.ProviderName, x.Summary, Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs));

    public static DailyPlanItemRecord ToRecord(this DailyPlanItem x) => new() { Id=x.Id.ToString("D"), DailyPlanId=x.DailyPlanId.ToString("D"),
        ItemType=(int)x.ItemType, SourceEntityId=x.SourceEntityId.ToString("D"), Title=x.Title, Rank=x.Rank, Reason=x.Reason,
        PlannedMinutes=x.PlannedMinutes, IsCompleted=x.IsCompleted, CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc) };
    public static DailyPlanItem ToDomain(this DailyPlanItemRecord x) => DailyPlanItem.Rehydrate(Guid.Parse(x.Id), Guid.Parse(x.DailyPlanId),
        (PlanItemType)x.ItemType, Guid.Parse(x.SourceEntityId), x.Title, x.Rank, x.Reason, x.IsCompleted, x.PlannedMinutes,
        Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs));

    public static WeeklyReviewRecord ToRecord(this WeeklyReview x) => new() { Id=x.Id.ToString("D"), WeekStartDate=Date(x.WeekStartDate),
        WeekEndDate=Date(x.WeekEndDate), CompletedTaskCount=x.CompletedTaskCount, MissedActivityCount=x.MissedActivityCount,
        HabitConsistency=(double)x.HabitConsistency, GoalProgressSummary=x.GoalProgressSummary,
        Observations=x.Observations, Recommendations=x.Recommendations,
        GenerationSource=(int)x.GenerationSource, ProviderName=x.ProviderName, GeneratedAtUtcMs=Ms(x.GeneratedAtUtc), CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc) };
    public static WeeklyReview ToDomain(this WeeklyReviewRecord x) => WeeklyReview.Rehydrate(Guid.Parse(x.Id), Date(x.WeekStartDate),
        Date(x.WeekEndDate), x.CompletedTaskCount, x.MissedActivityCount, (decimal)x.HabitConsistency,
        x.GoalProgressSummary, x.Observations, x.Recommendations, (PlanGenerationSource)x.GenerationSource, x.ProviderName, Dt(x.GeneratedAtUtcMs), Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs));

    public static LifeBalanceRecord ToRecord(this LifeBalanceSnapshot x) => new()
    {
        Id=x.Id.ToString("D"), SnapshotDate=Date(x.SnapshotDate),
        BusinessScore=(double?)x.BusinessScore, FinancialScore=(double?)x.FinancialScore,
        HealthScore=(double?)x.HealthScore, FamilyFriendsScore=(double?)x.FamilyFriendsScore,
        LoveRomanceScore=(double?)x.LoveRomanceScore,
        PersonalDevelopmentSpiritualityScore=(double?)x.PersonalDevelopmentSpiritualityScore,
        RecreationEntertainmentScore=(double?)x.RecreationEntertainmentScore,
        LivingEnvironmentScore=(double?)x.LivingEnvironmentScore,
        OverallScore=(double?)x.OverallScore,
        CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc)
    };
    public static LifeBalanceSnapshot ToDomain(this LifeBalanceRecord x) => LifeBalanceSnapshot.Rehydrate(
        Guid.Parse(x.Id), Date(x.SnapshotDate),
        (decimal?)x.BusinessScore, (decimal?)x.FinancialScore, (decimal?)x.HealthScore,
        (decimal?)x.FamilyFriendsScore, (decimal?)x.LoveRomanceScore,
        (decimal?)x.PersonalDevelopmentSpiritualityScore, (decimal?)x.RecreationEntertainmentScore,
        (decimal?)x.LivingEnvironmentScore, (decimal?)x.OverallScore,
        Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs));


    public static MemoryNodeRecord ToRecord(this MemoryNode x) => new()
    {
        Id=x.Id.ToString("D"), Title=x.Title, OriginalText=x.OriginalText, Summary=x.Summary,
        Kind=(int)x.Kind, FactStatus=(int)x.FactStatus, Scope=(int)x.Scope, Sensitivity=(int)x.Sensitivity,
        Importance=x.Importance, Confidence=(double)x.Confidence, RecordedAtUtcMs=Ms(x.RecordedAtUtc),
        OccurredAtUtcMs=Ms(x.OccurredAtUtc), ValidFromUtcMs=Ms(x.ValidFromUtc), ValidUntilUtcMs=Ms(x.ValidUntilUtc),
        LastConfirmedAtUtcMs=Ms(x.LastConfirmedAtUtc), IsUserConfirmed=x.IsUserConfirmed,
        CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc), DeletedAtUtcMs=Ms(x.DeletedAtUtc)
    };

    public static MemoryNode ToDomain(this MemoryNodeRecord x) => MemoryNode.Rehydrate(
        Guid.Parse(x.Id), x.Title, x.OriginalText, x.Summary, (MemoryKind)x.Kind, (FactStatus)x.FactStatus,
        (MemoryScope)x.Scope, (MemorySensitivity)x.Sensitivity, x.Importance, (decimal)x.Confidence,
        Dt(x.RecordedAtUtcMs), Dt(x.OccurredAtUtcMs), Dt(x.ValidFromUtcMs), Dt(x.ValidUntilUtcMs),
        Dt(x.LastConfirmedAtUtcMs), x.IsUserConfirmed, Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs), Dt(x.DeletedAtUtcMs));

    public static MemoryEdgeRecord ToRecord(this MemoryEdge x) => new()
    {
        Id=x.Id.ToString("D"), SourceNodeId=x.SourceNodeId.ToString("D"), TargetNodeId=x.TargetNodeId.ToString("D"),
        RelationType=(int)x.RelationType, Strength=(double)x.Strength, Confidence=(double)x.Confidence,
        IsUserConfirmed=x.IsUserConfirmed, CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc),
        DeletedAtUtcMs=Ms(x.DeletedAtUtc)
    };

    public static MemoryEdge ToDomain(this MemoryEdgeRecord x) => MemoryEdge.Rehydrate(
        Guid.Parse(x.Id), Guid.Parse(x.SourceNodeId), Guid.Parse(x.TargetNodeId), (MemoryRelationType)x.RelationType,
        (decimal)x.Strength, (decimal)x.Confidence, x.IsUserConfirmed, Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs), Dt(x.DeletedAtUtcMs));

    public static HabitCoachProgramRecord ToRecord(this HabitCoachProgram x) => new()
    {
        Id=x.Id.ToString("D"), HabitId=x.HabitId.ToString("D"), Title=x.Title, MinimumVersion=x.MinimumVersion,
        DailyMinuteBudget=x.DailyMinuteBudget, Status=(int)x.Status, StartedAtUtcMs=Ms(x.StartedAtUtc),
        ExperiencePoints=x.ExperiencePoints, RecoveryCount=x.RecoveryCount,
        CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc), DeletedAtUtcMs=Ms(x.DeletedAtUtc)
    };

    public static HabitCoachProgram ToDomain(this HabitCoachProgramRecord x) => HabitCoachProgram.Rehydrate(
        Guid.Parse(x.Id), Guid.Parse(x.HabitId), x.Title, x.MinimumVersion, x.DailyMinuteBudget,
        (CoachProgramStatus)x.Status, Dt(x.StartedAtUtcMs), x.ExperiencePoints, x.RecoveryCount,
        Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs), Dt(x.DeletedAtUtcMs));

    public static CoachMissionRecord ToRecord(this CoachMission x) => new()
    {
        Id=x.Id.ToString("D"), ProgramId=x.ProgramId.ToString("D"), ScheduledDate=Date(x.ScheduledDate),
        Title=x.Title, Description=x.Description, EstimatedMinutes=x.EstimatedMinutes, Status=(int)x.Status,
        Score=x.Score, Reflection=x.Reflection, CompletedAtUtcMs=Ms(x.CompletedAtUtc),
        CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc), DeletedAtUtcMs=Ms(x.DeletedAtUtc)
    };

    public static CoachMission ToDomain(this CoachMissionRecord x) => CoachMission.Rehydrate(
        Guid.Parse(x.Id), Guid.Parse(x.ProgramId), Date(x.ScheduledDate), x.Title, x.Description,
        x.EstimatedMinutes, (CoachMissionStatus)x.Status, x.Score, x.Reflection, Dt(x.CompletedAtUtcMs),
        Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs), Dt(x.DeletedAtUtcMs));


    public static DailyCheckInRecord ToRecord(this DailyCheckIn x) => new()
    {
        Id=x.Id.ToString("D"), Date=Date(x.Date), MorningFocus=x.MorningFocus,
        MorningEnergy=(int)x.MorningEnergy, MorningCompletedAtUtcMs=Ms(x.MorningCompletedAtUtc),
        EveningReflection=x.EveningReflection, EveningCompletedAtUtcMs=Ms(x.EveningCompletedAtUtc),
        CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc), DeletedAtUtcMs=Ms(x.DeletedAtUtc)
    };

    public static DailyCheckIn ToDomain(this DailyCheckInRecord x) => DailyCheckIn.Rehydrate(
        Guid.Parse(x.Id), Date(x.Date), x.MorningFocus, (DailyEnergyLevel)x.MorningEnergy,
        Dt(x.MorningCompletedAtUtcMs), x.EveningReflection, Dt(x.EveningCompletedAtUtcMs),
        Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs), Dt(x.DeletedAtUtcMs));

    public static LocalUserProfileRecord ToRecord(this LocalUserProfile x) => new()
    {
        Id = x.Id.ToString("D"),
        DisplayName = x.DisplayName,
        AccountType = (int)x.AccountType,
        OnboardingCompleted = x.OnboardingCompleted,
        CreatedAtUtcMs = Ms(x.CreatedAtUtc),
        UpdatedAtUtcMs = Ms(x.UpdatedAtUtc)
    };

    public static LocalUserProfile ToDomain(this LocalUserProfileRecord x) => LocalUserProfile.Rehydrate(
        Guid.Parse(x.Id), x.DisplayName, (LocalAccountType)x.AccountType, x.OnboardingCompleted,
        Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs));

    public static LifeWheelAssessmentRecord ToRecord(this LifeWheelAssessment x) => new()
    {
        Id = x.Id.ToString("D"),
        AssessmentDate = Date(x.AssessmentDate),
        Domain = (int)x.Domain,
        Satisfaction = x.Satisfaction,
        Importance = x.Importance,
        Target = x.Target,
        IsFocus = x.IsFocus,
        CreatedAtUtcMs = Ms(x.CreatedAtUtc),
        UpdatedAtUtcMs = Ms(x.UpdatedAtUtc)
    };

    public static LifeWheelAssessment ToDomain(this LifeWheelAssessmentRecord x) => LifeWheelAssessment.Rehydrate(
        Guid.Parse(x.Id), Date(x.AssessmentDate), (LifeArea)x.Domain, x.Satisfaction,
        x.Importance, x.Target, x.IsFocus, Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs));

    public static PerformanceSnapshotRecord ToRecord(this PerformanceSnapshot x) => new()
    {
        Id = x.Id.ToString("D"),
        SnapshotDate = Date(x.SnapshotDate),
        TaskReliability = (double)x.TaskReliability,
        HabitConsistency = (double)x.HabitConsistency,
        GoalMomentum = (double)x.GoalMomentum,
        PlanningRealism = (double)x.PlanningRealism,
        ReflectionRecovery = (double)x.ReflectionRecovery,
        OverallScore = (double)x.OverallScore,
        EvidenceCount = x.EvidenceCount,
        ActiveDays = x.ActiveDays,
        Confidence = (int)x.Confidence,
        CreatedAtUtcMs = Ms(x.CreatedAtUtc),
        UpdatedAtUtcMs = Ms(x.UpdatedAtUtc)
    };

    public static PerformanceSnapshot ToDomain(this PerformanceSnapshotRecord x) => PerformanceSnapshot.Rehydrate(
        Guid.Parse(x.Id), Date(x.SnapshotDate), (decimal)x.TaskReliability, (decimal)x.HabitConsistency,
        (decimal)x.GoalMomentum, (decimal)x.PlanningRealism, (decimal)x.ReflectionRecovery,
        (decimal)x.OverallScore, x.EvidenceCount, x.ActiveDays, (ScoreConfidence)x.Confidence,
        Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs));

    private static Guid? ParseGuid(string? value) => Guid.TryParse(value, out var id) ? id : null;
}
