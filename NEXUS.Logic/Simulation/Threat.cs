namespace NEXUS.Simulation;

public enum ThreatType { MalwareInfection, SuspiciousTraffic, DataBreachAttempt, DenialOfService, CompromisedNode }

public enum ThreatState { Hidden, Detected, Active, Contained, Resolved }

/// <summary>External threats arrive as a wave of packets; internal ones activate on a timer.</summary>
public enum ThreatOrigin { Internal, External }

/// <summary>A purely simulated incident. It only changes local game state.</summary>
public sealed class Threat
{
    public int Id { get; internal set; }
    public ThreatType Type { get; internal set; }
    public int Severity { get; internal set; } = 1;
    public int TargetNodeId { get; internal set; }
    public ThreatOrigin Origin { get; internal set; }
    public ThreatState State { get; internal set; } = ThreatState.Hidden;

    /// <summary>Seconds since the threat was created.</summary>
    public float Timer { get; internal set; }
    public float ActivationDelay { get; internal set; }

    /// <summary>True once the threat is actually doing something (State only says what the player knows).</summary>
    public bool Activated { get; internal set; }
    public float ActiveTime { get; internal set; }

    internal bool Launched;
    internal int WaveRemaining;
    internal float WaveTimer;
    internal bool WaveFinished;
    internal float SpreadTimer;
    internal float EmitTimer;
    internal bool WarnShown;
    internal bool EscalateShown;

    public bool IsLive => State is ThreatState.Hidden or ThreatState.Detected or ThreatState.Active;

    public string Label => LabelFor(Type);

    public static string LabelFor(ThreatType t) => t switch
    {
        ThreatType.MalwareInfection => "MALWARE INFECTION",
        ThreatType.SuspiciousTraffic => "SUSPICIOUS TRAFFIC",
        ThreatType.DataBreachAttempt => "DATA BREACH ATTEMPT",
        ThreatType.DenialOfService => "DENIAL-OF-SERVICE",
        ThreatType.CompromisedNode => "COMPROMISED NODE",
        _ => t.ToString().ToUpperInvariant()
    };
}
