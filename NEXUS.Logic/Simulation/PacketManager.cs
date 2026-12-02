using System.Numerics;
using NEXUS.Network;
using NEXUS.Utilities;

namespace NEXUS.Simulation;

public enum PacketVerdict { Continue, Consumed }

/// <summary>Hooks the packet mover calls so game rules (firewall, secured links) stay out of the mover.</summary>
public interface IPacketRules
{
    PacketVerdict OnEnterSegment(Packet packet, NetworkConnection connection);
    PacketVerdict OnShieldContact(Packet packet, NetworkNode shieldNode);
    PacketVerdict OnArriveNode(Packet packet, NetworkNode node, bool isFinal);
    void OnPacketDropped(Packet packet);
}

/// <summary>Fixed-size packet pool: no allocations while the simulation runs (apart from path lists reuse).</summary>
public sealed class PacketManager
{
    public const int PoolSize = 256;

    private readonly Packet[] _pool = new Packet[PoolSize];
    private readonly NetworkGraph _graph;
    private readonly Random _rng;
    private int _nextId = 1;

    public PacketManager(NetworkGraph graph, Random rng)
    {
        _graph = graph;
        _rng = rng;
        for (int i = 0; i < PoolSize; i++) _pool[i] = new Packet();
    }

    public int ActiveCount { get; private set; }
    public IReadOnlyList<Packet> Pool => _pool;

    public static float BaseSpeed(PacketType t) => t switch
    {
        PacketType.Normal => 130f,
        PacketType.Secure => 105f,
        PacketType.Suspicious => 165f,
        PacketType.Threat => 230f,
        _ => 120f
    };

    public Packet? Spawn(int sourceId, int destinationId, PacketType type, int threatId = -1)
    {
        var path = _graph.FindPath(sourceId, destinationId);
        if (path == null || path.Count < 2) return null;

        Packet? p = null;
        for (int i = 0; i < PoolSize; i++)
        {
            if (!_pool[i].Active) { p = _pool[i]; break; }
        }
        if (p == null) return null;

        p.Id = _nextId++;
        p.Active = true;
        p.Status = PacketStatus.Traveling;
        p.SourceId = sourceId;
        p.DestinationId = destinationId;
        p.Path.Clear();
        p.Path.AddRange(path);
        p.SegmentIndex = 0;
        p.Progress = 0f;
        p.Type = type;
        p.Speed = BaseSpeed(type) * (0.85f + 0.3f * _rng.NextSingle());
        p.Position = _graph.Nodes[sourceId].Position;
        p.Age = 0f;
        p.Inspected = false;
        p.ThreatId = threatId;
        p.ConnectionId = -1;
        p.Radius = type == PacketType.Threat ? 8f : 7f;
        p.SegmentEntered = false;
        p.ShieldChecked = false;
        ActiveCount++;
        return p;
    }

    public Packet? FindById(int id)
    {
        for (int i = 0; i < PoolSize; i++)
            if (_pool[i].Active && _pool[i].Id == id) return _pool[i];
        return null;
    }

    public bool AnyActiveForThreat(int threatId)
    {
        for (int i = 0; i < PoolSize; i++)
            if (_pool[i].Active && _pool[i].ThreatId == threatId) return true;
        return false;
    }

    public int CountActive(Func<Packet, bool> predicate)
    {
        int n = 0;
        for (int i = 0; i < PoolSize; i++)
            if (_pool[i].Active && predicate(_pool[i])) n++;
        return n;
    }

    public void Update(float dt, IPacketRules rules)
    {
        for (int i = 0; i < PoolSize; i++)
        {
            var p = _pool[i];
            if (!p.Active) continue;

            p.Age += dt;
            int from = p.Path[p.SegmentIndex];
            int to = p.Path[p.SegmentIndex + 1];
            var nFrom = _graph.Nodes[from];
            var nTo = _graph.Nodes[to];
            var conn = _graph.GetConnection(from, to);

            // The link was cut (isolation) or the next hop went down: the packet is lost.
            if (conn == null || !conn.IsActive || !nTo.IsReachable)
            {
                rules.OnPacketDropped(p);
                Release(p, PacketStatus.Dropped);
                continue;
            }

            if (!p.SegmentEntered)
            {
                p.SegmentEntered = true;
                p.ShieldChecked = false;
                p.ConnectionId = conn.Id;
                if (rules.OnEnterSegment(p, conn) == PacketVerdict.Consumed)
                {
                    Release(p, PacketStatus.Blocked);
                    continue;
                }
            }

            // Translation along the link: position = lerp(from, to, progress), advanced by speed * dt.
            float len = MathF.Max(Vector2.Distance(nFrom.Position, nTo.Position), 1f);
            p.Progress += p.Speed * dt / len;
            p.Position = Vector2.Lerp(nFrom.Position, nTo.Position, MathF.Min(p.Progress, 1f));
            conn.Traffic = MathF.Min(1f, conn.Traffic + dt * 0.8f);

            // Collision: a hostile packet touching a firewall shield circle.
            if (!p.ShieldChecked && nTo.Type == NodeType.Firewall && p.IsHostile &&
                Collision.CircleCircle(p.Position, p.Radius, nTo.Position, nTo.Radius + 10f))
            {
                p.ShieldChecked = true;
                if (rules.OnShieldContact(p, nTo) == PacketVerdict.Consumed)
                {
                    Release(p, PacketStatus.Blocked);
                    continue;
                }
            }

            if (p.Progress >= 1f)
            {
                bool isFinal = p.SegmentIndex + 1 == p.Path.Count - 1;
                p.Position = nTo.Position;
                var verdict = rules.OnArriveNode(p, nTo, isFinal);
                if (verdict == PacketVerdict.Consumed) Release(p, PacketStatus.Blocked);
                else if (isFinal) Release(p, PacketStatus.Delivered);
                else
                {
                    p.SegmentIndex++;
                    p.Progress = 0f;
                    p.SegmentEntered = false;
                }
            }
        }
    }

    private void Release(Packet p, PacketStatus status)
    {
        p.Active = false;
        p.Status = status;
        ActiveCount--;
    }
}
