using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;
using Microsoft.Maui.Graphics;

namespace LifeOS.Mobile.Pages;

internal sealed class MemoryGraphCanvas : ContentView
{
    private readonly GraphicsView _graphicsView;
    private readonly MemoryGraphDrawable _drawable = new();
    private float _scale = 1f;
    private PointF _offset = new(0, 0);
    private PointF _panStart;

    public MemoryGraphCanvas()
    {
        _graphicsView = new GraphicsView
        {
            Drawable = _drawable,
            HeightRequest = 640,
            MinimumHeightRequest = 420
        };
        Content = _graphicsView;

        var pinch = new PinchGestureRecognizer();
        pinch.PinchUpdated += OnPinchUpdated;
        GestureRecognizers.Add(pinch);

        var pan = new PanGestureRecognizer();
        pan.PanUpdated += OnPanUpdated;
        GestureRecognizers.Add(pan);
    }

    public void SetData(IReadOnlyList<MemoryNode> nodes, IReadOnlyList<MemoryEdge> edges)
    {
        _drawable.SetData(nodes, edges);
        _graphicsView.Invalidate();
    }

    private void OnPinchUpdated(object? sender, PinchGestureUpdatedEventArgs e)
    {
        if (e.Status == GestureStatus.Running)
        {
            _scale = Math.Clamp(_scale * (float)e.Scale, .55f, 2.8f);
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
            _offset = new PointF(_panStart.X + (float)e.TotalX, _panStart.Y + (float)e.TotalY);
            ApplyTransform();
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
    private float _scale = 1f;
    private PointF _offset;

    public void SetData(IReadOnlyList<MemoryNode> nodes, IReadOnlyList<MemoryEdge> edges)
    {
        _nodes = nodes.Take(80).ToArray();
        var nodeIds = _nodes.Select(x => x.Id).ToHashSet();
        _edges = edges.Where(x => nodeIds.Contains(x.SourceNodeId) && nodeIds.Contains(x.TargetNodeId)).Take(160).ToArray();
    }

    public void SetTransform(float scale, PointF offset)
    {
        _scale = scale;
        _offset = offset;
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();
        canvas.Translate(_offset.X, _offset.Y);
        canvas.Scale(_scale, _scale);

        var width = dirtyRect.Width / _scale;
        var height = dirtyRect.Height / _scale;
        var center = new PointF(width / 2f, height / 2f);
        var positions = CalculatePositions(center, Math.Max(130f, Math.Min(width, height) * .34f));

        canvas.StrokeColor = Color.FromArgb("#6B7280");
        canvas.StrokeSize = 1.2f;
        foreach (var edge in _edges)
        {
            if (!positions.TryGetValue(edge.SourceNodeId, out var source) ||
                !positions.TryGetValue(edge.TargetNodeId, out var target))
            {
                continue;
            }
            canvas.Alpha = edge.IsUserConfirmed ? .55f : .25f;
            canvas.DrawLine(source.X, source.Y, target.X, target.Y);
        }

        foreach (var node in _nodes)
        {
            if (!positions.TryGetValue(node.Id, out var position))
            {
                continue;
            }

            var radius = 18f + node.Importance * 2.4f;
            canvas.Alpha = node.IsUserConfirmed ? 1f : .62f;
            canvas.FillColor = ColorFor(node.Kind);
            canvas.FillCircle(position.X, position.Y, radius);
            canvas.StrokeColor = node.FactStatus == FactStatus.Inference
                ? Color.FromArgb("#F59E0B")
                : Color.FromArgb("#FFFFFF");
            canvas.StrokeSize = node.FactStatus == FactStatus.Inference ? 3f : 1.5f;
            canvas.DrawCircle(position.X, position.Y, radius);

            canvas.Alpha = 1f;
            canvas.FontColor = Color.FromArgb("#202334");
            canvas.FontSize = 11f;
            var label = node.Title.Length <= 25 ? node.Title : $"{node.Title[..22]}...";
            canvas.DrawString(
                label,
                position.X - 60f,
                position.Y + radius + 5f,
                120f,
                34f,
                HorizontalAlignment.Center,
                VerticalAlignment.Top);
        }

        if (_nodes.Count == 0)
        {
            canvas.FontColor = Color.FromArgb("#6B7280");
            canvas.FontSize = 18f;
            canvas.DrawString(
                "No memories yet",
                0,
                center.Y - 20,
                width,
                40,
                HorizontalAlignment.Center,
                VerticalAlignment.Center);
        }

        canvas.RestoreState();
    }

    private Dictionary<Guid, PointF> CalculatePositions(PointF center, float radius)
    {
        var result = new Dictionary<Guid, PointF>();
        if (_nodes.Count == 0)
        {
            return result;
        }

        var groups = _nodes
            .GroupBy(x => x.Kind)
            .OrderBy(x => x.Key)
            .ToArray();
        var groupCount = Math.Max(1, groups.Length);
        for (var groupIndex = 0; groupIndex < groups.Length; groupIndex++)
        {
            var group = groups[groupIndex].ToArray();
            var groupAngle = (float)(Math.PI * 2 * groupIndex / groupCount - Math.PI / 2);
            var groupCenter = new PointF(
                center.X + MathF.Cos(groupAngle) * radius * .48f,
                center.Y + MathF.Sin(groupAngle) * radius * .48f);
            var localRadius = Math.Max(48f, 22f * group.Length);
            for (var i = 0; i < group.Length; i++)
            {
                var angle = (float)(Math.PI * 2 * i / Math.Max(1, group.Length));
                var distance = group.Length == 1 ? 0f : Math.Min(localRadius, radius * .45f);
                result[group[i].Id] = new PointF(
                    groupCenter.X + MathF.Cos(angle) * distance,
                    groupCenter.Y + MathF.Sin(angle) * distance);
            }
        }

        return result;
    }

    private static Color ColorFor(MemoryKind kind) => kind switch
    {
        MemoryKind.Preference => Color.FromArgb("#A78BFA"),
        MemoryKind.Constraint => Color.FromArgb("#F59E0B"),
        MemoryKind.Decision => Color.FromArgb("#14B8A6"),
        MemoryKind.Event => Color.FromArgb("#60A5FA"),
        MemoryKind.Person => Color.FromArgb("#F472B6"),
        MemoryKind.Place => Color.FromArgb("#34D399"),
        MemoryKind.Skill => Color.FromArgb("#818CF8"),
        MemoryKind.Topic => Color.FromArgb("#FB7185"),
        _ => Color.FromArgb("#C4B5FD")
    };
}
