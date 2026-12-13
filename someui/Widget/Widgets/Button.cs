using System;
using SkiaSharp;

namespace someui;

public class Button : Label
{
    private readonly SKColor _backgroundIdleColor;
    private readonly SKColor _backgroundHoverColor;
    private readonly SKColor _backgroundHeldColor;

    private readonly SKColor _borderColor;
    private readonly SKPaint _borderPaint;

    public bool Flat;
    public event Action Command;

    public Action GetCommandAction() => Command;
    
    public Button(BaseWidget parent, string text, Action? command, string fontFamily = "Inter", int fontSize = 14,
        SKTypeface? typeface = null,
        SKFont? font = null, 
        SKColor? textColor = null, 
        SKColor? backgroundIdleColor = null, 
        SKColor? borderColor = null,
        SKColor? backgroundHoverColor = null, 
        SKColor? backgroundHeldColor = null, bool flat = false) : 
        base(parent, text, fontFamily, fontSize, typeface, font, textColor, backgroundIdleColor)
    {
        Flat = flat;
        _borderColor = borderColor ?? textColor ?? SKColors.White;
        _borderPaint = new SKPaint() { Color = _borderColor, Style = SKPaintStyle.Stroke, StrokeWidth = 1, IsAntialias = true, IsDither = true};
        
        _backgroundIdleColor = backgroundIdleColor ?? SKColors.Gray;
        _backgroundHoverColor = backgroundHoverColor ?? _backgroundIdleColor.ColorMix(80f, SKColors.White);
        _backgroundHeldColor = backgroundHeldColor ?? _backgroundIdleColor.ColorMix(80f, SKColors.Black);
        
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

    private void SetColors()
    {
        if (HeldNow)
            SetBackgroundColor(_backgroundHeldColor);
        else if (HoveredNow)
             SetBackgroundColor(_backgroundHoverColor);
        else
            SetBackgroundColor(_backgroundIdleColor);
    }

    protected override void DrawSelfBackdrop(SKCanvas ctx)
    {
        var targetRect = new SKRect(0, 0, (float)Math.Round(ActualWidth), (float)Math.Round(ActualHeight));
        targetRect.Top += _borderPaint.StrokeWidth;
        targetRect.Left += _borderPaint.StrokeWidth;
        targetRect.Right -= _borderPaint.StrokeWidth;
        targetRect.Bottom -= _borderPaint.StrokeWidth;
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