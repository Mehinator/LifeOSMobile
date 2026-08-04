using Microsoft.Maui.Graphics;

namespace LifeOS.Mobile.Pages;

public sealed class MiniGrowthTreeView : GraphicsView
{
    private readonly TreeDrawable _drawable = new();

    public static readonly BindableProperty ProgressProperty = BindableProperty.Create(
        nameof(Progress),
        typeof(double),
        typeof(MiniGrowthTreeView),
        .08d,
        propertyChanged: (bindable, _, value) =>
        {
            if (bindable is MiniGrowthTreeView view && value is double progress)
            {
                view._drawable.Progress = Math.Clamp(progress, .08d, 1d);
                view.Invalidate();
            }
        });

    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public MiniGrowthTreeView()
    {
        Drawable = _drawable;
        HeightRequest = 118;
        MinimumWidthRequest = 150;
    }

    public async Task CelebrateAsync()
    {
        _drawable.Celebration = 1;
        Invalidate();
        await this.ScaleTo(1.06, 180, Easing.CubicOut);
        await this.ScaleTo(1, 260, Easing.CubicInOut);
        for (var i = 10; i >= 0; i--)
        {
            _drawable.Celebration = i / 10f;
            Invalidate();
            await Task.Delay(35);
        }
    }

    private sealed class TreeDrawable : IDrawable
    {
        public double Progress { get; set; } = .08;
        public float Celebration { get; set; }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var width = dirtyRect.Width;
            var height = dirtyRect.Height;
            var centerX = width / 2f;
            var groundY = height - 12;
            var trunkTop = height * .42f;

            canvas.SaveState();
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeColor = Color.FromArgb("#8D6E63");
            canvas.StrokeSize = 8;
            canvas.DrawLine(centerX, groundY, centerX, trunkTop);

            canvas.StrokeSize = 4;
            canvas.DrawLine(centerX, height * .60f, centerX - width * .18f, height * .43f);
            canvas.DrawLine(centerX, height * .55f, centerX + width * .20f, height * .36f);
            canvas.DrawLine(centerX, height * .48f, centerX - width * .08f, height * .28f);

            var leafCount = Math.Clamp((int)Math.Ceiling(5 + Progress * 16), 5, 21);
            var canopyRadius = Math.Min(width, height) * .19f;
            for (var i = 0; i < leafCount; i++)
            {
                var angle = (float)(i * 2.399963229728653);
                var layer = (float)Math.Sqrt((i + 1d) / leafCount);
                var x = centerX + MathF.Cos(angle) * canopyRadius * 1.45f * layer;
                var y = height * .31f + MathF.Sin(angle) * canopyRadius * .78f * layer;
                var radius = 8f + (i % 3) * 2f;
                canvas.FillColor = (i % 3) switch
                {
                    0 => Color.FromArgb("#2E8B75"),
                    1 => Color.FromArgb("#55B89B"),
                    _ => Color.FromArgb("#8DD3B7")
                };
                canvas.FillCircle(x, y, radius);
            }

            canvas.StrokeColor = Color.FromArgb("#5B4636");
            canvas.StrokeSize = 2;
            canvas.DrawLine(width * .20f, groundY, width * .80f, groundY);

            if (Celebration > 0)
            {
                canvas.Alpha = Celebration;
                canvas.FillColor = Color.FromArgb("#B8FFF1");
                canvas.FillCircle(centerX + width * .26f, height * .16f, 7 + 5 * Celebration);
                canvas.StrokeColor = Color.FromArgb("#6CFFE2");
                canvas.StrokeSize = 3;
                canvas.DrawCircle(centerX, height * .35f, canopyRadius * (1.3f + Celebration * .35f));
            }

            canvas.RestoreState();
        }
    }
}
