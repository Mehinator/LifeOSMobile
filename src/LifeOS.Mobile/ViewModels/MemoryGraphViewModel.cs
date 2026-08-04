using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LifeOS.Application.Abstractions;
using LifeOS.Application.Services;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;
using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.ViewModels;

public sealed record MemoryRelationOption(MemoryRelationType Value, string Title);
public sealed record AtlasTimelineItem(MemoryNode Node, string GroupTitle, string KindTitle, string DateText);
public sealed record AtlasAreaSummary(LifeArea Area, string Title, string Description, int Count);
public sealed record AtlasInsightItem(string Title, string Description, string Evidence);
public sealed record AtlasRelationItem(Guid EdgeId, string RelationTitle, string OtherTitle, string DirectionText);

public sealed partial class MemoryGraphViewModel : BaseViewModel
{
    private readonly MemoryService _service;
    private readonly LifeAtlasSyncService _sync;
    private readonly LocalizationService _text;
    private readonly IClock _clock;
    private IReadOnlyList<MemoryNode> _allNodes = Array.Empty<MemoryNode>();

    public MemoryGraphViewModel(
        MemoryService service,
        LifeAtlasSyncService sync,
        LocalizationService text,
        IClock clock)
    {
        _service = service;
        _sync = sync;
        _text = text;
        _clock = clock;
        foreach (var relation in Enum.GetValues<MemoryRelationType>())
        {
            RelationOptions.Add(new MemoryRelationOption(relation, RelationTitle(relation)));
        }

        foreach (var relation in new[]
                 {
                     MemoryRelationType.RelatedTo,
                     MemoryRelationType.Supports,
                     MemoryRelationType.Blocks,
                     MemoryRelationType.CausedBy,
                     MemoryRelationType.PartOf,
                     MemoryRelationType.Affects
                 })
        {
            QuickRelationOptions.Add(new MemoryRelationOption(relation, RelationTitle(relation)));
        }

        SelectedRelation = RelationOptions.FirstOrDefault();
    }

    public ObservableCollection<MemoryNode> Nodes { get; } = new();
    public ObservableCollection<MemoryEdge> Edges { get; } = new();
    public ObservableCollection<MemoryNode> RelationTargets { get; } = new();
    public ObservableCollection<MemoryRelationOption> RelationOptions { get; } = new();
    public ObservableCollection<MemoryRelationOption> QuickRelationOptions { get; } = new();
    public ObservableCollection<AtlasTimelineItem> TimelineItems { get; } = new();
    public ObservableCollection<AtlasAreaSummary> AreaSummaries { get; } = new();
    public ObservableCollection<AtlasInsightItem> Insights { get; } = new();
    public ObservableCollection<AtlasRelationItem> SelectedRelationItems { get; } = new();

    [ObservableProperty] private int _selectedViewIndex;
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private bool _hasNodes;
    [ObservableProperty] private bool _hasTimelineItems;
    [ObservableProperty] private bool _hasSelection;
    [ObservableProperty] private bool _isDetailsOpen;
    [ObservableProperty] private bool _isRelationMode;
    [ObservableProperty] private bool _hasRelationTarget;
    [ObservableProperty] private string _relationTargetTitle = string.Empty;
    [ObservableProperty] private string _summary = string.Empty;
    [ObservableProperty] private string _selectedTitle = string.Empty;
    [ObservableProperty] private string _selectedSummary = string.Empty;
    [ObservableProperty] private string _selectedDateText = string.Empty;
    [ObservableProperty] private string _selectedOriginalText = string.Empty;
    [ObservableProperty] private string _selectedMetadata = string.Empty;
    [ObservableProperty] private string _selectedRelations = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private MemoryNode? _selectedNode;
    [ObservableProperty] private MemoryNode? _selectedTarget;
    [ObservableProperty] private MemoryRelationOption? _selectedRelation;

    public IReadOnlyList<Guid> OrderedAreaNodeIds => LifeAreaCatalog.All
        .Select(FindAreaNode)
        .Where(x => x is not null)
        .Select(x => x!.Id)
        .ToArray();

    public bool ShowConnections => SelectedViewIndex == 0;
    public bool ShowTimeline => SelectedViewIndex == 1;
    public bool ShowAreas => SelectedViewIndex == 2;
    public bool ShowInsights => SelectedViewIndex == 3;
    public bool ShowDetailsDrawer => HasSelection && IsDetailsOpen && !IsRelationMode;

    partial void OnSelectedViewIndexChanged(int value)
    {
        OnPropertyChanged(nameof(ShowConnections));
        OnPropertyChanged(nameof(ShowTimeline));
        OnPropertyChanged(nameof(ShowAreas));
        OnPropertyChanged(nameof(ShowInsights));
    }

    partial void OnHasSelectionChanged(bool value) => OnPropertyChanged(nameof(ShowDetailsDrawer));
    partial void OnIsDetailsOpenChanged(bool value) => OnPropertyChanged(nameof(ShowDetailsDrawer));
    partial void OnIsRelationModeChanged(bool value) => OnPropertyChanged(nameof(ShowDetailsDrawer));

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    [RelayCommand]
    public Task LoadAsync() => RunAsync(async () =>
    {
        var selectedId = SelectedNode?.Id;
        await _sync.SyncAsync();
        _allNodes = await _service.GetAllAsync(true);
        Replace(Edges, await _service.GetEdgesAsync());
        BuildAreas();
        BuildInsights();
        ApplyFilter();
        HasNodes = _allNodes.Any(x => x.Kind != MemoryKind.LifeArea);
        Summary = string.Format(_text["AtlasCountFormat"],
            _allNodes.Count(x => x.Kind != MemoryKind.LifeArea),
            Edges.Count);

        if (selectedId.HasValue && _allNodes.Any(x => x.Id == selectedId.Value))
        {
            SelectNode(selectedId.Value);
        }
        else
        {
            ClearSelection();
        }
    });

    [RelayCommand]
    private void SelectTimeline(AtlasTimelineItem? item)
    {
        if (item is null)
        {
            return;
        }

        SelectNode(item.Node.Id);
        SelectedViewIndex = 0;
        IsDetailsOpen = true;
    }

    [RelayCommand]
    private void SelectArea(AtlasAreaSummary? item)
    {
        if (item is null)
        {
            return;
        }

        var areaNode = FindAreaNode(item.Area);
        if (areaNode is null)
        {
            return;
        }

        SearchText = string.Empty;
        SelectNode(areaNode.Id);
        SelectedViewIndex = 0;
        IsDetailsOpen = true;
    }

    [RelayCommand]
    private void ClearSearch()
    {
        SearchText = string.Empty;
    }

    [RelayCommand]
    private Task CreateRelationAsync() => CreateSelectedRelationAsync(SelectedRelation);

    [RelayCommand]
    private Task CreateQuickRelationAsync(MemoryRelationOption? option) => CreateSelectedRelationAsync(option);

    [RelayCommand]
    private void BeginRelation()
    {
        if (SelectedNode is null)
        {
            return;
        }

        IsDetailsOpen = false;
        IsRelationMode = true;
        SelectedTarget = null;
        HasRelationTarget = false;
        RelationTargetTitle = string.Empty;
        StatusMessage = _text["AtlasRelationSelectTarget"];
    }

    [RelayCommand]
    private void CancelRelation()
    {
        IsRelationMode = false;
        SelectedTarget = null;
        HasRelationTarget = false;
        RelationTargetTitle = string.Empty;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    private void CloseDetails()
    {
        IsDetailsOpen = false;
    }

    [RelayCommand]
    private Task DeleteRelationAsync(AtlasRelationItem? item) => RunAsync(async () =>
    {
        if (item is null)
        {
            return;
        }

        await _service.DeleteEdgeAsync(item.EdgeId);
        Replace(Edges, await _service.GetEdgesAsync());
        Summary = string.Format(_text["AtlasCountFormat"],
            _allNodes.Count(x => x.Kind != MemoryKind.LifeArea),
            Edges.Count);
        RefreshSelectedDetails();
        BuildAreas();
        BuildInsights();
        ApplyFilter();
        StatusMessage = _text["GraphRelationDeleted"];

        AppDiagnostics.Write(
            DiagnosticLevel.Information,
            "Memory",
            "MemoryRelationDeleted",
            properties: new Dictionary<string, object?>
            {
                ["edgeId"] = item.EdgeId,
                ["selectedNodeId"] = SelectedNode?.Id
            });
    });

    private Task CreateSelectedRelationAsync(MemoryRelationOption? option) => RunAsync(async () =>
    {
        if (SelectedNode is null || SelectedTarget is null || option is null)
        {
            throw new InvalidOperationException(_text["GraphSelectRelationTarget"]);
        }

        var sourceId = SelectedNode.Id;
        var targetId = SelectedTarget.Id;
        var exists = Edges.Any(x =>
            x.SourceNodeId == sourceId &&
            x.TargetNodeId == targetId &&
            x.RelationType == option.Value);
        if (exists)
        {
            StatusMessage = _text["GraphRelationAlreadyExists"];
            return;
        }

        await _service.LinkOrRestoreAsync(sourceId, targetId, option.Value);
        Replace(Edges, await _service.GetEdgesAsync());
        Summary = string.Format(_text["AtlasCountFormat"],
            _allNodes.Count(x => x.Kind != MemoryKind.LifeArea),
            Edges.Count);
        RefreshSelectedDetails();
        BuildAreas();
        BuildInsights();
        ApplyFilter();
        StatusMessage = _text["GraphRelationCreated"];
        IsRelationMode = false;
        HasRelationTarget = false;
        RelationTargetTitle = string.Empty;
        IsDetailsOpen = true;

        AppDiagnostics.Write(
            DiagnosticLevel.Information,
            "Memory",
            "MemoryRelationCreated",
            properties: new Dictionary<string, object?>
            {
                ["sourceId"] = sourceId,
                ["targetId"] = targetId,
                ["relationType"] = option.Value
            });

        SelectedTarget = null;
    });

    public void HandleCanvasNode(Guid nodeId)
    {
        if (!IsRelationMode)
        {
            SelectNode(nodeId);
            IsDetailsOpen = false;
            return;
        }

        if (SelectedNode is null || nodeId == SelectedNode.Id)
        {
            StatusMessage = _text["AtlasRelationChooseDifferentTarget"];
            return;
        }

        SelectedTarget = _allNodes.FirstOrDefault(x => x.Id == nodeId);
        HasRelationTarget = SelectedTarget is not null;
        RelationTargetTitle = SelectedTarget?.Title ?? string.Empty;
        StatusMessage = HasRelationTarget
            ? string.Format(_text["AtlasRelationTargetSelected"], RelationTargetTitle)
            : _text["AtlasRelationSelectTarget"];
    }

    public void OpenNodeDetails(Guid nodeId)
    {
        if (IsRelationMode)
        {
            HandleCanvasNode(nodeId);
            return;
        }

        SelectNode(nodeId);
        IsDetailsOpen = HasSelection;
    }

    public void ClearCanvasSelection()
    {
        if (IsRelationMode)
        {
            SelectedTarget = null;
            HasRelationTarget = false;
            RelationTargetTitle = string.Empty;
            StatusMessage = _text["AtlasRelationSelectTarget"];
            return;
        }

        ClearSelection();
    }

    public void SelectNode(Guid nodeId)
    {
        SelectedNode = _allNodes.FirstOrDefault(x => x.Id == nodeId);
        HasSelection = SelectedNode is not null;
        RelationTargets.Clear();

        if (SelectedNode is null)
        {
            ClearSelection();
            return;
        }

        foreach (var node in _allNodes
                     .Where(x => x.Id != SelectedNode.Id)
                     .OrderBy(x => x.Kind == MemoryKind.LifeArea ? 1 : 0)
                     .ThenBy(x => x.Title))
        {
            RelationTargets.Add(node);
        }
        if (!IsRelationMode)
        {
            SelectedTarget = null;
            HasRelationTarget = false;
            RelationTargetTitle = string.Empty;
            StatusMessage = string.Empty;
        }
        RefreshSelectedDetails();
    }

    private void ApplyFilter()
    {
        var query = SearchText?.Trim() ?? string.Empty;
        var timeline = _allNodes
            .Where(x => x.Kind != MemoryKind.LifeArea)
            .Where(x => MatchesQuery(x, query))
            .OrderByDescending(x => x.OccurredAtUtc ?? x.RecordedAtUtc)
            .ToArray();

        Replace(TimelineItems, timeline.Select(ToTimelineItem));
        HasTimelineItems = timeline.Length > 0;

        if (string.IsNullOrWhiteSpace(query))
        {
            Replace(Nodes, _allNodes.OrderBy(x => x.Kind == MemoryKind.LifeArea ? 0 : 1).ThenBy(x => x.Title));
            return;
        }

        var directIds = timeline.Select(x => x.Id).ToHashSet();
        var connectedIds = Edges
            .Where(x => directIds.Contains(x.SourceNodeId) || directIds.Contains(x.TargetNodeId))
            .SelectMany(x => new[] { x.SourceNodeId, x.TargetNodeId })
            .ToHashSet();
        directIds.UnionWith(connectedIds);
        directIds.UnionWith(_allNodes
            .Where(x => x.Kind == MemoryKind.LifeArea || IsUserNode(x))
            .Select(x => x.Id));
        Replace(Nodes, _allNodes.Where(x => directIds.Contains(x.Id)));
    }

    private bool MatchesQuery(MemoryNode node, string query) =>
        string.IsNullOrWhiteSpace(query) ||
        node.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        node.Summary.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        KindTitle(node.Kind).Contains(query, StringComparison.OrdinalIgnoreCase) ||
        ConnectedAreaTitles(node.Id).Any(title => title.Contains(query, StringComparison.OrdinalIgnoreCase));

    private AtlasTimelineItem ToTimelineItem(MemoryNode node)
    {
        var local = _clock.ToLocal(node.OccurredAtUtc ?? node.RecordedAtUtc);
        var date = DateOnly.FromDateTime(local.DateTime);
        var group = date == _clock.LocalToday
            ? _text["AtlasToday"]
            : date == _clock.LocalToday.AddDays(-1)
                ? _text["AtlasYesterday"]
                : date >= _clock.LocalToday.AddDays(-6)
                    ? _text["AtlasThisWeek"]
                    : _text["AtlasOlder"];
        return new AtlasTimelineItem(node, group, KindTitle(node.Kind), local.ToString("yyyy/MM/dd HH:mm"));
    }

    private void BuildAreas()
    {
        AreaSummaries.Clear();
        foreach (var area in LifeAreaCatalog.All)
        {
            var areaNode = FindAreaNode(area);
            var count = areaNode is null
                ? 0
                : Edges.Count(x =>
                    x.RelationType == MemoryRelationType.BelongsToArea &&
                    !x.IsDeleted &&
                    (x.TargetNodeId == areaNode.Id || x.SourceNodeId == areaNode.Id));
            AreaSummaries.Add(new AtlasAreaSummary(
                area,
                LifeAreaCatalog.Title(_text, area),
                LifeAreaCatalog.Description(_text, area),
                count));
        }
    }

    private MemoryNode? FindAreaNode(LifeArea area) => _allNodes.FirstOrDefault(x =>
        x.Kind == MemoryKind.LifeArea &&
        string.Equals(x.Title, LifeAreaCatalog.Title(_text, area), StringComparison.OrdinalIgnoreCase));

    private void BuildInsights()
    {
        Insights.Clear();
        var confirmed = _allNodes.Where(x => x.IsUserConfirmed && x.Kind != MemoryKind.LifeArea).ToArray();
        var fatigue = confirmed.Count(x =>
            x.Kind == MemoryKind.Emotion &&
            (x.Title.Contains("خست", StringComparison.OrdinalIgnoreCase) ||
             x.Title.Contains("fatigue", StringComparison.OrdinalIgnoreCase)));
        if (fatigue >= 2)
        {
            Insights.Add(new AtlasInsightItem(
                _text.IsPersian ? "خستگی تکرارشونده" : "Repeated fatigue",
                _text.IsPersian
                    ? "خستگی در چند ثبت تأییدشده تکرار شده است. برای نتیجه‌گیری درباره علت، زمینه و زمان هر مورد را ثبت کن."
                    : "Fatigue appears in multiple confirmed records. Record context and time before drawing a conclusion about its cause.",
                string.Format(_text["AtlasInsightEvidence"], fatigue)));
        }

        var gaming = confirmed.Count(x =>
            (x.Kind is MemoryKind.Game or MemoryKind.Activity) &&
            (x.Title.Contains("بازی", StringComparison.OrdinalIgnoreCase) ||
             x.Title.Contains("game", StringComparison.OrdinalIgnoreCase) ||
             x.Title.Contains("Clash", StringComparison.OrdinalIgnoreCase) ||
             x.Title.Contains("Call of Duty", StringComparison.OrdinalIgnoreCase)));
        if (gaming >= 2)
        {
            Insights.Add(new AtlasInsightItem(
                _text.IsPersian ? "الگوی تفریح دیجیتال" : "Digital recreation pattern",
                _text.IsPersian
                    ? "چند بازی یا فعالیت بازی در اطلس ثبت شده است. زمان استفاده و اثر آن بر خواب یا انرژی هنوز باید با داده واقعی ثبت شود."
                    : "Several games or gaming activities are recorded. Their timing and effect on sleep or energy still need real evidence.",
                string.Format(_text["AtlasInsightEvidence"], gaming)));
        }

        var topArea = AreaSummaries.OrderByDescending(x => x.Count).FirstOrDefault();
        if (topArea is not null && topArea.Count >= 3)
        {
            Insights.Add(new AtlasInsightItem(
                _text.IsPersian ? $"تمرکز داده‌ها روی {topArea.Title}" : $"Data is concentrated in {topArea.Title}",
                _text.IsPersian
                    ? "این به معنی خوب یا بد بودن حوزه نیست؛ فقط نشان می‌دهد اطلاعات بیشتری درباره آن ثبت شده است."
                    : "This does not mean the area is good or bad; it only means more information has been recorded there.",
                string.Format(_text["AtlasInsightEvidence"], topArea.Count)));
        }

        if (Insights.Count == 0)
        {
            Insights.Add(new AtlasInsightItem(
                _text["AtlasInsights"],
                _text["AtlasNoInsights"],
                string.Format(_text["AtlasInsightEvidence"], confirmed.Length)));
        }
    }

    private IEnumerable<string> ConnectedAreaTitles(Guid nodeId)
    {
        var areaNodeIds = _allNodes
            .Where(x => x.Kind == MemoryKind.LifeArea)
            .Select(x => x.Id)
            .ToHashSet();
        var areaIds = Edges
            .Where(x => x.RelationType == MemoryRelationType.BelongsToArea && !x.IsDeleted)
            .Select(x =>
            {
                if (x.SourceNodeId == nodeId && areaNodeIds.Contains(x.TargetNodeId))
                {
                    return x.TargetNodeId;
                }
                if (x.TargetNodeId == nodeId && areaNodeIds.Contains(x.SourceNodeId))
                {
                    return x.SourceNodeId;
                }
                return Guid.Empty;
            })
            .Where(x => x != Guid.Empty)
            .Distinct()
            .ToHashSet();
        return _allNodes
            .Where(x => areaIds.Contains(x.Id))
            .OrderBy(x => x.Title)
            .Select(x => x.Title);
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
        SelectedOriginalText = SelectedNode.OriginalText;
        var effectiveDate = SelectedNode.OccurredAtUtc ?? SelectedNode.RecordedAtUtc;
        SelectedDateText = $"{_text[SelectedNode.OccurredAtUtc.HasValue ? "OccurredAt" : "AtlasRecordedAt"]}: " +
                           _clock.ToLocal(effectiveDate).ToString("yyyy/MM/dd HH:mm");
        var areas = ConnectedAreaTitles(SelectedNode.Id).ToArray();
        var areaText = string.Join(_text.IsPersian ? "، " : ", ", areas);
        SelectedMetadata = string.Format(
            _text["GraphNodeMetadataFormat"],
            KindTitle(SelectedNode.Kind),
            SelectedNode.Importance,
            FactTitle(SelectedNode.FactStatus)) +
            (string.IsNullOrWhiteSpace(areaText) ? string.Empty : $" • {areaText}");

        var connected = Edges
            .Where(x =>
                !x.IsDeleted &&
                (x.SourceNodeId == SelectedNode.Id || x.TargetNodeId == SelectedNode.Id))
            .ToArray();
        SelectedRelationItems.Clear();
        foreach (var edge in connected
                     .OrderBy(x => RelationTitle(x.RelationType))
                     .ThenBy(DescribeRelation))
        {
            var outgoing = edge.SourceNodeId == SelectedNode.Id;
            var otherId = outgoing ? edge.TargetNodeId : edge.SourceNodeId;
            var other = _allNodes.FirstOrDefault(x => x.Id == otherId)?.Title ?? _text["Unknown"];
            SelectedRelationItems.Add(new AtlasRelationItem(
                edge.Id,
                RelationTitle(edge.RelationType),
                other,
                outgoing ? "→" : "←"));
        }

        SelectedRelations = connected.Length == 0
            ? _text["GraphNoRelations"]
            : string.Empty;
    }

    private string DescribeRelation(MemoryEdge edge)
    {
        var outgoing = edge.SourceNodeId == SelectedNode?.Id;
        var otherId = outgoing ? edge.TargetNodeId : edge.SourceNodeId;
        var other = _allNodes.FirstOrDefault(x => x.Id == otherId)?.Title ?? _text["Unknown"];
        var relation = RelationTitle(edge.RelationType);
        return outgoing ? $"• {relation}: {other}" : $"• {other} ← {relation}";
    }

    private void ClearSelection()
    {
        SelectedNode = null;
        SelectedTarget = null;
        HasSelection = false;
        SelectedTitle = string.Empty;
        SelectedSummary = string.Empty;
        SelectedDateText = string.Empty;
        SelectedOriginalText = string.Empty;
        SelectedMetadata = string.Empty;
        SelectedRelations = string.Empty;
        SelectedRelationItems.Clear();
        RelationTargets.Clear();
        IsDetailsOpen = false;
        IsRelationMode = false;
        HasRelationTarget = false;
        RelationTargetTitle = string.Empty;
        StatusMessage = string.Empty;
    }


    private static bool IsUserNode(MemoryNode node) =>
        node.Kind == MemoryKind.Person &&
        (string.Equals(node.Title, "من", StringComparison.OrdinalIgnoreCase) ||
         string.Equals(node.Title, "Me", StringComparison.OrdinalIgnoreCase));

    private string RelationTitle(MemoryRelationType relation) => relation switch
    {
        MemoryRelationType.Supports => _text["Supports"],
        MemoryRelationType.Blocks => _text["Blocks"],
        MemoryRelationType.CausedBy => _text["CausedBy"],
        MemoryRelationType.PartOf => _text["PartOf"],
        MemoryRelationType.PreferredFor => _text["PreferredFor"],
        MemoryRelationType.OccurredAt => _text["OccurredAt"],
        MemoryRelationType.WorksAt => _text["WorksAt"],
        MemoryRelationType.HasRole => _text["HasRole"],
        MemoryRelationType.ColleagueOf => _text["ColleagueOf"],
        MemoryRelationType.Plays => _text["Plays"],
        MemoryRelationType.Includes => _text["Includes"],
        MemoryRelationType.Causes => _text["Causes"],
        MemoryRelationType.BelongsToArea => _text["BelongsToArea"],
        MemoryRelationType.PartOfRoutine => _text["PartOfRoutine"],
        MemoryRelationType.Prefers => _text["Prefers"],
        MemoryRelationType.Affects => _text["Affects"],
        MemoryRelationType.Knows => _text["Knows"],
        MemoryRelationType.ParticipatedIn => _text["ParticipatedIn"],
        MemoryRelationType.HasHabit => _text["HasHabit"],
        MemoryRelationType.Pursues => _text["Pursues"],
        MemoryRelationType.Plans => _text["Plans"],
        MemoryRelationType.LivesIn => _text["LivesIn"],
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
        MemoryKind.Organization => _text["Organization"],
        MemoryKind.Activity => _text["Activity"],
        MemoryKind.Habit => _text["Habits"],
        MemoryKind.Game => _text["Game"],
        MemoryKind.Goal => _text["Goals"],
        MemoryKind.Task => _text["Tasks"],
        MemoryKind.Emotion => _text["Emotion"],
        MemoryKind.Routine => _text["Routine"],
        MemoryKind.Role => _text["Role"],
        MemoryKind.LifeArea => _text["LifeArea"],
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
