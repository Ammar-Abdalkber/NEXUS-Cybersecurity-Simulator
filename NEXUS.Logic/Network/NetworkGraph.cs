using System.Numerics;

namespace NEXUS.Network;

public sealed class SecurityZone
{
    public SecurityZone(string name, ZoneType type, float x, float y, float w, float h)
    {
        Name = name; Type = type; X = x; Y = y; Width = w; Height = h;
    }

    public string Name { get; }
    public ZoneType Type { get; }
    public float X { get; }
    public float Y { get; }
    public float Width { get; }
    public float Height { get; }
}

/// <summary>Graph of nodes and connections. Node ids are indices into <see cref="Nodes"/>.</summary>
public sealed class NetworkGraph
{
    private readonly List<NetworkNode> _nodes = new();
    private readonly List<NetworkConnection> _connections = new();
    private readonly List<SecurityZone> _zones = new();

    public IReadOnlyList<NetworkNode> Nodes => _nodes;
    public IReadOnlyList<NetworkConnection> Connections => _connections;
    public IReadOnlyList<SecurityZone> Zones => _zones;

    public NetworkNode AddNode(string name, NodeType type, Vector2 position, ZoneType zone)
    {
        var node = new NetworkNode(_nodes.Count, name, type, position) { Zone = zone };
        _nodes.Add(node);
        return node;
    }

    public NetworkConnection Connect(int a, int b)
    {
        if (a == b) throw new ArgumentException("A node cannot connect to itself.");
        if (a < 0 || b < 0 || a >= _nodes.Count || b >= _nodes.Count)
            throw new ArgumentOutOfRangeException(nameof(a), "Unknown node id.");
        var existing = GetConnection(a, b);
        if (existing != null) return existing;

        var c = new NetworkConnection(_connections.Count, a, b);
        _connections.Add(c);
        _nodes[a].ConnectionIds.Add(c.Id);
        _nodes[b].ConnectionIds.Add(c.Id);
        _nodes[a].ConnectedNodeIds.Add(b);
        _nodes[b].ConnectedNodeIds.Add(a);
        return c;
    }

    public void AddZone(SecurityZone zone) => _zones.Add(zone);

    public NetworkNode GetNode(int id) => _nodes[id];

    public NetworkNode? FindByName(string name)
        => _nodes.FirstOrDefault(n => string.Equals(n.Name, name, StringComparison.OrdinalIgnoreCase));

    public NetworkNode? FindFirst(NodeType type) => _nodes.FirstOrDefault(n => n.Type == type);

    public IEnumerable<NetworkNode> OfType(NodeType type) => _nodes.Where(n => n.Type == type);

    public NetworkConnection? GetConnection(int a, int b)
    {
        if (a < 0 || a >= _nodes.Count) return null;
        foreach (int cid in _nodes[a].ConnectionIds)
        {
            var c = _connections[cid];
            if (c.Connects(a, b)) return c;
        }
        return null;
    }

    public IEnumerable<NetworkConnection> ConnectionsOf(int nodeId)
        => _nodes[nodeId].ConnectionIds.Select(i => _connections[i]);

    public int IncomingCount(int nodeId) => ConnectionsOf(nodeId).Count(c => c.TargetId == nodeId);
    public int OutgoingCount(int nodeId) => ConnectionsOf(nodeId).Count(c => c.SourceId == nodeId);

    /// <summary>
    /// Breadth-first shortest path over active links and reachable nodes.
    /// Returns node ids including both ends, or null if no route exists.
    /// </summary>
    public List<int>? FindPath(int from, int to)
    {
        if (from < 0 || to < 0 || from >= _nodes.Count || to >= _nodes.Count) return null;
        if (!_nodes[from].IsReachable || !_nodes[to].IsReachable) return null;
        if (from == to) return new List<int> { from };

        var prev = new int[_nodes.Count];
        Array.Fill(prev, -1);
        var visited = new bool[_nodes.Count];
        var queue = new Queue<int>();
        visited[from] = true;
        queue.Enqueue(from);

        while (queue.Count > 0)
        {
            int cur = queue.Dequeue();
            foreach (int cid in _nodes[cur].ConnectionIds)
            {
                var c = _connections[cid];
                if (!c.IsActive) continue;
                int next = c.Other(cur);
                if (visited[next] || !_nodes[next].IsReachable) continue;
                visited[next] = true;
                prev[next] = cur;
                if (next == to)
                {
                    var path = new List<int>();
                    for (int n = to; n != -1; n = prev[n]) path.Add(n);
                    path.Reverse();
                    return path;
                }
                queue.Enqueue(next);
            }
        }
        return null;
    }

    private static float StateFactor(NodeState s) => s switch
    {
        NodeState.Secure => 1f,
        NodeState.Warning => 0.8f,
        NodeState.Compromised => 0.3f,
        NodeState.Isolated => 0.5f,
        NodeState.Restoring => 0.5f,
        _ => 0f
    };

    /// <summary>Weighted network health, 0..100.</summary>
    public float ComputeHealth()
    {
        float sum = 0f, weight = 0f;
        foreach (var n in _nodes)
        {
            sum += n.Importance * n.Health * StateFactor(n.State);
            weight += n.Importance * 100f;
        }
        return weight <= 0f ? 0f : sum / weight * 100f;
    }

    public int CountState(NodeState state) => _nodes.Count(n => n.State == state);
}
