using System.Numerics;

namespace NEXUS.Simulation;

public enum PacketType { Normal, Secure, Suspicious, Threat }

public enum PacketStatus { Inactive, Traveling, Delivered, Blocked, Dropped }

/// <summary>A simulated data packet. Instances are pooled and reused by <see cref="PacketManager"/>.</summary>
public sealed class Packet
{
    public int Id { get; internal set; }
    public bool Active { get; internal set; }
    public int SourceId { get; internal set; }
    public int DestinationId { get; internal set; }

    /// <summary>Node ids from source to destination.</summary>
    public List<int> Path { get; } = new(8);

    /// <summary>Index into <see cref="Path"/> of the node the packet is currently leaving.</summary>
    public int SegmentIndex { get; internal set; }

    /// <summary>0..1 progress along the current connection.</summary>
    public float Progress { get; internal set; }

    /// <summary>Speed in world units per second.</summary>
    public float Speed { get; internal set; }

    public PacketType Type { get; internal set; }
    public PacketStatus Status { get; internal set; } = PacketStatus.Inactive;
    public Vector2 Position { get; internal set; }
    public float Age { get; internal set; }
    public bool Inspected { get; set; }
    public int ThreatId { get; internal set; } = -1;
    public int ConnectionId { get; internal set; } = -1;
    public float Radius { get; internal set; } = 7f;

    internal bool SegmentEntered;
    internal bool ShieldChecked;

    public int FromNodeId => Path[SegmentIndex];
    public int ToNodeId => Path[SegmentIndex + 1];
    public bool IsHostile => Type is PacketType.Suspicious or PacketType.Threat;
}
