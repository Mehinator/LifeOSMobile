using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Models;
using LifeOS.Application.Services;
using LifeOS.Domain.Enums;

namespace LifeOS.Mobile.ViewModels;

public sealed partial class HabitsViewModel(HabitService service) : BaseViewModel
{
    public ObservableCollection<HabitDayStatus> Items { get; } = new();
    [ObservableProperty] private string _editorTitle=string.Empty;
    [ObservableProperty] private string _description=string.Empty;
    [ObservableProperty] private int _selectedAreaIndex=3;
    [ObservableProperty] private Guid? _editingId;
    public bool IsEditing=>EditingId.HasValue;

    [RelayCommand] public Task LoadAsync()=>RunAsync(async()=>Replace(Items,await service.GetTodayAsync()));
    [RelayCommand] private Task SaveAsync()=>RunAsync(async()=>
    {
        var area=(LifeArea)Math.Clamp(SelectedAreaIndex,0,3);
        if(EditingId.HasValue)await service.UpdateAsync(EditingId.Value,EditorTitle,area,true,Description);
        else await service.CreateAsync(EditorTitle,area,Description);
        Clear();Replace(Items,await service.GetTodayAsync());
    });
    [RelayCommand] private void Edit(HabitDayStatus item){EditingId=item.Habit.Id;EditorTitle=item.Habit.Title;Description=item.Habit.Description??string.Empty;SelectedAreaIndex=(int)item.Habit.LifeArea;OnPropertyChanged(nameof(IsEditing));}
    [RelayCommand] private Task ToggleAsync(HabitDayStatus item)=>RunAsync(async()=>{await service.ToggleTodayAsync(item.Habit.Id);Replace(Items,await service.GetTodayAsync());});
    [RelayCommand] private Task SkipAsync(HabitDayStatus item)=>RunAsync(async()=>{await service.SkipTodayAsync(item.Habit.Id);Replace(Items,await service.GetTodayAsync());});
    [RelayCommand] private Task DeleteAsync(HabitDayStatus item)=>RunAsync(async()=>{await service.DeleteAsync(item.Habit.Id);Replace(Items,await service.GetTodayAsync());});
    [RelayCommand] private void Cancel()=>Clear();
    private void Clear(){EditingId=null;EditorTitle=Description=string.Empty;SelectedAreaIndex=3;OnPropertyChanged(nameof(IsEditing));}
    private static void Replace<T>(ObservableCollection<T> target,IEnumerable<T> source){target.Clear();foreach(var item in source)target.Add(item);}
}
