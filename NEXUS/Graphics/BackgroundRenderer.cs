using NEXUS.Utilities;
using Vec2 = System.Numerics.Vector2;

namespace NEXUS.Graphics;

/// <summary>Full-screen cyber background: gradient, sliding grid, drifting dust, scan band and vignette.</summary>
public sealed class BackgroundRenderer
{
    private const float GridStep = 50f;

    private readonly ShapeRenderer _s;
    private readonly Vec2[] _dust = new Vec2[150];
    private readonly float[] _phase = new float[150];
    private readonly Vertex[] _grid;

    public BackgroundRenderer(ShapeRenderer shapes)
    {
        _s = shapes;
        var rng = new Random(5);
        for (int i = 0; i < _dust.Length; i++)
        {
            _dust[i] = new Vec2(rng.NextSingle() * UiLayout.Width, rng.NextSingle() * UiLayout.Height);
            _phase[i] = rng.NextSingle() * MathUtils.Tau;
        }
        int cols = (int)(UiLayout.Width / GridStep) + 3;
        int rows = (int)(UiLayout.Height / GridStep) + 3;
        _grid = new Vertex[(cols + rows) * 2];
    }

    public void Draw(float t, bool animatedGrid)
    {
        float W = UiLayout.Width, H = UiLayout.Height;
        _s.RectGradientV(0, 0, W, H, ColorPalette.BackgroundTop, ColorPalette.Background);

        // Grid: GL_LINES. The whole grid is moved with a translation matrix, not by editing vertices.
        float ox = animatedGrid ? (t * 8f) % GridStep : 0f;
        float oy = animatedGrid ? (t * 5f) % GridStep : 0f;
        int n = 0;
        int cols = (int)(W / GridStep) + 3, rows = (int)(H / GridStep) + 3;
        for (int i = 0; i < cols; i++)
        {
            float x = (i - 1) * GridStep;
            var c = ColorPalette.Cyan.WithAlpha(i % 4 == 0 ? 0.09f : 0.04f);
            _grid[n++] = new Vertex(x, -GridStep, c);
            _grid[n++] = new Vertex(x, H + GridStep, c);
        }
        for (int j = 0; j < rows; j++)
        {
            float y = (j - 1) * GridStep;
            var c = ColorPalette.Cyan.WithAlpha(j % 4 == 0 ? 0.09f : 0.04f);
            _grid[n++] = new Vertex(-GridStep, y, c);
            _grid[n++] = new Vertex(W + GridStep, y, c);
        }
        _s.Push(Transform.Translation(ox, oy));
        _s.Primitives.Lines(_grid.AsSpan(0, n));
        _s.Pop();

        _s.Additive(true);

        // Dust: GL_POINTS, twinkling and drifting upward.
        for (int i = 0; i < _dust.Length; i++)
        {
            float speed = 6f + (i % 5) * 3f;
            float y = ((_dust[i].Y - t * speed) % H + H) % H;
            float x = _dust[i].X + MathF.Sin(t * 0.2f + _phase[i]) * 10f;
            float a = 0.10f + 0.16f * (0.5f + 0.5f * MathF.Sin(t * 1.5f + _phase[i]));
            _s.Dot(x, y, (i % 7 == 0 ? ColorPalette.Violet : ColorPalette.Cyan).WithAlpha(a), 2.4f);
        }

        // Scan band.
        float by = (t * 70f) % (H + 240f) - 120f;
        _s.RectGradientV(0, by, W, 60, ColorPalette.Cyan.WithAlpha(0f), ColorPalette.Cyan.WithAlpha(0.035f));
        _s.RectGradientV(0, by + 60, W, 60, ColorPalette.Cyan.WithAlpha(0.035f), ColorPalette.Cyan.WithAlpha(0f));
        _s.Additive(false);

        // Vignette.
        var dark = new Rgba(0.02f, 0.03f, 0.06f, 0.6f);
        var clear = dark.WithAlpha(0f);
        _s.RectGradientH(0, 0, 160, H, dark, clear);
        _s.RectGradientH(W - 160, 0, 160, H, clear, dark);
        _s.RectGradientV(0, 0, W, 110, dark, clear);
        _s.RectGradientV(0, H - 110, W, 110, clear, dark);
    }
}
