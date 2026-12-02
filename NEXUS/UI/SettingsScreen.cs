using NEXUS.Core;
using NEXUS.Utilities;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace NEXUS.UI;

public sealed class SettingsScreen : Screen
{
    private readonly Button[] _toggles = new Button[8];
    private readonly Button _back = new(new Rect(540, 520, 520, 54), "BACK", ButtonStyle.Primary);

    public SettingsScreen(AppServices services) : base(services)
    {
        for (int i = 0; i < _toggles.Length; i++)
            _toggles[i] = new Button(new Rect(290 + (i / 4) * 540, 170 + (i % 4) * 70, 500, 54), "");
    }

    public override void OnEnter()
    {
        base.OnEnter();
        Refresh();
    }

    private void Refresh()
    {
        var c = S.Store.Settings;
        _toggles[0].Label = $"PARTICLES: {OnOff(c.Particles)}";
        _toggles[1].Label = $"ANIMATED GRID: {OnOff(c.AnimatedGrid)}";
        _toggles[2].Label = $"SHOW FPS: {OnOff(c.ShowFps)}";
        _toggles[3].Label = $"VSYNC: {OnOff(c.VSync)}";
        _toggles[4].Label = $"FULLSCREEN: {OnOff(c.Fullscreen)}";
        _toggles[5].Label = $"UNLOCK ALL MISSIONS: {OnOff(c.UnlockAll)}";
        _toggles[6].Label = $"MUSIC VOLUME: {c.MusicVolume * 100f:0}%";
        _toggles[7].Label = $"SFX VOLUME: {c.SfxVolume * 100f:0}%";
    }

    private static string OnOff(bool v) => v ? "ON" : "OFF";

    /// <summary>Volume steps 0, 20, 40 ... 100 percent, wrapping around.</summary>
    private static float NextVolume(float v) => ((int)MathF.Round(v * 5f) + 1) % 6 / 5f;

    public override void Update(float dt)
    {
        base.Update(dt);
        bool input = Age > 0.2f;
        float d = S.Time.Delta;
        var c = S.Store.Settings;

        for (int i = 0; i < _toggles.Length; i++)
        {
            if (!_toggles[i].Update(d, S.Input, input)) continue;
            switch (i)
            {
                case 0: c.Particles = !c.Particles; break;
                case 1: c.AnimatedGrid = !c.AnimatedGrid; break;
                case 2: c.ShowFps = !c.ShowFps; break;
                case 3: c.VSync = !c.VSync; break;
                case 4: c.Fullscreen = !c.Fullscreen; break;
                case 5: c.UnlockAll = !c.UnlockAll; break;
                case 6: c.MusicVolume = NextVolume(c.MusicVolume); break;
                case 7: c.SfxVolume = NextVolume(c.SfxVolume); break;
            }
            S.Store.Save();
            S.Window.ApplyWindowSettings();
            Refresh();
        }

        if (_back.Update(d, S.Input, input) || S.Input.KeyPressed(Keys.Escape))
        {
            var ret = S.Scene.SettingsReturn;
            S.Scene.GoTo(ret, instant: ret == GameState.Paused);
        }
    }

    public override void Draw()
    {
        S.Background.Draw(S.Time.Time, S.Store.Settings.AnimatedGrid);
        S.Text.Draw("SETTINGS", 60, 52, 5, ColorPalette.Text, true);
        S.Shapes.SlantedBar(0, 0, 300, 6, -2.5f, ColorPalette.Cyan.WithAlpha(0.6f));
        S.Text.DrawCentered("CHANGES ARE SAVED AUTOMATICALLY", 800, 130, 2, ColorPalette.TextDim);

        for (int i = 0; i < _toggles.Length; i++)
        {
            float e = Entrance(i, 0.06f, 0.3f);
            _toggles[i].Draw(S.Ui, e, (1f - e) * -60f);
        }
        _back.Draw(S.Ui);
    }
}
