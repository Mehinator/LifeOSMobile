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
        var snapshot=new LifeBalanceSnapshot(new DateOnly(2026,7,28),80m,null,60m,null,null,null,null,null,DateTimeOffset.UtcNow);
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

    [Fact]
    public void Unknown_habit_days_pause_streak_but_explicit_skip_ends_it()
    {
        var today = new DateOnly(2026, 7, 31);
        var resolutions = new Dictionary<DateOnly, ActivityResolution>
        {
            [today] = ActivityResolution.Unknown,
            [today.AddDays(-1)] = ActivityResolution.Completed,
            [today.AddDays(-3)] = ActivityResolution.Completed,
            [today.AddDays(-4)] = ActivityResolution.Skipped,
            [today.AddDays(-5)] = ActivityResolution.Completed
        };

        Assert.Equal(2, HabitService.CalculateResolvedStreak(
            resolutions,
            today,
            today.AddDays(-10)));
    }

    [Fact]
    public void Confirming_memory_converts_inference_to_confirmed_inference()
    {
        var now = new DateTimeOffset(2026, 7, 31, 10, 0, 0, TimeSpan.Zero);
        var memory = new MemoryNode(
            "Morning focus",
            "I may focus better in the morning.",
            "Possible morning preference",
            MemoryKind.Preference,
            FactStatus.Inference,
            MemoryScope.LongTerm,
            MemorySensitivity.Private,
            3,
            .7m,
            now,
            isUserConfirmed: false);

        memory.Confirm(now.AddMinutes(1));

        Assert.True(memory.IsUserConfirmed);
        Assert.Equal(FactStatus.ConfirmedInference, memory.FactStatus);
        Assert.Equal(now.AddMinutes(1), memory.LastConfirmedAtUtc);
    }

    [Fact]
    public void Task_planning_metadata_is_clamped_to_a_valid_session()
    {
        var now = new DateTimeOffset(2026, 7, 31, 10, 0, 0, TimeSpan.Zero);
        var task = new TaskItem(
            "Practice English",
            TaskPriority.High,
            now,
            estimatedMinutes: 20,
            minimumSessionMinutes: 90,
            canBeSplit: true);

        Assert.Equal(20, task.EstimatedMinutes);
        Assert.Equal(20, task.MinimumSessionMinutes);
    }

    [Fact]
    public void Daily_check_in_keeps_morning_and_evening_evidence_separate()
    {
        var now = new DateTimeOffset(2026, 7, 31, 5, 30, 0, TimeSpan.Zero);
        var checkIn = new DailyCheckIn(new DateOnly(2026, 7, 31), now);

        checkIn.SetMorning("Finish the release", DailyEnergyLevel.High, now);
        checkIn.SetEvening("Release finished; documentation remains.", now.AddHours(12));

        Assert.True(checkIn.HasMorningCheckIn);
        Assert.True(checkIn.HasEveningCheckIn);
        Assert.Equal(DailyEnergyLevel.High, checkIn.MorningEnergy);
        Assert.Contains("documentation", checkIn.EveningReflection, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Performance_snapshot_uses_fixed_component_weights()
    {
        var snapshot = new PerformanceSnapshot(
            new DateOnly(2026, 7, 31),
            100m,
            80m,
            50m,
            100m,
            0m,
            20,
            10,
            ScoreConfidence.Medium,
            DateTimeOffset.UtcNow);

        Assert.Equal(75m, snapshot.OverallScore);
    }

    [Fact]
    public void Life_wheel_summary_separates_level_from_balance()
    {
        var now = DateTimeOffset.UtcNow;
        var date = new DateOnly(2026, 7, 31);
        var values = Enum.GetValues<LifeArea>()
            .Select((domain, index) => new LifeWheelAssessment(
                date, domain, domain == LifeArea.Health ? 2 : 8, 5, 8, domain == LifeArea.Health, now))
            .ToArray();

        var summary = LifeWheelService.BuildSummary(values);

        Assert.True(summary.OverallLevel > 60m);
        Assert.True(summary.BalanceScore < summary.OverallLevel);
        Assert.Equal(LifeArea.Health, summary.AttentionDomain);
    }

    [Fact]
    public void Life_wheel_target_cannot_be_lower_than_current_satisfaction()
    {
        var assessment = new LifeWheelAssessment(
            new DateOnly(2026, 8, 1),
            LifeArea.Health,
            satisfaction: 8,
            importance: 4,
            target: 3,
            isFocus: false,
            now: DateTimeOffset.UtcNow);

        Assert.Equal(8, assessment.Target);
        Assert.Equal(4, assessment.Importance);
    }

    [Fact]
    public void Canonical_life_area_taxonomy_contains_only_the_eight_fixed_areas()
    {
        Assert.Equal(
            new[]
            {
                LifeArea.Business,
                LifeArea.Financial,
                LifeArea.Health,
                LifeArea.FamilyFriends,
                LifeArea.LoveRomance,
                LifeArea.PersonalDevelopmentSpirituality,
                LifeArea.RecreationEntertainment,
                LifeArea.LivingEnvironment
            },
            Enum.GetValues<LifeArea>());
    }

    [Fact]
    public void Reduce_and_quit_habits_keep_safe_limits()
    {
        var now = DateTimeOffset.UtcNow;
        var reduce = new Habit(
            "Mobile gaming",
            LifeArea.RecreationEntertainment,
            new DateOnly(2026, 8, 1),
            now,
            direction: HabitDirection.Reduce,
            dailyLimitMinutes: 45);
        var quit = new Habit(
            "Gaming after midnight",
            LifeArea.Health,
            new DateOnly(2026, 8, 1),
            now,
            direction: HabitDirection.Quit,
            dailyLimitMinutes: 60);

        Assert.True(reduce.IsReductionHabit);
        Assert.Equal(45, reduce.DailyLimitMinutes);
        Assert.True(quit.IsReductionHabit);
        Assert.Equal(0, quit.DailyLimitMinutes);
    }

}

public sealed class NarrativeTextTests
{
    [Fact]
    public void Smart_title_rejects_invented_word_and_keeps_doctor()
    {
        var title = NarrativeText.SafeReminderTitle(
            "فردا باید با دکتر تماس بگیرم و وقت بگیرم",
            "با دکتر تماس بگیرم",
            "تماس با دکستر");

        Assert.Equal("تماس با دکتر", title);
    }

    [Theory]
    [InlineData("فردا باید با دکتر تماس بگیرم", "تماس با دکتر")]
    [InlineData("بعد میخوام روی پروژه زیستارا کار کنم", "کار روی پروژه زیستارا")]
    [InlineData("بستنی فروشی بسته بود و نتونستم بستنی بخورم", "بستنی خوردن")]
    public void Smart_title_is_short_and_reminder_like(string input, string expected)
    {
        Assert.Equal(expected, NarrativeText.BuildReminderTitle(input));
    }

    [Fact]
    public void Semantic_similarity_recognizes_rephrased_duplicate()
    {
        var score = NarrativeText.Similarity(
            "فردا با دکتر تماس بگیرم",
            "تماس با دکتر");

        Assert.True(score >= .8d);
    }

    [Fact]
    public void Ai_evidence_must_come_from_original_text()
    {
        Assert.True(NarrativeText.HasExactEvidence(
            "فردا باید با دکتر تماس بگیرم و وقت بگیرم",
            "با دکتر تماس بگیرم"));
        Assert.False(NarrativeText.HasExactEvidence(
            "فردا باید با دکتر تماس بگیرم و وقت بگیرم",
            "جلسه با مدیر"));
    }

    [Fact]
    public void Completion_state_requires_completion_evidence()
    {
        Assert.True(NarrativeText.IsStateSupported(
            "امروز رفتم سر کار",
            LifeOS.Application.Models.NarrativeEventState.Completed));
        Assert.False(NarrativeText.IsStateSupported(
            "فردا میخوام برم سر کار",
            LifeOS.Application.Models.NarrativeEventState.Completed));
    }

    [Fact]
    public void Habit_requires_repetition_evidence()
    {
        Assert.True(NarrativeText.IsHabitSupported("هر شب ده دقیقه کتاب بخونم"));
        Assert.False(NarrativeText.IsHabitSupported("امشب ده دقیقه کتاب بخونم"));
    }
}
