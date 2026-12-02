using NEXUS.Graphics;
using Vec2 = System.Numerics.Vector2;

namespace NEXUS.Effects;

public struct Particle
{
    public float X, Y, VX, VY;
    public float Life, MaxLife;
    public float Size, Drag;
    public Rgba Color;
}

/// <summary>Fixed-capacity particle pool. Position, velocity, lifetime, colour, size and alpha, all driven by deltaTime.</summary>
public sealed class ParticleSystem
{
    public const int Capacity = 2500;

    private readonly Particle[] _p = new Particle[Capacity];
    private readonly Vertex[] _small = new Vertex[Capacity];
    private readonly Vertex[] _medium = new Vertex[Capacity];
    private readonly Vertex[] _large = new Vertex[Capacity];
    private int _count;

    public int Count => _count;

    public void Clear() => _count = 0;

    public bool Emit(float x, float y, float vx, float vy, float life, float size, Rgba color, float drag = 1.5f)
    {
        if (_count >= Capacity) return false;
        _p[_count++] = new Particle { X = x, Y = y, VX = vx, VY = vy, Life = life, MaxLife = life, Size = size, Color = color, Drag = drag };
        return true;
    }

    public void Burst(Random rng, float x, float y, int count, float speedMin, float speedMax, float life, float size,
        Rgba color, float drag = 1.8f, float angleBias = float.NaN, float spread = MathF.PI * 2f)
    {
        for (int i = 0; i < count; i++)
        {
            float baseAngle = float.IsNaN(angleBias) ? 0f : angleBias;
            float a = float.IsNaN(angleBias)
                ? rng.NextSingle() * MathF.PI * 2f
                : baseAngle + (rng.NextSingle() - 0.5f) * spread;
            float sp = speedMin + (speedMax - speedMin) * rng.NextSingle();
            float l = life * (0.6f + 0.6f * rng.NextSingle());
            if (!Emit(x, y, MathF.Cos(a) * sp, MathF.Sin(a) * sp, l, size * (0.7f + 0.6f * rng.NextSingle()), color, drag)) break;
        }
    }

    public void Update(float dt)
    {
        for (int i = _count - 1; i >= 0; i--)
        {
            ref var p = ref _p[i];
            p.Life -= dt;
            if (p.Life <= 0f)
            {
                _p[i] = _p[--_count];
                continue;
            }
            p.X += p.VX * dt;
            p.Y += p.VY * dt;
            float damp = MathF.Exp(-p.Drag * dt);
            p.VX *= damp;
            p.VY *= damp;
        }
    }

    /// <summary>Draws all particles as round GL_POINTS in three size buckets. Call with additive blending on.</summary>
    public void Draw(ShapeRenderer shapes)
    {
        int ns = 0, nm = 0, nl = 0;
        for (int i = 0; i < _count; i++)
        {
            ref var p = ref _p[i];
            float t = p.Life / p.MaxLife;
            var v = new Vertex(p.X, p.Y, p.Color.MulAlpha(t));
            if (p.Size < 3f) _small[ns++] = v;
            else if (p.Size < 5f) _medium[nm++] = v;
            else _large[nl++] = v;
        }
        if (ns > 0) shapes.Primitives.Points(_small.AsSpan(0, ns), 2.5f);
        if (nm > 0) shapes.Primitives.Points(_medium.AsSpan(0, nm), 4.5f);
        if (nl > 0) shapes.Primitives.Points(_large.AsSpan(0, nl), 7f);
    }
}
