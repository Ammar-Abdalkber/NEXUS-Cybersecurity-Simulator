using System.Numerics;

namespace NEXUS.Network;

/// <summary>Pure network data for one device. Contains no rendering code.</summary>
public sealed class NetworkNode
{
    public NetworkNode(int id, string name, NodeType type, Vector2 position)
    {
        Id = id;
        Name = name;
        Type = type;
        Position = position;
        AnimationPhase = (id * 0.7371f) % 6.2831f;
        ApplyTypeDefaults();
    }

    public int Id { get; }
    public string Name { get; }
    public NodeType Type { get; }
    public Vector2 Position { get; set; }
    public ZoneType Zone { get; set; }

    public NodeState State { get; set; } = NodeState.Secure;
    public float Health { get; set; } = 100f;
    public int SecurityLevel { get; set; } = 1;
    public bool Selected { get; set; }
    public float Radius { get; set; } = 30f;
    public bool IsCritical { get; set; }
    public float Importance { get; set; } = 1f;

    // Scan / restore progress (0..1)
    public bool Scanned { get; set; }
    public bool Scanning { get; set; }
    public float ScanProgress { get; set; }
    public float RestoreProgress { get; set; }

    // Firewall-only data
    public bool FirewallActive { get; set; }
    public bool FirewallOverloaded { get; set; }
    public float FirewallLoad { get; set; }
    public float OverloadTimer { get; set; }
    public float FirewallCooldown { get; set; }

    public string Activity { get; set; } = "IDLE";
    public float TrafficLoad { get; set; }

    /// <summary>Phase offset so identical nodes do not animate in lockstep.</summary>
    public float AnimationPhase { get; }

    public List<int> ConnectedNodeIds { get; } = new();
    public List<int> ConnectionIds { get; } = new();

    public string TypeLabel => NetworkLabels.TypeLabel(Type);

    /// <summary>True when the node still forwards traffic.</summary>
    public bool IsReachable => State is NodeState.Secure or NodeState.Warning or NodeState.Compromised;

    public IReadOnlyList<NodeAction> GetAvailableActions()
    {
        var list = new List<NodeAction>(5);
        if (State != NodeState.Offline && State != NodeState.Restoring && !Scanning)
            list.Add(NodeAction.Scan);
        if (IsReachable && Type != NodeType.CoreServer)
            list.Add(NodeAction.Isolate);
        if (State is NodeState.Isolated or NodeState.Offline ||
            (Type == NodeType.CoreServer && State == NodeState.Compromised))
            list.Add(NodeAction.Restore);
        if (Type == NodeType.Firewall)
            list.Add(FirewallActive ? NodeAction.DisableFirewall : NodeAction.ActivateFirewall);
        list.Add(NodeAction.ViewDetails);
        return list;
    }

    private void ApplyTypeDefaults()
    {
        switch (Type)
        {
            case NodeType.CoreServer: Radius = 46; SecurityLevel = 5; IsCritical = true; Importance = 3f; break;
            case NodeType.DatabaseServer: Radius = 38; SecurityLevel = 4; IsCritical = true; Importance = 2f; break;
            case NodeType.Firewall: Radius = 40; SecurityLevel = 5; Importance = 2f; break;
            case NodeType.Router: Radius = 34; SecurityLevel = 4; Importance = 2f; break;
            case NodeType.SecurityGateway: Radius = 36; SecurityLevel = 4; Importance = 2f; break;
            case NodeType.Workstation: Radius = 28; SecurityLevel = 2; Importance = 1f; break;
            case NodeType.CloudNode: Radius = 36; SecurityLevel = 3; Importance = 1f; break;
            case NodeType.BackupServer: Radius = 34; SecurityLevel = 4; Importance = 1f; break;
            case NodeType.ExternalNetwork: Radius = 36; SecurityLevel = 1; Importance = 0.5f; break;
        }
    }
}
