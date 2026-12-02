using NEXUS.Network;
using NEXUS.Simulation;

namespace NEXUS.Gameplay.Missions;

/// <summary>An infected workstation spreads malware. Find it, isolate it, restore it, reconnect it.</summary>
public sealed class Mission03 : Mission
{
    private Objective _detect = null!, _isolate = null!, _restore = null!, _reconnect = null!, _integrity = null!, _breach = null!;
    private readonly HashSet<int> _isolatedWorkstations = new();
    private int _restoredNode = -1;

    public override int Index => 3;
    public override string Name => "Compromised Node";
    public override string Description => "A workstation is infected and the malware is spreading. Contain it before it reaches the Core.";
    public override string ObjectiveSummary => "Detect the infected workstation, isolate it, restore it and reconnect it safely.";
    public override int Difficulty => 3;
    public override float TimeLimit => 360f;
    protected override float MinNetworkHealth => 30f;
    public override int[] StarThresholds => new[] { 900, 1200 };

    public override NetworkGraph CreateNetwork() => NetworkFactory.CreateStandard(4);

    protected override void OnStart()
    {
        _isolatedWorkstations.Clear();
        _restoredNode = -1;
        _detect = Add(new Objective("detect", "Detect the infected workstation", "Look for an amber node, then scan it."));
        _isolate = Add(new Objective("isolate", "Isolate the node", "Cut it off from the network."));
        _restore = Add(new Objective("restore", "Restore the node", "Restore it once it is isolated."));
        _reconnect = Add(new Objective("reconnect", "Reconnect it safely", "The restored node must be Secure with all links active."));
        _integrity = Add(new Objective("integrity", "Keep the network healthy", "No live infections and network health at 60% or more."));
        _breach = Add(new Objective("breach", "Stop the data breach attempt", "Protect the database when it is targeted.", optional: true));

        At(5f, () => Sim.Threats.Spawn(ThreatType.CompromisedNode, Node("WS-A").Id, 2, ThreatOrigin.Internal, 6f));
        At(70f, () => Sim.Threats.Spawn(ThreatType.DataBreachAttempt, Node("DATABASE").Id, 2, ThreatOrigin.Internal, 8f));
    }

    public override void OnEvent(NetworkEvent e)
    {
        switch (e.Type)
        {
            case NetworkEventType.ThreatDetected when Sim.Graph.Nodes[e.NodeId].Type == NodeType.Workstation:
                Complete(_detect);
                break;

            case NetworkEventType.NodeIsolated when e.Value > 0.5f && Sim.Graph.Nodes[e.NodeId].Type == NodeType.Workstation:
                _isolatedWorkstations.Add(e.NodeId);
                Complete(_isolate);
                break;

            case NetworkEventType.NodeRestored when _isolatedWorkstations.Contains(e.NodeId):
                _restoredNode = e.NodeId;
                Complete(_restore);
                break;

            case NetworkEventType.ThreatContained or NetworkEventType.ThreatResolved
                when e.Value == (float)ThreatType.DataBreachAttempt:
                Complete(_breach);
                break;
        }
    }

    protected override void OnUpdate(float dt)
    {
        if (!_reconnect.Completed && _restoredNode >= 0)
        {
            var node = Sim.Graph.Nodes[_restoredNode];
            bool linksUp = Sim.Graph.ConnectionsOf(_restoredNode).All(c => c.IsActive);
            if (node.State == NodeState.Secure && linksUp) Complete(_reconnect);
        }

        if (!_integrity.Completed && _reconnect.Completed && Sim.NetworkHealth >= 60f &&
            !Sim.Threats.Threats.Any(t => t.IsLive && t.Type is ThreatType.MalwareInfection or ThreatType.CompromisedNode))
            Complete(_integrity);

        Hint = !_detect.Completed ? "One workstation is acting strangely and will turn amber. Select it and SCAN it."
            : !_isolate.Completed ? "Isolate the infected node (key 2) before the malware spreads."
            : !_restore.Completed ? "Select the isolated node and press RESTORE (key 3)."
            : !_reconnect.Completed ? "Restoring reconnects the links automatically if the neighbours are healthy."
            : "Check every node. Scan neighbours and clean up any remaining infection.";
    }
}
