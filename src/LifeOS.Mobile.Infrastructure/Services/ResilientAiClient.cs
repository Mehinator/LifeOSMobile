using System.Text.Json;
using System.Net.Http.Json;
using LifeOS.Application.Abstractions;
using LifeOS.Contracts;
using LifeOS.Domain.Enums;

namespace LifeOS.Mobile.Infrastructure.Services;

public sealed class ResilientAiClient(HttpClient httpClient, IUserPrivacySettings privacy) : IBrainDumpClassifier, IDailyPlanAdvisor, IWeeklyReviewAdvisor
{
    public async Task<ClassificationAdvice> ClassifyAsync(string text,string language,CancellationToken ct)
    {
        if(!privacy.AiProcessingAllowed) return LocalClassify(text,language);
        try
        {
            using var response=await httpClient.PostAsJsonAsync("api/v1/ai/classify-brain-dump",new BrainDumpClassificationRequest(text,language),ct);
            response.EnsureSuccessStatusCode();
            var value=await response.Content.ReadFromJsonAsync<BrainDumpClassificationResponse>(cancellationToken:ct) ?? throw new InvalidOperationException("Empty AI response.");
            if(string.IsNullOrWhiteSpace(value.Title))throw new InvalidOperationException("AI classification title was empty.");
            var title=value.Title.Trim();
            if(title.Length>120)title=title[..120];
            var description=string.IsNullOrWhiteSpace(value.Description)?null:value.Description.Trim();
            if(description is { Length: > 800 })description=description[..800];
            return new ClassificationAdvice(ParseClassification(value.Type),title,description,
                ParsePriority(value.Priority),ParseArea(value.LifeArea),Math.Clamp(value.Confidence,0m,1m),
                string.IsNullOrWhiteSpace(value.Provider)?"api":value.Provider.Trim());
        }
        catch(Exception ex) when(!ct.IsCancellationRequested && ex is (HttpRequestException or TaskCanceledException or InvalidOperationException or JsonException))
        {
            return LocalClassify(text,language);
        }
    }

    public async Task<PlanningAdvice> AdviseAsync(PlanningContext context,string language,CancellationToken ct)
    {
        if(!privacy.AiProcessingAllowed) return LocalPlan(context,language);
        var request=new DailyPlanRequest(context.Date,language,
            context.Tasks.Select(x=>new PlannerTaskCandidate(x.Id,x.Title,x.Priority.ToString(),x.DueDateUtc,x.GoalImportance,x.LifeArea?.ToString(),x.LocalScore)).ToArray(),
            context.Habits.Select(x=>new PlannerHabitCandidate(x.Id,x.Title,x.LifeArea.ToString(),x.CurrentStreak,x.CompletedToday)).ToArray());
        try
        {
            using var response=await httpClient.PostAsJsonAsync("api/v1/ai/generate-daily-plan",request,ct);
            response.EnsureSuccessStatusCode();
            var value=await response.Content.ReadFromJsonAsync<DailyPlanResponse>(cancellationToken:ct)
                ??throw new InvalidOperationException("Empty AI response.");
            var validatedItems=ValidatePlanItems(value.Items,context);
            if(validatedItems.Count==0&&(context.Tasks.Count>0||context.Habits.Any(x=>!x.CompletedToday)))
                return LocalPlan(context,language);
            var local=LocalPlan(context,language);
            var summary=string.IsNullOrWhiteSpace(value.Summary)?local.Summary:value.Summary.Trim();
            if(summary.Length>300)summary=summary[..300];
            return new PlanningAdvice(summary,validatedItems,
                string.IsNullOrWhiteSpace(value.Provider)?"api":value.Provider.Trim(),true);
        }
        catch(Exception ex) when(!ct.IsCancellationRequested && ex is (HttpRequestException or TaskCanceledException or InvalidOperationException or JsonException))
        {
            return LocalPlan(context,language);
        }
    }

    public async Task<ReviewAdvice> AdviseAsync(ReviewContext context,string language,CancellationToken ct)
    {
        if(!privacy.AiProcessingAllowed)return LocalReview(context,language);
        var request=new WeeklyReviewRequest(context.Start,context.End,language,context.CompletedTaskCount,context.MissedActivityCount,
            context.Goals.Select(x=>new GoalReviewMetric(x.Id,x.Title,x.ProgressPercent,x.PreviousProgressPercent)).ToArray(),
            context.Habits.Select(x=>new HabitReviewMetric(x.Id,x.Title,x.ConsistencyPercent,x.CurrentStreak)).ToArray());
        try
        {
            using var response=await httpClient.PostAsJsonAsync("api/v1/ai/generate-weekly-review",request,ct);response.EnsureSuccessStatusCode();
            var value=await response.Content.ReadFromJsonAsync<WeeklyReviewResponse>(cancellationToken:ct)??throw new InvalidOperationException("Empty AI response.");
            var local=LocalReview(context,language);
            return new ReviewAdvice(
                CleanNarrative(value.Observations,local.Observations),
                CleanNarrative(value.Recommendations,local.Recommendations),
                string.IsNullOrWhiteSpace(value.Provider)?"api":value.Provider.Trim(),true);
        }
        catch(Exception ex) when(!ct.IsCancellationRequested && ex is (HttpRequestException or TaskCanceledException or InvalidOperationException or JsonException))
        {
            return LocalReview(context,language);
        }
    }

    private static ClassificationAdvice LocalClassify(string text,string language)
    {
        var value=text.Trim();var lower=value.ToLowerInvariant();
        var habit=ContainsAny(lower,"every day","daily","habit","هر روز","روزانه","عادت");
        var goal=ContainsAny(lower,"i want to","become","learn","lose weight","می خواهم","میخوام","یاد بگیر","تبدیل شوم","هدف");
        var note=ContainsAny(lower,"note","remember","یادداشت","به خاطر بسپار");
        var type=habit?BrainDumpClassification.Habit:goal?BrainDumpClassification.Goal:note?BrainDumpClassification.Note:BrainDumpClassification.Task;
        var priority=ContainsAny(lower,"urgent","asap","فوری","ضروری")?TaskPriority.Critical:ContainsAny(lower,"important","مهم")?TaskPriority.High:TaskPriority.Medium;
        var area=ContainsAny(lower,"exercise","water","weight","health","ورزش","آب","وزن","سلامت")?LifeArea.Health:
            ContainsAny(lower,"money","finance","income","پول","مالی","درآمد")?LifeArea.Financial:
            ContainsAny(lower,"game","play","fun","بازی","تفریح","سرگرمی")?LifeArea.RecreationEntertainment:
            ContainsAny(lower,"family","friend","خانواده","دوست")?LifeArea.FamilyFriends:
            ContainsAny(lower,"love","partner","عشق","همسر")?LifeArea.LoveRomance:
            ContainsAny(lower,"home","room","خانه","اتاق","محیط")?LifeArea.LivingEnvironment:
            ContainsAny(lower,"developer","work","career","job","توسعه دهنده","کار","شغل")?LifeArea.Business:LifeArea.PersonalDevelopmentSpirituality;
        return new ClassificationAdvice(type,ShortTitle(value),null,priority,area,.65m,"local");
    }

    private static PlanningAdvice LocalPlan(PlanningContext context,string language)
    {
        var fa=language.StartsWith("fa",StringComparison.OrdinalIgnoreCase);
        var items=new List<PlanningItem>();
        var rank=1;
        var orderedTasks=context.Tasks.OrderByDescending(x=>x.LocalScore).ToArray();
        foreach(var task in orderedTasks.Take(3))
            items.Add(new PlanningItem(task.Id,PlanItemType.TopPriority,task.Title,rank++,
                fa?"براساس فوریت، اولویت و موعد انجام":"Based on urgency, priority, and due date", task.EstimatedMinutes));
        foreach(var task in orderedTasks.Skip(3).Take(2))
            items.Add(new PlanningItem(task.Id,PlanItemType.RecommendedTask,task.Title,rank++,
                fa?"پیشنهاد مناسب پس از اولویت‌های اصلی":"A useful next action after the top priorities", task.EstimatedMinutes));
        foreach(var habit in context.Habits.Where(x=>!x.CompletedToday).Take(2))
            items.Add(new PlanningItem(habit.Id,PlanItemType.SuggestedHabit,habit.Title,rank++,
                fa?"برای حفظ پیوستگی عادت":"To protect habit consistency", 10));
        return new PlanningAdvice(fa?"برنامه امروز براساس داده‌های محلی ساخته شد.":"Today's plan was created from local data.",items,"local",false);
    }

    private static IReadOnlyList<PlanningItem> ValidatePlanItems(
        IReadOnlyList<DailyPlanSuggestion>? suggestions,
        PlanningContext context)
    {
        if(suggestions is null)return Array.Empty<PlanningItem>();
        var taskById=context.Tasks.GroupBy(x=>x.Id).ToDictionary(x=>x.Key,x=>x.First());
        var habitById=context.Habits.GroupBy(x=>x.Id).ToDictionary(x=>x.Key,x=>x.First());
        var result=new List<PlanningItem>();
        var seen=new HashSet<Guid>();
        var topCount=0;
        var recommendedCount=0;
        var habitCount=0;

        foreach(var suggestion in suggestions.OrderBy(x=>x.Rank))
        {
            if(suggestion.SourceId==Guid.Empty||!seen.Add(suggestion.SourceId))continue;
            var type=ParsePlanType(suggestion.ItemType);
            if(type==PlanItemType.SuggestedHabit)
            {
                if(habitCount>=2||!habitById.TryGetValue(suggestion.SourceId,out var habit)||habit.CompletedToday)continue;
                habitCount++;
                result.Add(new PlanningItem(habit.Id,type,habit.Title,result.Count+1,CleanReason(suggestion.Reason),10));
            }
            else
            {
                if(!taskById.TryGetValue(suggestion.SourceId,out var task))continue;
                if(type==PlanItemType.TopPriority)
                {
                    if(topCount>=3)continue;
                    topCount++;
                }
                else
                {
                    if(recommendedCount>=2)continue;
                    recommendedCount++;
                }
                result.Add(new PlanningItem(task.Id,type,task.Title,result.Count+1,CleanReason(suggestion.Reason),task.EstimatedMinutes));
            }
            if(result.Count==7)break;
        }
        return result;
    }

    private static string CleanReason(string? value)
    {
        var result=string.IsNullOrWhiteSpace(value)?"Selected from your current priorities.":value.Trim();
        return result.Length<=160?result:result[..160];
    }

    private static ReviewAdvice LocalReview(ReviewContext context,string language)
    {
        var fa=language.StartsWith("fa",StringComparison.OrdinalIgnoreCase);
        var observations=fa
            ?$"این هفته {context.CompletedTaskCount} کار تکمیل شد و {context.MissedActivityCount} فعالیت انجام نشد."
            :$"You completed {context.CompletedTaskCount} tasks and missed {context.MissedActivityCount} planned activities this week.";
        var recommendations=context.MissedActivityCount>0
            ?(fa?"تعداد کارهای روزانه را کمتر و واقع‌بینانه‌تر انتخاب کنید.":"Choose fewer, more realistic daily commitments.")
            :(fa?"روند فعلی را ادامه دهید.":"Keep the current rhythm.");
        return new ReviewAdvice(observations,recommendations,"local",false);
    }

    private static string CleanNarrative(string? value,string fallback)
    {
        var result=string.IsNullOrWhiteSpace(value)?fallback:value.Trim();
        return result.Length<=800?result:result[..800];
    }

    private static bool ContainsAny(string text,params string[] values)=>values.Any(text.Contains);
    private static string ShortTitle(string text)=>text.Length<=80?text:text[..77]+"...";
    private static BrainDumpClassification ParseClassification(string value)=>Enum.TryParse<BrainDumpClassification>(value,true,out var x)?x:BrainDumpClassification.Note;
    private static TaskPriority ParsePriority(string value)=>Enum.TryParse<TaskPriority>(value,true,out var x)?x:TaskPriority.Medium;
    private static LifeArea? ParseArea(string? value)=>Enum.TryParse<LifeArea>(value,true,out var x)?x:null;
    private static PlanItemType ParsePlanType(string value)=>Enum.TryParse<PlanItemType>(value,true,out var x)?x:PlanItemType.RecommendedTask;
}
