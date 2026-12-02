using System.Numerics;

namespace NEXUS.Simulation;

public enum NetworkEventType
{
    MissionStarted, MissionWon, MissionFailed,
    NodeSelected, NodeScanStarted, NodeScanned,
    ThreatSpawned, ThreatDetected, ThreatContained, ThreatResolved, ThreatRepelled,
    NodeWarning, NodeCompromised, NodeIsolated, NodeRestoreStarted, NodeRestored,
    FirewallToggled, FirewallOverloaded, FirewallRecovered,
    ConnectionSecured,
    PacketInspected, PacketBlocked, PacketDelivered, PacketDropped,
    ObjectiveCompleted, ActionDenied, Info
}

public enum EventSeverity { Info, Success, Warning, Danger }

/// <summary>Something that happened in the simulation. Drives the log, missions, score and effects.</summary>
public sealed class NetworkEvent
{
    public NetworkEventType Type { get; init; }
    public float Time { get; init; }
    public int NodeId { get; init; } = -1;
    public int OtherId { get; init; } = -1;
    public string Message { get; init; } = "";
    public EventSeverity Severity { get; init; } = EventSeverity.Info;
    public bool ShowInLog { get; init; } = true;
    public float Value { get; init; }
    public bool HasPosition { get; init; }
    public Vector2 Position { get; init; }
}
