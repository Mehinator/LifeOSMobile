using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;

namespace LifeOS.Application.Vault;

/// <summary>A memory as stored in a Markdown file. Missing fields fall back to a plain user-written note.</summary>
public sealed record VaultMemoryDocument(
    Guid? Id,
    string Title,
    string OriginalText,
    string Summary,
    MemoryKind Kind,
    FactStatus FactStatus,
    MemoryScope Scope,
    MemorySensitivity Sensitivity,
    int Importance,
    decimal Confidence,
    DateTimeOffset? RecordedAtUtc,
    DateTimeOffset? OccurredAtUtc,
    DateTimeOffset? ValidUntilUtc,
    bool IsUserConfirmed);

/// <summary>
/// Reads and writes memories as Obsidian-compatible Markdown: a small YAML frontmatter followed by the original text.
/// Unknown frontmatter keys are ignored so notes edited in other tools keep working.
/// </summary>
public static class MemoryMarkdown
{
    private static readonly JsonSerializerOptions StringOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string Serialize(MemoryNode node)
    {
        var builder = new StringBuilder();
        builder.Append("---\n");
        Line(builder, "id", node.Id.ToString("D"));
        Line(builder, "title", Quote(OneLine(node.Title)));
        Line(builder, "summary", Quote(OneLine(node.Summary)));
        Line(builder, "kind", node.Kind.ToString());
        Line(builder, "fact_status", node.FactStatus.ToString());
        Line(builder, "scope", node.Scope.ToString());
        Line(builder, "sensitivity", node.Sensitivity.ToString());
        Line(builder, "importance", node.Importance.ToString(CultureInfo.InvariantCulture));
        Line(builder, "confidence", node.Confidence.ToString(CultureInfo.InvariantCulture));
        Line(builder, "confirmed", node.IsUserConfirmed ? "true" : "false");
        Line(builder, "recorded", Date(node.RecordedAtUtc));
        if (node.OccurredAtUtc.HasValue)
        {
            Line(builder, "occurred", Date(node.OccurredAtUtc.Value));
        }
        if (node.ValidUntilUtc.HasValue)
        {
            Line(builder, "valid_until", Date(node.ValidUntilUtc.Value));
        }
        builder.Append("---\n\n");
        builder.Append("# ").Append(OneLine(node.Title)).Append("\n\n");
        builder.Append(node.OriginalText.Replace("\r\n", "\n").Trim()).Append('\n');
        return builder.ToString();
    }

    /// <summary>Returns null when the text has no usable title or content.</summary>
    public static VaultMemoryDocument? Parse(string text, string fallbackTitle)
    {
        var content = text.TrimStart('﻿').Replace("\r\n", "\n");
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var body = content;

        if (content.StartsWith("---\n", StringComparison.Ordinal))
        {
            var end = content.IndexOf("\n---", 4, StringComparison.Ordinal);
            if (end >= 0)
            {
                foreach (var raw in content[4..end].Split('\n'))
                {
                    var colon = raw.IndexOf(':');
                    if (colon <= 0 || char.IsWhiteSpace(raw[0]))
                    {
                        continue;
                    }
                    fields[raw[..colon].Trim()] = raw[(colon + 1)..].Trim();
                }

                var afterFence = content.IndexOf('\n', end + 1);
                body = afterFence < 0 ? string.Empty : content[(afterFence + 1)..];
            }
        }

        body = body.Trim('\n', ' ', '\t');
        var title = Text(fields, "title");
        if (string.IsNullOrWhiteSpace(title))
        {
            var firstLine = body.Split('\n', 2)[0];
            title = firstLine.StartsWith("# ", StringComparison.Ordinal) ? firstLine[2..].Trim() : fallbackTitle;
        }

        if (body.StartsWith("# ", StringComparison.Ordinal))
        {
            var parts = body.Split('\n', 2);
            if (string.Equals(parts[0][2..].Trim(), title, StringComparison.Ordinal))
            {
                body = parts.Length > 1 ? parts[1].Trim('\n', ' ', '\t') : string.Empty;
            }
        }

        title = OneLine(title);
        if (string.IsNullOrWhiteSpace(title))
        {
            return null;
        }
        if (string.IsNullOrWhiteSpace(body))
        {
            body = title;
        }

        var confirmed = !fields.TryGetValue("confirmed", out var confirmedText) ||
                        !string.Equals(confirmedText, "false", StringComparison.OrdinalIgnoreCase);
        return new VaultMemoryDocument(
            Guid.TryParse(Text(fields, "id"), out var id) && id != Guid.Empty ? id : null,
            title,
            body,
            Text(fields, "summary") is { Length: > 0 } summary ? summary : title,
            Enum(fields, "kind", MemoryKind.Memory),
            Enum(fields, "fact_status", FactStatus.ExplicitFact),
            Enum(fields, "scope", MemoryScope.LongTerm),
            Enum(fields, "sensitivity", MemorySensitivity.Private),
            fields.TryGetValue("importance", out var importance) &&
                int.TryParse(importance, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) ? Math.Clamp(i, 1, 5) : 3,
            fields.TryGetValue("confidence", out var confidence) &&
                decimal.TryParse(confidence, NumberStyles.Number, CultureInfo.InvariantCulture, out var c) ? Math.Clamp(c, 0m, 1m) : 1m,
            Date(fields, "recorded"),
            Date(fields, "occurred"),
            Date(fields, "valid_until"),
            confirmed);
    }

    private static void Line(StringBuilder builder, string key, string value) =>
        builder.Append(key).Append(": ").Append(value).Append('\n');

    private static string Quote(string value) => JsonSerializer.Serialize(value, StringOptions);

    private static string Date(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    private static string OneLine(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string Text(Dictionary<string, string> fields, string key)
    {
        if (!fields.TryGetValue(key, out var raw))
        {
            return string.Empty;
        }
        if (raw.StartsWith('"'))
        {
            try
            {
                return JsonSerializer.Deserialize<string>(raw) ?? string.Empty;
            }
            catch (JsonException)
            {
                return raw.Trim('"');
            }
        }
        return raw.Trim('\'');
    }

    private static T Enum<T>(Dictionary<string, string> fields, string key, T fallback) where T : struct, Enum =>
        fields.TryGetValue(key, out var raw) && System.Enum.TryParse<T>(raw, true, out var value) ? value : fallback;

    private static DateTimeOffset? Date(Dictionary<string, string> fields, string key) =>
        fields.TryGetValue(key, out var raw) &&
        DateTimeOffset.TryParse(raw.Trim('"'), CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var value)
            ? value
            : null;
}
