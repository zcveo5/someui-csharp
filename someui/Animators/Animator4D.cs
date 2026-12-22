using System;
using System.Drawing;
using System.Numerics;

namespace someui.Animators;

public sealed class Animator4D
{
    private readonly SilkWindow _window;
    private readonly Action<RectangleF> _valueCallback;
    private readonly float _smoothTime;
    private readonly float _maxSpeed;
    private readonly float _epsilon;
    private readonly float _epsilonSq;

    private RectangleF _current;
    private RectangleF _target;
    private Vector4 _velocity;
    private bool _isRunning;
    private bool _isSubscribed;

    public bool IsRunning => _isRunning;
    public RectangleF Current => _current;
    public RectangleF Target => _target;

    public Animator4D(
        SilkWindow wnd,
        Action<RectangleF> valueCallback,
        float smoothTime = 0.14f,
        float maxSpeed = float.PositiveInfinity,
        float epsilon = 0.01f)
    {
        _window = wnd ?? throw new ArgumentNullException(nameof(wnd));
        _valueCallback = valueCallback ?? throw new ArgumentNullException(nameof(valueCallback));
        _smoothTime = smoothTime;
        _maxSpeed = maxSpeed;
        _epsilon = MathF.Max(0.0001f, epsilon);
        _epsilonSq = _epsilon * _epsilon;
    }

    public void Start(
        RectangleF current,
        RectangleF target,
        Vector4 initialVelocity = default,
        bool immediateFirstTick = false)
    {
        _current = current;
        _target = target;
        _velocity = initialVelocity;

        EnsureSubscribed();

        if (IsAtTarget())
        {
            _current = _target;
            _velocity = Vector4.Zero;
            _isRunning = false;
            Unsubscribe();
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

    public void Stop(bool snapToTarget = false)
    {
        _isRunning = false;
        _velocity = Vector4.Zero;
        Unsubscribe();

        if (snapToTarget)
        {
            _current = _target;
            _valueCallback(_current);
            _window.Invalidate();
        }
    }

    private void OnAnimationFrame(float dt)
    {
        if (!_isRunning)
            return;

        float clampedDt = MathF.Min(dt, 0.05f);

        float vx = _velocity.X;
        float vy = _velocity.Y;
        float vz = _velocity.Z;
        float vw = _velocity.W;

        float x = Util.SmoothDamp(_current.X, _target.X, ref vx, _smoothTime, clampedDt, _maxSpeed);
        float y = Util.SmoothDamp(_current.Y, _target.Y, ref vy, _smoothTime, clampedDt, _maxSpeed);
        float z = Util.SmoothDamp(_current.Width, _target.Width, ref vz, _smoothTime, clampedDt, _maxSpeed);
        float w = Util.SmoothDamp(_current.Height, _target.Height, ref vw, _smoothTime, clampedDt, _maxSpeed);

        _current = new RectangleF(x, y, z, w);
        _velocity = new Vector4(vx, vy, vz, vw);

        if (IsAtTarget())
        {
            _current = _target;
            _velocity = Vector4.Zero;
            _isRunning = false;
            Unsubscribe();
        }

        _valueCallback(_current);
        _window.Invalidate();
    }

    private bool IsAtTarget()
    {
        return MathF.Abs(_target.X - _current.X) <= _epsilon &&
               MathF.Abs(_target.Y - _current.Y) <= _epsilon &&
               MathF.Abs(_target.Width - _current.Width) <= _epsilon &&
               MathF.Abs(_target.Height - _current.Height) <= _epsilon &&
               MathF.Abs(_velocity.X) <= _epsilon &&
               MathF.Abs(_velocity.Y) <= _epsilon &&
               MathF.Abs(_velocity.Z) <= _epsilon &&
               MathF.Abs(_velocity.W) <= _epsilon;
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