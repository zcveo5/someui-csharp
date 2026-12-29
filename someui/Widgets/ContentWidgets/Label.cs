using System.Numerics;
using System.Runtime.InteropServices;
using SkiaSharp;
using someui.Widget.Widgets;

namespace someui.Widgets.ContentWidgets;

[Flags]
public enum TextAlign : byte
{
    None   = 0,

    // Горизонталь (биты 0..2)
    Left   = 1 << 0,
    Center = 1 << 1,
    Right  = 1 << 2,

    // Вертикаль (биты 3..5)
    Top    = 1 << 3,
    Middle = 1 << 4,
    Bottom = 1 << 5,

    // Удобные шорткаты для частых кейсов
    TopLeft      = Top | Left,
    TopCenter    = Top | Center,
    TopRight     = Top | Right,
    MiddleLeft   = Middle | Left,
    MiddleCenter = Middle | Center,
    MiddleRight  = Middle | Right,
    BottomLeft   = Bottom | Left,
    BottomCenter = Bottom | Center,
    BottomRight  = Bottom | Right,
}

[Flags]
public enum Style
{
    None = 0,
    Underline = 1,
    Strikethrough = 2
}

public readonly struct SimpleTextPart(string Text, TextAlign Align = TextAlign.TopLeft, SKColor? Color = null, Style Style = Style.None)
{
    public readonly string Text = Text;
    public readonly TextAlign Align = Align;
    public readonly SKColor? Color = Color;
    public readonly Style Style = Style;

    public static implicit operator SimpleTextPart(string s) => new (s);
}

internal readonly record struct SimpleBakedBlob(SKTextBlob Blob, SKRect Bounds, TextAlign Align, SKColor? Color = null, Style Style = Style.None);

public sealed class SimpleLabel : SceneWidget
{
    private readonly List<SimpleBakedBlob> _bakedBlobs = [];
    private readonly SKPaint _textPaint = new() { IsAntialias = true };
    private SKFont _font;
    private SKFontMetrics _metrics;
    private float _lineHeight;
    private Vector2 _totalBounds;

    public List<SimpleTextPart> TextParts
    {
        get;
        set
        {
            field = value;
            UpdateBlobs();
        }
    }

    public void AddPart(SimpleTextPart part)
    {
        TextParts.Add(part);
        UpdateBlobs();
    }
    
    public void AddParts(SimpleTextPart[] part)
    {
        TextParts.AddRange(part);
        UpdateBlobs();
    }

    public Vector2 TextPadding
    {
        get;
        set
        {
            field = value;
            InvalidateScene();
        }
    } = Vector2.Zero;

    public static SimpleLabel MakeString(SceneWidget parent, string text)
    {
        return new SimpleLabel(parent, [new SimpleTextPart(text)]);
    }

    public SimpleLabel(SceneWidget parent, SimpleTextPart[] textParts) : base(parent)
    {
        Clickable = false;
        Hoverable = false;
        Propagate = false;
        CurSizeHint = () => _totalBounds + TextPadding * 2;

        _font = CreateFont(ResolvedStyle.FontChain, ResolvedStyle.FontSize);
        UpdateMetrics();

        OnStyleUpdate += s =>
        {
            var oldFont = _font;
            _font = CreateFont(s.FontChain, s.FontSize);
            oldFont.Dispose();
            UpdateMetrics();
            UpdateBlobs();
            InvalidateScene();
        };

        TextParts = [.. textParts];

        OnDispose += () =>
        {
            foreach (var t in _bakedBlobs)
                t.Blob.Dispose();
            _bakedBlobs.Clear();
            _font.Dispose();
            _textPaint.Dispose();
        };
    }

    private static SKFont CreateFont(string[] fontChain, float fontSize)
    {
        var tf = FontManager.GetFromFamilyNameFromChain(fontChain);
        var font = tf.ToFont(fontSize);
        font.Hinting = SKFontHinting.Full;
        font.Edging = SKFontEdging.Antialias;
        return font;
    }

    private void UpdateMetrics()
    {
        _font.GetFontMetrics(out _metrics);
        _lineHeight = _metrics.Descent - _metrics.Ascent;
    }

    private void AddBlobsFromPart(SimpleTextPart part, List<SimpleBakedBlob> blobs)
    {
        var span = part.Text.AsSpan();
        foreach (var line in span.Split('\n'))
        {
            var lineSpan = span[line];
            var blob = SKTextBlob.Create(lineSpan, _font);
            if (blob == null)
            {
                // Пустая строка всё равно должна занимать высоту
                _totalBounds.Y += _lineHeight;
                continue;
            }

            _font.MeasureText(lineSpan, out var bounds);

            if (bounds.Width > _totalBounds.X)
                _totalBounds.X = bounds.Width;
            _totalBounds.Y += _lineHeight;

            blobs.Add(new SimpleBakedBlob(blob, bounds, part.Align, part.Color, part.Style));
        }
    }

    public void UpdateBlobs()
    {
        foreach (var t in _bakedBlobs)
            t.Blob.Dispose();
        _bakedBlobs.Clear();
        _totalBounds = Vector2.Zero;

        foreach (var p in TextParts)
            AddBlobsFromPart(p, _bakedBlobs);
    }

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        var curY = TextPadding.Y - _metrics.Ascent;

        foreach (ref readonly var b in CollectionsMarshal.AsSpan(_bakedBlobs))
        {
            float blockOffsetX = b.Align switch
            {
                _ when (b.Align & TextAlign.Center) != 0 => (_totalBounds.X - b.Bounds.Width) * 0.5f,
                _ when (b.Align & TextAlign.Right) != 0  => _totalBounds.X - b.Bounds.Width,
                _ => 0f
            } + TextPadding.X;

            float x = MathF.Round(blockOffsetX);
            float y = MathF.Round(curY);

            _textPaint.Color = b.Color ?? ResolvedStyle.Foreground;
            ctx.DrawText(b.Blob, x, y, _textPaint);

            if (b.Style.HasFlag(ContentWidgets.Style.Underline))
                ctx.DrawLine(x, y + 1f, x + b.Bounds.Width, y + 1f, _textPaint);

            if (b.Style.HasFlag(ContentWidgets.Style.Strikethrough))
            {
                float strikeY = y + _metrics.Ascent * 0.35f;
                ctx.DrawLine(x, strikeY, x + b.Bounds.Width, strikeY, _textPaint);
            }

            curY += _lineHeight;
        }
    }
}