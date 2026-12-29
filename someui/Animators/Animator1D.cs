using someui.Widgets;

namespace someui.Animators;

public sealed class Animator1D(
    BaseWidget wdg,
    Action<float> valueCallback,
    float smoothTime = 0.14f,
    float maxSpeed = float.PositiveInfinity,
    float epsilon = 0.01f) : BaseAnimator<float>(wdg, valueCallback, smoothTime, maxSpeed, epsilon)
{
    protected override bool IsAtTarget() =>
        MathF.Abs(Current - Target) <= Epsilon;

    protected override bool IsFinished() =>
        IsAtTarget() && MathF.Abs(Velocity) <= Epsilon;

    protected override float ProcessFrame(float dt) =>
        Util.SmoothDamp(Current, Target, ref Velocity, SmoothTime, dt, MaxSpeed);
}