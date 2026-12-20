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

        var sx = RealWindow?.ScalingX ?? 1f;
        var sy = RealWindow?.ScalingY ?? 1f;

        var iRect = SKRectI.Create(
            (int)((drawRect.Left - _padding) * sx),
            (int)((drawRect.Top - _padding) * sy),
            (int)((drawRect.Width + _padding * 2) * sx),
            (int)((drawRect.Height + _padding * 2) * sy)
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
