using NEXUS.Utilities;
using OpenTK.Mathematics;
using Vec2 = System.Numerics.Vector2;

namespace NEXUS.Graphics;

/// <summary>
/// Reusable basic shapes (line, circle, ellipse, rectangles, polygons...). All geometry is generated
/// in local coordinates; position/rotation/scale come from the matrix stack and the vertex shader.
/// </summary>
public sealed class ShapeRenderer
{
    private const float Tau = MathUtils.Tau;

    private readonly PrimitiveRenderer _p;
    private Vertex[] _tmp = new Vertex[4096];
    private readonly Vec2[] _perimA = new Vec2[128];
    private readonly Vec2[] _perimB = new Vec2[128];

    public ShapeRenderer(PrimitiveRenderer primitives) => _p = primitives;

    public PrimitiveRenderer Primitives => _p;
    public Renderer Renderer => _p.Renderer;

    public void Push(in Matrix4 local) => _p.Stack.Push(local);
    public void Pop() => _p.Stack.Pop();
    public void Additive(bool on) => _p.Renderer.SetAdditive(on);

    private Vertex[] Ensure(int n)
    {
        if (_tmp.Length < n) _tmp = new Vertex[Math.Max(n, _tmp.Length * 2)];
        return _tmp;
    }

    // ------------------------------------------------------------------ lines

    /// <summary>1-pixel line using the GL_LINES primitive.</summary>
    public void ThinLine(Vec2 a, Vec2 b, Rgba c)
    {
        var v = Ensure(2);
        v[0] = new Vertex(a, c);
        v[1] = new Vertex(b, c);
        _p.Lines(v.AsSpan(0, 2));
    }

    public void Line(Vec2 a, Vec2 b, float thickness, Rgba c) => LineGradient(a, b, thickness, c, c);

    /// <summary>Thick line as a quad with a colour per end (vertex colours are interpolated).</summary>
    public void LineGradient(Vec2 a, Vec2 b, float thickness, Rgba c0, Rgba c1)
    {
        Vec2 d = b - a;
        float len = d.Length();
        if (len < 1e-4f) return;
        Vec2 n = new Vec2(-d.Y, d.X) / len * (thickness * 0.5f);
        var v = Ensure(6);
        v[0] = new Vertex(a + n, c0);
        v[1] = new Vertex(a - n, c0);
        v[2] = new Vertex(b + n, c1);
        v[3] = new Vertex(b + n, c1);
        v[4] = new Vertex(a - n, c0);
        v[5] = new Vertex(b - n, c1);
        _p.Triangles(v.AsSpan(0, 6));
    }

    /// <summary>Dashed thick line. The offset slides the dashes (animate it with time).</summary>
    public void DashedLine(Vec2 a, Vec2 b, float dash, float gap, float offset, float thickness, Rgba c)
    {
        Vec2 d = b - a;
        float len = d.Length();
        if (len < 1e-3f) return;
        Vec2 dir = d / len;
        Vec2 n = new Vec2(-dir.Y, dir.X) * (thickness * 0.5f);
        float period = dash + gap;
        float start = -(offset % period);
        if (start > 0f) start -= period;

        int maxDashes = (int)(len / period) + 3;
        var v = Ensure(maxDashes * 6);
        int k = 0;
        for (float s = start; s < len; s += period)
        {
            float s0 = MathF.Max(0f, s), s1 = MathF.Min(len, s + dash);
            if (s1 <= s0) continue;
            Vec2 p0 = a + dir * s0, p1 = a + dir * s1;
            v[k++] = new Vertex(p0 + n, c); v[k++] = new Vertex(p0 - n, c); v[k++] = new Vertex(p1 + n, c);
            v[k++] = new Vertex(p1 + n, c); v[k++] = new Vertex(p0 - n, c); v[k++] = new Vertex(p1 - n, c);
        }
        if (k > 0) _p.Triangles(v.AsSpan(0, k));
    }

    public void LineStrip(ReadOnlySpan<Vec2> pts, Rgba c)
    {
        var v = Ensure(pts.Length);
        for (int i = 0; i < pts.Length; i++) v[i] = new Vertex(pts[i], c);
        _p.LineStrip(v.AsSpan(0, pts.Length));
    }

    // ------------------------------------------------------------------ rectangles

    public void Rect(float x, float y, float w, float h, Rgba c) => RectGradientV(x, y, w, h, c, c);

    public void RectGradientV(float x, float y, float w, float h, Rgba top, Rgba bottom)
    {
        var v = Ensure(6);
        v[0] = new Vertex(x, y, top); v[1] = new Vertex(x + w, y, top); v[2] = new Vertex(x, y + h, bottom);
        v[3] = new Vertex(x + w, y, top); v[4] = new Vertex(x + w, y + h, bottom); v[5] = new Vertex(x, y + h, bottom);
        _p.Triangles(v.AsSpan(0, 6));
    }

    public void RectGradientH(float x, float y, float w, float h, Rgba left, Rgba right)
    {
        var v = Ensure(6);
        v[0] = new Vertex(x, y, left); v[1] = new Vertex(x + w, y, right); v[2] = new Vertex(x, y + h, left);
        v[3] = new Vertex(x + w, y, right); v[4] = new Vertex(x + w, y + h, right); v[5] = new Vertex(x, y + h, left);
        _p.Triangles(v.AsSpan(0, 6));
    }

    public void Rect(Rect r, Rgba c) => Rect(r.X, r.Y, r.W, r.H, c);

    public void RectOutline(float x, float y, float w, float h, float t, Rgba c)
    {
        Rect(x, y, w, t, c);
        Rect(x, y + h - t, w, t, c);
        Rect(x, y + t, t, h - 2 * t, c);
        Rect(x + w - t, y + t, t, h - 2 * t, c);
    }

    /// <summary>1-pixel rectangle outline using GL_LINE_LOOP.</summary>
    public void RectLoop(float x, float y, float w, float h, Rgba c)
    {
        var v = Ensure(4);
        v[0] = new Vertex(x, y, c); v[1] = new Vertex(x + w, y, c); v[2] = new Vertex(x + w, y + h, c); v[3] = new Vertex(x, y + h, c);
        _p.LineLoop(v.AsSpan(0, 4));
    }

    private static int Perimeter(Vec2[] dst, float x, float y, float w, float h, float r, int seg)
    {
        r = MathF.Max(0.01f, MathF.Min(r, MathF.Min(w, h) * 0.5f));
        int n = 0;
        for (int k = 0; k < 4; k++)
        {
            float cx = (k == 0 || k == 3) ? x + r : x + w - r;
            float cy = k < 2 ? y + r : y + h - r;
            float a0 = MathF.PI + k * (MathF.PI * 0.5f);
            for (int j = 0; j <= seg; j++)
            {
                float a = a0 + j * (MathF.PI * 0.5f) / seg;
                dst[n++] = new Vec2(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r);
            }
        }
        return n;
    }

    public void RoundedRect(float x, float y, float w, float h, float r, Rgba c, int seg = 5)
        => RoundedRectGradient(x, y, w, h, r, c, c, seg);

    public void RoundedRect(Rect rc, float r, Rgba c, int seg = 5) => RoundedRect(rc.X, rc.Y, rc.W, rc.H, r, c, seg);

    /// <summary>Filled rounded rectangle (triangle fan) with a vertical colour gradient.</summary>
    public void RoundedRectGradient(float x, float y, float w, float h, float r, Rgba top, Rgba bottom, int seg = 5)
    {
        int n = Perimeter(_perimA, x, y, w, h, r, seg);
        var v = Ensure(n + 2);
        v[0] = new Vertex(x + w * 0.5f, y + h * 0.5f, top.Lerp(bottom, 0.5f));
        for (int i = 0; i < n; i++)
            v[i + 1] = new Vertex(_perimA[i], top.Lerp(bottom, MathUtils.Clamp01((_perimA[i].Y - y) / h)));
        v[n + 1] = v[1];
        _p.TriangleFan(v.AsSpan(0, n + 2));
    }

    /// <summary>Rounded outline drawn as a triangle strip between an outer and an inner rounded rectangle.</summary>
    public void RoundedRectOutline(float x, float y, float w, float h, float r, float t, Rgba c, int seg = 5)
    {
        int n = Perimeter(_perimA, x, y, w, h, r, seg);
        Perimeter(_perimB, x + t, y + t, w - 2 * t, h - 2 * t, MathF.Max(0.01f, r - t), seg);
        var v = Ensure(2 * (n + 1));
        for (int i = 0; i <= n; i++)
        {
            int k = i % n;
            v[2 * i] = new Vertex(_perimA[k], c);
            v[2 * i + 1] = new Vertex(_perimB[k], c);
        }
        _p.TriangleStrip(v.AsSpan(0, 2 * (n + 1)));
    }

    public void RoundedRectOutline(Rect rc, float r, float t, Rgba c, int seg = 5)
        => RoundedRectOutline(rc.X, rc.Y, rc.W, rc.H, r, t, c, seg);

    // ------------------------------------------------------------------ circles and ellipses

    /// <summary>Filled circle (triangle fan).</summary>
    public void Circle(float cx, float cy, float r, Rgba c, int seg = 32) => GradientCircle(cx, cy, r, c, c, seg);

    /// <summary>Filled circle whose colour goes from the centre to the edge (used for glows).</summary>
    public void GradientCircle(float cx, float cy, float r, Rgba centre, Rgba edge, int seg = 32)
    {
        var v = Ensure(seg + 2);
        v[0] = new Vertex(cx, cy, centre);
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Tau / seg;
            v[i + 1] = new Vertex(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r, edge);
        }
        _p.TriangleFan(v.AsSpan(0, seg + 2));
    }

    /// <summary>Soft light: draw with additive blending for the best result.</summary>
    public void Glow(float cx, float cy, float r, Rgba c, int seg = 28)
        => GradientCircle(cx, cy, r, c, c.WithAlpha(0f), seg);

    /// <summary>1-pixel circle outline (triangle-free GL_LINE_LOOP).</summary>
    public void CircleLoop(float cx, float cy, float r, Rgba c, int seg = 48)
    {
        var v = Ensure(seg);
        for (int i = 0; i < seg; i++)
        {
            float a = i * Tau / seg;
            v[i] = new Vertex(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r, c);
        }
        _p.LineLoop(v.AsSpan(0, seg));
    }

    /// <summary>Thick circle outline (triangle strip).</summary>
    public void Ring(float cx, float cy, float r, float thickness, Rgba c, int seg = 48)
        => Arc(cx, cy, r, 0f, Tau, thickness, c, seg);

    /// <summary>Thick arc from a0 to a1 (radians, 0 = right, clockwise on screen) as a triangle strip.</summary>
    public void Arc(float cx, float cy, float r, float a0, float a1, float thickness, Rgba c, int seg = 0)
    {
        if (seg <= 0) seg = Math.Max(4, (int)(MathF.Abs(a1 - a0) / Tau * 48f));
        float ro = r + thickness * 0.5f, ri = MathF.Max(0f, r - thickness * 0.5f);
        var v = Ensure(2 * (seg + 1));
        for (int i = 0; i <= seg; i++)
        {
            float a = a0 + (a1 - a0) * i / seg;
            float cs = MathF.Cos(a), sn = MathF.Sin(a);
            v[2 * i] = new Vertex(cx + cs * ro, cy + sn * ro, c);
            v[2 * i + 1] = new Vertex(cx + cs * ri, cy + sn * ri, c);
        }
        _p.TriangleStrip(v.AsSpan(0, 2 * (seg + 1)));
    }

    /// <summary>Ring of short dashes built from plain triangles, so it batches with its neighbours.</summary>
    public void DashedRing(float cx, float cy, float r, int dashes, float fill, float rotation, float thickness, Rgba c)
    {
        const int sub = 3;
        float ro = r + thickness * 0.5f, ri = MathF.Max(0f, r - thickness * 0.5f);
        var v = Ensure(dashes * sub * 6);
        int k = 0;
        float step = Tau / dashes;
        for (int d = 0; d < dashes; d++)
        {
            float a0 = rotation + d * step;
            for (int s = 0; s < sub; s++)
            {
                float u0 = a0 + step * fill * s / sub, u1 = a0 + step * fill * (s + 1) / sub;
                Vec2 o0 = new(cx + MathF.Cos(u0) * ro, cy + MathF.Sin(u0) * ro);
                Vec2 i0 = new(cx + MathF.Cos(u0) * ri, cy + MathF.Sin(u0) * ri);
                Vec2 o1 = new(cx + MathF.Cos(u1) * ro, cy + MathF.Sin(u1) * ro);
                Vec2 i1 = new(cx + MathF.Cos(u1) * ri, cy + MathF.Sin(u1) * ri);
                v[k++] = new Vertex(o0, c); v[k++] = new Vertex(i0, c); v[k++] = new Vertex(o1, c);
                v[k++] = new Vertex(o1, c); v[k++] = new Vertex(i0, c); v[k++] = new Vertex(i1, c);
            }
        }
        _p.Triangles(v.AsSpan(0, k));
    }

    public void Ellipse(float cx, float cy, float rx, float ry, Rgba c, int seg = 40)
    {
        var v = Ensure(seg + 2);
        v[0] = new Vertex(cx, cy, c);
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Tau / seg;
            v[i + 1] = new Vertex(cx + MathF.Cos(a) * rx, cy + MathF.Sin(a) * ry, c);
        }
        _p.TriangleFan(v.AsSpan(0, seg + 2));
    }

    public void EllipseLoop(float cx, float cy, float rx, float ry, Rgba c, int seg = 40)
    {
        var v = Ensure(seg);
        for (int i = 0; i < seg; i++)
        {
            float a = i * Tau / seg;
            v[i] = new Vertex(cx + MathF.Cos(a) * rx, cy + MathF.Sin(a) * ry, c);
        }
        _p.LineLoop(v.AsSpan(0, seg));
    }

    // ------------------------------------------------------------------ polygons

    public void RegularPolygon(float cx, float cy, float r, int sides, float rotation, Rgba c, bool filled = true)
    {
        var v = Ensure(sides + 2);
        if (filled)
        {
            v[0] = new Vertex(cx, cy, c);
            for (int i = 0; i <= sides; i++)
            {
                float a = rotation + i * Tau / sides;
                v[i + 1] = new Vertex(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r, c);
            }
            _p.TriangleFan(v.AsSpan(0, sides + 2));
        }
        else
        {
            for (int i = 0; i < sides; i++)
            {
                float a = rotation + i * Tau / sides;
                v[i] = new Vertex(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r, c);
            }
            _p.LineLoop(v.AsSpan(0, sides));
        }
    }

    /// <summary>Convex polygon filled as a fan around its centroid.</summary>
    public void PolygonFill(ReadOnlySpan<Vec2> pts, Rgba c)
    {
        var v = Ensure(pts.Length + 2);
        Vec2 centre = Vec2.Zero;
        foreach (var p in pts) centre += p;
        centre /= pts.Length;
        v[0] = new Vertex(centre, c);
        for (int i = 0; i < pts.Length; i++) v[i + 1] = new Vertex(pts[i], c);
        v[pts.Length + 1] = v[1];
        _p.TriangleFan(v.AsSpan(0, pts.Length + 2));
    }

    public void PolygonLoop(ReadOnlySpan<Vec2> pts, Rgba c)
    {
        var v = Ensure(pts.Length);
        for (int i = 0; i < pts.Length; i++) v[i] = new Vertex(pts[i], c);
        _p.LineLoop(v.AsSpan(0, pts.Length));
    }

    public void Triangle(Vec2 a, Vec2 b, Vec2 c, Rgba col)
    {
        var v = Ensure(3);
        v[0] = new Vertex(a, col); v[1] = new Vertex(b, col); v[2] = new Vertex(c, col);
        _p.Triangles(v.AsSpan(0, 3));
    }

    public void Star(float cx, float cy, float outer, float inner, int points, float rotation, Rgba c)
    {
        int n = points * 2;
        var v = Ensure(n + 2);
        v[0] = new Vertex(cx, cy, c);
        for (int i = 0; i <= n; i++)
        {
            float a = rotation + i * Tau / n;
            float r = (i % 2 == 0) ? outer : inner;
            v[i + 1] = new Vertex(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r, c);
        }
        _p.TriangleFan(v.AsSpan(0, n + 2));
    }

    // ------------------------------------------------------------------ points

    public void Dots(ReadOnlySpan<Vec2> pts, Rgba c, float size)
    {
        var v = Ensure(pts.Length);
        for (int i = 0; i < pts.Length; i++) v[i] = new Vertex(pts[i], c);
        _p.Points(v.AsSpan(0, pts.Length), size);
    }

    public void Dot(float x, float y, Rgba c, float size)
    {
        var v = Ensure(1);
        v[0] = new Vertex(x, y, c);
        _p.Points(v.AsSpan(0, 1), size);
    }

    // ------------------------------------------------------------------ decorations

    /// <summary>
    /// Four L-shaped corner brackets. One bracket is defined once and mirrored into the other
    /// corners with a reflection matrix (scale by -1) - a use of the Reflection transform.
    /// </summary>
    public void CornerBrackets(Rect r, float size, float thickness, Rgba c)
    {
        for (int i = 0; i < 4; i++)
        {
            bool flipX = (i & 1) != 0, flipY = (i & 2) != 0;
            float cx = flipX ? r.Right : r.X;
            float cy = flipY ? r.Bottom : r.Y;
            Push(Transform.Reflection(flipX, flipY) * Transform.Translation(cx, cy));
            Rect(0, 0, size, thickness, c);
            Rect(0, 0, thickness, size, c);
            Pop();
        }
    }

    /// <summary>Slanted stripe: a plain rectangle pushed through a shear matrix.</summary>
    public void SlantedBar(float x, float y, float w, float h, float shear, Rgba c)
    {
        Push(Transform.Translation(x, y) * Transform.Shear(shear, 0f));
        Rect(0, 0, w, h, c);
        Pop();
    }
}
