using NEXUS.Core;
using NEXUS.Gameplay;
using NEXUS.Graphics;
using NEXUS.Utilities;
using Vec2 = System.Numerics.Vector2;

namespace NEXUS.UI;

public sealed class MainMenuScreen : Screen
{
    private const float RingX = 1110f, RingY = 455f;

    private readonly Button _start, _missions, _howTo, _settings, _exit;
    private readonly Button[] _all;
    private readonly Vec2[] _base = new Vec2[26];
    private readonly Vertex[] _ticks = new Vertex[72 * 2];

    public MainMenuScreen(AppServices services) : base(services)
    {
        float x = 140, y = 430, w = 380, h = 54, step = 68;
        _start = new Button(new Rect(x, y, w, h), "START SIMULATION", ButtonStyle.Primary);
        _missions = new Button(new Rect(x, y + step, w, h), "MISSION SELECT");
        _howTo = new Button(new Rect(x, y + step * 2, w, h), "HOW TO PLAY");
        _settings = new Button(new Rect(x, y + step * 3, w, h), "SETTINGS");
        _exit = new Button(new Rect(x, y + step * 4, w, h), "EXIT", ButtonStyle.Danger);
        _all = new[] { _start, _missions, _howTo, _settings, _exit };

        var rng = new Random(21);
        for (int i = 0; i < _base.Length; i++)
            _base[i] = new Vec2(640 + rng.NextSingle() * 920, 90 + rng.NextSingle() * 730);

        var c = ColorPalette.Cyan.WithAlpha(0.35f);
        for (int i = 0; i < 72; i++)
        {
            float a = i * MathUtils.Tau / 72f;
            float r0 = 312f, r1 = i % 6 == 0 ? 332f : 322f;
            _ticks[i * 2] = new Vertex(RingX + MathF.Cos(a) * r0, RingY + MathF.Sin(a) * r0, c);
            _ticks[i * 2 + 1] = new Vertex(RingX + MathF.Cos(a) * r1, RingY + MathF.Sin(a) * r1, c);
        }
    }

    public override void Update(float dt)
    {
        base.Update(dt);
        bool input = Age > 0.3f;
        float d = S.Time.Delta;
        if (_start.Update(d, S.Input, input))
        {
            int next = 1;
            for (int i = 1; i <= MissionCatalog.Count; i++)
            {
                if (!S.Store.IsUnlocked(i)) break;
                next = i;
                if (!S.Store.Get(i).Completed) break;
            }
            S.Scene.StartMission(next);
        }
        else if (_missions.Update(d, S.Input, input)) S.Scene.GoTo(GameState.MissionSelect);
        else if (_howTo.Update(d, S.Input, input)) S.Scene.GoTo(GameState.HowToPlay);
        else if (_settings.Update(d, S.Input, input)) S.Scene.OpenSettings(GameState.MainMenu);
        else if (_exit.Update(d, S.Input, input)) S.Window.RequestExit();
    }

    public override void Draw()
    {
        float t = S.Time.Time;
        var s = S.Shapes;
        S.Background.Draw(t, S.Store.Settings.AnimatedGrid);

        DrawRing(t);
        DrawConstellation(t);
        DrawLogo(t);

        for (int i = 0; i < _all.Length; i++)
        {
            float e = Entrance(i, 0.08f, 0.4f);
            _all[i].Draw(S.Ui, e, (1f - e) * -90f);
        }

        int done = 0;
        for (int i = 1; i <= MissionCatalog.Count; i++) if (S.Store.Get(i).Completed) done++;
        S.Text.Draw($"MISSIONS COMPLETED: {done}/{MissionCatalog.Count}", 140, 790, 2, ColorPalette.TextDim);
        S.Text.Draw("NEXUS V1.0  //  COMPUTER GRAPHICS PROJECT  //  C# + OPENTK + OPENGL 3.3", 24, 876, 1, ColorPalette.TextDim.WithAlpha(0.7f));
        s.SlantedBar(0, 0, 340, 6, -2.5f, ColorPalette.Cyan.WithAlpha(0.6f));
    }

    private void DrawLogo(float t)
    {
        var s = S.Shapes;
        var tx = S.Text;
        float glitch = MathF.Pow(MathF.Max(0f, MathF.Sin(t * 1.3f)), 24f);
        float off = 2f + 12f * glitch;

        s.Additive(true);
        tx.Draw("NEXUS", 140 - off, 150, 14, ColorPalette.Magenta.WithAlpha(0.45f));
        tx.Draw("NEXUS", 140 + off, 150, 14, ColorPalette.Cyan.WithAlpha(0.45f));
        s.Additive(false);
        tx.Draw("NEXUS", 140, 150, 14, ColorPalette.Text);

        tx.Draw("CYBERSECURITY NETWORK DEFENSE SIMULATOR", 146, 280, 3, ColorPalette.Cyan);
        s.RectGradientH(146, 318, 700, 3, ColorPalette.Cyan.WithAlpha(0.9f), ColorPalette.Cyan.WithAlpha(0f));
        tx.Draw("DETECT THE THREAT. CONTAIN THE DAMAGE. RESTORE THE NETWORK.", 146, 340, 2, ColorPalette.TextDim);
    }

    private void DrawRing(float t)
    {
        var s = S.Shapes;
        s.DashedRing(RingX, RingY, 300, 40, 0.5f, t * 0.15f, 2f, ColorPalette.Cyan.WithAlpha(0.35f));
        s.Ring(RingX, RingY, 252, 1.5f, ColorPalette.Cyan.WithAlpha(0.18f), 80);
        s.DashedRing(RingX, RingY, 205, 12, 0.6f, -t * 0.3f, 3f, ColorPalette.Violet.WithAlpha(0.5f));
        s.RegularPolygon(RingX, RingY, 150, 6, t * 0.2f, ColorPalette.Cyan.WithAlpha(0.5f), false);
        s.RegularPolygon(RingX, RingY, 120, 6, -t * 0.25f, ColorPalette.Blue.WithAlpha(0.5f), false);
        s.Primitives.Lines(_ticks);

        s.Additive(true);
        s.Arc(RingX, RingY, 276, t * 0.8f, t * 0.8f + 1.2f, 4f, ColorPalette.Cyan.WithAlpha(0.55f));
        s.Glow(RingX, RingY, 140, ColorPalette.Cyan.WithAlpha(0.16f), 36);
        s.Additive(false);

        float pulse = 62f + 4f * MathF.Sin(t * 2f);
        s.RegularPolygon(RingX, RingY, pulse, 6, MathF.PI / 6f, ColorPalette.PanelDark);
        s.RegularPolygon(RingX, RingY, pulse, 6, MathF.PI / 6f, ColorPalette.Cyan, false);
        S.Text.DrawCentered("N", RingX, RingY - 28, 8, ColorPalette.Cyan, true);
    }

    private void DrawConstellation(float t)
    {
        var s = S.Shapes;
        var pos = new Vec2[_base.Length];
        for (int i = 0; i < pos.Length; i++)
            pos[i] = _base[i] + new Vec2(MathF.Sin(t * 0.3f + i) * 18f, MathF.Cos(t * 0.25f + i * 1.3f) * 14f);

        int pair = 0;
        for (int i = 0; i < pos.Length; i++)
        {
            for (int j = i + 1; j < pos.Length; j++)
            {
                float d = Vec2.Distance(pos[i], pos[j]);
                if (d > 230f) continue;
                s.ThinLine(pos[i], pos[j], ColorPalette.Cyan.WithAlpha(0.22f * (1f - d / 230f)));
                if (pair++ % 4 == 0)
                {
                    float f = (t * 0.25f + i * 0.13f) % 1f;
                    Vec2 p = Vec2.Lerp(pos[i], pos[j], f);
                    s.Additive(true);
                    s.Dot(p.X, p.Y, (pair % 8 == 0 ? ColorPalette.Amber : ColorPalette.Cyan).WithAlpha(0.8f), 4f);
                    s.Additive(false);
                }
            }
        }
        for (int i = 0; i < pos.Length; i++)
            s.Dot(pos[i].X, pos[i].Y, (i % 5 == 0 ? ColorPalette.Violet : ColorPalette.Cyan).WithAlpha(0.75f), 5f);
    }
}
