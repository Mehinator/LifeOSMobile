using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Models;
using LifeOS.Application.Services;
using LifeOS.Domain.Enums;

namespace LifeOS.Mobile.ViewModels;

public sealed partial class GoalsViewModel(GoalService service) : BaseViewModel
{
    public ObservableCollection<GoalWithProgress> Items { get; } = new();
    [ObservableProperty] private string _editorTitle=string.Empty;
    [ObservableProperty] private string _description=string.Empty;
    [ObservableProperty] private int _importance=3;
    [ObservableProperty] private int _selectedAreaIndex=3;
    [ObservableProperty] private bool _useTargetDate;
    [ObservableProperty] private DateTime _targetDate=DateTime.Today.AddMonths(1);
    [ObservableProperty] private Guid? _editingId;
    public bool IsEditing=>EditingId.HasValue;

    [RelayCommand] public Task LoadAsync()=>RunAsync(async()=>Replace(Items,await service.GetAllWithProgressAsync()));
    [RelayCommand] private Task SaveAsync()=>RunAsync(async()=>
    {
        var area=(LifeArea)Math.Clamp(SelectedAreaIndex,0,3);
        DateTimeOffset? target = UseTargetDate
            ? new DateTimeOffset(
                DateTime.SpecifyKind(
                    TargetDate.Date.AddHours(23).AddMinutes(59),
                    DateTimeKind.Local))
                .ToUniversalTime()
            : null;
        if(EditingId.HasValue)await service.UpdateAsync(EditingId.Value,EditorTitle,Math.Clamp(Importance,1,5),area,target,Description);
        else await service.CreateAsync(EditorTitle,Math.Clamp(Importance,1,5),area,target,Description);
        Clear();Replace(Items,await service.GetAllWithProgressAsync());
    });
    [RelayCommand] private void Edit(GoalWithProgress item){var g=item.Goal;EditingId=g.Id;EditorTitle=g.Title;Description=g.Description??string.Empty;Importance=g.Importance;SelectedAreaIndex=(int)g.LifeArea;UseTargetDate=g.TargetDateUtc.HasValue;TargetDate=g.TargetDateUtc?.LocalDateTime.Date??DateTime.Today.AddMonths(1);OnPropertyChanged(nameof(IsEditing));}
    [RelayCommand] private Task ToggleAsync(GoalWithProgress item)=>RunAsync(async()=>{await service.SetStatusAsync(item.Goal.Id,item.Goal.Status==GoalStatus.Completed?GoalStatus.Active:GoalStatus.Completed);Replace(Items,await service.GetAllWithProgressAsync());});
    [RelayCommand] private Task DeleteAsync(GoalWithProgress item)=>RunAsync(async()=>{await service.DeleteAsync(item.Goal.Id);Replace(Items,await service.GetAllWithProgressAsync());});
    [RelayCommand] private void Cancel()=>Clear();
    private void Clear(){EditingId=null;EditorTitle=Description=string.Empty;Importance=3;SelectedAreaIndex=3;UseTargetDate=false;TargetDate=DateTime.Today.AddMonths(1);OnPropertyChanged(nameof(IsEditing));}
    private static void Replace<T>(ObservableCollection<T> target,IEnumerable<T> source){target.Clear();foreach(var item in source)target.Add(item);}
}
