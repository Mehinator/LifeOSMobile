using System.Text.Json;
using LifeOS.Application.Abstractions;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Storage;
#if ANDROID
using Android.Content;
using Android.OS;
using Android.Speech;
#endif
#if WINDOWS
using Windows.Globalization;
using Windows.Media.SpeechRecognition;
#endif

namespace LifeOS.Mobile.Services;

public sealed class TodayPriorityStore(IClock clock)
{
    private const string Prefix = "today.priority.v1";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public IReadOnlyList<Guid> Get()
    {
        var json = Preferences.Default.Get(Key(), string.Empty);
        if (string.IsNullOrWhiteSpace(json))
        {
            return Array.Empty<Guid>();
        }

        try
        {
            return JsonSerializer.Deserialize<string[]>(json, JsonOptions)?
                .Select(x => Guid.TryParse(x, out var id) ? id : Guid.Empty)
                .Where(x => x != Guid.Empty)
                .Distinct()
                .Take(3)
                .ToArray() ?? Array.Empty<Guid>();
        }
        catch (JsonException)
        {
            return Array.Empty<Guid>();
        }
    }

    public void Set(IEnumerable<Guid> ids)
    {
        var values = ids
            .Where(x => x != Guid.Empty)
            .Distinct()
            .Take(3)
            .Select(x => x.ToString("D"))
            .ToArray();
        Preferences.Default.Set(Key(), JsonSerializer.Serialize(values, JsonOptions));
    }

    public void Add(Guid id)
    {
        var values = Get().Where(x => x != id).Prepend(id).Take(3);
        Set(values);
    }

    public void Remove(Guid id) => Set(Get().Where(x => x != id));

    private string Key() => $"{Prefix}.{clock.LocalToday:yyyy-MM-dd}";
}

public sealed class GrowthFeedbackService(PreferencesSettings settings)
{
    private const string PointsKey = "growth.tree.points.v1";
    private const string EventsKey = "growth.tree.events.v1";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public int Points => Preferences.Default.Get(PointsKey, 0);
    public double Progress => Math.Clamp(Points / 30d, 0.08d, 1d);

    public bool RecordImportantTask(Guid taskId)
    {
        var eventKey = $"task:{taskId:D}:completed";
        var events = ReadEvents();
        if (!events.Add(eventKey))
        {
            return false;
        }

        Preferences.Default.Set(EventsKey, JsonSerializer.Serialize(events.OrderBy(x => x).ToArray(), JsonOptions));
        Preferences.Default.Set(PointsKey, Points + 1);
        return true;
    }

    public async Task PlayAsync(CancellationToken ct = default)
    {
        if (settings.GrowthHapticsEnabled)
        {
            try
            {
                HapticFeedback.Default.Perform(HapticFeedbackType.Click);
            }
            catch (FeatureNotSupportedException)
            {
            }
        }

#if ANDROID
        if (settings.GrowthSoundEnabled)
        {
            await Task.Run(async () =>
            {
                using var tone = new Android.Media.ToneGenerator(Android.Media.Stream.Notification, 25);
                tone.StartTone(Android.Media.Tone.PropBeep, 90);
                await Task.Delay(120, ct);
            }, ct);
        }
#else
        await Task.CompletedTask;
#endif
    }

    private static HashSet<string> ReadEvents()
    {
        var json = Preferences.Default.Get(EventsKey, string.Empty);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        try
        {
            return new HashSet<string>(
                JsonSerializer.Deserialize<string[]>(json, JsonOptions) ?? Array.Empty<string>(),
                StringComparer.OrdinalIgnoreCase);
        }
        catch (JsonException)
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
    }
}

public interface ISpeechToTextService
{
    bool IsSupported { get; }
    Task<string?> ListenAsync(string language, CancellationToken ct = default);
}

public sealed class SpeechToTextService : ISpeechToTextService
{
#if ANDROID
    public bool IsSupported => Platform.CurrentActivity is { } activity && SpeechRecognizer.IsRecognitionAvailable(activity);

    public async Task<string?> ListenAsync(string language, CancellationToken ct = default)
    {
        var permission = await Permissions.RequestAsync<Permissions.Microphone>();
        if (permission != PermissionStatus.Granted)
        {
            throw new InvalidOperationException("Microphone permission is required for voice capture.");
        }

        var activity = Platform.CurrentActivity
            ?? throw new InvalidOperationException("Android activity is not available.");
        var completion = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        SpeechRecognizer? recognizer = null;
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            recognizer = SpeechRecognizer.CreateSpeechRecognizer(activity);
            var listener = new RecognitionListener(completion);
            recognizer.SetRecognitionListener(listener);
            var intent = new Intent(RecognizerIntent.ActionRecognizeSpeech);
            intent.PutExtra(RecognizerIntent.ExtraLanguageModel, RecognizerIntent.LanguageModelFreeForm);
            intent.PutExtra(RecognizerIntent.ExtraLanguage, language.StartsWith("fa", StringComparison.OrdinalIgnoreCase) ? "fa-IR" : "en-US");
            intent.PutExtra(RecognizerIntent.ExtraPartialResults, false);
            intent.PutExtra(RecognizerIntent.ExtraMaxResults, 1);
            recognizer.StartListening(intent);
        });

        using var registration = ct.Register(() => completion.TrySetCanceled(ct));
        try
        {
            return await completion.Task.WaitAsync(TimeSpan.FromSeconds(25), ct);
        }
        finally
        {
            if (recognizer is not null)
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    recognizer.Cancel();
                    recognizer.Destroy();
                    recognizer.Dispose();
                });
            }
        }
    }

    private sealed class RecognitionListener(TaskCompletionSource<string?> completion) : Java.Lang.Object, IRecognitionListener
    {
        public void OnBeginningOfSpeech() { }
        public void OnBufferReceived(byte[]? buffer) { }
        public void OnEndOfSpeech() { }
        public void OnEvent(int eventType, Bundle? @params) { }
        public void OnPartialResults(Bundle? partialResults) { }
        public void OnReadyForSpeech(Bundle? @params) { }
        public void OnRmsChanged(float rmsdB) { }

        public void OnError(SpeechRecognizerError error) =>
            completion.TrySetException(new InvalidOperationException($"Voice recognition failed: {error}."));

        public void OnResults(Bundle? results)
        {
            var values = results?.GetStringArrayList(SpeechRecognizer.ResultsRecognition);
            completion.TrySetResult(values?.FirstOrDefault());
        }
    }
#elif WINDOWS
    public bool IsSupported => true;

    public async Task<string?> ListenAsync(string language, CancellationToken ct = default)
    {
        var languageTag = language.StartsWith("fa", StringComparison.OrdinalIgnoreCase) ? "fa-IR" : "en-US";
        using var recognizer = new SpeechRecognizer(new Language(languageTag));
        ct.ThrowIfCancellationRequested();
        var compilation = await recognizer.CompileConstraintsAsync();
        ct.ThrowIfCancellationRequested();
        if (compilation.Status != SpeechRecognitionResultStatus.Success)
        {
            throw new InvalidOperationException($"Speech recognition is unavailable: {compilation.Status}.");
        }

        var result = await recognizer.RecognizeAsync();
        ct.ThrowIfCancellationRequested();
        return result.Status == SpeechRecognitionResultStatus.Success
            ? result.Text
            : null;
    }
#else
    public bool IsSupported => false;
    public Task<string?> ListenAsync(string language, CancellationToken ct = default) => Task.FromResult<string?>(null);
#endif
}
