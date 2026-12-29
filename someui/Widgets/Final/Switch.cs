using System.Numerics;
using SkiaSharp;
using someui.Animators;

namespace someui.Widgets.Final;

public class Switch : SceneWidget
{
    public event Action<bool>? OnValue;

    public bool Value
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            _bgPaint.Color = value
                ? ResolvedStyle.Accent
                : ResolvedStyle.Background.ColorMix(80, SKColors.Black);
            OnValue?.Invoke(value);
            RealWindow?.Invalidate();
        }
    }

    private readonly ColorAnimator _bgAnim;
    private readonly Animator1D _thumbPosAnim;
    private float _thumbPos;
    
    private readonly SKPaint _bgPaint;
    private readonly SKPaint _thumbPaint;

    public Switch(SceneWidget parent, Action<bool>? onValue = null) : base(parent)
    {
        Clickable = true;

        if (onValue != null)
            OnValue += onValue;

        _bgPaint = TrackObject(new SKPaint
        {
            Color = ResolvedStyle.Background.ColorMix(80, SKColors.Black),
            IsAntialias = true
        });
        
        _bgAnim = new ColorAnimator(this, v => _bgPaint.Color = v, smoothTime: 0.07f, epsilon:0.5f);
        
        _thumbPaint = TrackObject(new SKPaint
        {
            Color = ResolvedStyle.Foreground,
            IsAntialias = true
        });

        _thumbPosAnim = new Animator1D(this, v => _thumbPos = v, smoothTime: 0.07f, epsilon:0.1f);

        OnClick += e =>
        {
            if (e is not { IsPress: true, Button: MouseButton.Left }) return;
            Value = !Value;
            _thumbPosAnim.SetTarget(Value ? Rect.Width - ActualHeight : 0f);
            _bgAnim.SetTarget(Value ? ResolvedStyle.Accent : ResolvedStyle.Background.ColorMix(80, SKColors.Black));
        };

        CurSizeHint = () => new Vector2(20, 10); // Ratio 2:1
    }

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        var r = Rect.Height / 2f;
        var thumbSize = Rect.Height;
        var thumbX = _thumbPos;
        var thumb = new SKRect(thumbX, 0, thumbX + thumbSize, thumbSize);

        ctx.DrawRoundRect(Rect, r, r, _bgPaint);
        ctx.DrawRoundRect(thumb, r, r, _thumbPaint);
    }
}