using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Services;
using LifeOS.Domain.Entities;

namespace LifeOS.Mobile.ViewModels;

public sealed partial class MemoryGraphViewModel(MemoryService service) : BaseViewModel
{
    public ObservableCollection<MemoryNode> Nodes { get; } = new();
    public ObservableCollection<MemoryEdge> Edges { get; } = new();

    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () =>
    {
        Replace(Nodes, await service.GetAllAsync(true));
        Replace(Edges, await service.GetEdgesAsync());
    });

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> values)
    {
        target.Clear();
        foreach (var value in values)
        {
            target.Add(value);
        }
    }
}
