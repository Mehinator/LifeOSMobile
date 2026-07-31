using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Abstractions;
using LifeOS.Application.Services;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;
using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.ViewModels;

public sealed record MemoryChoice(Guid? Id, string Title);

public sealed partial class MemoryViewModel(
    MemoryService service,
    LifeContextService context,
    IClock clock) : BaseViewModel
{
    public ObservableCollection<MemoryNode> Items { get; } = new();
    public ObservableCollection<MemoryChoice> RelatedChoices { get; } = new();

    [ObservableProperty] private string _title = string.Empty;
    [ObservableProperty] private string _originalText = string.Empty;
    [ObservableProperty] private string _summary = string.Empty;
    [ObservableProperty] private int _selectedKindIndex;
    [ObservableProperty] private int _selectedScopeIndex = 2;
    [ObservableProperty] private int _selectedSensitivityIndex = 1;
    [ObservableProperty] private int _importance = 3;
    [ObservableProperty] private bool _useOccurredDate;
    [ObservableProperty] private DateTime _occurredDate = clock.LocalToday.ToDateTime(TimeOnly.MinValue);
    [ObservableProperty] private bool _useExpiry;
    [ObservableProperty] private DateTime _expiryDate = clock.LocalToday.AddDays(7).ToDateTime(TimeOnly.MinValue);
    [ObservableProperty] private MemoryChoice? _selectedRelatedMemory;
    [ObservableProperty] private int _selectedRelationIndex;

    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () =>
    {
        var nodes = await service.GetAllAsync(true);
        Replace(Items, nodes);
        var selectedId = SelectedRelatedMemory?.Id;
        RelatedChoices.Clear();
        RelatedChoices.Add(new MemoryChoice(null, "—"));
        foreach (var node in nodes)
        {
            RelatedChoices.Add(new MemoryChoice(node.Id, node.Title));
        }
        SelectedRelatedMemory = RelatedChoices.FirstOrDefault(x => x.Id == selectedId) ?? RelatedChoices.First();
    });

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        DateTimeOffset? occurred = UseOccurredDate
    ? clock.ToUtcStartOfDay(DateOnly.FromDateTime(OccurredDate)).AddHours(12)
    : null;

        DateTimeOffset? validUntil = UseExpiry
            ? clock.ToUtcStartOfDay(DateOnly.FromDateTime(ExpiryDate).AddDays(1)).AddTicks(-1)
            : null;
        var node = await service.CreateExplicitAsync(
            Title,
            OriginalText,
            Summary,
            (MemoryKind)Math.Clamp(SelectedKindIndex, 0, 8),
            (MemoryScope)Math.Clamp(SelectedScopeIndex, 0, 2),
            (MemorySensitivity)Math.Clamp(SelectedSensitivityIndex, 0, 2),
            Importance,
            occurred,
            validUntil);

        if (SelectedRelatedMemory?.Id is Guid relatedId && relatedId != node.Id)
        {
            await service.LinkAsync(node.Id, relatedId,
                (MemoryRelationType)Math.Clamp(SelectedRelationIndex, 0, 6));
        }

        context.MarkMeaningfulActivity();
        Clear();
        await LoadAsync();
    });

    [RelayCommand]
    private Task ConfirmAsync(MemoryNode node) => RunAsync(async () =>
    {
        await service.ConfirmAsync(node.Id);
        context.MarkMeaningfulActivity();
        await LoadAsync();
    });

    [RelayCommand]
    private Task DeleteAsync(MemoryNode node) => RunAsync(async () =>
    {
        await service.DeleteAsync(node.Id);
        context.MarkMeaningfulActivity();
        await LoadAsync();
    });

    private void Clear()
    {
        Title = string.Empty;
        OriginalText = string.Empty;
        Summary = string.Empty;
        SelectedKindIndex = 0;
        SelectedScopeIndex = 2;
        SelectedSensitivityIndex = 1;
        Importance = 3;
        UseOccurredDate = false;
        OccurredDate = clock.LocalToday.ToDateTime(TimeOnly.MinValue);
        UseExpiry = false;
        ExpiryDate = clock.LocalToday.AddDays(7).ToDateTime(TimeOnly.MinValue);
        SelectedRelatedMemory = RelatedChoices.FirstOrDefault();
        SelectedRelationIndex = 0;
    }

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> values)
    {
        target.Clear();
        foreach (var value in values)
        {
            target.Add(value);
        }
    }
}
