using SkiaSharp;
using someui.Animators;

namespace someui.Widgets.Final;

[Flags]
public enum ButtonStyle
{
    None = 0,
    OnHoverColorChange = 1 << 0,
    OnClickColorChange = 1 << 1,
    Scale =              1 << 2,
    Ripple =             1 << 3
}

public class Button : SceneWidget
{
    public event Action? Command;

    private SKColor _bgIdle;
    private SKColor _bgHover;
    private SKColor _bgPress;

    public ButtonStyle ButtonStyle
    {
        get;
        set 
        {
            field = value;

            if (field.HasFlag(ButtonStyle.Ripple) && field.HasFlag(ButtonStyle.OnClickColorChange))
                field &= ~ButtonStyle.OnClickColorChange;
            
            RealWindow.Invalidate();
        }
    } = ButtonStyle.OnHoverColorChange | ButtonStyle.OnClickColorChange;

    private SKPaint _bgPaint;
    private SKPaint _counterPaint;
    
    public Button(SceneWidget parent, Action? command = null) : base(parent)
    {
        Clickable = true;
        Hoverable = true;
        
        if (command is not null)
            Command += command;
        
        OnClick += e =>
        {
            if (e is { Button: MouseButton.Left, IsPress: false })
                Command?.Invoke();
        };

        _bgIdle = ResolvedStyle.Background;
        _bgHover = ResolvedStyle.Background.ColorMix(80, SKColors.White);
        _bgPress = ResolvedStyle.Background.ColorMix(80, SKColors.Black);
        
        _bgPaint = new SKPaint { Color = _bgIdle};

        _counterPaint = new SKPaint { Color = ResolvedStyle.Foreground, IsStroke = true, IsAntialias = true};

        OnHoverEnter += (_, _) => RealWindow.Invalidate();
        OnClick += (e) => RealWindow.Invalidate();
        OnHoverExit += (_, _) => RealWindow.Invalidate();

        OnStyleUpdate += s =>
        {
            _bgIdle = s.Background;
            _bgHover = s.Background.ColorMix(80, SKColors.White);
            _bgPress = s.Background.ColorMix(80, SKColors.Black);
            _counterPaint.Color = s.Foreground;
        };

        ContentInset += Thickness.All(_counterPaint.StrokeMiter);

        #region Scale

        OnHoverEnter += (_, _) => ResolveScale();
        OnHoverExit += (_, _) => ResolveScale();
        OnClick += e => ResolveScale();

        #endregion

        #region Ripple
        
        _window = RealWindow;

        OnWindowChange += nWnd =>
        {
            if (_isSubscribed)
            {
                _window.AnimationFrame -= OnFrame;
                _window = nWnd;
                _window.AnimationFrame += OnFrame;
            }
            else
            {
                _window = nWnd;
            }
        };

        OnClick += e =>
        {
            if (!ButtonStyle.HasFlag(ButtonStyle.Ripple)) return;
            if (e.Button != MouseButton.Left) return;

            if (e.IsPress)
            {
                float cx = e.Position.X - ActualX; // подставь свои локальные координаты
                float cy = e.Position.Y - ActualY;

                float dx = MathF.Max(cx, ActualWidth - cx);
                float dy = MathF.Max(cy, ActualHeight - cy);

                var ripple = new Ripple
                {
                    X = cx,
                    Y = cy,
                    MaxRadius = MathF.Sqrt(dx * dx + dy * dy)
                };

                _ripples.Add(ripple);
                _activeRipple = ripple;
                EnsureSubscribed();
            }
            else if (_activeRipple != null)
            {
                _activeRipple.FadingOut = true;
                _activeRipple = null;
            }
        };

        OnDispose += () =>
        {
            if (_isSubscribed)
                _window.AnimationFrame -= OnFrame;
            _ripplePaint.Dispose();
        };
        
        #endregion
    }
    
    #region Scale Behaviour
    
    private TweenAnimator<float>? _scaleAnimator;
    
    private void ResolveScale()
    {
        if (!ButtonStyle.HasFlag(ButtonStyle.Scale)) return;
        if (_scaleAnimator == null)
        {
            _scaleAnimator = new TweenAnimator<float>(this, v => VisualScale = v, float.Lerp, easing:Easings.CubicBezier(0.3f, 1.5f, 0.6f, 1f));
            _scaleAnimator.SetTarget(1f, 0);
        }
        _scaleAnimator.SetTarget(HeldNow ? 0.95f : HoveredNow ? 1.05f : 1f, 0.25f);
    }
    
    #endregion

    #region Ripple Behaviour
    
    protected sealed class Ripple
    {
        public float X;
        public float Y;
        public float MaxRadius;
        public float Elapsed;
        public float RadiusDuration = 0.3f;
        public float FadeElapsed;
        public float FadeDuration = 0.3f;
        public bool FadingOut;

        public float Radius
        {
            get
            {
                float t = Math.Clamp(Elapsed / RadiusDuration, 0f, 1f);
                return MaxRadius * Easings.EaseOutQuad(t);
            }
        }

        public float Alpha
        {
            get
            {
                if (!FadingOut) return 1f;
                float t = Math.Clamp(FadeElapsed / FadeDuration, 0f, 1f);
                return 1f - Easings.EaseOutQuad(t);
            }
        }

        public bool IsDead => FadingOut && FadeElapsed >= FadeDuration;
    }

    protected readonly List<Ripple> _ripples = [];
    private Ripple? _activeRipple; // та, которую сейчас держат нажатой
    protected readonly SKPaint _ripplePaint = new() { IsAntialias = true };
    private bool _isSubscribed;
    private Window _window;

    private void EnsureSubscribed()
    {
        if (_isSubscribed) return;
        _window.AnimationFrame += OnFrame;
        _isSubscribed = true;
    }

    private void OnFrame(float dt)
    {
        dt = Math.Clamp(dt, 0f, 0.05f);

        for (int i = _ripples.Count - 1; i >= 0; i--)
        {
            var r = _ripples[i];
            r.Elapsed += dt;
            if (r.FadingOut)
                r.FadeElapsed += dt;

            if (r.IsDead)
                _ripples.RemoveAt(i);
        }

        if (_ripples.Count == 0)
        {
            _window.AnimationFrame -= OnFrame;
            _isSubscribed = false;
        }

        _window.Invalidate();
    }

    #endregion

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        if (HeldNow && ButtonStyle.HasFlag(ButtonStyle.OnClickColorChange))
            _bgPaint.Color = _bgPress;
        else if (HoveredNow && ButtonStyle.HasFlag(ButtonStyle.OnHoverColorChange))
            _bgPaint.Color = _bgHover;
        else
            _bgPaint.Color = _bgIdle;

        var r = ResolvedStyle.CornerRadius;
        var cr = Rect;
        cr.Inflate(-0.5f, -0.5f);
        
        ctx.DrawRoundRect(Rect, r, r, _bgPaint);
        ctx.DrawRoundRect(cr, r, r, _counterPaint);
        
        if (_ripples.Count == 0) return;

        ctx.Save();
        
        ctx.ClipRoundRect(new SKRoundRect(Rect, ResolvedStyle.CornerRadius), antialias: true);

        foreach (var rp in _ripples)
        {
            byte alpha = (byte)(255 * 0.2f * rp.Alpha);
            _ripplePaint.Color = SKColors.White.WithAlpha(alpha);
            ctx.DrawCircle(rp.X, rp.Y, rp.Radius, _ripplePaint);
        }

        ctx.Restore();
    }
}