using System;
using System.Numerics;
using SkiaSharp;
using someui.Widgets;

namespace someui.Animators;

public sealed class ColorAnimator(
    BaseWidget wdg,
    Action<SKColor> valueCallback,
    float smoothTime = 0.14f,
    float maxSpeed = float.PositiveInfinity,
    float epsilon = 0.5f)
    : BaseAnimator<Vector4>(
        wdg,
        vec => valueCallback(ToSkColor(vec)),
        smoothTime,
        maxSpeed,
        epsilon)
{
    public new SKColor Current => ToSkColor(base.Current);
    public new SKColor Target => ToSkColor(base.Target);

    public void Start(
        SKColor current,
        SKColor target,
        Vector4 initialVelocity = default,
        bool immediateFirstTick = false)
    {
        base.Start(ToVector4(current), ToVector4(target), initialVelocity, immediateFirstTick);
    }

    public void SetTarget(SKColor target)
    {
        base.SetTarget(ToVector4(target));
    }

    public void SyncState(
        SKColor current,
        SKColor? target = null,
        bool zeroVelocityIfTargetMatches = false)
    {
        base.SyncState(
            ToVector4(current),
            target.HasValue ? ToVector4(target.Value) : null,
            zeroVelocityIfTargetMatches);
    }

    private Vector4 CurrentVector => base.Current;
    private Vector4 TargetVector => base.Target;

    protected override bool IsAtTarget()
    {
        float epsSq = Epsilon * Epsilon;
        return (TargetVector - CurrentVector).LengthSquared() <= epsSq;
    }

    protected override bool IsFinished()
    {
        float epsSq = Epsilon * Epsilon;
        return (TargetVector - CurrentVector).LengthSquared() <= epsSq &&
               Velocity.LengthSquared() <= epsSq;
    }

    protected override Vector4 ProcessFrame(float dt)
    {
        float vr = Velocity.X;
        float vg = Velocity.Y;
        float vb = Velocity.Z;
        float va = Velocity.W;

        float r = Util.SmoothDamp(base.Current.X, base.Target.X, ref vr, SmoothTime, dt, MaxSpeed);
        float g = Util.SmoothDamp(base.Current.Y, base.Target.Y, ref vg, SmoothTime, dt, MaxSpeed);
        float b = Util.SmoothDamp(base.Current.Z, base.Target.Z, ref vb, SmoothTime, dt, MaxSpeed);
        float a = Util.SmoothDamp(base.Current.W, base.Target.W, ref va, SmoothTime, dt, MaxSpeed);

        Velocity = new Vector4(vr, vg, vb, va);
        return new Vector4(r, g, b, a);
    }

    private static Vector4 ToVector4(SKColor color) =>
        new(color.Red, color.Green, color.Blue, color.Alpha);

    private static SKColor ToSkColor(Vector4 vec) => new(
        (byte)Math.Clamp(MathF.Round(vec.X), 0f, 255f),
        (byte)Math.Clamp(MathF.Round(vec.Y), 0f, 255f),
        (byte)Math.Clamp(MathF.Round(vec.Z), 0f, 255f),
        (byte)Math.Clamp(MathF.Round(vec.W), 0f, 255f)
    );
}