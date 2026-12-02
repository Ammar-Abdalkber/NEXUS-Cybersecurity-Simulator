using Vec2 = System.Numerics.Vector2;

namespace NEXUS.Utilities;

public readonly record struct Rect(float X, float Y, float W, float H)
{
    public float Right => X + W;
    public float Bottom => Y + H;
    public float CenterX => X + W * 0.5f;
    public float CenterY => Y + H * 0.5f;

    public bool Contains(Vec2 p) => p.X >= X && p.X <= X + W && p.Y >= Y && p.Y <= Y + H;
    public Rect Inflate(float d) => new(X - d, Y - d, W + 2 * d, H + 2 * d);
    public Rect Offset(float dx, float dy) => new(X + dx, Y + dy, W, H);
}
