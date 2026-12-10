using System;

namespace someui;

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