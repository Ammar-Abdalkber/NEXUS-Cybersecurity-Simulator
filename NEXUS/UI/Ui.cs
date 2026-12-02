using NEXUS.Graphics;
using NEXUS.Utilities;

namespace NEXUS.UI;

/// <summary>Reusable UI drawing helpers: panels, bars, chips, stars. One consistent look everywhere.</summary>
public sealed class Ui
{
    public Ui(ShapeRenderer shapes, TextRenderer text)
    {
        S = shapes;
        T = text;
    }

    public ShapeRenderer S { get; }
    public TextRenderer T { get; }

    /// <summary>Translucent panel with an accent header line.</summary>
    public void Panel(Rect r, string? title = null, Rgba? accent = null, float alpha = 1f)
    {
        var ac = accent ?? ColorPalette.Cyan;
        S.RoundedRect(r, 8, ColorPalette.PanelDark.WithAlpha(0.84f * alpha), 5);
        S.RoundedRectOutline(r, 8, 1.4f, ac.WithAlpha(0.28f * alpha), 5);
        S.Rect(r.X + 1, r.Y + 10, 3, 14, ac.WithAlpha(0.9f * alpha));
        if (title != null)
        {
            T.Draw(title, r.X + 14, r.Y + 9, 2, ac.WithAlpha(alpha));
            S.Rect(r.X + 12, r.Y + 29, r.W - 24, 1, ac.WithAlpha(0.22f * alpha));
        }
    }

    /// <summary>Horizontal progress bar. The fill uses a vertex-colour gradient.</summary>
    public void Bar(Rect r, float value, Rgba color)
    {
        value = MathUtils.Clamp01(value);
        S.RoundedRect(r, 3, new Rgba(1, 1, 1, 0.08f), 3);
        if (value > 0.002f)
        {
            float w = MathF.Max(4f, r.W * value);
            S.RoundedRectGradient(r.X, r.Y, w, r.H, 3, color.Scale(1.15f), color.Scale(0.7f), 3);
        }
        S.RoundedRectOutline(r, 3, 1f, new Rgba(1, 1, 1, 0.12f), 3);
    }

    public float Chip(float x, float y, string text, Rgba color, int scale = 1)
    {
        float w = TextRenderer.Measure(text, scale) + 14;
        float h = 7 * scale + 10;
        S.RoundedRect(x, y, w, h, 4, color.WithAlpha(0.18f), 3);
        S.RoundedRectOutline(x, y, w, h, 4, 1.2f, color.WithAlpha(0.8f), 3);
        T.Draw(text, x + 7, y + 5, scale, color);
        return w;
    }

    public void Pips(float x, float y, int count, int total, Rgba color, float size = 12f)
    {
        for (int i = 0; i < total; i++)
        {
            var c = i < count ? color : new Rgba(1, 1, 1, 0.12f);
            S.RoundedRect(x + i * (size + 4), y, size, size, 3, c, 3);
        }
    }

    public void Checkbox(float x, float y, float size, bool done, Rgba color)
    {
        S.RoundedRectOutline(x, y, size, size, 3, 1.6f, done ? color : ColorPalette.TextDim.WithAlpha(0.6f), 3);
        if (!done) return;
        S.RoundedRect(x + 3, y + 3, size - 6, size - 6, 2, color.WithAlpha(0.3f), 2);
        S.Line(new System.Numerics.Vector2(x + 4, y + size * 0.55f), new System.Numerics.Vector2(x + size * 0.42f, y + size - 4), 2.4f, color);
        S.Line(new System.Numerics.Vector2(x + size * 0.42f, y + size - 4), new System.Numerics.Vector2(x + size - 3, y + 4), 2.4f, color);
    }

    public void Stars(float cx, float cy, int count, int total, float size, float spacing, float time = 0f)
    {
        float startX = cx - (total - 1) * spacing * 0.5f;
        for (int i = 0; i < total; i++)
        {
            bool on = i < count;
            float x = startX + i * spacing;
            if (on)
            {
                S.Additive(true);
                S.Glow(x, cy, size * 1.8f, ColorPalette.Gold.WithAlpha(0.3f), 16);
                S.Additive(false);
            }
            S.Star(x, cy, size, size * 0.45f, 5, -MathF.PI / 2f + (on ? MathF.Sin(time * 2f + i) * 0.05f : 0f),
                on ? ColorPalette.Gold : new Rgba(1, 1, 1, 0.12f));
        }
    }

    public static string Clock(float seconds)
    {
        int s = Math.Max(0, (int)seconds);
        return $"{s / 60:00}:{s % 60:00}";
    }
}
