using System.Numerics;
using someui.Widgets;

namespace someui.Animators;

public sealed class Animator2D(
    BaseWidget wdg,
    Action<Vector2> valueCallback,
    float smoothTime = 0.14f,
    float maxSpeed = float.PositiveInfinity,
    float epsilon = 0.01f) : BaseAnimator<Vector2>(wdg, valueCallback, smoothTime, maxSpeed, epsilon)
{
    protected override bool IsAtTarget() =>
        (Current - Target).LengthSquared() <= Epsilon * Epsilon;

    protected override bool IsFinished() =>
        IsAtTarget() && Velocity.LengthSquared() <= Epsilon * Epsilon;

    protected override Vector2 ProcessFrame(float dt)
    {
        return new Vector2(
            Util.SmoothDamp(Current.X, Target.X, ref Velocity.X, SmoothTime, dt, MaxSpeed),
            Util.SmoothDamp(Current.Y, Target.Y, ref Velocity.Y, SmoothTime, dt, MaxSpeed)
        );
    }
}