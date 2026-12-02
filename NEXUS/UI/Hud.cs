using NEXUS.Gameplay;
using NEXUS.Graphics;
using NEXUS.Input;
using NEXUS.Network;
using NEXUS.Simulation;
using NEXUS.Text;
using NEXUS.Utilities;
using Vec2 = System.Numerics.Vector2;

namespace NEXUS.UI;

/// <summary>All in-game panels: top bar, dashboard, node panel, actions, controls, objectives and log.</summary>
public sealed class Hud
{
    private readonly Ui _ui;
    private readonly NodeDetailsPanel _node = new();
    private readonly ActionPanel _actions = new();
    private readonly EventLogPanel _log = new();
    private readonly ObjectivesPanel _objectives = new();
    private readonly Vertex[] _line = new Vertex[SimulationManager.HistoryLength];
    private readonly Vertex[] _hostile = new Vertex[SimulationManager.HistoryLength];
    private readonly Vertex[] _fill = new Vertex[SimulationManager.HistoryLength * 2];

    public Hud(Ui ui)
    {
        _ui = ui;
        PauseButton = new Button(new Rect(1380, 10, 90, 40), "PAUSE") { Tooltip = "PAUSE THE MISSION (P)" };
        SettingsButton = new Button(new Rect(1480, 10, 110, 40), "SETTINGS");
    }

    public Button PauseButton { get; }
    public Button SettingsButton { get; }
    public bool PauseClicked { get; private set; }
    public bool SettingsClicked { get; private set; }
    public bool ShowDetails { get => _node.ShowDetails; set => _node.ShowDetails = value; }

    /// <summary>Text for the tooltip near the mouse (empty = none).</summary>
    public string Tooltip { get; private set; } = "";

    public void Update(float dt, InputManager input, GameController gc, bool active, Action<NodeAction> request)
    {
        PauseClicked = PauseButton.Update(dt, input, active);
        SettingsClicked = SettingsButton.Update(dt, input, active);
        _node.Update(dt, input, gc);
        _actions.Update(dt, input, gc, ShowDetails, request);
        if (!active) { Tooltip = ""; return; }

        Tooltip = _actions.HoveredTooltip();
        if (Tooltip.Length == 0) Tooltip = _node.HoveredTooltip();
        if (Tooltip.Length == 0 && PauseButton.IsHovered) Tooltip = PauseButton.Tooltip;
    }

    // ------------------------------------------------------------------ drawing

    public void Draw(GameController gc, float t, int hoverPacketId, Vec2 mouse)
    {
        DrawTopBar(gc, t);
        DrawDashboard(gc, t);
        _node.Draw(_ui, gc, t);
        _actions.Draw(_ui, gc);
        DrawControls();
        _objectives.Draw(_ui, gc, t);
        _log.Draw(_ui, gc);
        DrawHint(gc);
    }

    public void DrawOverlays(GameController gc, int hoverPacketId, Vec2 mouse)
    {
        if (hoverPacketId >= 0)
        {
            var p = gc.Sim.Packets.FindById(hoverPacketId);
            if (p != null)
            {
                string title = p.Inspected
                    ? (p.IsHostile ? "CONFIRMED HOSTILE" : "CLEAN PACKET")
                    : "UNKNOWN PACKET - CLICK TO INSPECT";
                var col = p.Inspected ? (p.IsHostile ? ColorPalette.Red : ColorPalette.Green) : ColorPalette.Text;
                DrawTooltip(mouse, title, $"#{p.Id}  {gc.Graph.Nodes[p.SourceId].Name} -> {gc.Graph.Nodes[p.DestinationId].Name}", col);
            }
        }
        else if (Tooltip.Length > 0)
        {
            DrawTooltip(mouse, Tooltip, null, ColorPalette.Text);
        }
    }

    private void DrawTooltip(Vec2 mouse, string title, string? sub, Rgba col)
    {
        int maxW = 330;
        var lines = PixelFont.Wrap(title, 2, maxW);
        float h = lines.Count * 20 + 14 + (sub != null ? 18 : 0);
        float w = 0;
        foreach (var l in lines) w = MathF.Max(w, TextRenderer.Measure(l, 2));
        if (sub != null) w = MathF.Max(w, TextRenderer.Measure(sub, 1));
        w += 24;
        float x = MathUtils.Clamp(mouse.X + 18, 4, UiLayout.Width - w - 4);
        float y = MathUtils.Clamp(mouse.Y + 22, 4, UiLayout.Height - h - 4);
        _ui.S.RoundedRect(x, y, w, h, 6, new Rgba(0.03f, 0.06f, 0.11f, 0.96f), 4);
        _ui.S.RoundedRectOutline(x, y, w, h, 6, 1.4f, col.WithAlpha(0.7f), 4);
        for (int i = 0; i < lines.Count; i++) _ui.T.Draw(lines[i], x + 12, y + 8 + i * 20, 2, col);
        if (sub != null) _ui.T.Draw(sub, x + 12, y + 10 + lines.Count * 20, 1, ColorPalette.TextDim);
    }

    // ------------------------------------------------------------------ top bar

    private void DrawTopBar(GameController gc, float t)
    {
        var s = _ui.S;
        var tx = _ui.T;
        var bar = UiLayout.TopBar;
        s.RectGradientV(0, 0, bar.W, bar.H, new Rgba(0.04f, 0.08f, 0.15f, 0.96f), new Rgba(0.03f, 0.06f, 0.11f, 0.96f));
        s.Rect(0, bar.H - 2, bar.W, 2, ColorPalette.Cyan.WithAlpha(0.28f));
        s.RectGradientH(0, bar.H - 2, 420, 2, ColorPalette.Cyan, ColorPalette.Cyan.WithAlpha(0f));

        // Slanted stripes (shear transform).
        for (int i = 0; i < 3; i++)
            s.SlantedBar(10 + i * 11, 14, 5, 32, -0.45f, ColorPalette.Cyan.WithAlpha(0.35f + 0.2f * MathF.Sin(t * 2f - i)));
        tx.Draw("NEXUS", 52, 16, 4, ColorPalette.Cyan, true);

        var m = gc.Mission;
        tx.Draw($"MISSION {m.Index:00}", 232, 10, 1, ColorPalette.TextDim);
        tx.Draw(TextRenderer.Truncate(m.Name.ToUpperInvariant(), 2, 400), 232, 24, 2, ColorPalette.Text);

        // Timer
        float remaining = m.TimeLimit > 0 ? m.TimeLimit - gc.Elapsed : -1f;
        tx.Draw(m.TimeLimit > 0 ? "TIME LEFT" : "TIME", 690, 10, 1, ColorPalette.TextDim);
        var timeCol = remaining >= 0 && remaining < 30f ? ColorPalette.Red : ColorPalette.Text;
        tx.Draw(Ui.Clock(m.TimeLimit > 0 ? remaining : gc.Elapsed), 690, 22, 3, timeCol, true);

        // Status pills
        string status = gc.NetworkStatus;
        var statusCol = status == "SECURE" ? ColorPalette.Green : status == "DEGRADED" ? ColorPalette.Amber : status == "AT RISK" ? ColorPalette.ForThreatLevel(ThreatLevel.High) : ColorPalette.Red;
        Pill(850, "NETWORK", status, statusCol);
        var level = gc.Sim.ThreatLevel;
        Pill(1030, "THREAT LEVEL", level.ToString().ToUpperInvariant(), ColorPalette.ForThreatLevel(level));
        Pill(1210, "SCORE", gc.Score.Score.ToString(), ColorPalette.Gold);

        if (gc.Score.LastDeltaAge < 2f && gc.Score.LastDelta != 0)
        {
            float a = 1f - gc.Score.LastDeltaAge / 2f;
            string d = (gc.Score.LastDelta > 0 ? "+" : "") + gc.Score.LastDelta;
            tx.Draw(d, 1296, 10 - gc.Score.LastDeltaAge * 0, 2, (gc.Score.LastDelta > 0 ? ColorPalette.Green : ColorPalette.Red).WithAlpha(a));
        }

        PauseButton.Draw(_ui);
        SettingsButton.Draw(_ui);
    }

    private void Pill(float x, string label, string value, Rgba col)
    {
        var s = _ui.S;
        s.RoundedRect(x, 8, 168, 44, 6, col.WithAlpha(0.1f), 4);
        s.RoundedRectOutline(x, 8, 168, 44, 6, 1.3f, col.WithAlpha(0.55f), 4);
        _ui.T.Draw(label, x + 10, 14, 1, ColorPalette.TextDim);
        _ui.T.Draw(TextRenderer.Truncate(value, 2, 148), x + 10, 28, 2, col);
    }

    // ------------------------------------------------------------------ dashboard

    private void DrawDashboard(GameController gc, float t)
    {
        var r = UiLayout.Dashboard;
        var sim = gc.Sim;
        _ui.Panel(r, "NETWORK DASHBOARD", ColorPalette.Cyan);
        var tx = _ui.T;
        float x = r.X + 14, lw = 98, bw = r.W - 28 - lw - 56;

        float y = r.Y + 38;
        float nh = sim.NetworkHealth;
        tx.Draw("HEALTH", x, y, 2, ColorPalette.TextDim);
        _ui.Bar(new Rect(x + lw, y + 2, bw, 11), nh / 100f, ColorPalette.ForHealth(nh));
        tx.DrawRight($"{nh:0}%", r.Right - 14, y, 2, ColorPalette.Text);

        y += 22;
        tx.Draw("ENERGY", x, y, 2, ColorPalette.TextDim);
        _ui.Bar(new Rect(x + lw, y + 2, bw, 11), sim.Energy / SimulationManager.MaxEnergy, ColorPalette.Blue);
        tx.DrawRight($"{sim.Energy:0}", r.Right - 14, y, 2, ColorPalette.Text);

        y += 22;
        tx.Draw("MISSION", x, y, 2, ColorPalette.TextDim);
        _ui.Bar(new Rect(x + lw, y + 2, bw, 11), gc.Mission.Progress, ColorPalette.Green);
        tx.DrawRight($"{gc.Mission.Progress * 100f:0}%", r.Right - 14, y, 2, ColorPalette.Text);

        // Counters come straight from the simulation state.
        var g = gc.Graph;
        int total = g.Nodes.Count;
        int secure = g.CountState(NodeState.Secure);
        int comp = g.CountState(NodeState.Compromised);
        int known = 0;
        foreach (var th in sim.Threats.Threats)
            if (th.IsLive && (th.State == ThreatState.Detected ||
                (th.Activated && g.Nodes[th.TargetNodeId].State is NodeState.Warning or NodeState.Compromised))) known++;

        y += 26;
        float c2 = x + 190;
        tx.Draw($"THREATS {known}", x, y, 2, known > 0 ? ColorPalette.Red : ColorPalette.Text);
        tx.Draw($"SECURE {secure}/{total}", c2, y, 2, ColorPalette.Green);
        y += 20;
        tx.Draw($"COMPROMISED {comp}", x, y, 2, comp > 0 ? ColorPalette.Red : ColorPalette.Text);
        tx.Draw($"PACKETS {sim.Packets.ActiveCount}", c2, y, 2, ColorPalette.Cyan);

        DrawChart(new Rect(x, y + 28, r.W - 28, r.Bottom - (y + 28) - 10), sim);
    }

    private void DrawChart(Rect c, SimulationManager sim)
    {
        var s = _ui.S;
        s.RoundedRect(c, 4, new Rgba(0, 0, 0, 0.25f), 3);
        int n = SimulationManager.HistoryLength;
        float max = 8f;
        for (int i = 0; i < n; i++) max = MathF.Max(max, sim.ActivityHistory[i]);

        var cyan = ColorPalette.Cyan;
        var red = ColorPalette.Red;
        for (int i = 0; i < n; i++)
        {
            float px = c.X + 4 + (c.W - 8) * i / (n - 1);
            float ay = c.Bottom - 4 - (c.H - 8) * (sim.ActivityHistory[i] / max);
            float hy = c.Bottom - 4 - (c.H - 8) * (sim.HostileHistory[i] / max);
            _fill[2 * i] = new Vertex(px, c.Bottom - 4, cyan.WithAlpha(0f));
            _fill[2 * i + 1] = new Vertex(px, ay, cyan.WithAlpha(0.35f));
            _line[i] = new Vertex(px, ay, cyan);
            _hostile[i] = new Vertex(px, hy, red);
        }
        s.Primitives.TriangleStrip(_fill);   // gradient area under the curve
        s.Primitives.LineStrip(_line);       // traffic curve
        s.Primitives.LineStrip(_hostile);    // hostile traffic curve
        _ui.T.Draw("TRAFFIC", c.X + 6, c.Y + 4, 1, ColorPalette.TextDim);
        _ui.T.DrawRight("HOSTILE", c.Right - 6, c.Y + 4, 1, ColorPalette.Red);
    }

    // ------------------------------------------------------------------ controls + hint

    private void DrawControls()
    {
        var r = UiLayout.ControlsPanel;
        _ui.Panel(r, "CONTROLS", ColorPalette.Violet);
        string[] lines =
        {
            "MOUSE: CLICK NODE TO SELECT, PACKET TO INSPECT",
            "1-5: SCAN ISOLATE RESTORE FIREWALL DETAILS",
            "WHEEL: ZOOM  RIGHT DRAG: PAN  F: RESET VIEW",
            "P / ESC: PAUSE  R: RESTART  M: MUTE  F11: FULLSCREEN",
        };
        for (int i = 0; i < lines.Length; i++)
            _ui.T.Draw(lines[i], r.X + 14, r.Y + 36 + i * 15, 1, ColorPalette.Text.WithAlpha(0.85f));
    }

    private void DrawHint(GameController gc)
    {
        if (gc.Status != GameStatus.Running || string.IsNullOrEmpty(gc.Mission.Hint)) return;
        var lines = PixelFont.Wrap(gc.Mission.Hint, 2, 1040);
        float h = lines.Count * 20 + 16;
        var r = new Rect(14, 68, 1172, h);
        _ui.S.RoundedRect(r, 6, new Rgba(0.03f, 0.07f, 0.13f, 0.82f), 4);
        _ui.S.RoundedRectOutline(r, 6, 1.2f, ColorPalette.Amber.WithAlpha(0.5f), 4);
        _ui.Chip(r.X + 8, r.Y + (h - 24) * 0.5f, "HINT", ColorPalette.Amber, 1);
        for (int i = 0; i < lines.Count; i++)
            _ui.T.Draw(lines[i], r.X + 74, r.Y + 8 + i * 20, 2, ColorPalette.Text);
    }

    public void DrawBanner(string text, float age, Rgba color)
    {
        if (age > 3f) return;
        float a = MathUtils.Clamp01(MathF.Min(age / 0.2f, (3f - age) / 0.5f));
        float w = TextRenderer.Measure(text, 3) + 60;
        float x = UiLayout.NetView.CenterX - w * 0.5f, y = 140 - (1f - a) * 14f;
        _ui.S.RoundedRect(x, y, w, 52, 8, new Rgba(0.02f, 0.05f, 0.09f, 0.92f * a), 5);
        _ui.S.RoundedRectOutline(x, y, w, 52, 8, 1.6f, color.WithAlpha(a), 5);
        _ui.T.DrawCentered(text, x + w * 0.5f, y + 15, 3, color.WithAlpha(a), true);
    }

    public void DrawAlertFlash(float strength)
    {
        if (strength <= 0.01f) return;
        var edge = ColorPalette.Red.WithAlpha(0.35f * strength);
        var none = ColorPalette.Red.WithAlpha(0f);
        var net = UiLayout.NetView;
        _ui.S.Additive(true);
        _ui.S.RectGradientH(net.X, net.Y, 90, net.H, edge, none);
        _ui.S.RectGradientH(net.Right - 90, net.Y, 90, net.H, none, edge);
        _ui.S.RectGradientV(net.X, net.Y, net.W, 70, edge, none);
        _ui.S.RectGradientV(net.X, net.Bottom - 70, net.W, 70, none, edge);
        _ui.S.Additive(false);
    }
}
