using System.Numerics;

namespace NEXUS.Utilities;

/// <summary>Simple 2D collision tests (circles, points, rectangles, segments).</summary>
public static class Collision
{
    public static bool CircleCircle(Vector2 a, float ra, Vector2 b, float rb)
    {
        float r = ra + rb;
        return Vector2.DistanceSquared(a, b) <= r * r;
    }

    public static bool PointInCircle(Vector2 p, Vector2 c, float r)
        => Vector2.DistanceSquared(p, c) <= r * r;

    public static bool PointInRect(Vector2 p, float x, float y, float w, float h)
        => p.X >= x && p.X <= x + w && p.Y >= y && p.Y <= y + h;

    public static float PointSegmentDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.LengthSquared();
        if (lenSq < 1e-6f) return Vector2.Distance(p, a);
        float t = Math.Clamp(Vector2.Dot(p - a, ab) / lenSq, 0f, 1f);
        return Vector2.Distance(p, a + ab * t);
    }
}
