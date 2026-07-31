using Microsoft.Maui.Graphics;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

internal sealed class LifeWheelCanvas : ContentView
{
    private readonly LifeWheelDrawable _drawable = new();
    private readonly GraphicsView _graphics = new();

    public LifeWheelCanvas()
    {
        MinimumHeightRequest = 340;
        _graphics.Drawable = _drawable;
        Content = _graphics;
    }

    public void SetData(IReadOnlyList<LifeWheelDomainInput> domains)
    {
        _drawable.SetData(domains);
        _graphics.Invalidate();
    }
}

internal sealed class LifeWheelDrawable : IDrawable
{
    private IReadOnlyList<LifeWheelDomainInput> _domains = Array.Empty<LifeWheelDomainInput>();

    public void SetData(IReadOnlyList<LifeWheelDomainInput> domains) => _domains = domains.ToArray();

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();
        var center = new PointF(dirtyRect.Center.X, dirtyRect.Center.Y);
        var radius = Math.Max(40f, Math.Min(dirtyRect.Width, dirtyRect.Height) * .34f);
        var count = Math.Max(8, _domains.Count);

        canvas.StrokeColor = Color.FromArgb("#3B3F51");
        canvas.StrokeSize = 1;
        for (var ring = 1; ring <= 5; ring++)
        {
            DrawPolygon(canvas, center, radius * ring / 5f, count, null);
        }

        for (var index = 0; index < count; index++)
        {
            var point = Point(center, radius, index, count);
            canvas.DrawLine(center.X, center.Y, point.X, point.Y);
        }

        if (_domains.Count == count)
        {
            var target = _domains.Select(x => Math.Clamp(x.Target, 0, 10) / 10f).ToArray();
            var current = _domains.Select(x => Math.Clamp(x.Satisfaction, 0, 10) / 10f).ToArray();

            canvas.StrokeColor = Color.FromArgb("#9CA3AF");
            canvas.StrokeSize = 2;
            DrawPolygon(canvas, center, radius, count, target);

            canvas.FillColor = Color.FromRgba(109, 85, 238, 60);
            canvas.StrokeColor = Color.FromArgb("#6D55EE");
            canvas.StrokeSize = 3;
            DrawPolygon(canvas, center, radius, count, current, true);

            canvas.FontColor = Color.FromArgb("#D6D8E2");
            canvas.FontSize = 11;
            for (var index = 0; index < count; index++)
            {
                var point = Point(center, radius + 34, index, count);
                var label = _domains[index].Title;
                canvas.DrawString(label, point.X - 55, point.Y - 12, 110, 24,
                    HorizontalAlignment.Center, VerticalAlignment.Center);
            }
        }
        else
        {
            canvas.FontColor = Color.FromArgb("#9CA3AF");
            canvas.FontSize = 14;
            canvas.DrawString("Life Wheel", dirtyRect.X, dirtyRect.Y, dirtyRect.Width, dirtyRect.Height, HorizontalAlignment.Center, VerticalAlignment.Center);
        }

        canvas.RestoreState();
    }

    private static void DrawPolygon(
        ICanvas canvas,
        PointF center,
        float radius,
        int count,
        IReadOnlyList<float>? ratios,
        bool fill = false)
    {
        var path = new PathF();
        for (var index = 0; index < count; index++)
        {
            var effectiveRadius = radius * (ratios is null ? 1f : ratios[index]);
            var point = Point(center, effectiveRadius, index, count);
            if (index == 0)
            {
                path.MoveTo(point.X, point.Y);
            }
            else
            {
                path.LineTo(point.X, point.Y);
            }
        }
        path.Close();
        if (fill)
        {
            canvas.FillPath(path);
        }
        canvas.DrawPath(path);
    }

    private static PointF Point(PointF center, float radius, int index, int count)
    {
        var angle = -Math.PI / 2d + 2d * Math.PI * index / count;
        return new PointF(
            center.X + radius * (float)Math.Cos(angle),
            center.Y + radius * (float)Math.Sin(angle));
    }
}
