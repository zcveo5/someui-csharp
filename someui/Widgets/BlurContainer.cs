using SkiaSharp;

namespace someui.Widgets;

public class BlurContainer : Container
{
    private readonly int _padding;
    private readonly SKPaint _blurPaint;

    public BlurContainer(SceneWidget parent, SKColor color, float sigma) : base(parent, color)
    {
        _padding = (int)(sigma * 3);
        _blurPaint = new SKPaint
        {
            ImageFilter = SKImageFilter.CreateBlur(sigma, sigma, SKShaderTileMode.Clamp)
        };

        OnDispose += () =>
        {
            _blurPaint.ImageFilter?.Dispose();
            _blurPaint.Dispose();
        };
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