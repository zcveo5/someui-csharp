using System;
using System.Collections.Generic;
using SkiaSharp;

namespace someui;

public static class FontManager
{
    private static Dictionary<string, SKTypeface> _typefaceCache = new();

    public static List<string> FontLookup = new();

    public static void Find(string familyName, out SKTypeface? value)
    {
        value = null;
        if (FontLookup.Count > 0)
        {
            foreach (var dir in FontLookup)
            {
                var pth = Path.Join(dir, $"{familyName}.ttf");
                value = SKTypeface.FromFile(pth);
                //Console.WriteLine($"[FontLoad]: lookup {dir}, is loaded: {value != null}");
            }
        }
        
        if (value == null) return;
        _typefaceCache[familyName] = value;
    }

    public static SKTypeface GetFromFamilyName(string familyName)
    {
        Find(familyName, out var created);
        
        if (_typefaceCache.TryGetValue(familyName, out var value))
            return value;

        if (created == null) return SKTypeface.Default;
        _typefaceCache[familyName] = created;
        return created;
    }
    
}

public struct Paddings(float left, float top, float right, float bottom)
{
    public float Left = left;
    public float Top = top;
    public float Right = right;
    public float Bottom = bottom;
}

public struct BakedTextblob(SKTextBlob blob, SKRect bounds)
{
    public SKTextBlob Blob = blob;
    public SKRect Bounds = bounds;
}

public class Label : SceneWidget
{
    public string Text
    {
        get;
        set
        {
            field = value;
            UpdateText();
        }
    } = "";

    private List<BakedTextblob> _blobs = new();
    private readonly SKTypeface _typeface;
    private readonly SKFont _font;
    private readonly SKPaint _textPaint;
    protected readonly SKPaint BackgroundPaint;
    private bool _dirtyBlob = true;

    public float TextPadding = 4f;

    private float _textHeight = 0;
    private float _textWidth  = 0;
    private float _textOffsetX = 0;
    private float _textOffsetY = 0;
    
    public Label(BaseWidget parent, string text, string fontFamily = "Inter", int fontSize = 14, SKTypeface? typeface = null, 
        SKFont? font = null, SKColor? textColor = null, SKColor? backgroundColor = null) : base(parent)
    {
        ChildrenPlacementConfig.Propagate = false;
        Debug = true;        
        _textPaint = new SKPaint {Color = textColor ?? SKColors.White};
        BackgroundPaint = new SKPaint { Color = backgroundColor ?? SKColors.Gray };
        _typeface = typeface 
                    ?? FontManager.GetFromFamilyName(fontFamily);

        _font = font ?? new SKFont(_typeface, fontSize) { Edging = SKFontEdging.SubpixelAntialias, Hinting = SKFontHinting.Normal, Subpixel = true, LinearMetrics = true};

        Text = text;
        
        RebuildBlob();
    }

    private void UpdateText()
    {
        _dirtyBlob = true;
        RealWindow?.Invalidate();
    }
    
    public void SetTextColor(SKColor newColor)
    {
        _textPaint.Color = newColor;
        RealWindow?.Invalidate();
    }
    
    public void SetBackgroundColor(SKColor newColor)
    {
        BackgroundPaint.Color = newColor;
        RealWindow?.Invalidate();
    }

    public SKColor BgColor
    {
        get => BackgroundPaint.Color;
        set => BackgroundPaint.Color = value;
    }
    
    public SKColor TextColor
    {
        get => _textPaint.Color;
        set => _textPaint.Color = value;
    }

    private void RebuildBlob()
    {
        _dirtyBlob = false;
    
        foreach (var b in _blobs)
            b.Blob.Dispose();
        
        _blobs.Clear();
    
        _font.GetFontMetrics(out var metrics);
        // Стандартная высота строки: спуск вниз - подъём вверх + межстрочный отступ
        float lineHeight = metrics.Descent - metrics.Ascent + metrics.Leading;
        if (lineHeight <= 0f)
            lineHeight = _font.Size * 1.2f;
    
        string[] lines = Text.Split('\n');
        float maxLineWidth = 0f;
    
        foreach (var line in lines)
        {
            var blob = SKTextBlob.Create(line, _font);
            _font.MeasureText(line, out var bounds, _textPaint);
    
            if (blob != null)
            {
                _blobs.Add(new BakedTextblob(blob, bounds));
                maxLineWidth = Math.Max(maxLineWidth, bounds.Width);
            }
        }
    
        if (_blobs.Count == 0)
        {
            _textWidth = 0f;
            _textHeight = 0f;
            SetSize(TextPadding * 2f, lineHeight + TextPadding * 2f);
            return;
        }
    
        _textWidth = maxLineWidth;
        _textHeight = lineHeight * _blobs.Count;
    
        float formattedWidth = _textWidth + TextPadding * 2f;
        float formattedHeight = _textHeight + TextPadding * 2f;
    
        // Начало блока текста внутри виджета с учётом отступа
        _textOffsetX = TextPadding;
        // Первая базовая линия: отступ сверху + (-Ascent)
        _textOffsetY = TextPadding - metrics.Ascent;
    
        SetSize(formattedWidth, formattedHeight);
    }

    protected virtual void DrawSelfBackdrop(SKCanvas ctx)
    {
        var targetRect = new SKRect(0, 0, ActualWidth, ActualHeight);
        ctx.DrawRect(targetRect, BackgroundPaint);
    }

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        if (_dirtyBlob)
            RebuildBlob();

        DrawSelfBackdrop(ctx);

        if (_blobs.Count == 0)
            return;

        _font.GetFontMetrics(out var metrics);
        float lineHeight = metrics.Descent - metrics.Ascent + metrics.Leading;
        if (lineHeight <= 0f)
            lineHeight = _font.Size * 1.2f;

        for (int i = 0; i < _blobs.Count; i++)
        {
            var item = _blobs[i];
            // Центрируем строку по ширине внутри области с padding
            //float innerWidth = Math.Max(0f, ActualWidth - TextPadding * 2f);
            //float lineX = TextPadding + (innerWidth - item.Bounds.Width) * 0.5f - item.Bounds.Left;
            float baselineY = _textOffsetY + i * lineHeight;

            ctx.DrawText(item.Blob, TextPadding, baselineY, _textPaint);
        }
    }

    public override string? GetDebugString()
    {
        return (base.GetDebugString() ?? "") + $"Text: \"{Text}\"\nFont: {_font.Typeface.FamilyName}\nFSize: {_font.Size}\nBG: {BgColor}\nFG (Text): {TextColor}\n";
    }
}