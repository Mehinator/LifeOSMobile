using System.Text.Json;
using System.Text.Json.Nodes;
using LifeOS.Contracts;

namespace LifeOS.Api.Infrastructure.Ai;

public sealed class AiGateway(IAiProvider provider)
{
    private static readonly JsonSerializerOptions JsonOptions=new(JsonSerializerDefaults.Web);

    public async Task<BrainDumpClassificationResponse> ClassifyAsync(BrainDumpClassificationRequest request,CancellationToken ct)
    {
        var prompt=new AiPrompt<BrainDumpClassificationResponse>("brain_dump_classification",
            "Classify one personal life entry as Task, Goal, Habit, or Note. Return a concise title. Use only allowed enum values. Never add capabilities outside phase 1.",
            JsonSerializer.Serialize(request,JsonOptions),ClassificationSchema(),()=>LocalClassify(request));
        var result=await provider.GenerateAsync(prompt,ct);
        var value=result.Value;
        var fallback=LocalClassify(request);
        var fallbackTitle=request.Text.Trim();
        if(fallbackTitle.Length>80)fallbackTitle=fallbackTitle[..77]+"...";
        var title=string.IsNullOrWhiteSpace(value.Title)?fallbackTitle:value.Title.Trim();
        if(title.Length>120)title=title[..120];
        var description=string.IsNullOrWhiteSpace(value.Description)?null:value.Description.Trim();
        if(description is { Length: > 800 })description=description[..800];
        return value with
        {
            Type=NormalizeEnum(value.Type,["Task","Goal","Habit","Note"],fallback.Type),
            Title=title,
            Description=description,
            Priority=NormalizeEnum(value.Priority,["Low","Medium","High","Critical"],fallback.Priority),
            LifeArea=NormalizeNullableEnum(value.LifeArea,["Business","Financial","Health","FamilyFriends","LoveRomance","PersonalDevelopmentSpirituality","RecreationEntertainment","LivingEnvironment"],fallback.LifeArea),
            Confidence=Math.Clamp(value.Confidence,0m,1m),
            Provider=result.Provider
        };
    }

    public async Task<DailyPlanResponse> PlanAsync(DailyPlanRequest request,CancellationToken ct)
    {
        var prompt=new AiPrompt<DailyPlanResponse>("daily_plan",
            "Create a focused daily plan. Select at most 3 top task priorities, at most 2 additional recommended tasks, and at most 2 incomplete habits. SourceId must exactly match an input candidate. Keep reasons short.",
            JsonSerializer.Serialize(request,JsonOptions),DailyPlanSchema(),()=>LocalPlan(request));
        var result=await provider.GenerateAsync(prompt,ct);
        var taskById=request.Tasks.Where(x=>x.Id!=Guid.Empty).GroupBy(x=>x.Id).ToDictionary(x=>x.Key,x=>x.First());
        var habitById=request.Habits.Where(x=>x.Id!=Guid.Empty).GroupBy(x=>x.Id).ToDictionary(x=>x.Key,x=>x.First());
        var seen=new HashSet<Guid>();
        var selected=new List<DailyPlanSuggestion>();
        var topPriorityCount=0;
        var recommendedTaskCount=0;
        var habitCount=0;

        foreach(var item in result.Value.Items.OrderBy(x=>x.Rank))
        {
            if(!seen.Add(item.SourceId))continue;
            if(string.Equals(item.ItemType,"SuggestedHabit",StringComparison.OrdinalIgnoreCase))
            {
                if(habitCount>=2||!habitById.TryGetValue(item.SourceId,out var habit))continue;
                habitCount++;
                selected.Add(new DailyPlanSuggestion(habit.Id,"SuggestedHabit",habit.Title,
                    selected.Count+1,CleanReason(item.Reason)));
            }
            else if(string.Equals(item.ItemType,"TopPriority",StringComparison.OrdinalIgnoreCase))
            {
                if(topPriorityCount>=3||!taskById.TryGetValue(item.SourceId,out var task))continue;
                topPriorityCount++;
                selected.Add(new DailyPlanSuggestion(task.Id,"TopPriority",task.Title,
                    selected.Count+1,CleanReason(item.Reason)));
            }
            else
            {
                if(recommendedTaskCount>=2||!taskById.TryGetValue(item.SourceId,out var task))continue;
                recommendedTaskCount++;
                selected.Add(new DailyPlanSuggestion(task.Id,"RecommendedTask",task.Title,
                    selected.Count+1,CleanReason(item.Reason)));
            }
            if(selected.Count==7)break;
        }

        if(selected.Count==0&&(request.Tasks.Count>0||request.Habits.Any(x=>!x.CompletedToday)))
        {
            var local=LocalPlan(request);
            return local with{Provider=$"{result.Provider}-validation-fallback"};
        }

        var summary=string.IsNullOrWhiteSpace(result.Value.Summary)?LocalPlan(request).Summary:result.Value.Summary.Trim();
        if(summary.Length>300)summary=summary[..300];
        return new DailyPlanResponse(summary,selected,result.Provider);
    }

    public async Task<WeeklyReviewResponse> ReviewAsync(WeeklyReviewRequest request,CancellationToken ct)
    {
        var prompt=new AiPrompt<WeeklyReviewResponse>("weekly_review",
            "Write a brief, non-judgmental weekly observation and one practical recommendation. Do not invent metrics. Use the user's language.",
            JsonSerializer.Serialize(request,JsonOptions),WeeklyReviewSchema(),()=>LocalReview(request));
        var result=await provider.GenerateAsync(prompt,ct);
        var local=LocalReview(request);
        return new WeeklyReviewResponse(
            CleanNarrative(result.Value.Observations,local.Observations),
            CleanNarrative(result.Value.Recommendations,local.Recommendations),
            result.Provider);
    }

    private static BrainDumpClassificationResponse LocalClassify(BrainDumpClassificationRequest request)
    {
        var text=request.Text.Trim();var lower=text.ToLowerInvariant();
        var type=Contains(lower,"daily","every day","habit","روزانه","هر روز","عادت")?"Habit":Contains(lower,"i want","become","learn","میخوام","می خواهم","یاد بگیر","هدف")?"Goal":Contains(lower,"note","remember","یادداشت")?"Note":"Task";
        var priority=Contains(lower,"urgent","asap","فوری","ضروری")?"Critical":Contains(lower,"important","مهم")?"High":"Medium";
        var area=Contains(lower,"health","exercise","water","weight","سلامت","ورزش","آب","وزن")?"Health":
            Contains(lower,"money","finance","income","پول","مالی","درآمد")?"Financial":
            Contains(lower,"game","play","fun","بازی","تفریح","سرگرمی")?"RecreationEntertainment":
            Contains(lower,"family","friend","خانواده","دوست")?"FamilyFriends":
            Contains(lower,"love","partner","عشق","همسر")?"LoveRomance":
            Contains(lower,"home","room","خانه","اتاق","محیط")?"LivingEnvironment":
            Contains(lower,"work","career","developer","کار","شغل","توسعه دهنده")?"Business":"PersonalDevelopmentSpirituality";
        return new BrainDumpClassificationResponse(type,text.Length<=80?text:text[..77]+"...",null,priority,area,.65m,"rule-based");
    }

    private static DailyPlanResponse LocalPlan(DailyPlanRequest request)
    {
        var fa=request.Language.StartsWith("fa",StringComparison.OrdinalIgnoreCase);
        var items=new List<DailyPlanSuggestion>();
        var rank=1;
        var orderedTasks=request.Tasks.OrderByDescending(x=>x.LocalScore).ToArray();
        foreach(var task in orderedTasks.Take(3))
            items.Add(new DailyPlanSuggestion(task.Id,"TopPriority",task.Title,rank++,
                fa?"براساس اولویت و موعد انجام":"Based on priority and due date"));
        foreach(var task in orderedTasks.Skip(3).Take(2))
            items.Add(new DailyPlanSuggestion(task.Id,"RecommendedTask",task.Title,rank++,
                fa?"پیشنهاد مناسب پس از اولویت‌های اصلی":"A useful next action after the top priorities"));
        foreach(var habit in request.Habits.Where(x=>!x.CompletedToday).Take(2))
            items.Add(new DailyPlanSuggestion(habit.Id,"SuggestedHabit",habit.Title,rank++,
                fa?"برای حفظ پیوستگی":"To maintain consistency"));
        return new DailyPlanResponse(fa?"برنامه امروز آماده است.":"Today's focused plan is ready.",items,"rule-based");
    }

    private static WeeklyReviewResponse LocalReview(WeeklyReviewRequest request)
    {
        var fa=request.Language.StartsWith("fa",StringComparison.OrdinalIgnoreCase);
        return new WeeklyReviewResponse(
            fa?$"این هفته {request.CompletedTaskCount} کار تکمیل شد و {request.MissedActivityCount} فعالیت انجام نشد.":$"You completed {request.CompletedTaskCount} tasks and missed {request.MissedActivityCount} planned activities this week.",
            request.MissedActivityCount>0?(fa?"برای هفته بعد تعداد اولویت‌های روزانه را محدود کنید.":"Limit daily priorities next week."):(fa?"ریتم فعلی را حفظ کنید و فقط یک بهبود کوچک اضافه کنید.":"Keep the current rhythm and add only one small improvement."),"rule-based");
    }

    private static string NormalizeEnum(string? value,IReadOnlyList<string> allowed,string fallback) =>
        allowed.FirstOrDefault(x=>string.Equals(x,value,StringComparison.OrdinalIgnoreCase))??fallback;

    private static string? NormalizeNullableEnum(string? value,IReadOnlyList<string> allowed,string? fallback)
    {
        if(string.IsNullOrWhiteSpace(value))return fallback;
        return allowed.FirstOrDefault(x=>string.Equals(x,value,StringComparison.OrdinalIgnoreCase))??fallback;
    }

    private static string CleanReason(string? value)
    {
        var result=string.IsNullOrWhiteSpace(value)?"Selected from your current priorities.":value.Trim();
        return result.Length<=160?result:result[..160];
    }

    private static string CleanNarrative(string? value,string fallback)
    {
        var result=string.IsNullOrWhiteSpace(value)?fallback:value.Trim();
        return result.Length<=800?result:result[..800];
    }

    private static bool Contains(string text,params string[] values)=>values.Any(text.Contains);
    private static JsonObject ClassificationSchema()=>JsonNode.Parse("""{"type":"object","properties":{"type":{"type":"string","enum":["Task","Goal","Habit","Note"]},"title":{"type":"string"},"description":{"type":["string","null"]},"priority":{"type":"string","enum":["Low","Medium","High","Critical"]},"lifeArea":{"type":["string","null"],"enum":["Business","Financial","Health","FamilyFriends","LoveRomance","PersonalDevelopmentSpirituality","RecreationEntertainment","LivingEnvironment",null]},"confidence":{"type":"number","minimum":0,"maximum":1},"provider":{"type":"string"}},"required":["type","title","description","priority","lifeArea","confidence","provider"],"additionalProperties":false}""")!.AsObject();
    private static JsonObject DailyPlanSchema()=>JsonNode.Parse("""{"type":"object","properties":{"summary":{"type":"string"},"items":{"type":"array","maxItems":7,"items":{"type":"object","properties":{"sourceId":{"type":"string"},"itemType":{"type":"string","enum":["TopPriority","RecommendedTask","SuggestedHabit"]},"title":{"type":"string"},"rank":{"type":"integer","minimum":1,"maximum":7},"reason":{"type":"string"}},"required":["sourceId","itemType","title","rank","reason"],"additionalProperties":false}},"provider":{"type":"string"}},"required":["summary","items","provider"],"additionalProperties":false}""")!.AsObject();
    private static JsonObject WeeklyReviewSchema()=>JsonNode.Parse("""{"type":"object","properties":{"observations":{"type":"string"},"recommendations":{"type":"string"},"provider":{"type":"string"}},"required":["observations","recommendations","provider"],"additionalProperties":false}""")!.AsObject();
}
