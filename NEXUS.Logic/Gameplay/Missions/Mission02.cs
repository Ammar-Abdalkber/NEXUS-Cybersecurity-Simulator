using NEXUS.Network;
using NEXUS.Simulation;

namespace NEXUS.Gameplay.Missions;

/// <summary>Observe packet flow, inspect suspicious packets, find the source node and respond.</summary>
public sealed class Mission02 : Mission
{
    private Objective _inspect = null!, _detect = null!, _defend = null!, _protect = null!, _flood = null!;
    private const float HoldSeconds = 120f;
    private int _suspiciousNode = -1;

    public override int Index => 2;
    public override string Name => "Suspicious Traffic";
    public override string Description => "Strange packets are crossing the DMZ. Trace them back and shut the source down.";
    public override string ObjectiveSummary => "Inspect 3 suspicious packets, scan the source node and apply a defensive action.";
    public override int Difficulty => 2;
    public override float TimeLimit => 300f;
    public override int[] StarThresholds => new[] { 850, 1150 };

    public override NetworkGraph CreateNetwork() => NetworkFactory.CreateStandard(4);

    protected override void OnStart()
    {
        _suspiciousNode = -1;
        _inspect = Add(new Objective("inspect", "Inspect 3 hostile packets", "Click amber triangles while they travel.", target: 3));
        _detect = Add(new Objective("detect", "Detect the suspicious node", "Scan the workstation the packets come from."));
        _defend = Add(new Objective("defend", "Apply a defensive action", "Isolate the node or secure one of its links."));
        _protect = Add(new Objective("protect", "Hold the line for 2 minutes", "Keep the Core above 60% until the timer bar is full."));
        _flood = Add(new Objective("flood", "Stop the DoS flood", "Secure the EXTERNAL - GATEWAY link.", optional: true));

        At(6f, () => Sim.Threats.Spawn(ThreatType.SuspiciousTraffic, Node("WS-C").Id, 2, ThreatOrigin.Internal, 2f));
        At(55f, () => Sim.Threats.Spawn(ThreatType.DenialOfService, Node("SEC GATEWAY").Id, 2, ThreatOrigin.Internal, 3f));
        At(100f, () => Sim.Threats.Spawn(ThreatType.MalwareInfection, Node("DATABASE").Id, 2, ThreatOrigin.External, 0f));
    }

    public override void OnEvent(NetworkEvent e)
    {
        switch (e.Type)
        {
            case NetworkEventType.PacketInspected when e.Value > 0.5f:
                _inspect.Add();
                if (_inspect.Count >= _inspect.Target) Complete(_inspect);
                break;

            case NetworkEventType.ThreatDetected when e.Value == (float)ThreatType.SuspiciousTraffic:
                _suspiciousNode = e.NodeId;
                Complete(_detect);
                break;

            case NetworkEventType.NodeIsolated when _detect.Completed && e.NodeId == _suspiciousNode && e.Value > 0.5f:
                Complete(_defend);
                break;

            case NetworkEventType.ConnectionSecured when _detect.Completed && _suspiciousNode >= 0 &&
                                                          Sim.Graph.Connections[e.OtherId].Touches(_suspiciousNode):
                Complete(_defend);
                break;

            case NetworkEventType.ThreatContained when e.Value == (float)ThreatType.DenialOfService:
                Complete(_flood);
                break;
        }
    }

    protected override void OnUpdate(float dt)
    {
        _protect.Progress = Math.Min(1f, Elapsed / HoldSeconds);
        if (!_protect.Completed && Elapsed >= HoldSeconds && _inspect.Completed && _detect.Completed &&
            _defend.Completed && Sim.CoreHealth >= 60f)
            Complete(_protect);

        Hint = !_inspect.Completed ? "Amber triangles are suspicious packets. Click 3 of them to inspect them."
            : !_detect.Completed ? "Packets start at one workstation in the DMZ. Select it and press SCAN."
            : !_defend.Completed ? "Isolate the source (key 2) or open VIEW DETAILS and SECURE one of its links."
            : "Hold the line. A flood hits the gateway at about 1:00. Secure the EXTERNAL link to stop it.";
    }
}
