using System;
using SkiaSharp;
using someui;
using someui.Animators;

namespace someui.Widget.Widgets;

public class Switch : SceneWidget
{
    private readonly Animator1D _innerAnim;
    private readonly ColorAnimator _colorAnimator;

    private float _renderInnerAt;

    public bool State
    {
        get;
        set
        {
            field = value;
            OnValue?.Invoke(value);

            float width = ActualWidth > 0 ? ActualWidth : RequiredWidth;
            float height = ActualHeight > 0 ? ActualHeight : RequiredHeight;
            float thumbSize = MathF.Max(4f, height - 4f);
            float maxOffset = MathF.Max(0f, width - thumbSize - 4f);

            _innerAnim.Start(_renderInnerAt, value ? maxOffset : 0f);
            _colorAnimator.Start(_bgPaint.Color, value ? _bgActive : _bg);
        }
    }

    private readonly SKPaint _bgPaint;
    private readonly SKPaint _fgPaint;
    private readonly SKPaint _borderPaint;

    private readonly SKColor _bg;
    private readonly SKColor _bgActive;

    public Action<bool>? OnValue;

    public Switch(
        SceneWidget parent,
        Action<bool>? onValue,
        SKColor? bg = null,
        SKColor? fg = null,
        SKColor? bgActive = null,
        bool startState = false) : base(parent)
    {
        Propagate = false;
        OnValue = onValue;
        _bg = bg ?? new SKColor(75, 75, 80);
        _bgActive = bgActive ?? new SKColor(46, 160, 67);

        _bgPaint = new SKPaint
        {
            Color = startState ? _bgActive : _bg,
            IsAntialias = true
        };
        _fgPaint = new SKPaint
        {
            Color = fg ?? SKColors.White,
            IsAntialias = true
        };
        _borderPaint = new SKPaint
        {
            Color = new SKColor(255, 255, 255, 35),
            StrokeWidth = 1f,
            Style = SKPaintStyle.Stroke,
            IsAntialias = true
        };

        SetSize(48, 24);

        var win = RealWindow ?? parent.RealWindow!;
        _innerAnim = new Animator1D(this, v =>
        {
            _renderInnerAt = v;
        }, epsilon: 0.1f, smoothTime: 0.08f);
        _colorAnimator = new ColorAnimator(this, v => { _bgPaint.Color = v; }, epsilon: 0.5f, smoothTime: 0.08f);

        float initThumb = MathF.Max(4f, RequiredHeight - 4f);
        float initMaxOffset = MathF.Max(0f, RequiredWidth - initThumb - 4f);
        _renderInnerAt = startState ? initMaxOffset : 0f;
        State = startState;

        OnResize += () =>
        {
            if (!State) return;
            _renderInnerAt = MathF.Max(0f, RequiredWidth - MathF.Max(4f, RequiredHeight - 4f) - 4f);
        };

        OnLeftButtonRelease += (_, _) => State = !State;
    }

    public override void Dispose()
    {
        base.Dispose();
        _bgPaint.Dispose();
        _fgPaint.Dispose();
        _borderPaint.Dispose();
    }

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        var drawRect = DrawRect();
        float w = drawRect.Width;
        float h = drawRect.Height;
        if (w <= 0f || h <= 0f)
            return;

        float trackRadius = h * 0.5f;
        float thumbSize = MathF.Max(4f, h - 4f);
        float thumbX = 2f + _renderInnerAt;
        float thumbY = (h - thumbSize) * 0.5f;
        float thumbRadius = thumbSize * 0.5f;

        // Трек
        ctx.DrawRoundRect(0, 0, w, h, trackRadius, trackRadius, _bgPaint);
        ctx.DrawRoundRect(0.5f, 0.5f, w - 1f, h - 1f, trackRadius, trackRadius, _borderPaint);

        // Ползунок
        ctx.DrawRoundRect(thumbX, thumbY, thumbSize, thumbSize, thumbRadius, thumbRadius, _fgPaint);
    }

    public override string? GetDebugString()
    {
        return base.GetDebugString() ?? "" + $"\nState: {State}";
    }
}