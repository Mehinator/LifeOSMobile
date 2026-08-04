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
            MinimumHeightRequest = 560,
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
    private const float CardWidth = 174f;
    private const float CardHeight = 72f;
    private IReadOnlyList<MemoryNode> _nodes = Array.Empty<MemoryNode>();
    private IReadOnlyList<MemoryEdge> _edges = Array.Empty<MemoryEdge>();
    private readonly Dictionary<Guid, NodeVisual> _visuals = new();
    private float _scale = 1f;
    private PointF _offset;
    private Guid? _selectedNodeId;

    public void SetData(IReadOnlyList<MemoryNode> nodes, IReadOnlyList<MemoryEdge> edges)
    {
        _nodes = nodes.Take(160).ToArray();
        var nodeIds = _nodes.Select(x => x.Id).ToHashSet();
        _edges = edges
            .Where(x => !x.IsDeleted && nodeIds.Contains(x.SourceNodeId) && nodeIds.Contains(x.TargetNodeId))
            .Take(360)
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
        var world = new PointF(
            (screenPoint.X - _offset.X) / _scale,
            (screenPoint.Y - _offset.Y) / _scale);

        foreach (var item in _visuals.Values.OrderByDescending(x => x.IsSelected))
        {
            if (world.X >= item.Bounds.Left && world.X <= item.Bounds.Right &&
                world.Y >= item.Bounds.Top && world.Y <= item.Bounds.Bottom)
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

        var width = Math.Max(720f, dirtyRect.Width / _scale);
        var height = Math.Max(520f, dirtyRect.Height / _scale);
        var positions = CalculatePositions(width, height);

        _visuals.Clear();
        foreach (var node in _nodes.Where(x => positions.ContainsKey(x.Id)))
        {
            var center = positions[node.Id];
            _visuals[node.Id] = new NodeVisual(
                node.Id,
                new RectF(center.X - CardWidth / 2f, center.Y - CardHeight / 2f, CardWidth, CardHeight),
                node.Id == _selectedNodeId);
        }

        DrawEdges(canvas, positions);
        DrawNodes(canvas);
        canvas.RestoreState();
    }

    private Dictionary<Guid, PointF> CalculatePositions(float width, float height)
    {
        var result = new Dictionary<Guid, PointF>();
        if (_nodes.Count == 0)
        {
            return result;
        }

        var selected = _selectedNodeId.HasValue
            ? _nodes.FirstOrDefault(x => x.Id == _selectedNodeId.Value)
            : _nodes.FirstOrDefault(x => string.Equals(x.Title, "من", StringComparison.OrdinalIgnoreCase) ||
                                         string.Equals(x.Title, "Me", StringComparison.OrdinalIgnoreCase));
        selected ??= _nodes.First();
        _selectedNodeId ??= selected.Id;

        var center = new PointF(width / 2f, height / 2f);
        result[selected.Id] = center;

        var neighborIds = _edges
            .Where(x => x.SourceNodeId == selected.Id || x.TargetNodeId == selected.Id)
            .Select(x => x.SourceNodeId == selected.Id ? x.TargetNodeId : x.SourceNodeId)
            .Distinct()
            .Take(18)
            .ToArray();
        var radiusX = Math.Max(250f, width * .34f);
        var radiusY = Math.Max(170f, height * .34f);
        for (var index = 0; index < neighborIds.Length; index++)
        {
            var angle = -Math.PI / 2d + 2d * Math.PI * index / Math.Max(1, neighborIds.Length);
            result[neighborIds[index]] = new PointF(
                center.X + radiusX * (float)Math.Cos(angle),
                center.Y + radiusY * (float)Math.Sin(angle));
        }

        if (neighborIds.Length == 0)
        {
            var fallback = _nodes.Where(x => x.Id != selected.Id).Take(12).ToArray();
            for (var index = 0; index < fallback.Length; index++)
            {
                var angle = -Math.PI / 2d + 2d * Math.PI * index / Math.Max(1, fallback.Length);
                result[fallback[index].Id] = new PointF(
                    center.X + radiusX * (float)Math.Cos(angle),
                    center.Y + radiusY * (float)Math.Sin(angle));
            }
        }

        return result;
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

            var selectedEdge = edge.SourceNodeId == _selectedNodeId || edge.TargetNodeId == _selectedNodeId;
            canvas.Alpha = selectedEdge ? .9f : .28f;
            canvas.StrokeColor = selectedEdge ? Color.FromArgb("#9B8CFF") : Color.FromArgb("#7B8298");
            canvas.StrokeSize = selectedEdge ? 2.4f : 1.2f;
            canvas.DrawLine(source.X, source.Y, target.X, target.Y);
            DrawArrow(canvas, source, target);
        }
        canvas.Alpha = 1f;
    }

    private static void DrawArrow(ICanvas canvas, PointF source, PointF target)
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
        var endX = target.X - ux * (CardWidth / 2f + 4f);
        var endY = target.Y - uy * (CardHeight / 2f + 4f);
        var left = new PointF(endX - ux * 10f - uy * 5f, endY - uy * 10f + ux * 5f);
        var right = new PointF(endX - ux * 10f + uy * 5f, endY - uy * 10f - ux * 5f);
        canvas.DrawLine(endX, endY, left.X, left.Y);
        canvas.DrawLine(endX, endY, right.X, right.Y);
    }

    private void DrawNodes(ICanvas canvas)
    {
        foreach (var node in _nodes)
        {
            if (!_visuals.TryGetValue(node.Id, out var visual))
            {
                continue;
            }

            canvas.Alpha = node.IsUserConfirmed ? 1f : .7f;
            canvas.FillColor = ColorFor(node.Kind);
            canvas.FillRoundedRectangle(visual.Bounds.X, visual.Bounds.Y, visual.Bounds.Width, visual.Bounds.Height, 14f);
            canvas.StrokeColor = visual.IsSelected ? Colors.White : Color.FromArgb("#D9DCE8");
            canvas.StrokeSize = visual.IsSelected ? 3f : 1f;
            canvas.DrawRoundedRectangle(visual.Bounds.X, visual.Bounds.Y, visual.Bounds.Width, visual.Bounds.Height, 14f);

            canvas.Alpha = 1f;
            canvas.FontColor = Colors.White;
            canvas.FontSize = 13f;
            canvas.DrawString(
                Truncate(node.Title, 24),
                visual.Bounds.X + 10f,
                visual.Bounds.Y + 10f,
                visual.Bounds.Width - 20f,
                22f,
                HorizontalAlignment.Left,
                VerticalAlignment.Center);
            canvas.FontSize = 10f;
            canvas.Alpha = .84f;
            canvas.DrawString(
                KindCaption(node.Kind),
                visual.Bounds.X + 10f,
                visual.Bounds.Bottom - 27f,
                visual.Bounds.Width - 20f,
                18f,
                HorizontalAlignment.Left,
                VerticalAlignment.Center);
        }
        canvas.Alpha = 1f;
    }

    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : $"{value[..(max - 1)]}…";

    private static string KindCaption(MemoryKind kind) => kind switch
    {
        MemoryKind.Person => "PERSON",
        MemoryKind.Organization => "ORGANIZATION",
        MemoryKind.Activity => "ACTIVITY",
        MemoryKind.Habit => "HABIT",
        MemoryKind.Game => "GAME",
        MemoryKind.Goal => "GOAL",
        MemoryKind.Task => "TASK",
        MemoryKind.Emotion => "EMOTION",
        MemoryKind.Routine => "ROUTINE",
        MemoryKind.Role => "ROLE",
        MemoryKind.LifeArea => "LIFE AREA",
        MemoryKind.Place => "PLACE",
        MemoryKind.Preference => "PREFERENCE",
        MemoryKind.Event => "EVENT",
        _ => "MEMORY"
    };

    private static Color ColorFor(MemoryKind kind) => kind switch
    {
        MemoryKind.LifeArea => Color.FromArgb("#2F6B8A"),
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

    private readonly record struct NodeVisual(Guid NodeId, RectF Bounds, bool IsSelected);
}
