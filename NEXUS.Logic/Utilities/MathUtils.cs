namespace NEXUS.Utilities;

public static class MathUtils
{
    public const float Tau = MathF.PI * 2f;

    public static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
    public static int Clamp(int v, int min, int max) => v < min ? min : (v > max ? max : v);
    public static float Clamp01(float v) => Clamp(v, 0f, 1f);
    public static float Lerp(float a, float b, float t) => a + (b - a) * t;
    public static float InverseLerp(float a, float b, float v) => a == b ? 0f : Clamp01((v - a) / (b - a));

    public static float SmoothStep(float t)
    {
        t = Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    public static float EaseOutCubic(float t)
    {
        t = Clamp01(t);
        float u = 1f - t;
        return 1f - u * u * u;
    }

    /// <summary>Moves current toward target by at most maxDelta.</summary>
    public static float Approach(float current, float target, float maxDelta)
    {
        if (MathF.Abs(target - current) <= maxDelta) return target;
        return current + MathF.Sign(target - current) * maxDelta;
    }

    /// <summary>Frame-rate independent exponential smoothing factor.</summary>
    public static float Damp(float rate, float dt) => 1f - MathF.Exp(-rate * dt);

    public static float DegToRad(float deg) => deg * (MathF.PI / 180f);
}
