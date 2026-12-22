using System;
using System.Numerics;
using someui.Widget;

namespace someui.Animators;

public sealed class Animator2D
{
    private SilkWindow _window;
    private readonly Action<Vector2> _valueCallback;
    private readonly float _smoothTime;
    private readonly float _maxSpeed;
    private readonly float _epsilon;
    private readonly float _epsilonSq;

    private Vector2 _current;
    private Vector2 _target;
    private Vector2 _velocity;
    private bool _isRunning;
    private bool _isSubscribed;

    public bool IsRunning => _isRunning;
    public Vector2 Current => _current;
    public Vector2 Target => _target;

    public Animator2D(
        BaseWidget wdg,
        Action<Vector2> valueCallback,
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
        _smoothTime = smoothTime;
        _maxSpeed = maxSpeed;
        _epsilon = MathF.Max(0.0001f, epsilon);
        _epsilonSq = _epsilon * _epsilon;
    }

    public void Start(
        Vector2 current,
        Vector2 target,
        Vector2 initialVelocity = default,
        bool immediateFirstTick = false)
    {
        _current = current;
        _target = target;
        _velocity = initialVelocity;

        EnsureSubscribed();

        if (IsAtTarget())
        {
            FinishAtTarget();
            _valueCallback(_current);
            _window.Invalidate();
            return;
        }

        _isRunning = true;
        _window.Invalidate();

        if (immediateFirstTick)
        {
            _valueCallback(_current);
        }
    }

    public void SetTarget(Vector2 target)
    {
        _target = target;
        EnsureSubscribed();

        if (IsAtTarget())
        {
            FinishAtTarget();
            _valueCallback(_current);
            _window.Invalidate();
            return;
        }

        _isRunning = true;
        _window.Invalidate();
    }

    public void SyncState(Vector2 current, Vector2? target = null, bool zeroVelocityIfTargetMatches = false)
    {
        _current = current;
        if (target.HasValue)
            _target = target.Value;

        if (zeroVelocityIfTargetMatches && (_target - _current).LengthSquared() <= _epsilonSq)
        {
            _velocity = Vector2.Zero;
        }

        if (_isRunning && IsAtTarget())
        {
            FinishAtTarget();
        }
    }

    public void Stop(bool snapToTarget = false)
    {
        _isRunning = false;
        _velocity = Vector2.Zero;
        Unsubscribe();

        if (snapToTarget)
        {
            _current = _target;
            _valueCallback(_current);
            _window.Invalidate();
        }
    }

    private void FinishAtTarget()
    {
        _current = _target;
        _velocity = Vector2.Zero;
        _isRunning = false;
        Unsubscribe();
    }

    private void OnAnimationFrame(float dt)
    {
        if (!_isRunning)
            return;

        float clampedDt = MathF.Min(dt, 0.05f);
        if (clampedDt <= 0f)
            return;

        float vx = _velocity.X;
        float vy = _velocity.Y;

        float x = Util.SmoothDamp(_current.X, _target.X, ref vx, _smoothTime, clampedDt, _maxSpeed);
        float y = Util.SmoothDamp(_current.Y, _target.Y, ref vy, _smoothTime, clampedDt, _maxSpeed);

        _current = new Vector2(x, y);
        _velocity = new Vector2(vx, vy);

        if (IsAtTarget())
        {
            FinishAtTarget();
        }

        _valueCallback(_current);
        _window.Invalidate();
    }

    private bool IsAtTarget()
    {
        return (_target - _current).LengthSquared() <= _epsilonSq &&
               _velocity.LengthSquared() <= _epsilonSq;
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