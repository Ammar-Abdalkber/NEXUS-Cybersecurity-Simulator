using NEXUS.Gameplay;
using NEXUS.Network;
using NEXUS.Simulation;
using NEXUS.Utilities;
using Vec2 = System.Numerics.Vector2;

namespace NEXUS.Graphics;

public sealed partial class NetworkSceneRenderer
{
    private static readonly Rgba Dark = new(0.04f, 0.08f, 0.14f, 0.96f);
    private static readonly float[] Latitudes = { -0.5f, 0f, 0.5f };

    private void DrawNode(GameController gc, NetworkNode n, NodeVisual v, float t, bool hovered)
    {
        if (v.Appear <= 0f) return;

        float r = n.Radius;
        float dim = n.State switch { NodeState.Offline => 0.35f, NodeState.Isolated => 0.6f, NodeState.Restoring => 0.75f, _ => 1f };
        Rgba stateCol = ColorPalette.ForState(n.State);
        Rgba accent = n.State is NodeState.Offline or NodeState.Isolated ? stateCol : ColorPalette.ForType(n.Type);
        v.Accent = accent.WithAlpha(dim);

        float pulse = 1f + (n.Type == NodeType.CoreServer ? 0.05f : 0.03f) * MathF.Sin(t * 2.2f + n.AnimationPhase);
        float appear = MathUtils.EaseOutCubic(v.Appear);
        float sc = pulse * (1f + 0.07f * v.Hover) * (0.5f + 0.5f * appear);

        // Model matrix = Scale * Translation: pulse about the node centre, then move to its place.
        _s.Push(Transform.Scale(sc) * Transform.Translation(n.Position.X, n.Position.Y));

        // Soft glow.
        _s.Additive(true);
        float glow = 0.2f * dim + 0.08f * v.Hover;
        if (n.State == NodeState.Compromised) glow += 0.12f + 0.1f * MathF.Sin(t * 9f + n.AnimationPhase);
        _s.Glow(0, 0, r * 2.4f, (n.State == NodeState.Compromised ? ColorPalette.Red : accent).WithAlpha(glow), 30);
        _s.Additive(false);

        // Slow rotating dashed outer ring.
        _s.DashedRing(0, 0, r + 16f, 14, 0.5f, t * 0.4f * (n.Id % 2 == 0 ? 1f : -1f), 1.6f, accent.WithAlpha(0.4f * dim));

        // Reflection demo: mirrored halves of a small chevron ornament on both sides of the node.
        for (int side = 0; side < 2; side++)
        {
            _s.Push(Transform.Reflection(side == 1, false) * Transform.Translation(-(r + 26f), 0f));
            _s.Triangle(new Vec2(0, -5), new Vec2(0, 5), new Vec2(-6, 0), accent.WithAlpha(0.35f * dim));
            _s.Pop();
        }

        DrawBody(n, v, t, r, dim, accent, stateCol);

        // Health ring.
        _s.Ring(0, 0, r + 9f, 2.5f, new Rgba(1, 1, 1, 0.07f), 40);
        if (n.Health > 0.5f)
            _s.Arc(0, 0, r + 9f, -MathF.PI / 2f, -MathF.PI / 2f + MathUtils.Tau * n.Health / 100f, 2.5f,
                ColorPalette.ForHealth(n.Health).WithAlpha(0.95f));

        // Status LED.
        _s.Additive(true);
        _s.Glow(r * 0.78f, -r * 0.78f, 11f, stateCol.WithAlpha(0.6f), 14);
        _s.Additive(false);
        _s.Circle(r * 0.78f, -r * 0.78f, 5f, stateCol, 14);

        DrawOverlays(gc, n, v, t, r, stateCol, hovered);
        _s.Pop();

        // Label is drawn without the pulse scale so the pixel text stays crisp.
        _s.Push(Transform.Translation(n.Position.X, n.Position.Y));
        Rgba labelCol = n.Selected ? ColorPalette.Cyan : ColorPalette.Text.WithAlpha(0.88f * MathF.Max(dim, 0.6f));
        _t.DrawCentered(n.Name, 0, r + 24f, 2, labelCol, true);
        if (n.State == NodeState.Isolated) _t.DrawCentered("ISOLATED", 0, r + 42f, 1, ColorPalette.Isolated);
        else if (n.State == NodeState.Offline) _t.DrawCentered("OFFLINE", 0, r + 42f, 1, ColorPalette.Offline);
        else if (n.Type == NodeType.Firewall)
            _t.DrawCentered(n.FirewallOverloaded ? "OVERLOADED" : n.FirewallActive ? "ACTIVE" : "DISABLED", 0, r + 42f, 1,
                n.FirewallOverloaded ? ColorPalette.Red : n.FirewallActive ? ColorPalette.Green : ColorPalette.Offline);
        _s.Pop();
    }

    // ------------------------------------------------------------------ icons

    private void DrawBody(NetworkNode n, NodeVisual v, float t, float r, float dim, Rgba accent, Rgba stateCol)
    {
        Rgba ac = accent.WithAlpha(dim);
        switch (n.Type)
        {
            case NodeType.CoreServer: DrawCore(n, v, t, r, dim, ac); break;
            case NodeType.DatabaseServer: DrawDatabase(t, r, dim, ac); break;
            case NodeType.Firewall: DrawFirewall(n, v, t, r, dim, ac); break;
            case NodeType.Router: DrawRouter(t, r, ac); break;
            case NodeType.Workstation: DrawWorkstation(t, r, dim, ac, stateCol); break;
            case NodeType.CloudNode: DrawCloud(t, r, ac); break;
            case NodeType.SecurityGateway: DrawGateway(n, t, r, ac); break;
            case NodeType.BackupServer: DrawBackup(t, r, ac); break;
            case NodeType.ExternalNetwork: DrawExternal(t, r, ac); break;
        }
    }

    private void DrawCore(NetworkNode n, NodeVisual v, float t, float r, float dim, Rgba ac)
    {
        _s.RegularPolygon(0, 0, r, 6, MathF.PI / 6f, Dark);
        _s.RegularPolygon(0, 0, r, 6, MathF.PI / 6f, ac, false);
        _s.RegularPolygon(0, 0, r * 0.88f, 6, MathF.PI / 6f, ac.WithAlpha(0.3f * dim), false);

        for (int k = -1; k <= 1; k++)
        {
            float y = k * r * 0.34f;
            _s.RoundedRect(-r * 0.5f, y - r * 0.1f, r * 1.0f, r * 0.2f, 3, ColorPalette.Secondary, 3);
            bool on = MathF.Sin(t * 4f + k * 1.7f + n.AnimationPhase) > -0.2f;
            _s.Circle(r * 0.34f, y, 2.3f, on ? ColorPalette.Green : ColorPalette.Offline, 8);
            _s.Rect(-r * 0.4f, y - 1f, r * 0.35f, 2f, ac.WithAlpha(0.5f));
        }

        _s.Push(Transform.Rotation(t * 0.8f));
        _s.RegularPolygon(0, 0, r * 0.78f, 3, 0f, ac.WithAlpha(0.5f * dim), false);
        _s.Pop();

        // Expanding energy rings.
        _s.Additive(true);
        for (int k = 0; k < 3; k++)
        {
            float ph = (t * 0.45f + k / 3f) % 1f;
            _s.Ring(0, 0, r * (1.05f + 0.9f * ph), 1.5f, ac.WithAlpha((1f - ph) * 0.35f * dim), 40);
        }
        _s.Additive(false);

        // Hierarchical satellites (parent rotates, child inherits and adds its own motion).
        if (v.Orbit != null)
        {
            v.Orbit.Rotation = t * 0.7f;
            v.Orbit.Children[0].Children[0].Rotation = t * 3f;
            v.Orbit.Render(_s);
        }
    }

    private void DrawDatabase(float t, float r, float dim, Rgba ac)
    {
        float w = r * 0.72f, top = -r * 0.55f, bot = r * 0.55f, ry = r * 0.26f;
        _s.Rect(-w, top, 2 * w, bot - top, Dark);
        _s.Ellipse(0, bot, w, ry, Dark);
        _s.EllipseLoop(0, bot, w, ry, ac.WithAlpha(0.45f));
        _s.EllipseLoop(0, top + (bot - top) * 0.33f, w, ry, ac.WithAlpha(0.5f));
        _s.EllipseLoop(0, top + (bot - top) * 0.66f, w, ry, ac.WithAlpha(0.5f));
        _s.ThinLine(new Vec2(-w, top), new Vec2(-w, bot), ac);
        _s.ThinLine(new Vec2(w, top), new Vec2(w, bot), ac);
        _s.Ellipse(0, top, w, ry, ac.WithAlpha(0.28f * dim));
        _s.EllipseLoop(0, top, w, ry, ac);

        // Storage indicator.
        float lvl = 0.62f + 0.08f * MathF.Sin(t * 0.9f);
        float bx = w + 9f, bh = bot - top;
        _s.Rect(bx, top, 4, bh, new Rgba(1, 1, 1, 0.1f));
        _s.Rect(bx, bot - bh * lvl, 4, bh * lvl, ac.WithAlpha(0.9f));
    }

    private void DrawFirewall(NetworkNode n, NodeVisual v, float t, float r, float dim, Rgba ac)
    {
        bool live = n.FirewallActive && !n.FirewallOverloaded;
        Rgba body = n.FirewallOverloaded ? ColorPalette.Red : n.FirewallActive ? ac : ColorPalette.Offline.WithAlpha(dim);

        _s.Push(Transform.Scale(r));
        _s.PolygonFill(ShieldUnit, Dark);
        _s.PolygonLoop(ShieldUnit, body);
        _s.Pop();

        if (live)
        {
            for (int i = 0; i < 3; i++)
            {
                float y = -0.38f + i * 0.3f;
                float half = (0.5f - i * 0.12f) * r;
                float glow = 0.5f + 0.5f * MathF.Sin(t * 3f - i * 0.8f);
                _s.Rect(-half, y * r - 3f, half * 2f, 6f, ColorPalette.Cyan.WithAlpha(0.35f + 0.5f * glow));
            }
            // The barrier circle is the collision radius used to stop hostile packets.
            _s.Additive(true);
            _s.Ring(0, 0, r + 10f, 1.6f, ColorPalette.Cyan.WithAlpha(0.16f + 0.1f * MathF.Sin(t * 3f)), 48);
            _s.Additive(false);
        }
        else if (n.FirewallOverloaded)
        {
            _s.Push(Transform.Scale(r));
            _s.PolygonFill(ShieldUnit, ColorPalette.Red.WithAlpha(0.15f + 0.3f * MathF.Abs(MathF.Sin(t * 12f))));
            _s.Pop();
        }
        else
        {
            _s.Line(new Vec2(-r * 0.6f, -r * 0.5f), new Vec2(r * 0.6f, r * 0.5f), 3f, ColorPalette.Offline);
        }

        if (n.FirewallLoad > 1f)
            _s.Arc(0, 0, r + 4f, MathF.PI * 0.75f, MathF.PI * 0.75f + MathF.PI * 1.5f * n.FirewallLoad / 100f, 3f,
                n.FirewallLoad > 70f ? ColorPalette.Red : ColorPalette.Amber);

        if (v.Plates != null)
        {
            v.Plates.Rotation = t * (live ? 0.6f : 0.1f);
            for (int k = 0; k < 3; k++)
                v.Plates.Children[k].Children[0].Rotation = -t * 1.5f;
            v.Plates.Render(_s);
        }
    }

    private void DrawRouter(float t, float r, Rgba ac)
    {
        _s.Circle(0, 0, r, Dark, 36);
        _s.CircleLoop(0, 0, r, ac);
        _s.Ring(0, 0, r * 0.72f, 1.4f, ac.WithAlpha(0.35f), 36);
        _s.Push(Transform.Rotation(t * 0.6f));
        for (int k = 0; k < 4; k++)
        {
            _s.Push(Transform.Rotation(k * MathF.PI * 0.5f));
            _s.Triangle(new Vec2(r * 0.9f, 0), new Vec2(r * 0.55f, -r * 0.17f), new Vec2(r * 0.55f, r * 0.17f), ac);
            _s.Line(new Vec2(r * 0.16f, 0), new Vec2(r * 0.55f, 0), 2f, ac.WithAlpha(0.8f));
            _s.Pop();
        }
        _s.Pop();
        _s.Circle(0, 0, r * 0.17f, ac, 12);
    }

    private void DrawWorkstation(float t, float r, float dim, Rgba ac, Rgba stateCol)
    {
        _s.RoundedRect(-r * 0.95f, -r * 0.72f, r * 1.9f, r * 1.25f, 4, Dark, 3);
        _s.RoundedRectOutline(-r * 0.95f, -r * 0.72f, r * 1.9f, r * 1.25f, 4, 1.8f, ac, 3);
        _s.Rect(-r * 0.78f, -r * 0.56f, r * 1.56f, r * 0.9f, stateCol.WithAlpha(0.18f * dim));
        for (int k = 0; k < 4; k++)
        {
            float span = r * 0.8f;
            float y = -r * 0.52f + (t * 10f + k * r * 0.22f) % span;
            _s.ThinLine(new Vec2(-r * 0.7f, y), new Vec2(r * 0.7f, y), stateCol.WithAlpha(0.45f * dim));
        }
        _s.Rect(-r * 0.14f, r * 0.53f, r * 0.28f, r * 0.24f, ac.WithAlpha(0.7f));
        _s.Rect(-r * 0.5f, r * 0.76f, r, r * 0.1f, ac);
    }

    private void DrawCloud(float t, float r, Rgba ac)
    {
        // Two passes: slightly larger shapes in the accent colour, then dark shapes on top = an outline.
        for (int pass = 0; pass < 2; pass++)
        {
            float e = pass == 0 ? 2.6f : 0f;
            Rgba col = pass == 0 ? ac : Dark;
            _s.Circle(-r * 0.5f, r * 0.1f, r * 0.46f + e, col, 24);
            _s.Circle(0, -r * 0.22f, r * 0.62f + e, col, 28);
            _s.Circle(r * 0.52f, r * 0.1f, r * 0.46f + e, col, 24);
            _s.Rect(-r * 0.5f, r * 0.1f - e * 0.2f, r * 1.02f, r * 0.46f + e, col);
        }
        for (int k = 0; k < 3; k++)
        {
            float y = r * 0.3f - (t * 14f + k * 9f) % (r * 0.8f);
            _s.Circle((k - 1) * r * 0.4f, y, 2f, ac.WithAlpha(0.8f), 8);
        }
    }

    private void DrawGateway(NetworkNode n, float t, float r, Rgba ac)
    {
        _s.RoundedRect(-r * 0.82f, -r * 0.7f, r * 0.3f, r * 1.45f, 3, Dark, 3);
        _s.RoundedRect(r * 0.52f, -r * 0.7f, r * 0.3f, r * 1.45f, 3, Dark, 3);
        _s.RoundedRectOutline(-r * 0.82f, -r * 0.7f, r * 0.3f, r * 1.45f, 3, 1.6f, ac, 3);
        _s.RoundedRectOutline(r * 0.52f, -r * 0.7f, r * 0.3f, r * 1.45f, 3, 1.6f, ac, 3);
        _s.Arc(0, -r * 0.35f, r * 0.66f, MathF.PI, MathUtils.Tau, 4f, ac);

        float y = MathF.Sin(t * 2f + n.AnimationPhase) * r * 0.45f;
        _s.Additive(true);
        _s.LineGradient(new Vec2(0, y), new Vec2(-r * 0.5f, y), 2.5f, ac.WithAlpha(0.9f), ac.WithAlpha(0f));
        _s.LineGradient(new Vec2(0, y), new Vec2(r * 0.5f, y), 2.5f, ac.WithAlpha(0.9f), ac.WithAlpha(0f));
        _s.Additive(false);
    }

    private void DrawBackup(float t, float r, Rgba ac)
    {
        _s.Circle(0, 0, r, Dark, 36);
        _s.CircleLoop(0, 0, r, ac);
        for (int k = 0; k < 2; k++)
        {
            float y = -r * 0.34f + k * r * 0.42f;
            _s.RoundedRect(-r * 0.5f, y, r * 1.0f, r * 0.3f, 3, ColorPalette.Secondary, 3);
            _s.Circle(r * 0.32f, y + r * 0.15f, 2f, ColorPalette.Green, 8);
        }
        _s.Push(Transform.Rotation(-t * 1.2f));
        _s.Arc(0, 0, r * 0.82f, 0f, 4.4f, 2.4f, ac.WithAlpha(0.85f));
        _s.Triangle(new Vec2(MathF.Cos(4.4f) * r * 0.82f + 6f, MathF.Sin(4.4f) * r * 0.82f),
                    new Vec2(MathF.Cos(4.4f) * r * 0.82f - 4f, MathF.Sin(4.4f) * r * 0.82f - 6f),
                    new Vec2(MathF.Cos(4.4f) * r * 0.82f - 4f, MathF.Sin(4.4f) * r * 0.82f + 6f), ac);
        _s.Pop();
    }

    private void DrawExternal(float t, float r, Rgba ac)
    {
        _s.Circle(0, 0, r, Dark, 36);
        _s.CircleLoop(0, 0, r, ac);
        for (int k = 0; k < 3; k++)
        {
            // Scaling the ellipse width by |cos| fakes a rotating globe.
            float cw = MathF.Abs(MathF.Cos(t * 0.7f + k * MathF.PI / 3f));
            _s.EllipseLoop(0, 0, r * cw + 0.5f, r, ac.WithAlpha(0.6f), 32);
        }
        foreach (float lat in Latitudes)
        {
            float y = lat * r;
            float half = MathF.Sqrt(MathF.Max(0f, r * r - y * y));
            _s.ThinLine(new Vec2(-half, y), new Vec2(half, y), ac.WithAlpha(0.45f));
        }
    }

    // ------------------------------------------------------------------ overlays

    private void DrawOverlays(GameController gc, NetworkNode n, NodeVisual v, float t, float r, Rgba stateCol, bool hovered)
    {
        // Scanning: radar sweep (hierarchy) plus a progress arc.
        if (n.Scanning && v.Radar != null)
        {
            v.Radar.Rotation = t * 5f;
            v.Radar.Render(_s);
            _s.Arc(0, 0, r + 16f, -MathF.PI / 2f, -MathF.PI / 2f + MathUtils.Tau * n.ScanProgress, 3f, ColorPalette.Cyan);
            _t.DrawCentered($"{n.ScanProgress * 100f:0}%", 0, -7f, 2, ColorPalette.Cyan, true);
        }

        // Restoring: green progress arc.
        if (n.State == NodeState.Restoring)
        {
            _s.Arc(0, 0, r + 16f, -MathF.PI / 2f, -MathF.PI / 2f + MathUtils.Tau * n.RestoreProgress, 4f, ColorPalette.Green);
            _t.DrawCentered($"{n.RestoreProgress * 100f:0}%", 0, -7f, 2, ColorPalette.Green, true);
        }

        // Isolation cage: rotating hexagon and a cross over the node.
        if (n.State == NodeState.Isolated)
        {
            _s.RegularPolygon(0, 0, r + 20f, 6, -t * 0.4f, ColorPalette.Isolated.WithAlpha(0.8f), false);
            _s.RegularPolygon(0, 0, r + 24f, 6, -t * 0.4f + 0.2f, ColorPalette.Isolated.WithAlpha(0.35f), false);
            var c = ColorPalette.Isolated.WithAlpha(0.7f);
            _s.Line(new Vec2(-r * 0.7f, -r * 0.7f), new Vec2(r * 0.7f, r * 0.7f), 2f, c);
            _s.Line(new Vec2(-r * 0.7f, r * 0.7f), new Vec2(r * 0.7f, -r * 0.7f), 2f, c);
        }

        // Warning pulse and compromised glitch.
        if (n.State == NodeState.Warning)
        {
            float ph = (t * 0.9f + n.AnimationPhase) % 1f;
            _s.Ring(0, 0, r + 12f + 10f * ph, 1.8f, ColorPalette.Amber.WithAlpha((1f - ph) * 0.6f), 40);
        }
        else if (n.State == NodeState.Compromised)
        {
            float gy = MathF.Sin(t * 13f + n.AnimationPhase) * r * 0.8f;
            _s.Rect(-r * 0.8f, gy, r * 1.6f, 3f, ColorPalette.Red.WithAlpha(0.35f));
            float ph = (t * 1.4f + n.AnimationPhase) % 1f;
            _s.Ring(0, 0, r + 12f + 14f * ph, 2f, ColorPalette.Red.WithAlpha((1f - ph) * 0.7f), 40);
        }

        // Known threat marker: a red warning triangle above the node.
        bool known = false;
        var threats = gc.Sim.Threats.Threats;
        for (int i = 0; i < threats.Count; i++)
        {
            var th = threats[i];
            if (th.TargetNodeId == n.Id && th.State == ThreatState.Detected) { known = true; break; }
        }
        if (known)
        {
            float pop = 1f + 0.12f * MathF.Sin(t * 7f);
            _s.Push(Transform.Scale(pop) * Transform.Translation(0, -r - 34f));
            _s.Triangle(new Vec2(0, -13), new Vec2(13, 10), new Vec2(-13, 10), ColorPalette.Red);
            _s.Triangle(new Vec2(0, -7), new Vec2(7.5f, 7), new Vec2(-7.5f, 7), ColorPalette.PanelDark);
            _s.Rect(-1.2f, -3f, 2.4f, 6f, ColorPalette.Red);
            _s.Rect(-1.2f, 4f, 2.4f, 2.4f, ColorPalette.Red);
            _s.Pop();
        }

        // Hover ring and selection brackets.
        if (!n.Selected && v.Hover > 0.01f)
            _s.Ring(0, 0, r + 14f, 1.5f, ColorPalette.Text.WithAlpha(0.35f * v.Hover), 44);

        if (v.Select > 0.01f)
        {
            float k = 1.3f - 0.3f * v.Select;
            _s.Push(Transform.Scale(k));
            _s.CornerBrackets(new Rect(-(r + 26f), -(r + 26f), 2 * (r + 26f), 2 * (r + 26f)), 14f, 2.4f,
                ColorPalette.Text.WithAlpha(v.Select));
            _s.Pop();
            _s.DashedRing(0, 0, r + 22f, 18, 0.55f, -t * 0.9f, 2f, ColorPalette.Cyan.WithAlpha(0.75f * v.Select));
        }
    }
}
