using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Services;
using LifeOS.Domain.Entities;

namespace LifeOS.Mobile.ViewModels;

public sealed partial class MemoryGraphViewModel(MemoryService service) : BaseViewModel
{
    public ObservableCollection<MemoryNode> Nodes { get; } = new();
    public ObservableCollection<MemoryEdge> Edges { get; } = new();

    [ObservableProperty] private bool _hasNodes;
    [ObservableProperty] private string _summary = string.Empty;

    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () =>
    {
        Replace(Nodes, await service.GetAllAsync(true));
        Replace(Edges, await service.GetEdgesAsync());
        HasNodes = Nodes.Count > 0;
        Summary = $"{Nodes.Count} / {Edges.Count}";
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
