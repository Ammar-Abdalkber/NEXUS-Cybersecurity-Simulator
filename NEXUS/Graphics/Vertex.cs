using System.Runtime.InteropServices;
using Vec2 = System.Numerics.Vector2;

namespace NEXUS.Graphics;

/// <summary>GPU vertex: position (x, y) followed by colour (r, g, b, a). 6 floats = 24 bytes.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct Vertex
{
    public const int SizeInBytes = 6 * sizeof(float);

    public float X, Y, R, G, B, A;

    public Vertex(float x, float y, Rgba c)
    {
        X = x; Y = y; R = c.R; G = c.G; B = c.B; A = c.A;
    }

    public Vertex(Vec2 p, Rgba c) : this(p.X, p.Y, c) { }
}
