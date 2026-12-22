using System;

namespace someui.Animators;

public sealed class Animator1D
{
    private readonly SilkWindow _window;
    private readonly Action<float> _valueCallback;
    private readonly float _smoothTime;
    private readonly float _maxSpeed;
    private readonly float _epsilon;

    private float _current;
    private float _target;
    private float _velocity;
    private bool _isRunning;
    private bool _isSubscribed;

    public bool IsRunning => _isRunning;
    public float Current => _current;
    public float Target => _target;

    public Animator1D(
        SilkWindow wnd,
        Action<float> valueCallback,
        float smoothTime = 0.14f,
        float maxSpeed = float.PositiveInfinity,
        float epsilon = 0.01f)
    {
        _window = wnd ?? throw new ArgumentNullException(nameof(wnd));
        _valueCallback = valueCallback ?? throw new ArgumentNullException(nameof(valueCallback));
        _smoothTime = smoothTime;
        _maxSpeed = maxSpeed;
        _epsilon = MathF.Max(0.0001f, epsilon);
    }

    public void Start(float current, float target, float initialVelocity = 0f, bool immediateFirstTick = false)
    {
        _current = current;
        _target = target;
        _velocity = initialVelocity;

        EnsureSubscribed();

        // Если уже в цели и скорость нулевая — сразу отдаём значение и останавливаемся
        if (MathF.Abs(_target - _current) <= _epsilon && MathF.Abs(_velocity) <= _epsilon)
        {
            _current = _target;
            _velocity = 0f;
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
        _velocity = 0f;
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

        // Защита от больших скачков dt при паузах или сворачивании окна
        float clampedDt = MathF.Min(dt, 0.05f);

        _current = Util.SmoothDamp(
            _current,
            _target,
            ref _velocity,
            _smoothTime,
            clampedDt,
            _maxSpeed
        );

        // Дощёлкиваем и отписываемся от AnimationFrame, когда анимация дошла до цели
        if (MathF.Abs(_target - _current) <= _epsilon && MathF.Abs(_velocity) <= _epsilon)
        {
            _current = _target;
            _velocity = 0f;
            _isRunning = false;
            Unsubscribe();
        }

        _valueCallback(_current);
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