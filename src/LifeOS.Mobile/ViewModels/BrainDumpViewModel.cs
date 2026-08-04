using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Services;
using LifeOS.Domain.Entities;
using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.ViewModels;

public sealed partial class BrainDumpViewModel(
    BrainDumpService service,
    MemoryService memoryService,
    LocalizationService text,
    LifeContextService context) : BaseViewModel
{
    public ObservableCollection<BrainDumpEntry> RecentEntries { get; } = new();

    [ObservableProperty] private string _inputText = string.Empty;
    [ObservableProperty] private string _resultText = string.Empty;
    [ObservableProperty] private bool _hasResult;
    [ObservableProperty] private bool _canSaveAsMemory;
    [ObservableProperty] private string _memorySaveStatus = string.Empty;
    private string _pendingMemoryText = string.Empty;
    private string _pendingMemoryTitle = string.Empty;

    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () => Replace(RecentEntries, await service.GetRecentAsync()));

    [RelayCommand]
    private Task ProcessAsync() => RunAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(InputText))
        {
            throw new InvalidOperationException(text["CaptureHint"]);
        }

        var capturedText = InputText.Trim();
        var result = await service.ProcessAsync(capturedText, text.Language);
        var classification = result.Classification switch
        {
            LifeOS.Domain.Enums.BrainDumpClassification.Task => text["ClassTask"],
            LifeOS.Domain.Enums.BrainDumpClassification.Goal => text["ClassGoal"],
            LifeOS.Domain.Enums.BrainDumpClassification.Habit => text["ClassHabit"],
            LifeOS.Domain.Enums.BrainDumpClassification.Memory => text["ClassMemory"],
            LifeOS.Domain.Enums.BrainDumpClassification.Concern => text["ClassConcern"],
            _ => text["ClassNote"]
        };
        var provider = string.IsNullOrWhiteSpace(result.Entry.AiProvider)
            ? text["GeneratedLocally"]
            : $"{text["GeneratedBy"]}: {result.Entry.AiProvider}";
        ResultText = $"{text["Result"]}: {classification} — {result.Title}\n{provider}";
        HasResult = true;
        _pendingMemoryText = capturedText;
        _pendingMemoryTitle = result.Title;
        CanSaveAsMemory = result.Classification is LifeOS.Domain.Enums.BrainDumpClassification.Note or LifeOS.Domain.Enums.BrainDumpClassification.Memory;
        MemorySaveStatus = string.Empty;
        InputText = string.Empty;
        context.MarkMeaningfulActivity();
        Replace(RecentEntries, await service.GetRecentAsync());
    });


    [RelayCommand]
    private Task SaveAsMemoryAsync() => RunAsync(async () =>
    {
        if (!CanSaveAsMemory || string.IsNullOrWhiteSpace(_pendingMemoryText))
        {
            return;
        }

        await memoryService.CreateExplicitAsync(
            _pendingMemoryTitle,
            _pendingMemoryText,
            _pendingMemoryTitle,
            LifeOS.Domain.Enums.MemoryKind.Memory,
            LifeOS.Domain.Enums.MemoryScope.LongTerm,
            LifeOS.Domain.Enums.MemorySensitivity.Private,
            3,
            null,
            null);
        CanSaveAsMemory = false;
        MemorySaveStatus = text["CaptureSavedToMemory"];
        context.MarkMeaningfulActivity();
    });

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> source)
    {
        target.Clear();
        foreach (var item in source)
        {
            target.Add(item);
        }
    }
}
