using SkiaSharp;

namespace someui.Widgets;

public class Container : SceneWidget
{
    public Container(BaseWidget? parent, SKColor? color = null, bool counter = false) : base(parent)
    {
        _rectPaint = new() { Color = color ?? SKColors.Gray };
        _counterPaint = counter
            ? new SKPaint { Color = color ?? SKColors.White, IsStroke = true, StrokeWidth = 1f }
            : null;
        if (counter)
            ContentInset = Thickness.All(_counterPaint?.StrokeMiter ?? 0);
        Propagate = true;

        OnDispose += () =>
        {
            _rectPaint.Dispose();
            _counterPaint?.Dispose();
        };

        OnStyleUpdate += s =>
        {
            _counterPaint?.Color = s.Foreground;
            _rectPaint.Color = s.Background;
        };
    }

    private readonly SKPaint _rectPaint;
    private readonly SKPaint? _counterPaint;

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        base.DrawContent(ctx, surface);
        var drawRect = DrawRect();
        ctx.DrawRoundRect(0, 0, drawRect.Width, drawRect.Height, 2f, 2f, _rectPaint);
        if (_counterPaint == null) return;
        ctx.DrawRoundRect(0, 0, drawRect.Width, drawRect.Height, 2f, 2f, _counterPaint);
    }
    
}