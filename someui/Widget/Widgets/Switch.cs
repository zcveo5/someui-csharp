using System;
using SkiaSharp;
using someui;
using someui.Animators;

namespace someui;

public class Switch : SceneWidget
{
    private Animator1D _innerAnim;
    private float _renderInnerAt;

    public bool State
    {
        get;
        set
        {
            field = value;
            OnValue.Invoke(value);
            if (value)
                _innerAnim.Start(_renderInnerAt, ActualWidth * 0.4f);
            else
                _innerAnim.Start(_renderInnerAt, 0f);
        }
    }
    
    private SKPaint _bgPaint;
    private SKPaint _fgPaint;
    private SKPaint _counterPaint;

    public Action<bool> OnValue;
    
    public Switch(SceneWidget parent, Action<bool> onValue, SKColor? bg = null, SKColor? fg = null) : base(parent)
    {
        OnValue = onValue;
        _bgPaint = new SKPaint { Color = bg ?? SKColors.Gray };
        _fgPaint = new SKPaint { Color = bg ?? SKColors.White };
        _counterPaint = new SKPaint { Color = bg ?? SKColors.Black, StrokeWidth = 1f, Style = SKPaintStyle.Stroke, IsAntialias = true};
        
        _innerAnim = new Animator1D(RealWindow, (v) => { _renderInnerAt = v; }, epsilon:0.1f);
        MouseEvents.OnLeftButtonRelease += (x, y) => { State = !State; };

        RequiredWidth = 60;
        RequiredHeight = 20;
    }

    public override void Dispose()
    {
        base.Dispose();
        _bgPaint.Dispose();
        _fgPaint.Dispose();
        _counterPaint.Dispose();
    }

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        var drawRect = DrawRect();
        ctx.DrawRoundRect(0, 0, drawRect.Width, drawRect.Height, 5, 5, _bgPaint);
        ctx.DrawRoundRect(2 + _renderInnerAt, 2, drawRect.Width * 0.6f - 4, drawRect.Height - 4, 5, 5, _fgPaint);
        ctx.DrawRoundRect(2 + _renderInnerAt, 2, drawRect.Width * 0.6f - 4, drawRect.Height - 4, 5, 5, _counterPaint);
        ctx.DrawRoundRect(0, 0, drawRect.Width, drawRect.Height, 5, 5, _counterPaint);
    }
}