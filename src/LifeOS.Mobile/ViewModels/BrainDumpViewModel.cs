using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Services;
using LifeOS.Domain.Entities;
using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.ViewModels;

public sealed partial class BrainDumpViewModel(BrainDumpService service,LocalizationService text) : BaseViewModel
{
    public ObservableCollection<BrainDumpEntry> RecentEntries { get; } = new();

    [ObservableProperty] private string _inputText=string.Empty;
    [ObservableProperty] private string _resultText=string.Empty;
    [ObservableProperty] private bool _hasResult;

    [RelayCommand] public Task LoadAsync()=>RunAsync(async()=>Replace(RecentEntries,await service.GetRecentAsync()));

    [RelayCommand]
    private Task ProcessAsync()=>RunAsync(async()=>
    {
        if(string.IsNullOrWhiteSpace(InputText))throw new InvalidOperationException(text["CaptureHint"]);
        var result=await service.ProcessAsync(InputText,text.Language);
        var classification=result.Classification switch
        {
            LifeOS.Domain.Enums.BrainDumpClassification.Task=>text["ClassTask"],
            LifeOS.Domain.Enums.BrainDumpClassification.Goal=>text["ClassGoal"],
            LifeOS.Domain.Enums.BrainDumpClassification.Habit=>text["ClassHabit"],
            _=>text["ClassNote"]
        };
        ResultText=$"{text["Result"]}: {classification} — {result.Title}";
        HasResult=true;InputText=string.Empty;
        Replace(RecentEntries,await service.GetRecentAsync());
    });

    private static void Replace<T>(ObservableCollection<T> target,IEnumerable<T> source)
    {
        target.Clear();
        foreach(var item in source)target.Add(item);
    }
}
