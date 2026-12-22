using System;
using System.Numerics;
using SkiaSharp;

namespace someui.Animators;

public sealed class ColorAnimator
{
    private readonly SilkWindow _window;
    private readonly Action<SKColor> _valueCallback;
    private readonly float _smoothTime;
    private readonly float _maxSpeed;
    private readonly float _epsilon;
    private readonly float _epsilonSq;

    // Храним RGBA как float (0..255), чтобы избежать ступенчатости при SmoothDamp
    private Vector4 _current;
    private Vector4 _target;
    private Vector4 _velocity;
    private bool _isRunning;
    private bool _isSubscribed;

    public bool IsRunning => _isRunning;
    public SKColor Current => ToSkColor(_current);
    public SKColor Target => ToSkColor(_target);

    public ColorAnimator(
        SilkWindow wnd,
        Action<SKColor> valueCallback,
        float smoothTime = 0.14f,
        float maxSpeed = float.PositiveInfinity,
        float epsilon = 0.5f)
    {
        _window = wnd ?? throw new ArgumentNullException(nameof(wnd));
        _valueCallback = valueCallback ?? throw new ArgumentNullException(nameof(valueCallback));
        _smoothTime = smoothTime;
        _maxSpeed = maxSpeed;
        _epsilon = MathF.Max(0.0001f, epsilon);
        _epsilonSq = _epsilon * _epsilon;
    }

    public void Start(
        SKColor current,
        SKColor target,
        Vector4 initialVelocity = default,
        bool immediateFirstTick = false)
    {
        _current = ToVector4(current);
        _target = ToVector4(target);
        _velocity = initialVelocity;

        EnsureSubscribed();

        if (IsAtTarget())
        {
            FinishAtTarget();
            _valueCallback(Current);
            _window.Invalidate();
            return;
        }

        _isRunning = true;
        _window.Invalidate();

        if (immediateFirstTick)
        {
            _valueCallback(Current);
        }
    }

    public void SetTarget(SKColor target)
    {
        _target = ToVector4(target);
        EnsureSubscribed();

        if (IsAtTarget())
        {
            FinishAtTarget();
            _valueCallback(Current);
            _window.Invalidate();
            return;
        }

        _isRunning = true;
        _window.Invalidate();
    }

    public void SyncState(SKColor current, SKColor? target = null, bool zeroVelocityIfTargetMatches = false)
    {
        _current = ToVector4(current);
        if (target.HasValue)
            _target = ToVector4(target.Value);

        if (zeroVelocityIfTargetMatches && (_target - _current).LengthSquared() <= _epsilonSq)
        {
            _velocity = Vector4.Zero;
        }

        if (_isRunning && IsAtTarget())
        {
            FinishAtTarget();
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
            _valueCallback(Current);
            _window.Invalidate();
        }
    }

    private void FinishAtTarget()
    {
        _current = _target;
        _velocity = Vector4.Zero;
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

        float vr = _velocity.X;
        float vg = _velocity.Y;
        float vb = _velocity.Z;
        float va = _velocity.W;

        float r = Util.SmoothDamp(_current.X, _target.X, ref vr, _smoothTime, clampedDt, _maxSpeed);
        float g = Util.SmoothDamp(_current.Y, _target.Y, ref vg, _smoothTime, clampedDt, _maxSpeed);
        float b = Util.SmoothDamp(_current.Z, _target.Z, ref vb, _smoothTime, clampedDt, _maxSpeed);
        float a = Util.SmoothDamp(_current.W, _target.W, ref va, _smoothTime, clampedDt, _maxSpeed);

        _current = new Vector4(r, g, b, a);
        _velocity = new Vector4(vr, vg, vb, va);

        if (IsAtTarget())
        {
            FinishAtTarget();
        }

        _valueCallback(Current);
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

    private static Vector4 ToVector4(SKColor color)
    {
        return new Vector4(color.Red, color.Green, color.Blue, color.Alpha);
    }

    private static SKColor ToSkColor(Vector4 vec)
    {
        return new SKColor(
            (byte)Math.Clamp(MathF.Round(vec.X), 0f, 255f),
            (byte)Math.Clamp(MathF.Round(vec.Y), 0f, 255f),
            (byte)Math.Clamp(MathF.Round(vec.Z), 0f, 255f),
            (byte)Math.Clamp(MathF.Round(vec.W), 0f, 255f)
        );
    }
}