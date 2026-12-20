using System;
using SkiaSharp;

namespace someui.Widget.Widgets;

public class Button : Label
{
    public SKColor BackgroundIdleColor
    {
        get;
        set
        {
            field = value;
            SetColors();
            RealWindow?.Invalidate();
        }
    }

    public SKColor BackgroundHoverColor
    {
        get;
        set
        {
            field = value;
            SetColors();
            RealWindow?.Invalidate();
        }
    }
    
    public SKColor BackgroundHeldColor
    {
        get;
        set
        {
            field = value;
            SetColors();
            RealWindow?.Invalidate();
        }
    }

    public SKColor BorderColor 
    {
        get;
        set
        {
            field = value;
            RealWindow?.Invalidate();
        }
    }
    
    private readonly SKPaint _borderPaint;

    public bool Flat;
    public event Action Command;

    public Action GetCommandAction() => Command;
    
    public Button(BaseWidget parent, string text, Action? command, string? fontFamily = null, float? fontSize = null,
        SKTypeface? typeface = null,
        SKFont? font = null, 
        SKColor? textColor = null, 
        SKColor? backgroundIdleColor = null, 
        SKColor? borderColor = null,
        SKColor? backgroundHoverColor = null, 
        SKColor? backgroundHeldColor = null, bool flat = false) : 
        base(parent, text, fontFamily, fontSize, typeface, font, textColor, backgroundIdleColor, vertAlign: TextVAlign.Center, horiAlign: TextHAlign.Center)
    {
        Flat = flat;
        BorderColor = borderColor ?? textColor ?? SKColors.White;
        _borderPaint = new SKPaint() { Color = BorderColor, Style = SKPaintStyle.Stroke, StrokeWidth = 1, IsAntialias = true, IsDither = true};
        
        BackgroundIdleColor = backgroundIdleColor ?? SKColors.Gray;
        BackgroundHoverColor = backgroundHoverColor ?? BackgroundIdleColor.ColorMix(80f, SKColors.White);
        BackgroundHeldColor = backgroundHeldColor ?? BackgroundIdleColor.ColorMix(80f, SKColors.Black);
        
        MouseEvents.OnLeftButtonRelease += (_, _) => {SetColors();};
        MouseEvents.OnLeftButtonPress += (_, _) => {SetColors();};

        MouseEvents.OnHoverEnter += (_, _) => { SetColors(); };
        MouseEvents.OnHoverExit += (_, _) => {SetColors();};
        
        SetColors();

        OnDispose += () =>
        {
            _borderPaint.Dispose();
        };
        Command += command;
        MouseEvents.OnLeftButtonRelease += (_, _) => Command?.Invoke();
    }

    public void ConfigColors(SKColor? backgroundIdleColor = null,
        SKColor? backgroundHoverColor = null, 
        SKColor? backgroundHeldColor = null)
    {
        BackgroundIdleColor = backgroundIdleColor ?? SKColors.Gray;
        BackgroundHoverColor = backgroundHoverColor ?? BackgroundIdleColor.ColorMix(80f, SKColors.White);
        BackgroundHeldColor = backgroundHeldColor ?? BackgroundIdleColor.ColorMix(80f, SKColors.Black);
    }

    private void SetColors()
    {
        if (HeldNow)
            SetBackgroundColor(BackgroundHeldColor);
        else if (HoveredNow)
             SetBackgroundColor(BackgroundHoverColor);
        else
            SetBackgroundColor(BackgroundIdleColor);
    }

    protected override void DrawSelfBackdrop(SKCanvas ctx)
    {
        var targetRect = new SKRect(0, 0, (float)Math.Round(ActualWidth), (float)Math.Round(ActualHeight));
        targetRect.Inflate(-_borderPaint.StrokeWidth / 2, -_borderPaint.StrokeWidth / 2);
        if (!Flat)
        {
            ctx.DrawRoundRect(targetRect, 5f, 5f, BackgroundPaint);
            ctx.DrawRoundRect(targetRect, 5f, 5f, _borderPaint);
            return;
        }
        
        ctx.DrawRect(targetRect, BackgroundPaint);
        ctx.DrawRect(targetRect, _borderPaint);
        
    }
}