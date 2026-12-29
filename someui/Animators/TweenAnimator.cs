using someui.Widgets;

namespace someui.Animators;

public static class Easings
{
    public static float Linear(float t) => t;
    public static float EaseInCubic(float t) => t * t * t;
    public static float EaseOutCubic(float t) => 1f - MathF.Pow(1f - t, 3f);
    public static float EaseInOutCubic(float t) =>
        t < 0.5f ? 4f * t * t * t : 1f - MathF.Pow(-2f * t + 2f, 3f) * 0.5f;
    public static float EaseOutQuad(float t) => 1f - (1f - t) * (1f - t);
    public static float EaseInOutQuad(float t) =>
        t < 0.5f ? 2f * t * t : 1f - MathF.Pow(-2f * t + 2f, 2f) * 0.5f;
    
    public static Func<float, float> CubicBezier(float x1, float y1, float x2, float y2)
    {
        return t =>
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;

            // Ищем параметр u по x(u) = t (метод Ньютона + страховка бисекцией)
            float u = t;
            for (int i = 0; i < 6; i++)
            {
                float x = SampleCurve(u, x1, x2) - t;
                float dx = SampleCurveDerivative(u, x1, x2);
                if (MathF.Abs(x) < 1e-5f) break;
                if (MathF.Abs(dx) < 1e-5f) break;
                u = Math.Clamp(u - x / dx, 0f, 1f);
            }

            return SampleCurve(u, y1, y2);
        };
    }

    private static float SampleCurve(float u, float p1, float p2)
    {
        // ((1 - 3*p2 + 3*p1)*u + (3*p2 - 6*p1))*u + 3*p1)*u
        float c = 3f * p1;
        float b = 3f * (p2 - p1) - c;
        float a = 1f - c - b;
        return ((a * u + b) * u + c) * u;
    }

    private static float SampleCurveDerivative(float u, float p1, float p2)
    {
        float c = 3f * p1;
        float b = 3f * (p2 - p1) - c;
        float a = 1f - c - b;
        return (3f * a * u + 2f * b) * u + c;
    }
}

public sealed class TweenAnimator<T> where T : struct
{
    private Window _window;
    private readonly Action<T> _valueCallback;
    private readonly Func<T, T, float, T> _lerp;
    private readonly Func<float, float> _easing;

    private T _start;
    private float _elapsed;
    private float _duration;
    private bool _isSubscribed;

    public bool IsRunning { get; private set; }
    public T Current { get; private set; }
    public T Target { get; private set; }

    public TweenAnimator(
        BaseWidget wdg,
        Action<T> valueCallback,
        Func<T, T, float, T> lerp,
        float duration = 0.25f,
        Func<float, float>? easing = null)
    {
        var wnd = wdg.RealWindow!;
        wdg.OnWindowChange += nWnd =>
        {
            if (IsRunning)
            {
                Unsubscribe();
                _window = nWnd;
                EnsureSubscribed();
            }
            else
            {
                _window = nWnd;
            }
        };
        _window = wnd ?? throw new ArgumentNullException(nameof(wnd));
        _valueCallback = valueCallback ?? throw new ArgumentNullException(nameof(valueCallback));
        _lerp = lerp ?? throw new ArgumentNullException(nameof(lerp));
        _duration = MathF.Max(0.0001f, duration);
        _easing = easing ?? Easings.EaseOutCubic;
    }

    public void Start(T from, T to, float? duration = null)
    {
        _start = from;
        Current = from;
        Target = to;
        _elapsed = 0f;
        if (duration.HasValue)
            _duration = MathF.Max(0.0001f, duration.Value);

        IsRunning = true;
        EnsureSubscribed();
        _window.Invalidate();
    }

    public void SetTarget(T to, float? duration = null)
    {
        if (duration == 0)
        {
            Current = to;
            return;
        }
        Start(Current, to, duration);
    }

    public void Stop(bool snapToTarget = false)
    {
        IsRunning = false;
        Unsubscribe();
        if (snapToTarget)
        {
            Current = Target;
            _valueCallback(Current);
            _window.Invalidate();
        }
    }

    private void OnAnimationFrame(float dt)
    {
        if (!IsRunning) return;

        dt = Math.Clamp(dt, 0f, 0.05f);
        _elapsed += dt;

        float t = Math.Clamp(_elapsed / _duration, 0f, 1f);
        float k = _easing(t);
        Current = _lerp(_start, Target, k);

        if (t >= 1f)
        {
            Current = Target;
            IsRunning = false;
            Unsubscribe();
        }

        _valueCallback(Current);
        _window.Invalidate();
    }

    private void EnsureSubscribed()
    {
        if (_isSubscribed) return;
        _window.AnimationFrame += OnAnimationFrame;
        _isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!_isSubscribed) return;
        _window.AnimationFrame -= OnAnimationFrame;
        _isSubscribed = false;
    }
}