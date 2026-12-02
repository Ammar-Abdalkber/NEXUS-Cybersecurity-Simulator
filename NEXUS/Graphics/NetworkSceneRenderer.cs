using NEXUS.Gameplay;
using NEXUS.Network;
using NEXUS.Simulation;
using NEXUS.Utilities;
using Vec2 = System.Numerics.Vector2;

namespace NEXUS.Graphics;

/// <summary>
/// Draws the live network: zones, links, packets and node icons. It only READS simulation data.
/// Purely visual state (hover glow, selection animation, scene-graph nodes) lives in NodeVisual.
/// </summary>
public sealed partial class NetworkSceneRenderer
{
    private const float Tau = MathUtils.Tau;

    private sealed class NodeVisual
    {
        public float Hover, Select, Appear;
        public Rgba Accent;
        public SceneNode? Orbit;   // core: satellites
        public SceneNode? Plates;  // firewall: orbiting shield plates
        public SceneNode? Radar;   // any node while scanning
    }

    private readonly ShapeRenderer _s;
    private readonly TextRenderer _t;
    private readonly Dictionary<int, NodeVisual> _visuals = new();
    private readonly Vertex[] _trail = new Vertex[8];
    private readonly Vertex[] _worldGrid = BuildWorldGrid();

    private static readonly Vec2[] ShieldUnit =
    {
        new(-0.78f, -0.72f), new(0.78f, -0.72f), new(0.78f, 0.08f), new(0f, 0.92f), new(-0.78f, 0.08f)
    };

    public NetworkSceneRenderer(ShapeRenderer shapes, TextRenderer text)
    {
        _s = shapes;
        _t = text;
    }

    public void Reset() => _visuals.Clear();

    private NodeVisual VisualFor(NetworkNode n)
    {
        if (_visuals.TryGetValue(n.Id, out var v)) return v;
        v = new NodeVisual { Appear = -n.Id * 0.12f };
        float r = n.Radius;

        if (n.Type == NodeType.CoreServer)
        {
            // Hierarchy: orbit (rotates) -> satellite (offset) -> moon (offset, rotates faster).
            var orbit = new SceneNode();
            var sat = orbit.Add(new SceneNode { X = r + 30f });
            sat.Draw = s => s.Circle(0, 0, 4.5f, v.Accent);
            var moon = sat.Add(new SceneNode { X = 12f });
            moon.Draw = s => s.Circle(0, 0, 2.2f, ColorPalette.Text.WithAlpha(0.9f));
            v.Orbit = orbit;
        }

        if (n.Type == NodeType.Firewall)
        {
            // Hierarchy: plates root (rotates) -> arm (fixed angle) -> plate (spins) -> led (blinks).
            var root = new SceneNode();
            for (int k = 0; k < 3; k++)
            {
                var arm = root.Add(new SceneNode { Rotation = k * Tau / 3f });
                var plate = arm.Add(new SceneNode { X = r + 24f });
                plate.Draw = s =>
                {
                    s.RoundedRect(-8, -3, 16, 6, 2, v.Accent.WithAlpha(0.9f), 2);
                };
                var led = plate.Add(new SceneNode { X = 11f });
                led.Draw = s => s.Circle(0, 0, 2f, ColorPalette.Green);
            }
            v.Plates = root;
        }

        // Scan radar: sweep wedge plus a blip at the tip. Child inherits the sweep rotation.
        var radar = new SceneNode();
        radar.Draw = s =>
        {
            const int steps = 10;
            for (int j = 0; j < steps; j++)
            {
                float a0 = -j * 0.11f, a1 = -(j + 1) * 0.11f;
                float al = 0.5f * (1f - j / (float)steps);
                var c0 = ColorPalette.Cyan.WithAlpha(al);
                s.Triangle(Vec2.Zero,
                    new Vec2(MathF.Cos(a0), MathF.Sin(a0)) * (r + 18f),
                    new Vec2(MathF.Cos(a1), MathF.Sin(a1)) * (r + 18f), c0);
            }
            s.Line(Vec2.Zero, new Vec2(r + 18f, 0f), 2f, ColorPalette.Cyan.WithAlpha(0.9f));
        };
        var blip = radar.Add(new SceneNode { X = r + 18f });
        blip.Draw = s => s.Circle(0, 0, 3.5f, ColorPalette.Text);
        v.Radar = radar;

        _visuals[n.Id] = v;
        return v;
    }

    /// <summary>Advance purely visual animation (hover, selection, appear).</summary>
    public void Update(float dt, GameController gc, int hoverNodeId)
    {
        foreach (var n in gc.Graph.Nodes)
        {
            var v = VisualFor(n);
            v.Hover = MathUtils.Approach(v.Hover, hoverNodeId == n.Id ? 1f : 0f, dt * 8f);
            v.Select = MathUtils.Approach(v.Select, n.Selected ? 1f : 0f, dt * 7f);
            v.Appear = MathF.Min(1f, v.Appear + dt * 2.2f);
        }
    }

    public void Draw(GameController gc, float t, int hoverNodeId, int hoverPacketId)
    {
        var g = gc.Graph;
        DrawWorldGrid(t);
        foreach (var z in g.Zones) DrawZone(z, t);
        foreach (var c in g.Connections) DrawConnection(g, c, t);
        DrawPackets(gc, t, hoverPacketId);
        foreach (var n in g.Nodes) DrawNode(gc, n, VisualFor(n), t, hoverNodeId == n.Id);
    }

    // ------------------------------------------------------------------ world grid and zones

    private void DrawWorldGrid(float t)
    {
        _s.Primitives.Lines(_worldGrid);
    }

    private static Vertex[] BuildWorldGrid()
    {
        const float step = 60f;
        var c = ColorPalette.Blue.WithAlpha(0.06f);
        var list = new List<Vertex>();
        for (float x = -300f; x <= 1500f; x += step)
        {
            list.Add(new Vertex(x, -300f, c));
            list.Add(new Vertex(x, 960f, c));
        }
        for (float y = -300f; y <= 960f; y += step)
        {
            list.Add(new Vertex(-300f, y, c));
            list.Add(new Vertex(1500f, y, c));
        }
        return list.ToArray();
    }

    private void DrawZone(SecurityZone z, float t)
    {
        var col = ColorPalette.ForZone(z.Type);
        _s.RoundedRect(z.X, z.Y, z.Width, z.Height, 18, col.WithAlpha(0.045f));
        _s.RoundedRectOutline(z.X, z.Y, z.Width, z.Height, 18, 1.5f, col.WithAlpha(0.32f));
        _s.CornerBrackets(new Rect(z.X, z.Y, z.Width, z.Height), 22, 2.5f, col.WithAlpha(0.75f));
        _t.Draw(z.Name, z.X + 18, z.Y + 14, 2, col.WithAlpha(0.8f));
        // Little activity ticks next to the zone name.
        for (int i = 0; i < 4; i++)
        {
            float a = 0.25f + 0.5f * (0.5f + 0.5f * MathF.Sin(t * 2f + i));
            _s.Rect(z.X + 18 + PixelFontWidth(z.Name) + 12 + i * 8, z.Y + 14, 5, 14, col.WithAlpha(a * 0.6f));
        }
    }

    private static int PixelFontWidth(string s) => TextRenderer.Measure(s, 2);

    // ------------------------------------------------------------------ connections

    private void DrawConnection(NetworkGraph g, NetworkConnection c, float t)
    {
        var a = g.Nodes[c.SourceId];
        var b = g.Nodes[c.TargetId];
        Vec2 d = b.Position - a.Position;
        float len = d.Length();
        if (len < 1f) return;
        Vec2 u = d / len;
        Vec2 start = a.Position + u * (a.Radius + 8f);
        Vec2 end = b.Position - u * (b.Radius + 8f);
        Vec2 mid = (start + end) * 0.5f;

        if (!c.IsActive)
        {
            _s.DashedLine(start, end, 7, 9, t * 8f, 2f, ColorPalette.Red.WithAlpha(0.45f));
            var red = ColorPalette.Red.WithAlpha(0.85f);
            _s.Line(mid + new Vec2(-7, -7), mid + new Vec2(7, 7), 2.5f, red);
            _s.Line(mid + new Vec2(-7, 7), mid + new Vec2(7, -7), 2.5f, red);
            return;
        }

        Rgba col = c.Secured ? ColorPalette.Green : ColorPalette.Cyan;
        float load = c.Traffic;

        _s.Line(start, end, 4f, col.WithAlpha(0.07f + 0.10f * load));      // soft underlay
        _s.ThinLine(start, end, col.WithAlpha(0.5f));                      // GL_LINES core

        if (c.Secured)
        {
            Vec2 n = new Vec2(-u.Y, u.X) * 4.5f;
            _s.Line(start + n, end + n, 1.4f, col.WithAlpha(0.35f));
            _s.Line(start - n, end - n, 1.4f, col.WithAlpha(0.35f));
            _s.RegularPolygon(mid.X, mid.Y, 8f, 6, t * 0.8f, ColorPalette.PanelDark);
            _s.RegularPolygon(mid.X, mid.Y, 8f, 6, t * 0.8f, col, false);
            _s.Circle(mid.X, mid.Y, 2.2f, col);
        }

        // Moving dashes show the direction of flow; brighter when the link is busy.
        _s.Additive(true);
        _s.DashedLine(start, end, 9, 27, -t * 46f, 2.2f, col.WithAlpha(0.3f + 0.5f * load));
        _s.Additive(false);
    }

    // ------------------------------------------------------------------ packets

    private void DrawPackets(GameController gc, float t, int hoverPacketId)
    {
        var g = gc.Graph;
        var pool = gc.Sim.Packets.Pool;

        // Pass 1 (additive): trails and glows.
        _s.Additive(true);
        for (int i = 0; i < pool.Count; i++)
        {
            var p = pool[i];
            if (!p.Active) continue;
            var col = ColorPalette.ForPacket(p.Type);
            Vec2 from = g.Nodes[p.FromNodeId].Position;
            Vec2 dir = p.Position - from;
            float dist = dir.Length();
            Vec2 unit = dist > 0.001f ? dir / dist : Vec2.UnitX;
            float trailLen = p.Type == PacketType.Threat ? 46f : 30f;
            const int pts = 6;
            for (int k = 0; k < pts; k++)
            {
                float back = MathF.Min(trailLen * k / (pts - 1), dist);
                Vec2 q = p.Position - unit * back;
                float fade = MathF.Pow(1f - k / (float)pts, 1.6f);
                _trail[k] = new Vertex(q, col.WithAlpha(0.85f * fade));
            }
            _s.Primitives.LineStrip(_trail.AsSpan(0, pts));
            _s.Glow(p.Position.X, p.Position.Y, p.Radius * 3.2f, col.WithAlpha(p.IsHostile ? 0.55f : 0.35f), 16);
        }
        _s.Additive(false);

        // Pass 2: bodies.
        for (int i = 0; i < pool.Count; i++)
        {
            var p = pool[i];
            if (!p.Active) continue;
            var col = ColorPalette.ForPacket(p.Type);
            float x = p.Position.X, y = p.Position.Y;
            float spin = t * (p.Type == PacketType.Threat ? 5f : 3f) + p.Id;

            switch (p.Type)
            {
                case PacketType.Normal:
                    _s.Circle(x, y, 4.2f, col, 14);
                    break;
                case PacketType.Secure:
                    _s.RegularPolygon(x, y, 6f, 6, spin * 0.3f, col);
                    _s.Circle(x, y, 2.2f, ColorPalette.PanelDark, 10);
                    break;
                case PacketType.Suspicious:
                    _s.RegularPolygon(x, y, 8f, 3, spin, col);
                    _s.RegularPolygon(x, y, 3f, 3, spin, ColorPalette.PanelDark);
                    break;
                case PacketType.Threat:
                    _s.RegularPolygon(x, y, 8.5f, 4, spin, col);
                    for (int k = 0; k < 4; k++)
                    {
                        float a = spin + k * MathF.PI * 0.5f + MathF.PI * 0.25f;
                        _s.ThinLine(new Vec2(x + MathF.Cos(a) * 9f, y + MathF.Sin(a) * 9f),
                                    new Vec2(x + MathF.Cos(a) * 15f, y + MathF.Sin(a) * 15f), col);
                    }
                    break;
            }

            if (p.Inspected) _s.Ring(x, y, 12f, 1.8f, ColorPalette.Text.WithAlpha(0.85f), 20);
            if (p.Id == hoverPacketId) _s.Ring(x, y, 15f + MathF.Sin(t * 8f) * 1.5f, 2f, ColorPalette.Text, 24);
        }
    }
}
