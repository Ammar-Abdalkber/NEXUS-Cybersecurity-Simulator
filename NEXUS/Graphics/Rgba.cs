namespace NEXUS.Graphics;

/// <summary>Straight (non-premultiplied) RGBA colour, components 0..1.</summary>
public readonly struct Rgba
{
    public readonly float R, G, B, A;

    public Rgba(float r, float g, float b, float a = 1f)
    {
        R = r; G = g; B = b; A = a;
    }

    public static Rgba FromHex(uint rgb, float a = 1f)
        => new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, a);

    public Rgba WithAlpha(float a) => new(R, G, B, a);
    public Rgba MulAlpha(float f) => new(R, G, B, A * f);
    public Rgba Scale(float f) => new(R * f, G * f, B * f, A);

    public Rgba Lerp(Rgba o, float t)
        => new(R + (o.R - R) * t, G + (o.G - G) * t, B + (o.B - B) * t, A + (o.A - A) * t);
}
