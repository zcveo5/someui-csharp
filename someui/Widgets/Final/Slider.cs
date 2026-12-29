using SkiaSharp;

namespace someui.Widgets.Final;

public class Slider : SceneWidget
{
    public event Action<float>? OnValue;

    public float From
    {
        get;
        set
        {
            field = value;
            _value = Math.Clamp(_value, MathF.Min(From, To), MathF.Max(From, To));
            RealWindow?.Invalidate();
        }
    }

    public float To
    {
        get;
        set
        {
            field = value;
            _value = Math.Clamp(_value, MathF.Min(From, To), MathF.Max(From, To));
            RealWindow?.Invalidate();
        }
    }

    private float _value;
    public float Value
    {
        get => _value;
        set
        {
            var min = MathF.Min(From, To);
            var max = MathF.Max(From, To);
            var clamped = Math.Clamp(value, min, max);
            if (MathF.Abs(_value - clamped) < 0.0001f) return;

            _value = clamped;
            OnValue?.Invoke(_value);
            RealWindow?.Invalidate();
        }
    }

    private readonly SKPaint _trackPaint;
    private readonly SKPaint _fillPaint;
    private readonly SKPaint _thumbPaint;

    private bool _dragging;

    public Slider(SceneWidget parent, float from = 0f, float to = 1f, float value = 0f, Action<float>? onValue = null)
        : base(parent)
    {
        From = from;
        To = to;
        _value = Math.Clamp(value, MathF.Min(from, to), MathF.Max(from, to));

        Clickable = true;

        if (onValue != null)
            OnValue += onValue;

        _trackPaint = TrackObject(new SKPaint
        {
            Color = ResolvedStyle.Background.ColorMix(80, SKColors.Black),
            IsAntialias = true
        });
        _fillPaint = TrackObject(new SKPaint
        {
            Color = ResolvedStyle.Accent,
            IsAntialias = true
        });
        _thumbPaint = TrackObject(new SKPaint
        {
            Color = ResolvedStyle.Foreground,
            IsAntialias = true
        });

        OnClick += e =>
        {
            if (e.Button != MouseButton.Left) return;

            if (e.IsPress)
            {
                _dragging = true;
                UpdateValueFromScreenX(e.Position.X);
            }
            else
            {
                _dragging = false;
            }
        };

        void HandleMove(System.Numerics.Vector2 pos)
        {
            if (!_dragging || !Alive || !Enabled) return;
            UpdateValueFromScreenX(pos.X);
        }

        RealWindow.OnMouseMove += HandleMove;
        OnDispose += () => RealWindow.OnMouseMove -= HandleMove;
    }

    private float NormalizedValue
    {
        get
        {
            var range = To - From;
            if (MathF.Abs(range) < 0.0001f) return 0f;
            return Math.Clamp((_value - From) / range, 0f, 1f);
        }
    }

    private void UpdateValueFromScreenX(float screenX)
    {
        var (lx, _) = CordToLocal(screenX, 0f);
        var thumbRadius = Rect.Height / 2f;
        var usableWidth = MathF.Max(1f, Rect.Width - thumbRadius * 2f);

        var t = Math.Clamp((lx - thumbRadius) / usableWidth, 0f, 1f);
        Value = From + (To - From) * t;
    }

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        var thumbRadius = Rect.Height / 2f;
        var trackHeight = MathF.Max(4f, Rect.Height * 0.25f);
        var trackY = (Rect.Height - trackHeight) / 2f;
        var trackRadius = trackHeight / 2f;

        var usableWidth = MathF.Max(0f, Rect.Width - thumbRadius * 2f);
        var thumbCenterX = thumbRadius + usableWidth * NormalizedValue;

        // Фон трека
        var trackRect = new SKRect(0, trackY, Rect.Width, trackY + trackHeight);
        ctx.DrawRoundRect(trackRect, trackRadius, trackRadius, _trackPaint);

        // Заполненная часть
        var fillRect = new SKRect(0, trackY, thumbCenterX, trackY + trackHeight);
        ctx.DrawRoundRect(fillRect, trackRadius, trackRadius, _fillPaint);

        // Ползунок
        ctx.DrawCircle(thumbCenterX, thumbRadius, thumbRadius, _thumbPaint);
    }
}