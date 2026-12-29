using System;
using System.Drawing;

namespace someui;

public struct Thickness(float left = 0, float top = 0, float right = 0, float bottom = 0)
{
    public float Left = left;
    public float Top = top;
    public float Right = right;
    public float Bottom = bottom;

    public readonly float Horizontal => Left + Right;
    public readonly float Vertical => Top + Bottom;

    public static Thickness Zero => new(0, 0, 0, 0);
    public static Thickness All(float value) => new(value, value, value, value);
    public static Thickness Symmetric(float horizontal, float vertical) =>
        new(horizontal, vertical, horizontal, vertical);

    public static Thickness operator +(Thickness a, Thickness b) =>
        new(a.Left + b.Left, a.Top + b.Top, a.Right + b.Right, a.Bottom + b.Bottom);

    public static implicit operator Thickness(RectangleF r) => new(r.Left, r.Top, r.Right, r.Bottom);

    public override string ToString()
    {
        return $"{GetType()}({Left}, {Top}, {Right}, {Bottom})";
    }
}

public static class Util
{
    public static float SmoothDamp(
        float current,
        float target,
        ref float currentVelocity,
        float smoothTime,
        float deltaTime,
        float maxSpeed = float.PositiveInfinity)
    {
        if (deltaTime <= 0f)
            return current;

        smoothTime = MathF.Max(0.0001f, smoothTime);
        float omega = 2f / smoothTime;

        float x = omega * deltaTime;
        float exp = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x);

        float change = current - target;
        float originalTo = target;

        // Ограничиваем максимальное смещение за шаг, если задан maxSpeed
        if (float.IsFinite(maxSpeed))
        {
            float maxChange = maxSpeed * smoothTime;
            change = Math.Clamp(change, -maxChange, maxChange);
        }

        target = current - change;

        float temp = (currentVelocity + omega * change) * deltaTime;
        currentVelocity = (currentVelocity - omega * temp) * exp;

        float output = target + (change + temp) * exp;

        // Защита от пролёта цели при приближении
        if ((originalTo - current > 0f) == (output > originalTo))
        {
            output = originalTo;
            currentVelocity = (output - originalTo) / deltaTime;
        }

        return output;
    }
}