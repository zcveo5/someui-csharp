using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using SkiaSharp;

namespace someui.Widget.Widgets;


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


public enum TextVAlign : int
{
    Left = 0,
    Center = 1,
    Right = 2
}

public enum TextHAlign : int
{
    Top = 0,
    Center = 1,
    Bottom = 2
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
    private SKFont _font;
    private readonly SKPaint _textPaint;
    protected readonly SKPaint BackgroundPaint;
    private bool _dirtyBlob = true;

    public float TextPadding = 4f;

    private float _textHeight;
    private float _textWidth;
    private float _rawTextOffsetY;

    private float _textOffsetX;
    private float _textOffsetY;

    public static bool OverrideToSimple = false;

    public TextVAlign VertAlign
    {
        get;
        set
        {
            field = value;
            RebuildAlign();
        }
    }

    public TextHAlign HoriAlign
    {
        get;
        set
        {
            field = value;
            RebuildAlign();
        }
    }

    private static Action? _updateFields;

    public static float DefaultFontSize = 14;

    public float? FontSize
    {
        get;
        set
        {
            field = value;
            _font?.Size = RealFontSize;
        }
    }

    private float RealFontSize => FontSize ?? DefaultFontSize;

    private SKTypeface _typeface;

    public static List<string> DefaultFontChain = ["Default", "Segoe UI", "Arial", "Inter"];
    public List<string> FontChain;
    
    public float LineHeight()
    {
        if (_blobs.Count == 0) return RealFontSize * 1.5f;
        _font.GetFontMetrics(out var metrics);
        return MathF.Round( metrics.Descent - metrics.Ascent + metrics.Leading);
    }
    
    public Label(BaseWidget parent, string text, string? fontFamily = null, float? fontSize = null, SKTypeface? typeface = null, 
        SKFont? font = null, SKColor? textColor = null, SKColor? backgroundColor = null, 
        TextVAlign vertAlign = TextVAlign.Left, TextHAlign horiAlign = TextHAlign.Top) : base(parent)
    {
        FontChain = new List<string>(DefaultFontChain);
        if (fontFamily is not null)
            FontChain.Add(fontFamily);

        FontSize = fontSize;
        VertAlign = vertAlign;
        HoriAlign = horiAlign;
        
        Propagate = false;
        Clickable = false;
        Hoverable = false;
        
        _textPaint = new SKPaint {Color = textColor ?? SKColors.White};
        BackgroundPaint = new SKPaint { Color = backgroundColor ?? SKColors.Gray };
        FontChain.Reverse();
        _typeface = typeface ?? FontManager.GetFromFamilyNameFromChain(FontChain);
        _font = new SKFont(_typeface, RealFontSize)
        {
            Edging = SKFontEdging.Antialias,
            Subpixel = true,
            Hinting = SKFontHinting.Slight,
            LinearMetrics = true
        };

        Text = text;
        
        RebuildBlob();

        CurrentSizeHint = LabelSizeHint;

        OnDispose += () =>
        {
            if (_font != WidgetStatic.DebugFont)
                _font.Dispose();
            _textPaint.Dispose();
            BackgroundPaint.Dispose();
            foreach (var blob in _blobs)
                blob.Blob.Dispose();
        };

        OnActualSet += RebuildAlign;
    }

    public Vector2 LabelSizeHint() => new(_textWidth + TextPadding * 2f, _textHeight + TextPadding * 2f);

    private void UpdateText()
    {
        _dirtyBlob = true;
        RebuildBlob();
        RealWindow?.Invalidate();
        InvalidateScene();
    }
    
    public void SetTextColor(SKColor newColor)
    {
        _textPaint.Color = newColor;
        RealWindow?.Invalidate();
    }
    
    public void SetBackgroundColor(SKColor newColor)
    {
        if (!Alive || newColor == BgColor) return;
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
        set
        {
            _textPaint.Color = value;
            RealWindow?.Invalidate();
        }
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
            return;
        }
    
        _textWidth = maxLineWidth;
        _textHeight = lineHeight * _blobs.Count;
        
        _rawTextOffsetY = -metrics.Ascent;
    }

    private void RebuildAlign()
    {
        _textOffsetX = VertAlign switch
        {
            TextVAlign.Left => TextPadding,
            TextVAlign.Center => ActualWidth / 2 - _textWidth / 2,
            TextVAlign.Right => ActualWidth - _textWidth,
            _ => _textOffsetX
        };
        
        _textOffsetY = HoriAlign switch
        {
            TextHAlign.Top => TextPadding,
            TextHAlign.Center => ActualHeight / 2 - _textHeight / 2,
            TextHAlign.Bottom => ActualHeight - _textHeight,
            _ => _textOffsetY
        };
    }

    protected virtual void DrawSelfBackdrop(SKCanvas ctx)
    {
        var targetRect = new SKRect(0, 0, ActualWidth, ActualHeight);
        ctx.DrawRect(targetRect, BackgroundPaint);
    }

    public static bool DeepDebug = false;
    private string blobsPosition = "";

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        if (_dirtyBlob)
            RebuildBlob();
        if (DeepDebug)
            blobsPosition = $"\nBLOB DEBUG : ";

        DrawSelfBackdrop(ctx);

        if (_blobs.Count == 0)
            return;

        _font.GetFontMetrics(out var metrics);
        float lineHeight = metrics.Descent - metrics.Ascent + metrics.Leading;
        if (lineHeight <= 0f)
            lineHeight = _font.Size * 1.2f;

        if (!OverrideToSimple)
        {
            for (int i = 0; i < _blobs.Count; i++)
            {
                var item = _blobs[i];
                // Центрируем строку по ширине внутри области с padding
                //float innerWidth = Math.Max(0f, ActualWidth - TextPadding * 2f);
                //float lineX = TextPadding + (innerWidth - item.Bounds.Width) * 0.5f - item.Bounds.Left;
                float baselineY = _rawTextOffsetY + i * lineHeight;

                var x = MathF.Round(_textOffsetX);
                var y = MathF.Round(baselineY + _textOffsetY);

                ctx.DrawText(item.Blob, x, y, _textPaint);

                if (DeepDebug)
                    blobsPosition += $"\n{i}: {x}x{y}";
            }
        }
        else
        {
            var c = 0;
            foreach (var line in Text.Split("\n"))
            {
                float baselineY = _rawTextOffsetY + c * lineHeight;

                var x = MathF.Round(_textOffsetX);
                var y = MathF.Round(baselineY + _textOffsetY);
                
                ctx.DrawText(line, x, y, WidgetStatic.DebugFont, _textPaint);
                c++;
            }
        }
    }

    public override string? GetDebugString()
    {
        if (!Alive) return "Destroyed";
        return (base.GetDebugString() ?? "") + $"Font: {_font.Typeface.FamilyName}\nFSize: {_font.Size}\nBG: {BgColor}\nFG (Text): {TextColor}" + (DeepDebug ? blobsPosition : "");
    }
}