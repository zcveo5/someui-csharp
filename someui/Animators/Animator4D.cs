using System;
using System.Drawing;
using System.Numerics;
using someui.Widgets;

namespace someui.Animators;

public static class Vec4ToRectF
{
    public static RectangleF ToRectangleF(this Vector4 vector4) => new (vector4);
}

public sealed class Animator4D(
    BaseWidget wdg,
    Action<Vector4> valueCallback,
    float smoothTime = 0.14f,
    float maxSpeed = float.PositiveInfinity,
    float epsilon = 0.01f) : BaseAnimator<Vector4>(wdg, valueCallback, smoothTime, maxSpeed, epsilon)
{
    protected override bool IsAtTarget() =>
        (Current - Target).LengthSquared() <= Epsilon * Epsilon;

    protected override bool IsFinished() =>
        IsAtTarget() && Velocity.LengthSquared() <= Epsilon * Epsilon;

    protected override Vector4 ProcessFrame(float dt)
    {
        return new Vector4(
            Util.SmoothDamp(Current.X, Target.X, ref Velocity.X, SmoothTime, dt, MaxSpeed),
            Util.SmoothDamp(Current.Y, Target.Y, ref Velocity.Y, SmoothTime, dt, MaxSpeed),
            Util.SmoothDamp(Current.X, Target.X, ref Velocity.X, SmoothTime, dt, MaxSpeed),
            Util.SmoothDamp(Current.Y, Target.Y, ref Velocity.Y, SmoothTime, dt, MaxSpeed)
        );
    }
}