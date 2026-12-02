using NEXUS.Core;
using NEXUS.Gameplay;
using NEXUS.Graphics;
using NEXUS.Utilities;

namespace NEXUS.UI;

/// <summary>Pause menu drawn over the frozen game.</summary>
public sealed class PauseOverlay
{
    private readonly AppServices _s;
    private readonly Button _resume, _restart, _settings, _menu;
    private float _age;

    public PauseOverlay(AppServices s)
    {
        _s = s;
        float x = 580, w = 440, h = 56;
        _resume = new Button(new Rect(x, 360, w, h), "RESUME", ButtonStyle.Primary) { Hotkey = "P" };
        _restart = new Button(new Rect(x, 428, w, h), "RESTART MISSION") { Hotkey = "R" };
        _settings = new Button(new Rect(x, 496, w, h), "SETTINGS");
        _menu = new Button(new Rect(x, 564, w, h), "MAIN MENU", ButtonStyle.Danger);
    }

    public Action? OnResume, OnRestart, OnSettings, OnMenu;

    public void Show() => _age = 0f;

    public void Update(float dt)
    {
        _age += dt;
        bool input = _age > 0.12f;
        if (_resume.Update(dt, _s.Input, input)) OnResume?.Invoke();
        else if (_restart.Update(dt, _s.Input, input)) OnRestart?.Invoke();
        else if (_settings.Update(dt, _s.Input, input)) OnSettings?.Invoke();
        else if (_menu.Update(dt, _s.Input, input)) OnMenu?.Invoke();
    }

    public void Draw()
    {
        float e = MathUtils.EaseOutCubic(_age / 0.25f);
        var s = _s.Shapes;
        s.Rect(0, 0, UiLayout.Width, UiLayout.Height, new Rgba(0.01f, 0.02f, 0.05f, 0.72f * e));
        var panel = new Rect(540, 250 + (1f - e) * 20f, 520, 440);
        _s.Ui.Panel(panel, null, ColorPalette.Cyan, e);
        s.CornerBrackets(panel.Inflate(-8), 20, 2f, ColorPalette.Cyan.WithAlpha(0.7f * e));
        _s.Text.DrawCentered("PAUSED", panel.CenterX, panel.Y + 40, 6, ColorPalette.Text.WithAlpha(e), true);
        _s.Text.DrawCentered("THE SIMULATION IS FROZEN", panel.CenterX, panel.Y + 100, 2, ColorPalette.TextDim.WithAlpha(e));
        foreach (var b in new[] { _resume, _restart, _settings, _menu }) b.Draw(_s.Ui, e);
    }
}

/// <summary>Mission completion / failure screen with score, stars and statistics.</summary>
public sealed class ResultOverlay
{
    private readonly AppServices _s;
    private readonly Button _next, _retry, _menu;
    private float _age;
    private GameController? _gc;

    public ResultOverlay(AppServices s)
    {
        _s = s;
        float y = 770, w = 300, h = 56;
        _next = new Button(new Rect(310, y, w, h), "NEXT MISSION", ButtonStyle.Primary);
        _retry = new Button(new Rect(650, y, w, h), "RETRY");
        _menu = new Button(new Rect(990, y, w, h), "MAIN MENU", ButtonStyle.Danger);
    }

    public Action? OnNext, OnRetry, OnMenu;

    public void Show(GameController gc)
    {
        _gc = gc;
        _age = 0f;
    }

    private bool HasNext => _gc != null && _gc.Status == GameStatus.Won && _gc.Mission.Index < MissionCatalog.Count;

    public void Update(float dt)
    {
        _age += dt;
        bool input = _age > 0.6f;
        _next.Visible = HasNext;
        if (_next.Update(dt, _s.Input, input)) OnNext?.Invoke();
        else if (_retry.Update(dt, _s.Input, input)) OnRetry?.Invoke();
        else if (_menu.Update(dt, _s.Input, input)) OnMenu?.Invoke();
    }

    public void Draw()
    {
        if (_gc?.Result == null) return;
        var r = _gc.Result;
        float t = _s.Time.Time;
        float e = MathUtils.EaseOutCubic(_age / 0.4f);
        var s = _s.Shapes;
        var tx = _s.Text;
        var col = r.Won ? ColorPalette.Green : ColorPalette.Red;

        s.Rect(0, 0, UiLayout.Width, UiLayout.Height, new Rgba(0.01f, 0.02f, 0.05f, 0.82f * e));
        var panel = new Rect(260, 90 + (1f - e) * 30f, 1080, 720);
        _s.Ui.Panel(panel, null, col, e);
        s.CornerBrackets(panel.Inflate(-8), 24, 2.5f, col.WithAlpha(0.8f * e));

        s.Additive(true);
        s.Glow(panel.CenterX, panel.Y + 80, 260, col.WithAlpha(0.12f * e), 40);
        s.Additive(false);
        tx.DrawCentered(r.Won ? "MISSION COMPLETE" : "MISSION FAILED", panel.CenterX, panel.Y + 40, 6, col.WithAlpha(e), true);
        tx.DrawCentered(_gc.Mission.Name.ToUpperInvariant(), panel.CenterX, panel.Y + 100, 3, ColorPalette.Text.WithAlpha(e));
        if (!r.Won) tx.DrawCentered(r.FailReason, panel.CenterX, panel.Y + 140, 2, ColorPalette.Red.WithAlpha(e));

        int shown = r.Won ? r.Stars : 0;
        _s.Ui.Stars(panel.CenterX, panel.Y + 205, shown, 3, 30f, 90f, t);

        // Animated score count-up.
        int score = (int)(r.Score * MathUtils.Clamp01((_age - 0.3f) / 1.0f));
        tx.DrawCentered("SCORE", panel.CenterX, panel.Y + 262, 2, ColorPalette.TextDim.WithAlpha(e));
        tx.DrawCentered(score.ToString(), panel.CenterX, panel.Y + 286, 6, ColorPalette.Gold.WithAlpha(e), true);

        (string, string)[] rows =
        {
            ("TIME", Ui.Clock(r.TimeSeconds)),
            ("NETWORK HEALTH", $"{r.NetworkHealth:0}%"),
            ("OBJECTIVES", $"{r.ObjectivesDone}/{r.ObjectivesTotal}"),
            ("THREATS FOUND", r.Detections.ToString()),
            ("THREATS CONTAINED", r.CorrectIsolations.ToString()),
            ("NODES RESTORED", r.Restores.ToString()),
            ("PACKETS BLOCKED", r.PacketsBlocked.ToString()),
            ("PACKETS INSPECTED", r.Inspections.ToString()),
        };
        for (int i = 0; i < rows.Length; i++)
        {
            int col2 = i / 4, row = i % 4;
            float x = panel.X + 130 + col2 * 480, y = panel.Y + 400 + row * 52;
            s.RoundedRect(x - 14, y - 10, 420, 40, 5, new Rgba(1, 1, 1, 0.04f * e), 3);
            tx.Draw(rows[i].Item1, x, y, 2, ColorPalette.TextDim.WithAlpha(e));
            tx.DrawRight(rows[i].Item2, x + 392, y, 2, ColorPalette.Text.WithAlpha(e));
        }

        if (_next.Visible) _next.Draw(_s.Ui, e);
        _retry.Draw(_s.Ui, e);
        _menu.Draw(_s.Ui, e);
    }
}
