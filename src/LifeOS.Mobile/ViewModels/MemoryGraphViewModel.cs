using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Services;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;
using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.ViewModels;

public sealed record MemoryRelationOption(MemoryRelationType Value, string Title);

public sealed partial class MemoryGraphViewModel : BaseViewModel
{
    private readonly MemoryService _service;
    private readonly LocalizationService _text;

    public MemoryGraphViewModel(MemoryService service, LocalizationService text)
    {
        _service = service;
        _text = text;
        RelationOptions.Add(new MemoryRelationOption(MemoryRelationType.RelatedTo, text["RelatedTo"]));
        RelationOptions.Add(new MemoryRelationOption(MemoryRelationType.Supports, text["Supports"]));
        RelationOptions.Add(new MemoryRelationOption(MemoryRelationType.Blocks, text["Blocks"]));
        RelationOptions.Add(new MemoryRelationOption(MemoryRelationType.CausedBy, text["CausedBy"]));
        RelationOptions.Add(new MemoryRelationOption(MemoryRelationType.PartOf, text["PartOf"]));
        RelationOptions.Add(new MemoryRelationOption(MemoryRelationType.PreferredFor, text["PreferredFor"]));
        RelationOptions.Add(new MemoryRelationOption(MemoryRelationType.OccurredAt, text["OccurredAt"]));
        SelectedRelation = RelationOptions.First();
    }

    public ObservableCollection<MemoryNode> Nodes { get; } = new();
    public ObservableCollection<MemoryEdge> Edges { get; } = new();
    public ObservableCollection<MemoryNode> RelationTargets { get; } = new();
    public ObservableCollection<MemoryRelationOption> RelationOptions { get; } = new();

    [ObservableProperty] private bool _hasNodes;
    [ObservableProperty] private bool _hasSelection;
    [ObservableProperty] private string _summary = string.Empty;
    [ObservableProperty] private string _selectedTitle = string.Empty;
    [ObservableProperty] private string _selectedSummary = string.Empty;
    [ObservableProperty] private string _selectedMetadata = string.Empty;
    [ObservableProperty] private string _selectedRelations = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private MemoryNode? _selectedNode;
    [ObservableProperty] private MemoryNode? _selectedTarget;
    [ObservableProperty] private MemoryRelationOption? _selectedRelation;

    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () =>
    {
        var selectedId = SelectedNode?.Id;
        Replace(Nodes, await _service.GetAllAsync(true));
        Replace(Edges, await _service.GetEdgesAsync());
        HasNodes = Nodes.Count > 0;
        Summary = $"{Nodes.Count} / {Edges.Count}";

        if (selectedId.HasValue && Nodes.Any(x => x.Id == selectedId.Value))
        {
            SelectNode(selectedId.Value);
        }
        else
        {
            ClearSelection();
        }
    });

    [RelayCommand]
    private Task CreateRelationAsync() => RunAsync(async () =>
    {
        if (SelectedNode is null || SelectedTarget is null || SelectedRelation is null)
        {
            throw new InvalidOperationException(_text["GraphSelectRelationTarget"]);
        }

        var exists = Edges.Any(x =>
            x.SourceNodeId == SelectedNode.Id &&
            x.TargetNodeId == SelectedTarget.Id &&
            x.RelationType == SelectedRelation.Value);
        if (exists)
        {
            StatusMessage = _text["GraphRelationAlreadyExists"];
            return;
        }

        await _service.LinkAsync(
            SelectedNode.Id,
            SelectedTarget.Id,
            SelectedRelation.Value);
        Replace(Edges, await _service.GetEdgesAsync());
        Summary = $"{Nodes.Count} / {Edges.Count}";
        RefreshSelectedDetails();
        StatusMessage = _text["GraphRelationCreated"];

        AppDiagnostics.Write(
            DiagnosticLevel.Information,
            "Memory",
            "MemoryRelationCreated",
            properties: new Dictionary<string, object?>
            {
                ["sourceId"] = SelectedNode.Id,
                ["targetId"] = SelectedTarget.Id,
                ["relationType"] = SelectedRelation.Value
            });
    });

    public void SelectNode(Guid nodeId)
    {
        SelectedNode = Nodes.FirstOrDefault(x => x.Id == nodeId);
        HasSelection = SelectedNode is not null;
        RelationTargets.Clear();

        if (SelectedNode is null)
        {
            ClearSelection();
            return;
        }

        foreach (var node in Nodes.Where(x => x.Id != SelectedNode.Id).OrderBy(x => x.Title))
        {
            RelationTargets.Add(node);
        }
        SelectedTarget = RelationTargets.FirstOrDefault();
        StatusMessage = string.Empty;
        RefreshSelectedDetails();
    }

    private void RefreshSelectedDetails()
    {
        if (SelectedNode is null)
        {
            ClearSelection();
            return;
        }

        SelectedTitle = SelectedNode.Title;
        SelectedSummary = SelectedNode.Summary;
        SelectedMetadata = string.Format(
            _text["GraphNodeMetadataFormat"],
            KindTitle(SelectedNode.Kind),
            SelectedNode.Importance,
            FactTitle(SelectedNode.FactStatus));

        var connected = Edges
            .Where(x => x.SourceNodeId == SelectedNode.Id || x.TargetNodeId == SelectedNode.Id)
            .ToArray();
        SelectedRelations = connected.Length == 0
            ? _text["GraphNoRelations"]
            : string.Join(Environment.NewLine, connected.Select(DescribeRelation));
    }

    private string DescribeRelation(MemoryEdge edge)
    {
        var outgoing = edge.SourceNodeId == SelectedNode?.Id;
        var otherId = outgoing ? edge.TargetNodeId : edge.SourceNodeId;
        var other = Nodes.FirstOrDefault(x => x.Id == otherId)?.Title ?? _text["Unknown"];
        var relation = RelationTitle(edge.RelationType);
        return outgoing
            ? $"• {relation}: {other}"
            : $"• {other} ← {relation}";
    }

    private void ClearSelection()
    {
        SelectedNode = null;
        SelectedTarget = null;
        HasSelection = false;
        SelectedTitle = string.Empty;
        SelectedSummary = string.Empty;
        SelectedMetadata = string.Empty;
        SelectedRelations = string.Empty;
        RelationTargets.Clear();
    }

    private string RelationTitle(MemoryRelationType relation) => relation switch
    {
        MemoryRelationType.Supports => _text["Supports"],
        MemoryRelationType.Blocks => _text["Blocks"],
        MemoryRelationType.CausedBy => _text["CausedBy"],
        MemoryRelationType.PartOf => _text["PartOf"],
        MemoryRelationType.PreferredFor => _text["PreferredFor"],
        MemoryRelationType.OccurredAt => _text["OccurredAt"],
        _ => _text["RelatedTo"]
    };

    private string KindTitle(MemoryKind kind) => kind switch
    {
        MemoryKind.Preference => _text["Preference"],
        MemoryKind.Constraint => _text["Constraint"],
        MemoryKind.Decision => _text["Decision"],
        MemoryKind.Event => _text["Event"],
        MemoryKind.Person => _text["Person"],
        MemoryKind.Place => _text["Place"],
        MemoryKind.Skill => _text["Skill"],
        MemoryKind.Topic => _text["Topic"],
        _ => _text["MemoryKindMemory"]
    };

    private string FactTitle(FactStatus status) => status switch
    {
        FactStatus.ExplicitFact => _text["ExplicitFact"],
        FactStatus.ImportedFact => _text["ImportedFact"],
        FactStatus.ObservedPattern => _text["ObservedPattern"],
        FactStatus.Inference => _text["Inference"],
        _ => _text["ConfirmedInference"]
    };

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> values)
    {
        target.Clear();
        foreach (var value in values)
        {
            target.Add(value);
        }
    }
}
