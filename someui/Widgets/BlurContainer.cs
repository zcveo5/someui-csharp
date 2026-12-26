using SkiaSharp;

namespace someui.Widget.Widgets;

public class BlurContainer(SceneWidget parent, SKColor color, float sigma) : Container(parent, color)
{
    private readonly int _padding = (int)(sigma * 3);
    private readonly SKPaint _blurPaint = new()
    {
        ImageFilter = SKImageFilter.CreateBlur(sigma, sigma, SKShaderTileMode.Clamp)
    };

    public override void Dispose()
    {
        base.Dispose();
        _blurPaint.ImageFilter.Dispose();
        _blurPaint.Dispose();
    }

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        var drawRect = DrawRect();
        ctx.Save();

        var s = RealWindow?.Backend.ScaleFactor ?? 1f;

        var iRect = SKRectI.Create(
            (int)((drawRect.Left - _padding) * s),
            (int)((drawRect.Top - _padding) * s),
            (int)((drawRect.Width + _padding * 2) * s),
            (int)((drawRect.Height + _padding * 2) * s)
        );

        using var subsetImage = surface.Snapshot(iRect);

        if (subsetImage != null)
        {
            var dstRect = new SKRect(-_padding, -_padding, ActualWidth + _padding, ActualHeight + _padding);
            ctx.DrawImage(subsetImage, dstRect, new SKSamplingOptions(SKFilterMode.Linear), _blurPaint);
        }

        ctx.Restore();
        
        base.DrawContent(ctx, surface);
    }
}
