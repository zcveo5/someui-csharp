using System.Numerics;
using SkiaSharp;
using Svg.Skia;

namespace someui.Widgets.ContentWidgets;

public class SvgWidget : SceneWidget
{
    private readonly SKSvg _svg;
    private SKPaint? _paint;
    private SKColor? _tint;
    private float _opacity = 1f;

    public SKColor? Tint
    {
        get => _tint;
        set
        {
            if (_tint == value) return;
            _tint = value;
            UpdatePaint();
            RealWindow?.Invalidate();
        }
    }

    public float Opacity
    {
        get => _opacity;
        set
        {
            float clamped = Math.Clamp(value, 0f, 1f);
            if (Math.Abs(_opacity - clamped) < 0.001f) return;
            _opacity = clamped;
            UpdatePaint();
            RealWindow?.Invalidate();
        }
    }

    public SvgWidget(SceneWidget parent, string? filePath = null, string? svg = null) : base(parent)
    {
        _svg = new SKSvg();
        if (!string.IsNullOrEmpty(filePath))
            Load(filePath);
        else if (!string.IsNullOrEmpty(svg))
            LoadSvg(svg);

        OnDispose += () =>
        {
            _paint?.Dispose();
            _svg.Dispose();
        };

        CurSizeHint = SvgSizeHint;
    }

    public void Load(string filePath)
    {
        _svg.Load(filePath);
        RealWindow?.Invalidate();
    }

    public void LoadSvg(string svg)
    {
        _svg.FromSvg(svg);
        RealWindow?.Invalidate();
    }

    /// <summary>
    /// Useful for auto-sizing the widget when Width/Height aren't explicitly set.
    /// </summary>
    public Vector2 SvgSizeHint()
    {
        if (_svg.Picture is null) return Vector2.Zero;
        var size = _svg.Picture.CullRect.Size;
        return new Vector2(size.Width, size.Height);
    }

    private void UpdatePaint()
    {
        _paint?.Dispose();
        _paint = null;

        if (_tint is null && _opacity >= 1f) return;

        _paint = new SKPaint();

        if (_tint is SKColor color)
        {
            // Apply opacity to the tint color directly
            byte alpha = (byte)(color.Alpha * _opacity);
            var tintedColor = color.WithAlpha(alpha);
            _paint.ColorFilter = SKColorFilter.CreateBlendMode(tintedColor, SKBlendMode.SrcIn);
        }
        else if (_opacity < 1f)
        {
            _paint.Color = SKColors.White.WithAlpha((byte)(255 * _opacity));
        }
    }

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        if (_svg.Picture == null) return;
        if (ActualWidth <= 0 || ActualHeight <= 0) return; // Guard against zero-sized layout passes

        var bounds = _svg.Picture.CullRect;
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        float scale = Math.Min(ActualWidth / bounds.Width, ActualHeight / bounds.Height);
        float offsetX = (ActualWidth - bounds.Width * scale) / 2f;
        float offsetY = (ActualHeight - bounds.Height * scale) / 2f;

        var matrix = SKMatrix.CreateScaleTranslation(scale, scale, offsetX, offsetY);

        ctx.DrawPicture(_svg.Picture, in matrix, _paint);
    }
}
