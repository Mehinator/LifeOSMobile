using LifeOS.Application.Abstractions;
using LifeOS.Application.Services;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Mobile.Services;

public sealed record LifeGraphCaptureResult(int NodesCreated, int RelationsCreated);

/// <summary>
/// Extracts only explicit, low-risk entities and relations from the user's own text.
/// Ambiguous or sensitive interpretations remain outside the graph until confirmed.
/// </summary>
public sealed class LifeGraphCaptureService(
    MemoryService memories,
    LocalizationService text,
    IClock clock)
{
    public async Task<LifeGraphCaptureResult> CaptureAsync(
        string userText,
        Guid? sourceMemoryId = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(userText))
        {
            return new LifeGraphCaptureResult(0, 0);
        }

        var input = Normalize(userText);
        var lower = input.ToLowerInvariant();
        var nodesBefore = (await memories.GetAllAsync(true, ct)).Count;
        var edgesBefore = (await memories.GetEdgesAsync(ct)).Count;
        var me = await GetOrCreateAsync(
            text.IsPersian ? "من" : "Me",
            input,
            text.IsPersian ? "کاربر این دستگاه" : "The user of this device",
            MemoryKind.Person,
            ct);

        var related = new List<MemoryNode>();
        var detectedAreas = LifeAreaCatalog.InferAllFromText(input).ToHashSet();
        var detectedGames = DetectGames(input).ToArray();
        if (detectedGames.Length > 0)
        {
            detectedAreas.Add(LifeArea.RecreationEntertainment);
        }

        var areaNodes = new Dictionary<LifeArea, MemoryNode>();
        foreach (var area in detectedAreas)
        {
            areaNodes[area] = await GetAreaNodeAsync(area, input, ct);
        }

        MemoryNode? gamingActivity = null;
        if (detectedGames.Length > 0 || ContainsAny(lower, "بازی", "گیم", "game", "gaming", "mobile game"))
        {
            gamingActivity = await GetOrCreateAsync(
                text.IsPersian ? "بازی با گوشی" : "Mobile gaming",
                input,
                text.IsPersian ? "فعالیت بازی‌کردن با تلفن همراه" : "Playing games on a mobile phone",
                MemoryKind.Activity,
                ct);
            await memories.LinkIfMissingAsync(me.Id, gamingActivity.Id, MemoryRelationType.Plays, ct);
            related.Add(gamingActivity);

            foreach (var game in detectedGames)
            {
                var gameNode = await GetOrCreateAsync(game, input, game, MemoryKind.Game, ct);
                await memories.LinkIfMissingAsync(gamingActivity.Id, gameNode.Id, MemoryRelationType.Includes, ct);
                related.Add(gameNode);
            }
        }

        MemoryNode? roleNode = null;
        if (ContainsAny(lower, "برنامه نویس", "برنامه‌نویس", "programmer", "software developer", "developer"))
        {
            roleNode = await GetOrCreateAsync(
                text.IsPersian ? "برنامه‌نویس" : "Software developer",
                input,
                text.IsPersian ? "نقش یا حرفه برنامه‌نویسی" : "Software development role",
                MemoryKind.Role,
                ct);
            await memories.LinkIfMissingAsync(me.Id, roleNode.Id, MemoryRelationType.HasRole, ct);
            related.Add(roleNode);
        }

        var companyName = ExtractAfterMarker(input, new[] { "در شرکت ", "شرکت ", "at company ", "at " }, 50);
        MemoryNode? companyNode = null;
        if (!string.IsNullOrWhiteSpace(companyName) &&
            !ContainsAny(companyName.ToLowerInvariant(), "کار می", "هستم", "می کنم", "می‌کنم"))
        {
            companyNode = await GetOrCreateAsync(
                companyName,
                input,
                text.IsPersian ? $"محل کار ثبت‌شده: {companyName}" : $"Recorded workplace: {companyName}",
                MemoryKind.Organization,
                ct);
            await memories.LinkIfMissingAsync(me.Id, companyNode.Id, MemoryRelationType.WorksAt, ct);
            related.Add(companyNode);
        }

        var colleagueName = ExtractColleagueName(input);
        if (!string.IsNullOrWhiteSpace(colleagueName))
        {
            var colleagueNode = await GetOrCreateAsync(
                colleagueName,
                input,
                text.IsPersian ? $"همکار ثبت‌شده: {colleagueName}" : $"Recorded colleague: {colleagueName}",
                MemoryKind.Person,
                ct);
            await memories.LinkIfMissingAsync(me.Id, colleagueNode.Id, MemoryRelationType.ColleagueOf, ct);
            if (companyNode is not null)
            {
                await memories.LinkIfMissingAsync(colleagueNode.Id, companyNode.Id, MemoryRelationType.WorksAt, ct);
            }
            related.Add(colleagueNode);
        }

        if (ContainsAny(lower, "هر روز", "روزانه", "every day", "daily", "معمولاً", "معمولا", "usually"))
        {
            var routine = await GetOrCreateAsync(
                BuildRoutineTitle(input),
                input,
                input,
                MemoryKind.Routine,
                ct);
            await memories.LinkIfMissingAsync(me.Id, routine.Id, MemoryRelationType.PartOfRoutine, ct);
            if (gamingActivity is not null)
            {
                await memories.LinkIfMissingAsync(routine.Id, gamingActivity.Id, MemoryRelationType.Includes, ct);
            }
            related.Add(routine);
        }

        if (ContainsAny(lower, "خسته", "بی حال", "بی‌حال", "فرسوده", "tired", "exhausted"))
        {
            var emotion = await GetOrCreateAsync(
                text.IsPersian ? "خستگی" : "Fatigue",
                input,
                text.IsPersian ? "احساس یا تجربه خستگی" : "A feeling or experience of fatigue",
                MemoryKind.Emotion,
                ct);
            related.Add(emotion);
        }
        else if (ContainsAny(lower, "استرس", "نگران", "اضطراب", "stress", "anxious", "worried"))
        {
            var emotion = await GetOrCreateAsync(
                text.IsPersian ? "استرس یا نگرانی" : "Stress or worry",
                input,
                text.IsPersian ? "احساس استرس یا نگرانی" : "A feeling of stress or worry",
                MemoryKind.Emotion,
                ct);
            related.Add(emotion);
        }

        var distinctRelated = related.DistinctBy(x => x.Id).ToArray();
        foreach (var entity in distinctRelated)
        {
            var entityAreas = InferEntityAreas(entity, detectedAreas);
            foreach (var area in entityAreas)
            {
                if (!areaNodes.TryGetValue(area, out var areaNode))
                {
                    areaNode = await GetAreaNodeAsync(area, input, ct);
                    areaNodes[area] = areaNode;
                }
                await memories.LinkIfMissingAsync(entity.Id, areaNode.Id, MemoryRelationType.BelongsToArea, ct);
            }
        }

        if (sourceMemoryId.HasValue)
        {
            foreach (var areaNode in areaNodes.Values)
            {
                await memories.LinkIfMissingAsync(sourceMemoryId.Value, areaNode.Id, MemoryRelationType.BelongsToArea, ct);
            }

            foreach (var entity in distinctRelated)
            {
                await memories.LinkIfMissingAsync(sourceMemoryId.Value, entity.Id, MemoryRelationType.RelatedTo, ct);
            }
        }

        var nodesAfter = (await memories.GetAllAsync(true, ct)).Count;
        var edgesAfter = (await memories.GetEdgesAsync(ct)).Count;
        return new LifeGraphCaptureResult(
            Math.Max(0, nodesAfter - nodesBefore),
            Math.Max(0, edgesAfter - edgesBefore));
    }

    private static IReadOnlyCollection<LifeArea> InferEntityAreas(
        MemoryNode entity,
        IReadOnlySet<LifeArea> detectedAreas)
    {
        var result = LifeAreaCatalog
            .InferAllFromText($"{entity.Title} {entity.Summary}")
            .ToHashSet();

        if (entity.Kind is MemoryKind.Game or MemoryKind.Activity)
        {
            result.Add(LifeArea.RecreationEntertainment);
        }
        else if (entity.Kind is MemoryKind.Organization or MemoryKind.Role)
        {
            result.Add(LifeArea.Business);
        }
        else if (entity.Kind == MemoryKind.Emotion)
        {
            result.Add(LifeArea.Health);
        }

        result.IntersectWith(detectedAreas);
        if (result.Count == 0 && detectedAreas.Count == 1)
        {
            result.Add(detectedAreas.First());
        }
        return result;
    }

    private Task<MemoryNode> GetAreaNodeAsync(LifeArea area, string originalText, CancellationToken ct) =>
        GetOrCreateAsync(
            LifeAreaCatalog.Title(text, area),
            originalText,
            LifeAreaCatalog.Description(text, area),
            MemoryKind.LifeArea,
            ct);

    private Task<MemoryNode> GetOrCreateAsync(
        string title,
        string originalText,
        string summary,
        MemoryKind kind,
        CancellationToken ct) =>
        memories.FindOrCreateExplicitAsync(
            title,
            originalText,
            summary,
            kind,
            MemoryScope.LongTerm,
            MemorySensitivity.Private,
            kind == MemoryKind.LifeArea ? 5 : 3,
            kind is MemoryKind.Event or MemoryKind.Emotion ? clock.UtcNow : null,
            ct);

    private static IEnumerable<string> DetectGames(string input)
    {
        var known = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["کلش رویال"] = "Clash Royale",
            ["clash royale"] = "Clash Royale",
            ["کال اف"] = "Call of Duty",
            ["کالاف"] = "Call of Duty",
            ["call of duty"] = "Call of Duty",
            ["پابجی"] = "PUBG",
            ["pubg"] = "PUBG",
            ["ماینکرفت"] = "Minecraft",
            ["minecraft"] = "Minecraft"
        };

        return known
            .Where(x => input.Contains(x.Key, StringComparison.OrdinalIgnoreCase))
            .Select(x => x.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

    private static string? ExtractColleagueName(string input)
    {
        var markers = new[] { " همکار من است", " همکارمه", " همکارم است", " is my colleague" };
        foreach (var marker in markers)
        {
            var index = input.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (index > 0)
            {
                return CleanEntity(input[..index], 30);
            }
        }

        foreach (var prefix in new[] { "همکارم ", "همکار من ", "my colleague " })
        {
            var index = input.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
            if (index >= 0)
            {
                return CleanEntity(input[(index + prefix.Length)..], 30);
            }
        }

        return null;
    }

    private static string? ExtractAfterMarker(string input, IEnumerable<string> markers, int maxLength)
    {
        foreach (var marker in markers)
        {
            var index = input.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                continue;
            }

            var tail = input[(index + marker.Length)..];
            var stop = FindFirstStop(tail);
            var value = stop >= 0 ? tail[..stop] : tail;
            var cleaned = CleanEntity(value, maxLength);
            if (!string.IsNullOrWhiteSpace(cleaned))
            {
                return cleaned;
            }
        }

        return null;
    }

    private static int FindFirstStop(string value)
    {
        var candidates = new[]
        {
            value.IndexOf('،'), value.IndexOf(','), value.IndexOf('.'), value.IndexOf('؛'),
            value.IndexOf(';'), value.IndexOf(" کار ", StringComparison.OrdinalIgnoreCase),
            value.IndexOf(" هست", StringComparison.OrdinalIgnoreCase),
            value.IndexOf(" and ", StringComparison.OrdinalIgnoreCase)
        };
        return candidates.Where(x => x >= 0).DefaultIfEmpty(-1).Min();
    }

    private static string? CleanEntity(string value, int maxLength)
    {
        var compact = Normalize(value).Trim(' ', '.', '،', ',', '؛', ';', ':');
        if (compact.Length < 2)
        {
            return null;
        }
        return compact.Length <= maxLength ? compact : compact[..maxLength].Trim();
    }

    private static string BuildRoutineTitle(string input)
    {
        var compact = Normalize(input);
        return compact.Length <= 80 ? compact : $"{compact[..77]}...";
    }

    private static string Normalize(string value) => string.Join(
        " ",
        value.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));

    private static bool ContainsAny(string value, params string[] candidates) =>
        candidates.Any(candidate => value.Contains(candidate, StringComparison.OrdinalIgnoreCase));
}
