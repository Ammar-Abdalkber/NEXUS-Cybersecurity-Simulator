namespace NEXUS.Network;

/// <summary>An undirected link. Source/Target only define the "incoming/outgoing" labelling.</summary>
public sealed class NetworkConnection
{
    public NetworkConnection(int id, int sourceId, int targetId)
    {
        Id = id;
        SourceId = sourceId;
        TargetId = targetId;
    }

    public int Id { get; }
    public int SourceId { get; }
    public int TargetId { get; }
    public ConnectionStatus Status { get; set; } = ConnectionStatus.Active;
    public bool Secured { get; set; }

    /// <summary>Recent traffic load 0..1 (rises while packets travel, decays over time).</summary>
    public float Traffic { get; set; }

    public bool IsActive => Status == ConnectionStatus.Active;

    public int Other(int nodeId) => nodeId == SourceId ? TargetId : SourceId;
    public bool Touches(int nodeId) => nodeId == SourceId || nodeId == TargetId;
    public bool Connects(int a, int b) => (SourceId == a && TargetId == b) || (SourceId == b && TargetId == a);
}
