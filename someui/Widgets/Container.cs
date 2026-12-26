using SkiaSharp;

namespace someui.Widget.Widgets;

public class Container(BaseWidget? parent, SKColor? color = null, bool counter = false) : SceneWidget(parent)
{
    private readonly SKPaint _rectPaint = new() { Color = color ?? SKColors.Gray};
    private readonly SKPaint? _counterPaint = counter ? new SKPaint { Color = color ?? SKColors.White, IsStroke = true, StrokeWidth = 1f} : null;

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        base.DrawContent(ctx, surface);
        var drawRect = DrawRect();
        ctx.DrawRoundRect(0, 0, drawRect.Width, drawRect.Height, 5f, 5f, _rectPaint);
        if (_counterPaint == null) return;
        ctx.DrawRoundRect(0, 0, drawRect.Width, drawRect.Height, 5f, 5f, _counterPaint);
    }

    public override void Dispose()
    {
        base.Dispose();
        _rectPaint.Dispose();
        _counterPaint?.Dispose();
    }
}