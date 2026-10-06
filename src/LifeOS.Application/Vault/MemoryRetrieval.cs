using System.Text;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Vault;

public sealed record RetrievalOptions(int Take = 8, int FallbackTake = 3, bool IncludeSensitive = false);

public sealed record ScoredMemory(MemoryNode Node, double Score, bool IsFallback);

/// <summary>
/// Picks the memories that matter for the current message instead of always sending the same top-N.
/// Works offline for Persian and English; no embeddings are required.
/// </summary>
public static class MemoryRetrieval
{
    private const double TitleWeight = 3, SummaryWeight = 2, BodyWeight = 1;

    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "و", "در", "به", "از", "که", "این", "آن", "را", "با", "برای", "است", "هم", "یا", "من", "تو", "رو", "هر",
        "the", "an", "of", "to", "and", "is", "in", "on", "for", "my", "me", "it", "that", "this", "with", "are", "was"
    };

    public static IReadOnlyList<ScoredMemory> Rank(
        IEnumerable<MemoryNode> nodes,
        string query,
        DateTimeOffset utcNow,
        RetrievalOptions? options = null)
    {
        options ??= new RetrievalOptions();
        var eligible = nodes.Where(x => IsEligible(x, utcNow, options)).ToArray();
        var queryTokens = Tokenize(query).Distinct().ToArray();

        var scored = new List<ScoredMemory>();
        foreach (var node in eligible)
        {
            var lexical = LexicalScore(node, queryTokens);
            if (lexical <= 0)
            {
                continue;
            }

            var importanceBoost = node.Importance * .25;
            var confirmedBoost = node.IsUserConfirmed ? .5 : 0;
            var ageDays = Math.Max(0, (utcNow - node.UpdatedAtUtc).TotalDays);
            var recencyBoost = 1d / (1d + ageDays / 30d);
            scored.Add(new ScoredMemory(node, lexical + importanceBoost + confirmedBoost + recencyBoost, false));
        }

        var result = scored.OrderByDescending(x => x.Score).Take(options.Take).ToList();
        if (result.Count < options.FallbackTake)
        {
            var used = result.Select(x => x.Node.Id).ToHashSet();
            result.AddRange(eligible
                .Where(x => !used.Contains(x.Id))
                .OrderByDescending(x => x.Importance)
                .ThenByDescending(x => x.UpdatedAtUtc)
                .Take(options.FallbackTake - result.Count)
                .Select(x => new ScoredMemory(x, 0, true)));
        }

        return result;
    }

    public static bool IsEligible(MemoryNode node, DateTimeOffset utcNow, RetrievalOptions options) =>
        node.IsActiveAt(utcNow) &&
        node.Kind is not (MemoryKind.LifeArea or MemoryKind.Task or MemoryKind.Goal or MemoryKind.Habit) &&
        (node.IsUserConfirmed || node.FactStatus == FactStatus.ObservedPattern) &&
        (options.IncludeSensitive || node.Sensitivity != MemorySensitivity.Sensitive);

    public static IReadOnlyList<string> Tokenize(string text)
    {
        var normalized = Normalize(text);
        var tokens = new List<string>();
        var current = new StringBuilder();
        foreach (var ch in normalized)
        {
            if (char.IsLetterOrDigit(ch))
            {
                current.Append(ch);
                continue;
            }
            Flush(current, tokens);
        }
        Flush(current, tokens);
        return tokens;
    }

    private static void Flush(StringBuilder current, List<string> tokens)
    {
        if (current.Length >= 2)
        {
            var token = current.ToString();
            if (!StopWords.Contains(token))
            {
                tokens.Add(token);
            }
        }
        current.Clear();
    }

    private static string Normalize(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var raw in text.ToLowerInvariant())
        {
            var ch = raw switch
            {
                'ي' => 'ی',
                'ك' => 'ک',
                'ۀ' or 'ة' => 'ه',
                >= '٠' and <= '٩' => (char)('0' + (raw - '٠')),
                >= '۰' and <= '۹' => (char)('0' + (raw - '۰')),
                _ => raw
            };

            // Zero-width non-joiner, tatweel and Arabic diacritics carry no meaning for matching.
            if (ch is '‌' or 'ـ' || (ch >= 'ً' && ch <= 'ٟ'))
            {
                continue;
            }
            builder.Append(ch);
        }
        return builder.ToString();
    }

    private static double LexicalScore(MemoryNode node, IReadOnlyList<string> queryTokens)
    {
        if (queryTokens.Count == 0)
        {
            return 0;
        }

        var title = Tokenize(node.Title).ToHashSet();
        var summary = Tokenize(node.Summary).ToHashSet();
        var body = Tokenize(node.OriginalText).ToHashSet();

        var total = 0d;
        foreach (var token in queryTokens)
        {
            total += Math.Max(
                Math.Max(Match(token, title) * TitleWeight, Match(token, summary) * SummaryWeight),
                Match(token, body) * BodyWeight);
        }
        return total;
    }

    // Exact match counts fully; a shared prefix of 3+ letters handles Persian/English suffixes (کتاب / کتاب‌ها, run / running).
    private static double Match(string token, HashSet<string> field)
    {
        if (field.Contains(token))
        {
            return 1;
        }
        if (token.Length < 3)
        {
            return 0;
        }
        foreach (var candidate in field)
        {
            if (candidate.Length >= 3 &&
                Math.Abs(candidate.Length - token.Length) <= 3 &&
                (candidate.StartsWith(token, StringComparison.Ordinal) || token.StartsWith(candidate, StringComparison.Ordinal)))
            {
                return .6;
            }
        }
        return 0;
    }
}
