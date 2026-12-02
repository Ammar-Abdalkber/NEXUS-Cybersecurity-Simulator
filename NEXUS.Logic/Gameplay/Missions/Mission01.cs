using NEXUS.Network;
using NEXUS.Simulation;

namespace NEXUS.Gameplay.Missions;

/// <summary>Tutorial: learn the topology, scan devices, switch the firewall on, protect the core.</summary>
public sealed class Mission01 : Mission
{
    private const float ProtectSeconds = 120f;

    private Objective _select = null!, _scan = null!, _firewall = null!, _find = null!, _protect = null!;
    private readonly HashSet<int> _scanned = new();

    public override int Index => 1;
    public override string Name => "First Line of Defense";
    public override string Description => "Learn the network layout and keep the Core Server safe from the first attacks.";
    public override string ObjectiveSummary => "Scan 3 devices, switch the firewall on, find the suspicious workstation and protect the Core for 2 minutes.";
    public override int Difficulty => 1;
    public override float TimeLimit => 240f;
    public override int[] StarThresholds => new[] { 1000, 1300 };

    public override NetworkGraph CreateNetwork()
    {
        var g = NetworkFactory.CreateStandard(4);
        g.FindFirst(NodeType.Firewall)!.FirewallActive = false; // the player has to turn it on
        return g;
    }

    protected override void OnStart()
    {
        _scanned.Clear();
        _select = Add(new Objective("select", "Select the Core Server", "Click the large hexagon on the right."));
        _scan = Add(new Objective("scan", "Scan 3 devices", "Select a node and press SCAN.", target: 3));
        _firewall = Add(new Objective("firewall", "Activate the firewall", "Select the FIREWALL node and activate it."));
        _find = Add(new Objective("find", "Find the suspicious workstation", "Scan the workstation that sends amber packets."));
        _protect = Add(new Objective("protect", "Protect the Core Server", $"Keep the Core above 60% health for {ProtectSeconds:0} seconds."));

        var core = Node("CORE SERVER");
        At(14f, () => Sim.Threats.Spawn(ThreatType.SuspiciousTraffic, Node("WS-B").Id, 1, ThreatOrigin.Internal, 2f));
        At(45f, () => Sim.Threats.Spawn(ThreatType.MalwareInfection, core.Id, 2, ThreatOrigin.External, 0f));
        At(95f, () => Sim.Threats.Spawn(ThreatType.MalwareInfection, core.Id, 2, ThreatOrigin.External, 0f));
    }

    public override void OnEvent(NetworkEvent e)
    {
        switch (e.Type)
        {
            case NetworkEventType.NodeSelected when e.NodeId == Node("CORE SERVER").Id:
                Complete(_select);
                break;

            case NetworkEventType.NodeScanned:
                if (_scanned.Add(e.NodeId) && !_scan.Completed)
                {
                    _scan.Add();
                    if (_scan.Count >= _scan.Target) Complete(_scan);
                }
                break;

            case NetworkEventType.FirewallToggled when e.Value > 0.5f:
                Complete(_firewall);
                break;

            case NetworkEventType.ThreatDetected when e.Value == (float)ThreatType.SuspiciousTraffic:
                Complete(_find);
                break;
        }
    }

    protected override void OnUpdate(float dt)
    {
        _protect.Progress = Math.Min(1f, Elapsed / ProtectSeconds);
        if (!_protect.Completed && Elapsed >= ProtectSeconds && Sim.CoreHealth >= 60f)
            Complete(_protect);

        Hint = !_select.Completed ? "Click the CORE SERVER, the big hexagon on the right."
            : !_scan.Completed ? "Pick any node and press SCAN (key 1). Scan 3 different devices."
            : !_firewall.Completed ? "Click the FIREWALL node and press ACTIVATE FIREWALL (key 4). It stops hostile packets."
            : !_find.Completed ? "Amber packets are suspicious. Find where they come from and scan that workstation."
            : "Keep the firewall on and watch the Core. Survive until the timer bar fills.";
    }
}
