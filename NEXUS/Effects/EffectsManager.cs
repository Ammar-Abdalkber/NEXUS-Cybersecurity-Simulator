using NEXUS.Graphics;
using NEXUS.Network;
using NEXUS.Simulation;
using NEXUS.Utilities;
using Vec2 = System.Numerics.Vector2;

namespace NEXUS.Effects;

/// <summary>Turns simulation events into particles and expanding shock-wave rings.</summary>
public sealed class EffectsManager
{
    private struct Shockwave
    {
        public float X, Y, Radius, MaxRadius, Life, MaxLife, Thickness;
        public Rgba Color;
    }

    private readonly ParticleSystem _particles = new();
    private readonly List<Shockwave> _waves = new();
    private readonly Random _rng = new(77);

    public bool ParticlesEnabled { get; set; } = true;
    public int ParticleCount => _particles.Count;

    public void Clear()
    {
        _particles.Clear();
        _waves.Clear();
    }

    public void Handle(NetworkEvent e, NetworkGraph graph)
    {
        Vec2 pos;
        if (e.HasPosition) pos = e.Position;
        else if (e.NodeId >= 0 && e.NodeId < graph.Nodes.Count) pos = graph.Nodes[e.NodeId].Position;
        else return;

        switch (e.Type)
        {
            case NetworkEventType.PacketDelivered:
                Burst(pos, 4, 40, 90, 0.5f, 2.2f, ColorPalette.ForPacket((PacketType)(int)e.Value));
                break;
            case NetworkEventType.PacketBlocked:
                Burst(pos, 16, 60, 170, 0.6f, 3f, ColorPalette.Red);
                Wave(pos, 46, 0.45f, ColorPalette.Red, 2f);
                break;
            case NetworkEventType.PacketDropped:
                Burst(pos, 3, 20, 60, 0.4f, 2f, ColorPalette.Offline);
                break;
            case NetworkEventType.NodeScanStarted:
                Wave(pos, 70, 0.7f, ColorPalette.Cyan, 2f);
                break;
            case NetworkEventType.NodeScanned:
                Burst(pos, 26, 60, 190, 0.9f, 3f, ColorPalette.Cyan);
                Wave(pos, 95, 0.8f, ColorPalette.Cyan, 2.5f);
                break;
            case NetworkEventType.ThreatDetected:
                Wave(pos, 90, 0.7f, ColorPalette.Red, 3f);
                Wave(pos, 140, 1.0f, ColorPalette.Red, 2f);
                Burst(pos, 34, 80, 220, 1.0f, 4f, ColorPalette.Red);
                break;
            case NetworkEventType.NodeWarning:
                Wave(pos, 80, 0.8f, ColorPalette.Amber, 2f);
                break;
            case NetworkEventType.NodeCompromised:
                Burst(pos, 30, 80, 230, 1.0f, 4f, ColorPalette.Red);
                Wave(pos, 100, 0.8f, ColorPalette.Red, 3f);
                break;
            case NetworkEventType.NodeIsolated:
                Wave(pos, 120, 0.9f, ColorPalette.Isolated, 4f);
                Burst(pos, 36, 70, 200, 1.1f, 3.5f, ColorPalette.Isolated);
                break;
            case NetworkEventType.NodeRestoreStarted:
                Wave(pos, 60, 0.6f, ColorPalette.Cyan, 2f);
                break;
            case NetworkEventType.NodeRestored:
                _particles.Burst(_rng, pos.X, pos.Y, ParticlesEnabled ? 46 : 0, 40, 150, 1.3f, 3.5f, ColorPalette.Green,
                    1.4f, -MathF.PI / 2f, 1.8f);
                Wave(pos, 110, 1.0f, ColorPalette.Green, 3f);
                break;
            case NetworkEventType.FirewallToggled:
                Wave(pos, 110, 0.9f, e.Value > 0.5f ? ColorPalette.Cyan : ColorPalette.Offline, 3f);
                break;
            case NetworkEventType.FirewallOverloaded:
                Wave(pos, 130, 1.0f, ColorPalette.Red, 3f);
                break;
            case NetworkEventType.ConnectionSecured:
                Burst(pos, 20, 50, 140, 0.9f, 3f, ColorPalette.Green);
                Wave(pos, 70, 0.7f, ColorPalette.Green, 2f);
                break;
            case NetworkEventType.ThreatRepelled:
                Burst(pos, 30, 60, 180, 0.9f, 3f, ColorPalette.Green);
                break;
        }
    }

    private void Burst(Vec2 pos, int count, float smin, float smax, float life, float size, Rgba c)
    {
        if (!ParticlesEnabled) return;
        _particles.Burst(_rng, pos.X, pos.Y, count, smin, smax, life, size, c);
    }

    private void Wave(Vec2 pos, float maxRadius, float life, Rgba c, float thickness)
    {
        if (_waves.Count > 80) return;
        _waves.Add(new Shockwave { X = pos.X, Y = pos.Y, Radius = 4f, MaxRadius = maxRadius, Life = life, MaxLife = life, Color = c, Thickness = thickness });
    }

    public void Update(float dt)
    {
        _particles.Update(dt);
        for (int i = _waves.Count - 1; i >= 0; i--)
        {
            var w = _waves[i];
            w.Life -= dt;
            if (w.Life <= 0f) { _waves.RemoveAt(i); continue; }
            float t = 1f - w.Life / w.MaxLife;
            w.Radius = w.MaxRadius * MathUtils.EaseOutCubic(t);
            _waves[i] = w;
        }
    }

    public void Draw(ShapeRenderer shapes)
    {
        shapes.Additive(true);
        foreach (var w in _waves)
        {
            float a = w.Life / w.MaxLife;
            shapes.Ring(w.X, w.Y, w.Radius, w.Thickness * (0.5f + a * 0.5f), w.Color.MulAlpha(a * 0.8f), 40);
        }
        _particles.Draw(shapes);
        shapes.Additive(false);
    }
}
