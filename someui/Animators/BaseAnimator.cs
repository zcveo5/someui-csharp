using someui.Widgets;

namespace someui.Animators;

public abstract class BaseAnimator<T> where T : struct
{
    private Window _window;
    private readonly Action<T> _valueCallback;
    protected readonly float SmoothTime;
    protected readonly float MaxSpeed;
    protected readonly float Epsilon;
    protected T Velocity;

    private bool _isSubscribed;

    public bool IsRunning { get; private set; }
    public T Current { get; private set; }

    public T Target
    {
        get;
        private set;
    }

    protected BaseAnimator(
        BaseWidget wdg,
        Action<T> valueCallback,
        float smoothTime = 0.14f,
        float maxSpeed = float.PositiveInfinity,
        float epsilon = 0.01f)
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
        SmoothTime = smoothTime;
        MaxSpeed = maxSpeed;
        Epsilon = MathF.Max(0.0001f, epsilon);
    }

    public void Start(T current, T target, T initialVelocity = default, bool immediateFirstTick = false)
    {
        Current = current;
        Target = target;
        Velocity = initialVelocity;

        EnsureSubscribed();

        if (IsFinished())
        {
            Current = Target;
            Velocity = default;
            IsRunning = false;
            Unsubscribe();
            _valueCallback(Current);
            _window.Invalidate();
            return;
        }

        IsRunning = true;
        _window.Invalidate();

        if (immediateFirstTick)
        {
            _valueCallback(Current);
        }
    }

    public void Stop(bool snapToTarget = false)
    {
        IsRunning = false;
        Velocity = default;
        Unsubscribe();

        if (snapToTarget)
        {
            Current = Target;
            _valueCallback(Current);
            _window.Invalidate();
        }
    }
    
    public void SyncState(T current, T? target = null, bool zeroVelocityIfTargetMatches = false)
    {
        Current = current;
        if (target.HasValue)
            Target = target.Value;

        if (zeroVelocityIfTargetMatches && IsAtTarget())
            Velocity = default;

        if (IsRunning && IsAtTarget())
            FinishAtTarget();
    }
    
    public void SetTarget(T target)
    {
        Target = target;
        EnsureSubscribed();

        if (IsFinished())
        {
            FinishAtTarget();
            return;
        }

        IsRunning = true;
        _window.Invalidate();
    }

    protected void FinishAtTarget()
    {
        Current = Target;
        Velocity = default;
        IsRunning = false;
        Unsubscribe();
        _valueCallback(Current);
        _window.Invalidate();
    }

    // Только проверка позиции (без скорости)
    protected abstract bool IsAtTarget();
    protected abstract T ProcessFrame(float dt);
    // Позиция + скорость
    protected abstract bool IsFinished();

    private void OnAnimationFrame(float dt)
    {
        if (!IsRunning)
            return;

        // Защита от больших скачков dt при паузах или сворачивании окна
        dt = Math.Clamp(dt, 0f, 0.05f);

        Current = ProcessFrame(dt);

        if (IsFinished())
        {
            Current = Target;
            Velocity = default;
            IsRunning = false;
            Unsubscribe();
        }

        _valueCallback(Current);
        _window.Invalidate();
    }

    private void EnsureSubscribed()
    {
        if (_isSubscribed)
            return;

        _window.AnimationFrame += OnAnimationFrame;
        _isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!_isSubscribed)
            return;

        _window.AnimationFrame -= OnAnimationFrame;
        _isSubscribed = false;
    }
}