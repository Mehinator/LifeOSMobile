using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Graphics;

namespace LifeOS.Mobile.Pages;

internal sealed class MemoryGraphNodeSelectedEventArgs(Guid nodeId) : EventArgs
{
    public Guid NodeId { get; } = nodeId;
}

internal sealed class MemoryGraphCanvas : ContentView
{
    private const int LongPressDelayMilliseconds = 650;
    private const float LongPressMoveTolerance = 14f;

    private readonly GraphicsView _graphicsView;
    private readonly MemoryGraphDrawable _drawable = new();
    private float _scale = 1f;
    private float _pinchStartScale = 1f;
    private PointF _offset = new(0, 0);
    private PointF _panStart;
    private PointF _pointerDownPoint;
    private CancellationTokenSource? _longPressCancellation;
    private bool _longPressTriggered;
    private bool _isPanning;

    public MemoryGraphCanvas(string openDetailsHint)
    {
        FlowDirection = Microsoft.Maui.FlowDirection.LeftToRight;
        _drawable.SetOpenDetailsHint(openDetailsHint);
        _graphicsView = new GraphicsView
        {
            FlowDirection = Microsoft.Maui.FlowDirection.LeftToRight,
            Drawable = _drawable,
            MinimumHeightRequest = DeviceInfo.Idiom == DeviceIdiom.Phone ? 360 : 560,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill
        };
        Content = _graphicsView;

        var pinch = new PinchGestureRecognizer();
        pinch.PinchUpdated += OnPinchUpdated;
        _graphicsView.GestureRecognizers.Add(pinch);

        var pan = new PanGestureRecognizer();
        pan.PanUpdated += OnPanUpdated;
        _graphicsView.GestureRecognizers.Add(pan);

        var singleTap = new TapGestureRecognizer { NumberOfTapsRequired = 1 };
        singleTap.Tapped += OnTapped;
        _graphicsView.GestureRecognizers.Add(singleTap);

        var doubleTap = new TapGestureRecognizer { NumberOfTapsRequired = 2 };
        doubleTap.Tapped += OnDoubleTapped;
        _graphicsView.GestureRecognizers.Add(doubleTap);

        var pointer = new PointerGestureRecognizer();
        pointer.PointerPressed += OnPointerPressed;
        pointer.PointerMoved += OnPointerMoved;
        pointer.PointerReleased += OnPointerReleased;
        pointer.PointerExited += OnPointerExited;
        _graphicsView.GestureRecognizers.Add(pointer);
    }

    public event EventHandler<MemoryGraphNodeSelectedEventArgs>? NodeSelected;
    public event EventHandler<MemoryGraphNodeSelectedEventArgs>? NodeDetailsRequested;
    public event EventHandler? SelectionCleared;

    public void SetData(
        IReadOnlyList<MemoryNode> nodes,
        IReadOnlyList<MemoryEdge> edges,
        IReadOnlyList<Guid> orderedAreaNodeIds)
    {
        _drawable.SetData(nodes, edges, orderedAreaNodeIds);
        _graphicsView.Invalidate();
    }

    public void SelectNode(Guid? nodeId)
    {
        _drawable.SetSelected(nodeId);
        _graphicsView.Invalidate();
    }

    public void SetRelationTarget(Guid? nodeId)
    {
        _drawable.SetRelationTarget(nodeId);
        _graphicsView.Invalidate();
    }

    public void ZoomIn() => ZoomBy(1.18f);
    public void ZoomOut() => ZoomBy(1f / 1.18f);

    public void ResetView()
    {
        _scale = 1f;
        _offset = new PointF(0, 0);
        ApplyTransform();
    }

    private void ZoomBy(float factor)
    {
        _scale = Math.Clamp(_scale * factor, .55f, 2.8f);
        ApplyTransform();
    }

    private void OnPinchUpdated(object? sender, PinchGestureUpdatedEventArgs e)
    {
        CancelLongPress();
        if (e.Status == GestureStatus.Started)
        {
            _pinchStartScale = _scale;
        }
        else if (e.Status == GestureStatus.Running)
        {
            _scale = Math.Clamp(_pinchStartScale * (float)e.Scale, .55f, 2.8f);
            ApplyTransform();
        }
    }

    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        if (e.StatusType == GestureStatus.Started)
        {
            CancelLongPress();
            _isPanning = true;
            _drawable.SetHovered(null);
            _panStart = _offset;
        }
        else if (e.StatusType == GestureStatus.Running)
        {
            _offset = new PointF(
                _panStart.X + (float)e.TotalX,
                _panStart.Y + (float)e.TotalY);
            ApplyTransform();
        }
        else if (e.StatusType is GestureStatus.Completed or GestureStatus.Canceled)
        {
            _isPanning = false;
        }
    }

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        if (_longPressTriggered)
        {
            _longPressTriggered = false;
            return;
        }

        if (!TryGetNode(e.GetPosition(_graphicsView), out var nodeId))
        {
            _drawable.RevealNode(null);
            _drawable.SetSelected(null);
            _drawable.SetRelationTarget(null);
            _graphicsView.Invalidate();
            SelectionCleared?.Invoke(this, EventArgs.Empty);
            return;
        }

        _drawable.RevealNode(nodeId);
        _graphicsView.Invalidate();
        NodeSelected?.Invoke(this, new MemoryGraphNodeSelectedEventArgs(nodeId));
    }

    private void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        CancelLongPress();
        if (TryGetNode(e.GetPosition(_graphicsView), out var nodeId))
        {
            RequestNodeDetails(nodeId);
        }
    }

    private void OnPointerPressed(object? sender, PointerEventArgs e)
    {
        CancelLongPress();
        _longPressTriggered = false;

        var position = e.GetPosition(_graphicsView);
        if (position is null)
        {
            return;
        }

        _pointerDownPoint = new PointF((float)position.Value.X, (float)position.Value.Y);
        if (!_drawable.TryHitTest(_pointerDownPoint, out var nodeId))
        {
            return;
        }

        var cancellation = new CancellationTokenSource();
        _longPressCancellation = cancellation;
        _ = WaitForLongPressAsync(nodeId, cancellation);
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        var position = e.GetPosition(_graphicsView);
        if (position is null)
        {
            return;
        }

        var current = new PointF((float)position.Value.X, (float)position.Value.Y);
        if (_longPressCancellation is not null)
        {
            var dx = current.X - _pointerDownPoint.X;
            var dy = current.Y - _pointerDownPoint.Y;
            if (MathF.Sqrt(dx * dx + dy * dy) > LongPressMoveTolerance)
            {
                CancelLongPress();
            }
        }

        if (_isPanning)
        {
            return;
        }

        _drawable.SetHovered(_drawable.TryHitTest(current, out var nodeId) ? nodeId : null);
        _graphicsView.Invalidate();
    }

    private void OnPointerReleased(object? sender, PointerEventArgs e) => CancelLongPress();

    private void OnPointerExited(object? sender, PointerEventArgs e)
    {
        CancelLongPress();
        _drawable.SetHovered(null);
        _graphicsView.Invalidate();
    }

    private async Task WaitForLongPressAsync(Guid nodeId, CancellationTokenSource cancellation)
    {
        try
        {
            await Task.Delay(LongPressDelayMilliseconds, cancellation.Token);
            if (cancellation.IsCancellationRequested || _longPressCancellation != cancellation)
            {
                return;
            }

            Dispatcher.Dispatch(() =>
            {
                if (cancellation.IsCancellationRequested || _longPressCancellation != cancellation)
                {
                    return;
                }

                _longPressTriggered = true;
                RequestNodeDetails(nodeId);
            });
        }
        catch (OperationCanceledException)
        {
            // Normal when the pointer moves or is released before the hold threshold.
        }
    }

    private void RequestNodeDetails(Guid nodeId)
    {
        _drawable.RevealNode(nodeId);
        _graphicsView.Invalidate();
        NodeDetailsRequested?.Invoke(this, new MemoryGraphNodeSelectedEventArgs(nodeId));
    }

    private bool TryGetNode(Point? position, out Guid nodeId)
    {
        if (position is null)
        {
            nodeId = Guid.Empty;
            return false;
        }

        var point = new PointF((float)position.Value.X, (float)position.Value.Y);
        return _drawable.TryHitTest(point, out nodeId);
    }

    private void CancelLongPress()
    {
        var cancellation = Interlocked.Exchange(ref _longPressCancellation, null);
        if (cancellation is null)
        {
            return;
        }

        cancellation.Cancel();
        cancellation.Dispose();
    }

    private void ApplyTransform()
    {
        _drawable.SetTransform(_scale, _offset);
        _graphicsView.Invalidate();
    }
}

internal sealed class MemoryGraphDrawable : IDrawable
{
    private const float UserRadius = 40f;
    private const float AreaRadius = 34f;
    private const float MinimumEntityRadius = 16f;
    private const float MaximumEntityRadius = 22f;
    private const float CollisionPadding = 9f;
    private const float MinimumScreenHitRadius = 30f;
    private const double GoldenAngle = 2.39996322972865332d;

    private IReadOnlyList<MemoryNode> _nodes = Array.Empty<MemoryNode>();
    private IReadOnlyList<MemoryEdge> _edges = Array.Empty<MemoryEdge>();
    private readonly Dictionary<Guid, NodeVisual> _visuals = new();
    private readonly Dictionary<Guid, AreaVisual> _areaVisuals = new();
    private float _scale = 1f;
    private PointF _offset;
    private Guid? _selectedNodeId;
    private Guid? _revealedNodeId;
    private Guid? _hoveredNodeId;
    private Guid? _relationTargetNodeId;
    private string _openDetailsHint = string.Empty;
    private IReadOnlyList<Guid> _orderedAreaNodeIds = Array.Empty<Guid>();

    public void SetData(
        IReadOnlyList<MemoryNode> nodes,
        IReadOnlyList<MemoryEdge> edges,
        IReadOnlyList<Guid> orderedAreaNodeIds)
    {
        _orderedAreaNodeIds = orderedAreaNodeIds;
        var prioritized = nodes
            .OrderBy(x => x.Kind == MemoryKind.LifeArea ? 0 : IsUserNode(x) ? 1 : 2)
            .ThenByDescending(x => x.Importance)
            .ThenBy(x => x.Title)
            .Take(160)
            .ToArray();

        _nodes = prioritized;
        var nodeIds = _nodes.Select(x => x.Id).ToHashSet();
        _edges = edges
            .Where(x => !x.IsDeleted && nodeIds.Contains(x.SourceNodeId) && nodeIds.Contains(x.TargetNodeId))
            .Take(420)
            .ToArray();

        if (_selectedNodeId.HasValue && !nodeIds.Contains(_selectedNodeId.Value))
        {
            _selectedNodeId = null;
        }
        if (_revealedNodeId.HasValue && !nodeIds.Contains(_revealedNodeId.Value))
        {
            _revealedNodeId = null;
        }
        if (_hoveredNodeId.HasValue && !nodeIds.Contains(_hoveredNodeId.Value))
        {
            _hoveredNodeId = null;
        }
        if (_relationTargetNodeId.HasValue && !nodeIds.Contains(_relationTargetNodeId.Value))
        {
            _relationTargetNodeId = null;
        }
    }

    public void SetSelected(Guid? nodeId) => _selectedNodeId = nodeId;
    public void RevealNode(Guid? nodeId) => _revealedNodeId = nodeId;
    public void SetHovered(Guid? nodeId) => _hoveredNodeId = nodeId;
    public void SetRelationTarget(Guid? nodeId) => _relationTargetNodeId = nodeId;
    public void SetOpenDetailsHint(string value) => _openDetailsHint = value;

    public void SetTransform(float scale, PointF offset)
    {
        _scale = scale;
        _offset = offset;
    }

    public bool TryHitTest(PointF screenPoint, out Guid nodeId)
    {
        var world = new PointF(
            (screenPoint.X - _offset.X) / _scale,
            (screenPoint.Y - _offset.Y) / _scale);
        var minimumWorldRadius = MinimumScreenHitRadius / Math.Max(_scale, .25f);

        var candidate = _visuals.Values
            .Select(item =>
            {
                var dx = world.X - item.Center.X;
                var dy = world.Y - item.Center.Y;
                var distanceSquared = dx * dx + dy * dy;
                var hitRadius = Math.Max(item.Radius + 4f, minimumWorldRadius);
                return new { Item = item, DistanceSquared = distanceSquared, HitRadius = hitRadius };
            })
            .Where(x => x.DistanceSquared <= x.HitRadius * x.HitRadius)
            .OrderBy(x => x.DistanceSquared)
            .ThenByDescending(x => x.Item.NodeId == _selectedNodeId)
            .ThenByDescending(x => x.Item.NodeId == _hoveredNodeId)
            .ThenByDescending(x => x.Item.Layer)
            .FirstOrDefault();

        if (candidate is not null)
        {
            nodeId = candidate.Item.NodeId;
            return true;
        }

        nodeId = Guid.Empty;
        return false;
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();
        canvas.Translate(_offset.X, _offset.Y);
        canvas.Scale(_scale, _scale);

        var width = Math.Max(760f, dirtyRect.Width / _scale);
        var height = Math.Max(580f, dirtyRect.Height / _scale);
        var positions = CalculatePositions(width, height);

        BuildVisuals(positions);
        DrawAtlasBackground(canvas, width, height);
        DrawAreaZones(canvas);
        DrawAreaSpokes(canvas, positions);
        DrawSelectedRelations(canvas, positions);
        DrawNodes(canvas);
        DrawRevealedTitle(canvas, width, height);

        canvas.RestoreState();
    }

    private Dictionary<Guid, PointF> CalculatePositions(float width, float height)
    {
        var result = new Dictionary<Guid, PointF>();
        _areaVisuals.Clear();
        if (_nodes.Count == 0)
        {
            return result;
        }

        var center = new PointF(width / 2f, height / 2f);
        var user = _nodes.FirstOrDefault(IsUserNode)
                   ?? _nodes.FirstOrDefault(x => x.Kind != MemoryKind.LifeArea)
                   ?? _nodes.First();
        result[user.Id] = center;

        var areaNodesById = _nodes
            .Where(x => x.Kind == MemoryKind.LifeArea)
            .ToDictionary(x => x.Id);
        var orderedAreaNodes = _orderedAreaNodeIds
            .Where(areaNodesById.ContainsKey)
            .Select(x => areaNodesById[x]);
        var remainingAreaNodes = areaNodesById.Values
            .Where(x => !_orderedAreaNodeIds.Contains(x.Id))
            .OrderBy(x => x.Title);
        var areaNodes = orderedAreaNodes
            .Concat(remainingAreaNodes)
            .Take(8)
            .ToArray();

        var atlasRadius = Math.Clamp(MathF.Min(width, height) * .36f, 205f, 315f);
        var zoneRadius = Math.Clamp(atlasRadius * .44f, 92f, 132f);
        for (var index = 0; index < areaNodes.Length; index++)
        {
            var angle = -Math.PI / 2d + 2d * Math.PI * index / Math.Max(1, areaNodes.Length);
            var areaCenter = new PointF(
                center.X + atlasRadius * (float)Math.Cos(angle),
                center.Y + atlasRadius * (float)Math.Sin(angle));
            result[areaNodes[index].Id] = areaCenter;
            _areaVisuals[areaNodes[index].Id] = new AreaVisual(
                areaNodes[index].Id,
                areaCenter,
                zoneRadius,
                AreaColor(index));
        }

        var occupied = new List<OccupiedCircle>
        {
            new(user.Id, center, UserRadius + 8f)
        };
        occupied.AddRange(areaNodes.Select(x =>
            new OccupiedCircle(x.Id, result[x.Id], AreaRadius + 8f)));

        var areaIds = areaNodes.Select(x => x.Id).ToHashSet();
        var entities = _nodes
            .Where(x => x.Id != user.Id && x.Kind != MemoryKind.LifeArea)
            .OrderByDescending(x => GetAreaMemberships(x.Id, areaIds).Count)
            .ThenByDescending(x => x.Importance)
            .ThenBy(x => x.Title)
            .ToArray();

        var unassignedIndex = 0;
        foreach (var node in entities)
        {
            var memberships = GetAreaMemberships(node.Id, areaIds);
            PointF basePoint;
            if (memberships.Count > 0)
            {
                var membershipCenters = memberships
                    .Where(result.ContainsKey)
                    .Select(x => result[x])
                    .ToArray();
                basePoint = membershipCenters.Length == 0
                    ? center
                    : new PointF(
                        membershipCenters.Average(x => x.X),
                        membershipCenters.Average(x => x.Y));
            }
            else
            {
                var angle = SeedAngle(node.Id) + 2d * Math.PI * unassignedIndex / Math.Max(1, entities.Length);
                var neutralRadius = Math.Clamp(atlasRadius * .42f, 88f, 132f);
                basePoint = new PointF(
                    center.X + neutralRadius * (float)Math.Cos(angle),
                    center.Y + neutralRadius * (float)Math.Sin(angle));
                unassignedIndex++;
            }

            var radius = RadiusFor(node);
            var placed = FindAvailablePosition(
                node.Id,
                basePoint,
                radius,
                occupied,
                width,
                height);
            result[node.Id] = placed;
            occupied.Add(new OccupiedCircle(node.Id, placed, radius));
        }

        return result;
    }

    private void BuildVisuals(IReadOnlyDictionary<Guid, PointF> positions)
    {
        _visuals.Clear();
        foreach (var node in _nodes)
        {
            if (!positions.TryGetValue(node.Id, out var center))
            {
                continue;
            }

            var layer = IsUserNode(node) ? 3 : node.Kind == MemoryKind.LifeArea ? 1 : 2;
            _visuals[node.Id] = new NodeVisual(node.Id, center, RadiusFor(node), layer);
        }
    }

    private static PointF FindAvailablePosition(
        Guid nodeId,
        PointF basePoint,
        float radius,
        IReadOnlyList<OccupiedCircle> occupied,
        float width,
        float height)
    {
        var seedAngle = SeedAngle(nodeId);
        for (var attempt = 0; attempt < 56; attempt++)
        {
            var distance = attempt == 0 ? 0f : 13f * MathF.Sqrt(attempt);
            var angle = seedAngle + attempt * GoldenAngle;
            var candidate = new PointF(
                basePoint.X + distance * (float)Math.Cos(angle),
                basePoint.Y + distance * (float)Math.Sin(angle));
            candidate = ClampPoint(candidate, radius + 14f, width, height);

            var overlaps = occupied.Any(existing =>
            {
                var dx = candidate.X - existing.Center.X;
                var dy = candidate.Y - existing.Center.Y;
                var minimum = radius + existing.Radius + CollisionPadding;
                return dx * dx + dy * dy < minimum * minimum;
            });
            if (!overlaps)
            {
                return candidate;
            }
        }

        return ClampPoint(basePoint, radius + 14f, width, height);
    }

    private HashSet<Guid> GetAreaMemberships(Guid nodeId, IReadOnlySet<Guid> areaIds)
    {
        var result = new HashSet<Guid>();
        foreach (var edge in _edges.Where(x => x.RelationType == MemoryRelationType.BelongsToArea))
        {
            if (edge.SourceNodeId == nodeId && areaIds.Contains(edge.TargetNodeId))
            {
                result.Add(edge.TargetNodeId);
            }
            else if (edge.TargetNodeId == nodeId && areaIds.Contains(edge.SourceNodeId))
            {
                result.Add(edge.SourceNodeId);
            }
        }
        return result;
    }

    private static PointF ClampPoint(PointF point, float margin, float width, float height) => new(
        Math.Clamp(point.X, margin, width - margin),
        Math.Clamp(point.Y, margin, height - margin));

    private static double SeedAngle(Guid id)
    {
        var bytes = id.ToByteArray();
        var seed = BitConverter.ToUInt32(bytes, 0);
        return seed / (double)uint.MaxValue * Math.PI * 2d;
    }

    private void DrawAtlasBackground(ICanvas canvas, float width, float height)
    {
        canvas.FillColor = ResourceColor("CardBackground", "#111521");
        canvas.FillRectangle(0, 0, width, height);

        var userNode = _nodes.FirstOrDefault(IsUserNode)
                       ?? _nodes.FirstOrDefault(x => x.Kind != MemoryKind.LifeArea);
        if (userNode is null || !_visuals.TryGetValue(userNode.Id, out var user))
        {
            return;
        }

        canvas.Alpha = .12f;
        canvas.StrokeColor = ResourceColor("TextSecondary", "#A7AEC4");
        canvas.StrokeSize = 1f;
        foreach (var radius in new[] { 92f, 168f, 248f })
        {
            canvas.DrawCircle(user.Center.X, user.Center.Y, radius);
        }
        canvas.Alpha = 1f;
    }

    private void DrawAreaZones(ICanvas canvas)
    {
        foreach (var area in _areaVisuals.Values)
        {
            canvas.FillColor = area.Color;
            canvas.Alpha = .10f;
            canvas.FillCircle(area.Center.X, area.Center.Y, area.Radius);
            canvas.StrokeColor = area.Color;
            canvas.StrokeSize = 1.4f;
            canvas.Alpha = .35f;
            canvas.DrawCircle(area.Center.X, area.Center.Y, area.Radius);
        }
        canvas.Alpha = 1f;
    }

    private void DrawAreaSpokes(ICanvas canvas, IReadOnlyDictionary<Guid, PointF> positions)
    {
        var user = _nodes.FirstOrDefault(IsUserNode)
                   ?? _nodes.FirstOrDefault(x => x.Kind != MemoryKind.LifeArea);
        if (user is null || !positions.TryGetValue(user.Id, out var center))
        {
            return;
        }

        canvas.StrokeSize = 1.1f;
        canvas.Alpha = .18f;
        foreach (var area in _areaVisuals.Values)
        {
            canvas.StrokeColor = area.Color;
            canvas.DrawLine(center.X, center.Y, area.Center.X, area.Center.Y);
        }
        canvas.Alpha = 1f;
    }

    private void DrawSelectedRelations(ICanvas canvas, IReadOnlyDictionary<Guid, PointF> positions)
    {
        if (!_selectedNodeId.HasValue || !positions.TryGetValue(_selectedNodeId.Value, out var selectedCenter))
        {
            return;
        }

        foreach (var edge in _edges
                     .Where(x => x.SourceNodeId == _selectedNodeId || x.TargetNodeId == _selectedNodeId)
                     .Take(36))
        {
            var otherId = edge.SourceNodeId == _selectedNodeId ? edge.TargetNodeId : edge.SourceNodeId;
            if (!positions.TryGetValue(otherId, out var otherCenter))
            {
                continue;
            }

            var targetId = edge.TargetNodeId;
            var source = edge.SourceNodeId == _selectedNodeId ? selectedCenter : otherCenter;
            var target = edge.SourceNodeId == _selectedNodeId ? otherCenter : selectedCenter;
            canvas.Alpha = edge.IsUserConfirmed ? .82f : .45f;
            canvas.StrokeColor = RelationColor(edge.RelationType);
            canvas.StrokeSize = edge.RelationType == MemoryRelationType.BelongsToArea ? 1.8f : 2.4f;
            canvas.DrawLine(source.X, source.Y, target.X, target.Y);

            var targetRadius = _visuals.TryGetValue(targetId, out var targetVisual)
                ? targetVisual.Radius
                : MinimumEntityRadius;
            DrawArrow(canvas, source, target, targetRadius);
        }
        canvas.Alpha = 1f;
    }

    private static void DrawArrow(ICanvas canvas, PointF source, PointF target, float targetRadius)
    {
        var dx = target.X - source.X;
        var dy = target.Y - source.Y;
        var length = MathF.Sqrt(dx * dx + dy * dy);
        if (length < 1f)
        {
            return;
        }

        var ux = dx / length;
        var uy = dy / length;
        var endX = target.X - ux * (targetRadius + 4f);
        var endY = target.Y - uy * (targetRadius + 4f);
        var left = new PointF(endX - ux * 9f - uy * 4f, endY - uy * 9f + ux * 4f);
        var right = new PointF(endX - ux * 9f + uy * 4f, endY - uy * 9f - ux * 4f);
        canvas.DrawLine(endX, endY, left.X, left.Y);
        canvas.DrawLine(endX, endY, right.X, right.Y);
    }

    private void DrawNodes(ICanvas canvas)
    {
        foreach (var node in _nodes
                     .OrderBy(x => _visuals.TryGetValue(x.Id, out var visual) ? visual.Layer : 0)
                     .ThenBy(x => x.Id == _hoveredNodeId ? 1 : 0)
                     .ThenBy(x => x.Id == _relationTargetNodeId ? 1 : 0)
                     .ThenBy(x => x.Id == _selectedNodeId ? 1 : 0))
        {
            if (!_visuals.TryGetValue(node.Id, out var visual))
            {
                continue;
            }

            if (node.Kind == MemoryKind.LifeArea)
            {
                DrawAreaNode(canvas, node, visual);
            }
            else if (IsUserNode(node))
            {
                DrawUserNode(canvas, node, visual);
            }
            else
            {
                DrawEntityNode(canvas, node, visual);
            }
        }
    }

    private void DrawAreaNode(ICanvas canvas, MemoryNode node, NodeVisual visual)
    {
        var color = _areaVisuals.TryGetValue(node.Id, out var area)
            ? area.Color
            : Color.FromArgb("#2F6B8A");
        var selected = node.Id == _selectedNodeId;
        var hovered = node.Id == _hoveredNodeId;
        var relationTarget = node.Id == _relationTargetNodeId;
        var highlighted = selected || hovered || relationTarget;

        if (highlighted)
        {
            canvas.Alpha = relationTarget ? .24f : .18f;
            canvas.FillColor = relationTarget ? Color.FromArgb("#42D392") : color;
            canvas.FillCircle(visual.Center.X, visual.Center.Y, visual.Radius + 10f);
        }

        canvas.Alpha = NodeOpacity(node);
        canvas.FillColor = color;
        canvas.FillCircle(visual.Center.X, visual.Center.Y, visual.Radius);
        canvas.StrokeColor = relationTarget
            ? Color.FromArgb("#42D392")
            : highlighted
                ? Colors.White
                : Color.FromArgb("#DCE5F2");
        canvas.StrokeSize = selected ? 3.4f : relationTarget ? 3f : hovered ? 2.6f : 1.4f;
        canvas.DrawCircle(visual.Center.X, visual.Center.Y, visual.Radius);
        canvas.Alpha = 1f;

        canvas.FontColor = Colors.White;
        canvas.FontSize = 9.5f;
        canvas.DrawString(
            Truncate(node.Title, 15),
            visual.Center.X - visual.Radius + 4f,
            visual.Center.Y - 12f,
            visual.Radius * 2f - 8f,
            24f,
            HorizontalAlignment.Center,
            VerticalAlignment.Center);
    }

    private void DrawUserNode(ICanvas canvas, MemoryNode node, NodeVisual visual)
    {
        var selected = node.Id == _selectedNodeId;
        var hovered = node.Id == _hoveredNodeId;
        if (selected || hovered)
        {
            canvas.Alpha = .20f;
            canvas.FillColor = Color.FromArgb("#9D8CFF");
            canvas.FillCircle(visual.Center.X, visual.Center.Y, visual.Radius + 12f);
        }

        canvas.Alpha = 1f;
        canvas.FillColor = Color.FromArgb("#6C5CE7");
        canvas.FillCircle(visual.Center.X, visual.Center.Y, visual.Radius);
        canvas.StrokeColor = Colors.White;
        canvas.StrokeSize = selected ? 4f : 3f;
        canvas.DrawCircle(visual.Center.X, visual.Center.Y, visual.Radius);
        canvas.FontColor = Colors.White;
        canvas.FontSize = 14f;
        canvas.DrawString(
            Truncate(node.Title, 8),
            visual.Center.X - visual.Radius,
            visual.Center.Y - 14f,
            visual.Radius * 2f,
            28f,
            HorizontalAlignment.Center,
            VerticalAlignment.Center);
    }

    private void DrawEntityNode(ICanvas canvas, MemoryNode node, NodeVisual visual)
    {
        var selected = node.Id == _selectedNodeId;
        var hovered = node.Id == _hoveredNodeId;
        var revealed = node.Id == _revealedNodeId;
        var relationTarget = node.Id == _relationTargetNodeId;
        var highlighted = selected || hovered || revealed || relationTarget;
        var color = ColorFor(node.Kind);

        if (highlighted)
        {
            canvas.Alpha = relationTarget ? .26f : .17f;
            canvas.FillColor = relationTarget ? Color.FromArgb("#42D392") : color;
            canvas.FillCircle(visual.Center.X, visual.Center.Y, visual.Radius + (selected ? 11f : 8f));
        }

        canvas.Alpha = NodeOpacity(node);
        canvas.FillColor = color;
        canvas.FillCircle(visual.Center.X, visual.Center.Y, visual.Radius);
        canvas.StrokeColor = relationTarget
            ? Color.FromArgb("#42D392")
            : highlighted
                ? Colors.White
                : Color.FromArgb("#C8CDDB");
        canvas.StrokeSize = selected ? 3.4f : relationTarget ? 3f : highlighted ? 2.4f : 1f;
        canvas.DrawCircle(visual.Center.X, visual.Center.Y, visual.Radius);
        canvas.Alpha = 1f;

        canvas.FontColor = Colors.White;
        canvas.FontSize = Math.Clamp(visual.Radius * .72f, 10f, 14f);
        canvas.DrawString(
            Initial(node.Title),
            visual.Center.X - visual.Radius,
            visual.Center.Y - visual.Radius,
            visual.Radius * 2f,
            visual.Radius * 2f,
            HorizontalAlignment.Center,
            VerticalAlignment.Center);
    }

    private void DrawRevealedTitle(ICanvas canvas, float width, float height)
    {
        var nodeId = _hoveredNodeId ?? _revealedNodeId ?? _selectedNodeId;
        if (!nodeId.HasValue || !_visuals.TryGetValue(nodeId.Value, out var visual))
        {
            return;
        }

        var node = _nodes.FirstOrDefault(x => x.Id == nodeId.Value);
        if (node is null || IsUserNode(node))
        {
            return;
        }

        var title = Truncate(node.Title, 42);
        var subtitle = string.IsNullOrWhiteSpace(node.Summary)
            ? _openDetailsHint
            : Truncate(node.Summary, 58);
        var cardWidth = Math.Clamp(80f + Math.Max(title.Length, subtitle.Length) * 5.7f, 190f, 350f);
        const float cardHeight = 70f;
        var x = Math.Clamp(visual.Center.X - cardWidth / 2f, 10f, width - cardWidth - 10f);
        var preferredY = visual.Center.Y - visual.Radius - cardHeight - 12f;
        var y = preferredY >= 10f
            ? preferredY
            : Math.Clamp(visual.Center.Y + visual.Radius + 12f, 10f, height - cardHeight - 10f);

        canvas.Alpha = .97f;
        canvas.FillColor = Color.FromArgb("#202534");
        canvas.FillRoundedRectangle(x, y, cardWidth, cardHeight, 16f);
        canvas.StrokeColor = node.Id == _relationTargetNodeId
            ? Color.FromArgb("#42D392")
            : Color.FromArgb("#9D8CFF");
        canvas.StrokeSize = 1.6f;
        canvas.DrawRoundedRectangle(x, y, cardWidth, cardHeight, 16f);
        canvas.Alpha = 1f;

        canvas.FontColor = Colors.White;
        canvas.FontSize = 12.5f;
        canvas.DrawString(
            title,
            x + 14f,
            y + 8f,
            cardWidth - 28f,
            24f,
            HorizontalAlignment.Center,
            VerticalAlignment.Center);

        canvas.FontColor = Color.FromArgb("#C9CEDC");
        canvas.FontSize = 10f;
        canvas.DrawString(
            subtitle,
            x + 14f,
            y + 34f,
            cardWidth - 28f,
            26f,
            HorizontalAlignment.Center,
            VerticalAlignment.Center);
    }

    private float NodeOpacity(MemoryNode node)
    {
        var baseOpacity = node.IsUserConfirmed ? 1f : .62f;
        if (!_selectedNodeId.HasValue || node.Id == _selectedNodeId || IsConnectedToSelected(node.Id))
        {
            return baseOpacity;
        }

        if (node.Id == _hoveredNodeId || node.Id == _relationTargetNodeId)
        {
            return baseOpacity;
        }

        return Math.Min(baseOpacity, .28f);
    }

    private bool IsConnectedToSelected(Guid nodeId) =>
        _selectedNodeId.HasValue && _edges.Any(x =>
            (x.SourceNodeId == _selectedNodeId.Value && x.TargetNodeId == nodeId) ||
            (x.TargetNodeId == _selectedNodeId.Value && x.SourceNodeId == nodeId));

    private static float RadiusFor(MemoryNode node)
    {
        if (IsUserNode(node))
        {
            return UserRadius;
        }
        if (node.Kind == MemoryKind.LifeArea)
        {
            return AreaRadius;
        }
        return Math.Clamp(MinimumEntityRadius + (node.Importance - 1) * 1.5f, MinimumEntityRadius, MaximumEntityRadius);
    }

    private static bool IsUserNode(MemoryNode node) =>
        node.Kind == MemoryKind.Person &&
        (string.Equals(node.Title, "من", StringComparison.OrdinalIgnoreCase) ||
         string.Equals(node.Title, "Me", StringComparison.OrdinalIgnoreCase));

    private static string Initial(string value)
    {
        var trimmed = value.Trim();
        return string.IsNullOrEmpty(trimmed) ? "•" : trimmed[..1].ToUpperInvariant();
    }

    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : $"{value[..(max - 1)]}…";

    private static Color RelationColor(MemoryRelationType relation) => relation switch
    {
        MemoryRelationType.Supports => Color.FromArgb("#42D392"),
        MemoryRelationType.Blocks => Color.FromArgb("#FF6B6B"),
        MemoryRelationType.Causes or MemoryRelationType.CausedBy => Color.FromArgb("#FFB454"),
        MemoryRelationType.BelongsToArea => Color.FromArgb("#78B7D0"),
        _ => Color.FromArgb("#A99CFF")
    };

    private static Color ResourceColor(string key, string fallback)
    {
        if (Microsoft.Maui.Controls.Application.Current?.Resources.TryGetValue(key, out var value) == true &&
            value is Color color)
        {
            return color;
        }
        return Color.FromArgb(fallback);
    }

    private static Color AreaColor(int index) => (index % 8) switch
    {
        0 => Color.FromArgb("#4F6BED"),
        1 => Color.FromArgb("#2E8B78"),
        2 => Color.FromArgb("#D15B64"),
        3 => Color.FromArgb("#C96F3B"),
        4 => Color.FromArgb("#C6538C"),
        5 => Color.FromArgb("#8A64D6"),
        6 => Color.FromArgb("#D49A32"),
        _ => Color.FromArgb("#4C8A6B")
    };

    private static Color ColorFor(MemoryKind kind) => kind switch
    {
        MemoryKind.Person => Color.FromArgb("#9B4D7C"),
        MemoryKind.Organization => Color.FromArgb("#5B5FC7"),
        MemoryKind.Activity => Color.FromArgb("#356F62"),
        MemoryKind.Habit => Color.FromArgb("#4A7A45"),
        MemoryKind.Game => Color.FromArgb("#7B5796"),
        MemoryKind.Goal => Color.FromArgb("#9A6B2F"),
        MemoryKind.Task => Color.FromArgb("#486A9A"),
        MemoryKind.Emotion => Color.FromArgb("#A34F55"),
        MemoryKind.Routine => Color.FromArgb("#4E7780"),
        MemoryKind.Role => Color.FromArgb("#6C5B8C"),
        MemoryKind.Place => Color.FromArgb("#397A67"),
        MemoryKind.Preference => Color.FromArgb("#7655A6"),
        MemoryKind.Constraint => Color.FromArgb("#986A30"),
        MemoryKind.Decision => Color.FromArgb("#347A78"),
        MemoryKind.Event => Color.FromArgb("#3F6EA8"),
        _ => Color.FromArgb("#61578B")
    };

    private readonly record struct NodeVisual(Guid NodeId, PointF Center, float Radius, int Layer);
    private readonly record struct AreaVisual(Guid NodeId, PointF Center, float Radius, Color Color);
    private readonly record struct OccupiedCircle(Guid NodeId, PointF Center, float Radius);
}
