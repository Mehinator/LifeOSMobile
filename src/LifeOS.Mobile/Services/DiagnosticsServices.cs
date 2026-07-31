using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Storage;

namespace LifeOS.Mobile.Services;

public enum DiagnosticLevel
{
    Trace,
    Information,
    Warning,
    Error,
    Critical
}

public sealed record DiagnosticLogSummary(
    bool IsEnabled,
    long TotalBytes,
    int FileCount,
    DateTimeOffset? FirstEntryUtc,
    DateTimeOffset? LastEntryUtc);

public interface IDiagnosticLogger
{
    bool IsEnabled { get; set; }

    Task LogAsync(
        DiagnosticLevel level,
        string category,
        string eventName,
        string? message = null,
        IReadOnlyDictionary<string, object?>? properties = null,
        Exception? exception = null,
        CancellationToken ct = default);

    Task<string> BuildReportAsync(int maxEntries = 500, CancellationToken ct = default);
    Task<DiagnosticLogSummary> GetSummaryAsync(CancellationToken ct = default);
    Task ClearAsync(CancellationToken ct = default);
}

public static class AppDiagnostics
{
    public static IDiagnosticLogger? Current { get; private set; }

    public static void Configure(IDiagnosticLogger logger) => Current = logger;

    public static void Write(
        DiagnosticLevel level,
        string category,
        string eventName,
        string? message = null,
        IReadOnlyDictionary<string, object?>? properties = null,
        Exception? exception = null,
        [CallerMemberName] string caller = "")
    {
        var logger = Current;
        if (logger is null || !logger.IsEnabled)
        {
            return;
        }

        var safeProperties = properties is null
            ? new Dictionary<string, object?> { ["caller"] = caller }
            : new Dictionary<string, object?>(properties, StringComparer.OrdinalIgnoreCase)
            {
                ["caller"] = caller
            };

        _ = logger.LogAsync(level, category, eventName, message, safeProperties, exception);
    }
}

public sealed class DiagnosticLogger : IDiagnosticLogger
{
    private const string EnabledKey = "diagnostics.enabled";
    private const int MaxFiles = 5;
    private const long MaxFileBytes = 2 * 1024 * 1024;
    private const int RetentionDays = 7;
    private const string ActiveFileName = "zistara-diagnostics-0.jsonl";

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _directory = Path.Combine(FileSystem.AppDataDirectory, "diagnostics");
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly Regex NamedSecretPattern = new(
        "(?i)(api[_-]?key|authorization|bearer|access[_-]?token|refresh[_-]?token|password|secret)\\s*[:=]\\s*[^\\s,;]+",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex GoogleSecretPattern = new(
        "(?i)\\b(?:AIza[0-9A-Za-z_-]+|AQ\\.[0-9A-Za-z_-]+)\\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public bool IsEnabled
    {
        get => Preferences.Default.Get(EnabledKey, false);
        set
        {
            var changed = IsEnabled != value;
            Preferences.Default.Set(EnabledKey, value);
            if (changed && value)
            {
                _ = LogAsync(
                    DiagnosticLevel.Information,
                    "Diagnostics",
                    "LoggingEnabled",
                    "Diagnostic logging was enabled by the user.");
            }
        }
    }

    public async Task LogAsync(
        DiagnosticLevel level,
        string category,
        string eventName,
        string? message = null,
        IReadOnlyDictionary<string, object?>? properties = null,
        Exception? exception = null,
        CancellationToken ct = default)
    {
        if (!IsEnabled)
        {
            return;
        }

        var entry = new DiagnosticEntry(
            DateTimeOffset.UtcNow,
            level.ToString(),
            Sanitize(category),
            Sanitize(eventName),
            Sanitize(message),
            SanitizeProperties(properties),
            exception?.GetType().FullName,
            Sanitize(exception?.Message),
            Sanitize(exception?.StackTrace));

        await _gate.WaitAsync(ct);
        try
        {
            Directory.CreateDirectory(_directory);
            CleanupExpiredFiles();
            RotateIfNeeded();
            var json = JsonSerializer.Serialize(entry, JsonOptions) + Environment.NewLine;
            await File.AppendAllTextAsync(Path.Combine(_directory, ActiveFileName), json, Encoding.UTF8, ct);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<string> BuildReportAsync(int maxEntries = 500, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var summary = GetSummaryUnsafe();
            var lines = ReadRecentLinesUnsafe(Math.Clamp(maxEntries, 20, 2000));
            var report = new StringBuilder();
            report.AppendLine("Zistara Diagnostic Report");
            report.AppendLine($"GeneratedUtc: {DateTimeOffset.UtcNow:O}");
            report.AppendLine($"AppVersion: {AppInfo.Current.VersionString} ({AppInfo.Current.BuildString})");
            report.AppendLine($"Platform: {DeviceInfo.Current.Platform}");
            report.AppendLine($"OSVersion: {DeviceInfo.Current.VersionString}");
            report.AppendLine($"DeviceType: {DeviceInfo.Current.DeviceType}");
            report.AppendLine($"TimeZone: {TimeZoneInfo.Local.Id}");
            report.AppendLine($"LoggingEnabled: {summary.IsEnabled}");
            report.AppendLine($"LogFiles: {summary.FileCount}");
            report.AppendLine($"LogBytes: {summary.TotalBytes}");
            report.AppendLine();
            report.AppendLine("RecentEntriesJsonl:");
            foreach (var line in lines)
            {
                report.AppendLine(Sanitize(line));
            }
            return report.ToString();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<DiagnosticLogSummary> GetSummaryAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            return GetSummaryUnsafe();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ClearAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            if (!Directory.Exists(_directory))
            {
                return;
            }

            foreach (var file in Directory.EnumerateFiles(_directory, "zistara-diagnostics-*.jsonl"))
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    File.Delete(file);
                }
                catch (IOException)
                {
                    // A locked file will be retried on the next clear action.
                }
                catch (UnauthorizedAccessException)
                {
                    // Keep the app usable even when the OS temporarily locks a diagnostic file.
                }
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private DiagnosticLogSummary GetSummaryUnsafe()
    {
        if (!Directory.Exists(_directory))
        {
            return new DiagnosticLogSummary(IsEnabled, 0, 0, null, null);
        }

        var files = Directory.EnumerateFiles(_directory, "zistara-diagnostics-*.jsonl")
            .Select(path => new FileInfo(path))
            .OrderBy(x => x.CreationTimeUtc)
            .ToArray();
        return new DiagnosticLogSummary(
            IsEnabled,
            files.Sum(x => x.Exists ? x.Length : 0),
            files.Length,
            files.Length == 0 ? null : new DateTimeOffset(files[0].CreationTimeUtc, TimeSpan.Zero),
            files.Length == 0 ? null : new DateTimeOffset(files[^1].LastWriteTimeUtc, TimeSpan.Zero));
    }

    private IReadOnlyList<string> ReadRecentLinesUnsafe(int maxEntries)
    {
        if (!Directory.Exists(_directory))
        {
            return Array.Empty<string>();
        }

        var result = new Queue<string>(maxEntries);
        var files = Directory.EnumerateFiles(_directory, "zistara-diagnostics-*.jsonl")
            .OrderBy(path => File.GetLastWriteTimeUtc(path));
        foreach (var file in files)
        {
            foreach (var line in File.ReadLines(file))
            {
                if (result.Count == maxEntries)
                {
                    result.Dequeue();
                }
                result.Enqueue(line);
            }
        }
        return result.ToArray();
    }

    private void CleanupExpiredFiles()
    {
        var cutoff = DateTime.UtcNow.AddDays(-RetentionDays);
        foreach (var file in Directory.EnumerateFiles(_directory, "zistara-diagnostics-*.jsonl"))
        {
            if (File.GetLastWriteTimeUtc(file) < cutoff)
            {
                try
                {
                    File.Delete(file);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }
    }

    private void RotateIfNeeded()
    {
        var activePath = Path.Combine(_directory, ActiveFileName);
        if (!File.Exists(activePath) || new FileInfo(activePath).Length < MaxFileBytes)
        {
            return;
        }

        var oldest = Path.Combine(_directory, $"zistara-diagnostics-{MaxFiles - 1}.jsonl");
        if (File.Exists(oldest))
        {
            File.Delete(oldest);
        }

        for (var index = MaxFiles - 2; index >= 0; index--)
        {
            var source = Path.Combine(_directory, $"zistara-diagnostics-{index}.jsonl");
            if (!File.Exists(source))
            {
                continue;
            }
            var destination = Path.Combine(_directory, $"zistara-diagnostics-{index + 1}.jsonl");
            File.Move(source, destination, true);
        }
    }

    private static IReadOnlyDictionary<string, string>? SanitizeProperties(
        IReadOnlyDictionary<string, object?>? properties)
    {
        if (properties is null || properties.Count == 0)
        {
            return null;
        }

        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in properties)
        {
            if (IsSensitiveKey(key))
            {
                result[key] = "[REDACTED]";
                continue;
            }

            result[Sanitize(key)] = Sanitize(value?.ToString());
        }
        return result;
    }

    private static bool IsSensitiveKey(string key) =>
        key.Contains("key", StringComparison.OrdinalIgnoreCase) ||
        key.Contains("token", StringComparison.OrdinalIgnoreCase) ||
        key.Contains("secret", StringComparison.OrdinalIgnoreCase) ||
        key.Contains("authorization", StringComparison.OrdinalIgnoreCase) ||
        key.Contains("password", StringComparison.OrdinalIgnoreCase) ||
        key.Contains("content", StringComparison.OrdinalIgnoreCase) ||
        key.Contains("messageText", StringComparison.OrdinalIgnoreCase) ||
        key.Contains("memoryText", StringComparison.OrdinalIgnoreCase);

    private static string Sanitize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var sanitized = NamedSecretPattern.Replace(value, "$1=[REDACTED]");
        sanitized = GoogleSecretPattern.Replace(sanitized, "[REDACTED_API_KEY]");
        return sanitized.Length <= 4000 ? sanitized : sanitized[..4000] + "…";
    }

    private sealed record DiagnosticEntry(
        DateTimeOffset TimestampUtc,
        string Level,
        string Category,
        string EventName,
        string Message,
        IReadOnlyDictionary<string, string>? Properties,
        string? ExceptionType,
        string ExceptionMessage,
        string StackTrace);
}
