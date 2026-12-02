using NEXUS.Text;
using NEXUS.Utilities;

namespace NEXUS.Graphics;

/// <summary>Draws text from the built-in 5x7 pixel font as batched rectangles.</summary>
public sealed class TextRenderer
{
    private static readonly Rgba ShadowColor = new(0f, 0f, 0f, 0.55f);

    private readonly PrimitiveRenderer _p;
    private Vertex[] _buf = new Vertex[8192];
    private int _n;

    public TextRenderer(PrimitiveRenderer primitives) => _p = primitives;

    public static int Measure(string text, int scale) => PixelFont.Measure(text, scale);

    public float Draw(string text, float x, float y, int scale, Rgba color, bool shadow = false)
    {
        if (string.IsNullOrEmpty(text)) return 0f;
        _n = 0;
        if (shadow) Append(text, x + scale, y + scale, scale, ShadowColor.MulAlpha(color.A));
        Append(text, x, y, scale, color);
        _p.Triangles(_buf.AsSpan(0, _n));
        return Measure(text, scale);
    }

    public float DrawCentered(string text, float cx, float y, int scale, Rgba color, bool shadow = false)
        => Draw(text, cx - Measure(text, scale) * 0.5f, y, scale, color, shadow);

    public float DrawRight(string text, float right, float y, int scale, Rgba color, bool shadow = false)
        => Draw(text, right - Measure(text, scale), y, scale, color, shadow);

    /// <summary>Word-wrapped text. Returns the height used.</summary>
    public float DrawWrapped(string text, float x, float y, int scale, int maxWidth, Rgba color, int maxLines = 99)
    {
        var lines = PixelFont.Wrap(text, scale, maxWidth);
        float lineH = (PixelFont.LineHeight + 1) * scale;
        int count = Math.Min(lines.Count, maxLines);
        for (int i = 0; i < count; i++) Draw(lines[i], x, y + i * lineH, scale, color);
        return count * lineH;
    }

    public static string Truncate(string text, int scale, int maxWidth)
    {
        if (Measure(text, scale) <= maxWidth) return text;
        int max = Math.Max(1, (maxWidth + scale) / (PixelFont.Advance * scale) - 2);
        return text.Substring(0, Math.Min(max, text.Length)) + "..";
    }

    private void Append(string text, float x, float y, int scale, Rgba c)
    {
        float px = x;
        foreach (char ch in text)
        {
            if (ch != ' ')
            {
                foreach (var run in PixelFont.GetRuns(ch))
                {
                    if (_n + 6 > _buf.Length) Array.Resize(ref _buf, _buf.Length * 2);
                    float x0 = px + run.X * scale, x1 = px + (run.X + run.Width) * scale;
                    float y0 = y + run.Y * scale, y1 = y + (run.Y + 1) * scale;
                    _buf[_n++] = new Vertex(x0, y0, c); _buf[_n++] = new Vertex(x1, y0, c); _buf[_n++] = new Vertex(x0, y1, c);
                    _buf[_n++] = new Vertex(x1, y0, c); _buf[_n++] = new Vertex(x1, y1, c); _buf[_n++] = new Vertex(x0, y1, c);
                }
            }
            px += PixelFont.Advance * scale;
        }
    }
}
