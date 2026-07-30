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
        CompletedAtUtcMs=Ms(x.CompletedAtUtc), SortOrder=x.SortOrder, CreatedAtUtcMs=Ms(x.CreatedAtUtc),
        UpdatedAtUtcMs=Ms(x.UpdatedAtUtc), DeletedAtUtcMs=Ms(x.DeletedAtUtc)
    };
    public static TaskItem ToDomain(this TaskRecord x) => TaskItem.Rehydrate(Guid.Parse(x.Id), x.Title, x.Description,
        (WorkItemStatus)x.Status, (TaskPriority)x.Priority, Dt(x.DueDateUtcMs), ParseGuid(x.GoalId),
        x.LifeArea.HasValue?(LifeArea)x.LifeArea.Value:null, Dt(x.CompletedAtUtcMs), x.SortOrder, Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs), Dt(x.DeletedAtUtcMs));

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
        StartDate=Date(x.StartDate), IsActive=x.IsActive, CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc), DeletedAtUtcMs=Ms(x.DeletedAtUtc)
    };
    public static Habit ToDomain(this HabitRecord x) => Habit.Rehydrate(Guid.Parse(x.Id), x.Title, x.Description,
        (LifeArea)x.LifeArea, Date(x.StartDate), x.IsActive, Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs), Dt(x.DeletedAtUtcMs));

    public static HabitCompletionRecord ToRecord(this HabitCompletion x) => new()
    {
        Id=x.Id.ToString("D"), HabitId=x.HabitId.ToString("D"), CompletionDate=Date(x.CompletionDate),
        CompletedAtUtcMs=Ms(x.CompletedAtUtc), CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc)
    };
    public static HabitCompletion ToDomain(this HabitCompletionRecord x) => HabitCompletion.Rehydrate(Guid.Parse(x.Id),
        Guid.Parse(x.HabitId), Date(x.CompletionDate), Dt(x.CompletedAtUtcMs), Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs));

    public static BrainDumpRecord ToRecord(this BrainDumpEntry x) => new()
    {
        Id=x.Id.ToString("D"), RawText=x.RawText, Classification=x.Classification.HasValue?(int)x.Classification.Value:null,
        ClassificationConfidence=x.ClassificationConfidence.HasValue?(double)x.ClassificationConfidence.Value:null,
        ProcessingStatus=(int)x.ProcessingStatus, ProcessedAtUtcMs=Ms(x.ProcessedAtUtc), CreatedEntityId=x.CreatedEntityId?.ToString("D"),
        CreatedEntityType=x.CreatedEntityType, AiProvider=x.AiProvider, FailureMessage=x.FailureMessage,
        CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc), DeletedAtUtcMs=Ms(x.DeletedAtUtc)
    };
    public static BrainDumpEntry ToDomain(this BrainDumpRecord x) => BrainDumpEntry.Rehydrate(Guid.Parse(x.Id), x.RawText,
        x.Classification.HasValue?(BrainDumpClassification)x.Classification.Value:null, x.ClassificationConfidence.HasValue?(decimal)x.ClassificationConfidence.Value:null,
        (BrainDumpProcessingStatus)x.ProcessingStatus, Dt(x.ProcessedAtUtcMs), ParseGuid(x.CreatedEntityId), x.CreatedEntityType,
        x.AiProvider, x.FailureMessage, Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs), Dt(x.DeletedAtUtcMs));

    public static NoteRecord ToRecord(this NoteItem x) => new() { Id=x.Id.ToString("D"), Title=x.Title, Content=x.Content,
        CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc), DeletedAtUtcMs=Ms(x.DeletedAtUtc) };
    public static NoteItem ToDomain(this NoteRecord x) => NoteItem.Rehydrate(Guid.Parse(x.Id), x.Title, x.Content,
        Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs), Dt(x.DeletedAtUtcMs));

    public static DailyPlanRecord ToRecord(this DailyPlan x) => new() { Id=x.Id.ToString("D"), PlanDate=Date(x.PlanDate),
        GeneratedAtUtcMs=Ms(x.GeneratedAtUtc), GenerationSource=(int)x.GenerationSource, Summary=x.Summary,
        CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc) };
    public static DailyPlan ToDomain(this DailyPlanRecord x) => DailyPlan.Rehydrate(Guid.Parse(x.Id), Date(x.PlanDate),
        Dt(x.GeneratedAtUtcMs), (PlanGenerationSource)x.GenerationSource, x.Summary, Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs));

    public static DailyPlanItemRecord ToRecord(this DailyPlanItem x) => new() { Id=x.Id.ToString("D"), DailyPlanId=x.DailyPlanId.ToString("D"),
        ItemType=(int)x.ItemType, SourceEntityId=x.SourceEntityId.ToString("D"), Title=x.Title, Rank=x.Rank, Reason=x.Reason,
        IsCompleted=x.IsCompleted, CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc) };
    public static DailyPlanItem ToDomain(this DailyPlanItemRecord x) => DailyPlanItem.Rehydrate(Guid.Parse(x.Id), Guid.Parse(x.DailyPlanId),
        (PlanItemType)x.ItemType, Guid.Parse(x.SourceEntityId), x.Title, x.Rank, x.Reason, x.IsCompleted, Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs));

    public static WeeklyReviewRecord ToRecord(this WeeklyReview x) => new() { Id=x.Id.ToString("D"), WeekStartDate=Date(x.WeekStartDate),
        WeekEndDate=Date(x.WeekEndDate), CompletedTaskCount=x.CompletedTaskCount, MissedActivityCount=x.MissedActivityCount,
        HabitConsistency=(double)x.HabitConsistency, GoalProgressSummary=x.GoalProgressSummary,
        Observations=x.Observations, Recommendations=x.Recommendations,
        GenerationSource=(int)x.GenerationSource, GeneratedAtUtcMs=Ms(x.GeneratedAtUtc), CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc) };
    public static WeeklyReview ToDomain(this WeeklyReviewRecord x) => WeeklyReview.Rehydrate(Guid.Parse(x.Id), Date(x.WeekStartDate),
        Date(x.WeekEndDate), x.CompletedTaskCount, x.MissedActivityCount, (decimal)x.HabitConsistency,
        x.GoalProgressSummary, x.Observations, x.Recommendations, (PlanGenerationSource)x.GenerationSource, Dt(x.GeneratedAtUtcMs), Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs));

    public static LifeBalanceRecord ToRecord(this LifeBalanceSnapshot x) => new() { Id=x.Id.ToString("D"), SnapshotDate=Date(x.SnapshotDate),
        CareerScore=(double?)x.CareerScore, HealthScore=(double?)x.HealthScore, LearningScore=(double?)x.LearningScore,
        PersonalDevelopmentScore=(double?)x.PersonalDevelopmentScore, OverallScore=(double?)x.OverallScore,
        CreatedAtUtcMs=Ms(x.CreatedAtUtc), UpdatedAtUtcMs=Ms(x.UpdatedAtUtc) };
    public static LifeBalanceSnapshot ToDomain(this LifeBalanceRecord x) => LifeBalanceSnapshot.Rehydrate(Guid.Parse(x.Id), Date(x.SnapshotDate),
        (decimal?)x.CareerScore, (decimal?)x.HealthScore, (decimal?)x.LearningScore, (decimal?)x.PersonalDevelopmentScore,
        (decimal?)x.OverallScore, Dt(x.CreatedAtUtcMs), Dt(x.UpdatedAtUtcMs));

    private static Guid? ParseGuid(string? value) => Guid.TryParse(value, out var id) ? id : null;
}
