using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;
using Microsoft.Maui.Graphics;

namespace LifeOS.Mobile.Pages;

internal sealed class MemoryGraphNodeSelectedEventArgs(Guid nodeId) : EventArgs
{
    public Guid NodeId { get; } = nodeId;
}

internal sealed class MemoryGraphCanvas : ContentView
{
    private readonly GraphicsView _graphicsView;
    private readonly MemoryGraphDrawable _drawable = new();
    private float _scale = 1f;
    private float _pinchStartScale = 1f;
    private PointF _offset = new(0, 0);
    private PointF _panStart;

    public MemoryGraphCanvas()
    {
        _graphicsView = new GraphicsView
        {
            Drawable = _drawable,
            MinimumHeightRequest = 420,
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

        var tap = new TapGestureRecognizer();
        tap.Tapped += OnTapped;
        _graphicsView.GestureRecognizers.Add(tap);
    }

    public event EventHandler<MemoryGraphNodeSelectedEventArgs>? NodeSelected;

    public void SetData(IReadOnlyList<MemoryNode> nodes, IReadOnlyList<MemoryEdge> edges)
    {
        _drawable.SetData(nodes, edges);
        _graphicsView.Invalidate();
    }

    public void SelectNode(Guid? nodeId)
    {
        _drawable.SetSelected(nodeId);
        _graphicsView.Invalidate();
    }

    public void ZoomIn() => ZoomBy(1.2f);
    public void ZoomOut() => ZoomBy(1f / 1.2f);

    public void ResetView()
    {
        _scale = 1f;
        _offset = new PointF(0, 0);
        ApplyTransform();
    }

    private void ZoomBy(float factor)
    {
        _scale = Math.Clamp(_scale * factor, .6f, 3.2f);
        ApplyTransform();
    }

    private void OnPinchUpdated(object? sender, PinchGestureUpdatedEventArgs e)
    {
        if (e.Status == GestureStatus.Started)
        {
            _pinchStartScale = _scale;
        }
        else if (e.Status == GestureStatus.Running)
        {
            _scale = Math.Clamp(_pinchStartScale * (float)e.Scale, .6f, 3.2f);
            ApplyTransform();
        }
    }

    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        if (e.StatusType == GestureStatus.Started)
        {
            _panStart = _offset;
        }
        else if (e.StatusType == GestureStatus.Running)
        {
            _offset = new PointF(
                _panStart.X + (float)e.TotalX,
                _panStart.Y + (float)e.TotalY);
            ApplyTransform();
        }
    }

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        var position = e.GetPosition(_graphicsView);
        if (position is null)
        {
            return;
        }

        var point = new PointF((float)position.Value.X, (float)position.Value.Y);
        if (_drawable.TryHitTest(point, out var nodeId))
        {
            NodeSelected?.Invoke(this, new MemoryGraphNodeSelectedEventArgs(nodeId));
        }
    }

    private void ApplyTransform()
    {
        _drawable.SetTransform(_scale, _offset);
        _graphicsView.Invalidate();
    }
}

internal sealed class MemoryGraphDrawable : IDrawable
{
    private IReadOnlyList<MemoryNode> _nodes = Array.Empty<MemoryNode>();
    private IReadOnlyList<MemoryEdge> _edges = Array.Empty<MemoryEdge>();
    private readonly Dictionary<Guid, NodeVisual> _visuals = new();
    private float _scale = 1f;
    private PointF _offset;
    private Guid? _selectedNodeId;

    public void SetData(IReadOnlyList<MemoryNode> nodes, IReadOnlyList<MemoryEdge> edges)
    {
        _nodes = nodes.Take(120).ToArray();
        var nodeIds = _nodes.Select(x => x.Id).ToHashSet();
        _edges = edges
            .Where(x => nodeIds.Contains(x.SourceNodeId) && nodeIds.Contains(x.TargetNodeId))
            .Take(240)
            .ToArray();
    }

    public void SetSelected(Guid? nodeId) => _selectedNodeId = nodeId;

    public void SetTransform(float scale, PointF offset)
    {
        _scale = scale;
        _offset = offset;
    }

    public bool TryHitTest(PointF screenPoint, out Guid nodeId)
    {
        var worldPoint = new PointF(
            (screenPoint.X - _offset.X) / _scale,
            (screenPoint.Y - _offset.Y) / _scale);

        foreach (var item in _visuals.Values.OrderByDescending(x => x.IsSelected))
        {
            var dx = worldPoint.X - item.Center.X;
            var dy = worldPoint.Y - item.Center.Y;
            if (dx * dx + dy * dy <= item.Radius * item.Radius)
            {
                nodeId = item.NodeId;
                return true;
            }
        }

        nodeId = Guid.Empty;
        return false;
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();
        canvas.Translate(_offset.X, _offset.Y);
        canvas.Scale(_scale, _scale);

        var width = Math.Max(320f, dirtyRect.Width / _scale);
        var height = Math.Max(360f, dirtyRect.Height / _scale);
        var center = new PointF(width / 2f, height / 2f);
        var positions = CalculatePositions(center, width, height);

        _visuals.Clear();
        for (var index = 0; index < _nodes.Count; index++)
        {
            var node = _nodes[index];
            var radius = 22f + Math.Clamp(node.Importance, 1, 5) * 1.8f;
            _visuals[node.Id] = new NodeVisual(
                node.Id,
                positions[node.Id],
                radius,
                node.Id == _selectedNodeId,
                index + 1);
        }

        DrawEdges(canvas, positions);
        DrawNodes(canvas);

        canvas.RestoreState();
    }

    private void DrawEdges(ICanvas canvas, IReadOnlyDictionary<Guid, PointF> positions)
    {
        foreach (var edge in _edges)
        {
            if (!positions.TryGetValue(edge.SourceNodeId, out var source) ||
                !positions.TryGetValue(edge.TargetNodeId, out var target))
            {
                continue;
            }

            var isSelected = edge.SourceNodeId == _selectedNodeId || edge.TargetNodeId == _selectedNodeId;
            canvas.Alpha = isSelected ? .9f : edge.IsUserConfirmed ? .42f : .22f;
            canvas.StrokeColor = isSelected
                ? Color.FromArgb("#8B7CF6")
                : Color.FromArgb("#7B8298");
            canvas.StrokeSize = isSelected ? 2.6f : 1.3f;
            canvas.DrawLine(source.X, source.Y, target.X, target.Y);
        }
        canvas.Alpha = 1f;
    }

    private void DrawNodes(ICanvas canvas)
    {
        foreach (var node in _nodes)
        {
            var visual = _visuals[node.Id];
            canvas.Alpha = node.IsUserConfirmed ? 1f : .64f;
            canvas.FillColor = ColorFor(node.Kind);
            canvas.FillCircle(visual.Center.X, visual.Center.Y, visual.Radius);

            canvas.StrokeColor = visual.IsSelected
                ? Color.FromArgb("#FFFFFF")
                : node.FactStatus == FactStatus.Inference
                    ? Color.FromArgb("#F59E0B")
                    : Color.FromArgb("#D9DCE8");
            canvas.StrokeSize = visual.IsSelected ? 4f : node.FactStatus == FactStatus.Inference ? 3f : 1.5f;
            canvas.DrawCircle(visual.Center.X, visual.Center.Y, visual.Radius);

            canvas.Alpha = 1f;
            canvas.FontColor = Color.FromArgb("#FFFFFF");
            canvas.FontSize = 12f;
            canvas.DrawString(
                visual.DisplayNumber.ToString(),
                visual.Center.X - visual.Radius,
                visual.Center.Y - 10f,
                visual.Radius * 2f,
                20f,
                HorizontalAlignment.Center,
                VerticalAlignment.Center);
        }
    }

    private Dictionary<Guid, PointF> CalculatePositions(PointF center, float width, float height)
    {
        var result = new Dictionary<Guid, PointF>();
        if (_nodes.Count == 0)
        {
            return result;
        }

        if (_nodes.Count == 1)
        {
            result[_nodes[0].Id] = center;
            return result;
        }

        var maxRadius = Math.Max(120f, Math.Min(width, height) * .38f);
        var ringSpacing = 92f;
        var consumed = 0;
        var ring = 1;

        while (consumed < _nodes.Count)
        {
            var capacity = Math.Max(8, ring * 8);
            var count = Math.Min(capacity, _nodes.Count - consumed);
            var ringRadius = Math.Min(maxRadius, 82f + (ring - 1) * ringSpacing);

            for (var index = 0; index < count; index++)
            {
                var globalIndex = consumed + index;
                var angle = -Math.PI / 2d + 2d * Math.PI * index / count + (ring % 2 == 0 ? Math.PI / count : 0d);
                result[_nodes[globalIndex].Id] = new PointF(
                    center.X + ringRadius * (float)Math.Cos(angle),
                    center.Y + ringRadius * (float)Math.Sin(angle));
            }

            consumed += count;
            ring++;
        }

        return result;
    }

    private static Color ColorFor(MemoryKind kind) => kind switch
    {
        MemoryKind.Preference => Color.FromArgb("#8B5CF6"),
        MemoryKind.Constraint => Color.FromArgb("#F59E0B"),
        MemoryKind.Decision => Color.FromArgb("#0D9488"),
        MemoryKind.Event => Color.FromArgb("#3B82F6"),
        MemoryKind.Person => Color.FromArgb("#EC4899"),
        MemoryKind.Place => Color.FromArgb("#10B981"),
        MemoryKind.Skill => Color.FromArgb("#6366F1"),
        MemoryKind.Topic => Color.FromArgb("#F43F5E"),
        _ => Color.FromArgb("#7C6CE7")
    };

    private readonly record struct NodeVisual(
        Guid NodeId,
        PointF Center,
        float Radius,
        bool IsSelected,
        int DisplayNumber);
}
