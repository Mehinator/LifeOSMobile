using Xunit;
using LifeOS.Application.Services;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Tests;

public sealed class CoreLogicTests
{
    [Fact]
    public void Habit_streak_uses_yesterday_when_today_is_not_completed()
    {
        var today=new DateOnly(2026,7,28);
        IReadOnlySet<DateOnly> dates=new HashSet<DateOnly>{today.AddDays(-1),today.AddDays(-2),today.AddDays(-3)};
        Assert.Equal(3,HabitService.CalculateStreak(dates,today));
    }

    [Fact]
    public void Completed_task_sets_completion_timestamp()
    {
        var now=new DateTimeOffset(2026,7,28,12,0,0,TimeSpan.Zero);
        var task=new TaskItem("Ship Phase 1",TaskPriority.High,now);
        task.SetStatus(WorkItemStatus.Completed,now.AddHours(1));
        Assert.Equal(WorkItemStatus.Completed,task.Status);
        Assert.Equal(now.AddHours(1),task.CompletedAtUtc);
    }

    [Fact]
    public void Local_planner_score_prioritizes_overdue_critical_task()
    {
        var now=new DateTimeOffset(2026,7,28,12,0,0,TimeSpan.Zero);
        var critical=new TaskItem("Urgent",TaskPriority.Critical,now.AddDays(-2),now.AddDays(-1));
        var low=new TaskItem("Later",TaskPriority.Low,now,now.AddDays(20));
        Assert.True(
            DailyPlannerService.CalculateLocalScore(critical,new Dictionary<Guid,int>(),now) >
            DailyPlannerService.CalculateLocalScore(low,new Dictionary<Guid,int>(),now));
    }

    [Fact]
    public void Reopened_task_clears_completion_timestamp()
    {
        var now=new DateTimeOffset(2026,7,28,12,0,0,TimeSpan.Zero);
        var task=new TaskItem("Review plan",TaskPriority.Medium,now);
        task.SetStatus(WorkItemStatus.Completed,now.AddMinutes(5));
        task.SetStatus(WorkItemStatus.InProgress,now.AddMinutes(10));

        Assert.Equal(WorkItemStatus.InProgress,task.Status);
        Assert.Null(task.CompletedAtUtc);
    }

    [Fact]
    public void Habit_streak_stops_at_first_gap()
    {
        var today=new DateOnly(2026,7,28);
        IReadOnlySet<DateOnly> dates=new HashSet<DateOnly>
        {
            today,
            today.AddDays(-1),
            today.AddDays(-3)
        };

        Assert.Equal(2,HabitService.CalculateStreak(dates,today));
    }

    [Fact]
    public void Life_balance_ignores_areas_without_data()
    {
        var snapshot=new LifeBalanceSnapshot(new DateOnly(2026,7,28),80m,null,60m,null,DateTimeOffset.UtcNow);
        Assert.Equal(70m,snapshot.OverallScore);
    }
    [Fact]
    public void Weekly_review_keeps_goal_progress_and_clamps_negative_counts()
    {
        var review = new WeeklyReview(
            new DateOnly(2026, 7, 22),
            new DateOnly(2026, 7, 28),
            -1,
            -2,
            75m,
            "Learn English: 50%",
            "Good consistency.",
            "Keep going.",
            PlanGenerationSource.Local,
            DateTimeOffset.UtcNow);

        Assert.Equal(0, review.CompletedTaskCount);
        Assert.Equal(0, review.MissedActivityCount);
        Assert.Equal("Learn English: 50%", review.GoalProgressSummary);
    }

}
