using System.Numerics;
using NEXUS.Network;
using NEXUS.Utilities;

namespace NEXUS.Simulation;

public readonly record struct ActionResult(bool Success, string Message)
{
    public static ActionResult Ok(string message) => new(true, message);
    public static ActionResult Fail(string message) => new(false, message);
}

public enum ThreatLevel { Low, Elevated, High, Critical }

public enum TimedActionKind { Scan, Restore }

public sealed class TimedAction
{
    public TimedActionKind Kind { get; init; }
    public int NodeId { get; init; }
    public float Duration { get; init; }
    public float Elapsed { get; set; }
    public bool Emergency { get; init; }
}

/// <summary>
/// Owns the whole simulation: graph, packets, threats, energy and the player's actions.
/// It never touches rendering. Everything advances through <see cref="Update"/> with a delta time.
/// </summary>
public sealed class SimulationManager : IPacketRules
{
    public const float MaxEnergy = 100f;
    public const float ScanCost = 5f, IsolateCost = 10f, RestoreCost = 15f, EmergencyRestoreExtra = 10f, SecureCost = 12f;
    public const float ScanDuration = 2.5f, RestoreDuration = 5f, EmergencyRestoreDuration = 8f;
    public const int HistoryLength = 60;

    private readonly Queue<NetworkEvent> _events = new();
    private readonly List<TimedAction> _actions = new();
    private readonly List<(int Src, int Dst, PacketType Type)> _flows = new();
    private float _ambientTimer = 0.5f;
    private float _activityTimer;
    private float _sampleTimer;
    private int _blockLogCounter;

    public SimulationManager(NetworkGraph graph, int seed)
    {
        Graph = graph;
        Seed = seed;
        Rng = new Random(seed);
        Packets = new PacketManager(graph, Rng);
        Threats = new ThreatManager(this);
        Energy = MaxEnergy;
        BuildFlows();
    }

    public NetworkGraph Graph { get; }
    public PacketManager Packets { get; }
    public ThreatManager Threats { get; }
    public Random Rng { get; }
    public int Seed { get; }

    public float Time { get; private set; }
    public float Energy { get; private set; }
    public bool AmbientTraffic { get; set; } = true;
    public float AmbientInterval { get; set; } = 0.4f;

    public IReadOnlyList<TimedAction> ActionsInProgress => _actions;

    // Statistics for score and result screen
    public int PacketsDelivered { get; private set; }
    public int PacketsBlocked { get; private set; }
    public int Scans { get; private set; }
    public int Detections { get; private set; }
    public int CorrectIsolations { get; private set; }
    public int FalseIsolations { get; private set; }
    public int Restores { get; private set; }
    public int Inspections { get; private set; }

    public float[] ActivityHistory { get; } = new float[HistoryLength];
    public float[] HostileHistory { get; } = new float[HistoryLength];

    public NetworkNode? Core => Graph.FindFirst(NodeType.CoreServer);
    public float CoreHealth => Core?.Health ?? 0f;
    public float NetworkHealth => Graph.ComputeHealth();

    public ThreatLevel ThreatLevel
    {
        get
        {
            int score = 0;
            foreach (var t in Threats.Threats)
            {
                if (!t.IsLive) continue;
                if (t.Activated) score += t.Severity;
                else if (t.Launched && !t.WaveFinished) score += 1;
            }
            if (CoreHealth < 40f || score >= 6) return ThreatLevel.Critical;
            if (score >= 3) return ThreatLevel.High;
            if (score >= 1) return ThreatLevel.Elevated;
            return ThreatLevel.Low;
        }
    }

    // ------------------------------------------------------------ events

    public void Raise(NetworkEventType type, string message, EventSeverity severity = EventSeverity.Info,
        int nodeId = -1, int otherId = -1, float value = 0f, bool showInLog = true, Vector2? position = null)
    {
        bool hasPos = position.HasValue;
        Vector2 pos = position ?? default;
        if (!hasPos && nodeId >= 0 && nodeId < Graph.Nodes.Count)
        {
            hasPos = true;
            pos = Graph.Nodes[nodeId].Position;
        }

        _events.Enqueue(new NetworkEvent
        {
            Type = type,
            Time = Time,
            NodeId = nodeId,
            OtherId = otherId,
            Message = message,
            Severity = severity,
            ShowInLog = showInLog,
            Value = value,
            HasPosition = hasPos,
            Position = pos
        });
    }

    public bool TryDequeueEvent(out NetworkEvent evt) => _events.TryDequeue(out evt!);

    // ------------------------------------------------------------ update

    public void Update(float dt)
    {
        if (dt <= 0f) return;
        if (dt > 0.1f) dt = 0.1f; // a long hitch must not break the simulation
        Time += dt;

        UpdateTimedActions(dt);
        Threats.Update(dt);
        Packets.Update(dt, this);
        UpdateAmbientTraffic(dt);
        UpdateFirewalls(dt);
        UpdateNodes(dt);
        UpdateConnections(dt);
        UpdateEnergy(dt);
        UpdateSamples(dt);
    }

    private void BuildFlows()
    {
        var core = Graph.FindFirst(NodeType.CoreServer);
        var db = Graph.FindFirst(NodeType.DatabaseServer);
        var backup = Graph.FindFirst(NodeType.BackupServer);
        var cloud = Graph.FindFirst(NodeType.CloudNode);
        var ext = Graph.FindFirst(NodeType.ExternalNetwork);

        foreach (var ws in Graph.OfType(NodeType.Workstation))
        {
            if (core != null) _flows.Add((ws.Id, core.Id, PacketType.Normal));
            if (cloud != null)
            {
                _flows.Add((ws.Id, cloud.Id, PacketType.Normal));
                _flows.Add((cloud.Id, ws.Id, PacketType.Normal));
            }
        }
        if (core != null && db != null)
        {
            _flows.Add((core.Id, db.Id, PacketType.Secure));
            _flows.Add((db.Id, core.Id, PacketType.Secure));
        }
        if (backup != null)
        {
            if (db != null) _flows.Add((db.Id, backup.Id, PacketType.Secure));
            if (core != null) _flows.Add((core.Id, backup.Id, PacketType.Secure));
        }
        if (ext != null && cloud != null)
        {
            _flows.Add((ext.Id, cloud.Id, PacketType.Normal));
            _flows.Add((cloud.Id, ext.Id, PacketType.Normal));
        }
    }

    private void UpdateAmbientTraffic(float dt)
    {
        _ambientTimer -= dt;
        if (_ambientTimer > 0f) return;
        _ambientTimer = AmbientInterval * (0.6f + 0.8f * Rng.NextSingle());
        if (!AmbientTraffic || _flows.Count == 0) return;
        var f = _flows[Rng.Next(_flows.Count)];
        Packets.Spawn(f.Src, f.Dst, f.Type);
    }

    private void UpdateFirewalls(float dt)
    {
        foreach (var n in Graph.Nodes)
        {
            if (n.Type != NodeType.Firewall) continue;
            if (n.FirewallCooldown > 0f) n.FirewallCooldown = MathF.Max(0f, n.FirewallCooldown - dt);

            if (n.FirewallOverloaded)
            {
                n.OverloadTimer -= dt;
                if (n.OverloadTimer <= 0f)
                {
                    n.FirewallOverloaded = false;
                    n.FirewallLoad = 0f;
                    Threats.RecomputeVisualState(n);
                    Raise(NetworkEventType.FirewallRecovered, "FIREWALL RECOVERED FROM OVERLOAD",
                        EventSeverity.Success, n.Id);
                }
            }
            else if (n.FirewallLoad > 0f)
            {
                n.FirewallLoad = MathF.Max(0f, n.FirewallLoad - 6f * dt);
            }
        }
    }

    private void UpdateNodes(float dt)
    {
        _activityTimer -= dt;
        bool refresh = _activityTimer <= 0f;
        if (refresh) _activityTimer = 0.5f;

        foreach (var n in Graph.Nodes)
        {
            n.TrafficLoad = MathF.Max(0f, n.TrafficLoad - 0.4f * dt);

            // Slow self-repair for healthy nodes that no live threat is attacking.
            if (n.State is NodeState.Secure or NodeState.Warning && n.Health < 100f && !Threats.HasActiveThreat(n.Id))
                n.Health = MathF.Min(100f, n.Health + 0.8f * dt);

            if (refresh) n.Activity = DescribeActivity(n);
        }
    }

    private static string DescribeActivity(NetworkNode n)
    {
        switch (n.State)
        {
            case NodeState.Isolated: return "ISOLATED - NO TRAFFIC";
            case NodeState.Offline: return "OFFLINE";
            case NodeState.Restoring: return "RESTORING SYSTEM";
            case NodeState.Compromised: return "ANOMALOUS TRAFFIC";
            case NodeState.Warning: return "SUSPICIOUS BEHAVIOUR";
        }
        if (n.Type == NodeType.Firewall)
        {
            if (n.FirewallOverloaded) return "FIREWALL OVERLOADED";
            return n.FirewallActive ? $"FILTERING - LOAD {n.FirewallLoad:0}%" : "FIREWALL DISABLED";
        }
        if (n.TrafficLoad < 0.15f) return "IDLE";
        return n.TrafficLoad < 0.6f ? "NORMAL TRAFFIC" : "HEAVY TRAFFIC";
    }

    private void UpdateConnections(float dt)
    {
        foreach (var c in Graph.Connections)
            c.Traffic = MathF.Max(0f, c.Traffic - 0.5f * dt);
    }

    private void UpdateEnergy(float dt)
    {
        int firewalls = 0;
        foreach (var n in Graph.Nodes)
            if (n.Type == NodeType.Firewall && n.FirewallActive && !n.FirewallOverloaded) firewalls++;
        Energy = MathUtils.Clamp(Energy + (2f - 0.5f * firewalls) * dt, 0f, MaxEnergy);
    }

    private void UpdateSamples(float dt)
    {
        _sampleTimer += dt;
        if (_sampleTimer < 0.5f) return;
        _sampleTimer = 0f;
        Array.Copy(ActivityHistory, 1, ActivityHistory, 0, HistoryLength - 1);
        Array.Copy(HostileHistory, 1, HostileHistory, 0, HistoryLength - 1);
        ActivityHistory[HistoryLength - 1] = Packets.ActiveCount;
        HostileHistory[HistoryLength - 1] = Packets.CountActive(p => p.IsHostile);
    }

    // ------------------------------------------------------------ timed actions

    private void UpdateTimedActions(float dt)
    {
        for (int i = _actions.Count - 1; i >= 0; i--)
        {
            var a = _actions[i];
            a.Elapsed += dt;
            var node = Graph.Nodes[a.NodeId];
            float p = MathUtils.Clamp01(a.Elapsed / a.Duration);
            if (a.Kind == TimedActionKind.Scan) node.ScanProgress = p; else node.RestoreProgress = p;

            if (a.Elapsed >= a.Duration)
            {
                _actions.RemoveAt(i);
                if (a.Kind == TimedActionKind.Scan) CompleteScan(node); else CompleteRestore(node);
            }
        }
    }

    public void CancelActions(int nodeId)
    {
        for (int i = _actions.Count - 1; i >= 0; i--)
        {
            if (_actions[i].NodeId != nodeId) continue;
            _actions.RemoveAt(i);
        }
        var n = Graph.Nodes[nodeId];
        n.Scanning = false;
        n.ScanProgress = 0f;
    }

    private void CompleteScan(NetworkNode node)
    {
        node.Scanning = false;
        node.ScanProgress = 0f;
        node.Scanned = true;
        Scans++;
        node.Activity = DescribeActivity(node);

        int found = Threats.Detect(node.Id);
        Detections += found;
        Raise(NetworkEventType.NodeScanned,
            found > 0 ? $"SCAN COMPLETE: {node.Name} - {found} THREAT(S) FOUND" : $"SCAN COMPLETE: {node.Name} IS CLEAN",
            found > 0 ? EventSeverity.Danger : EventSeverity.Info, node.Id, value: found);
    }

    private void CompleteRestore(NetworkNode node)
    {
        node.RestoreProgress = 0f;
        node.Health = 100f;
        node.State = NodeState.Secure;
        Threats.Resolve(node.Id);
        Restores++;

        // Reconnect only the links whose other end is healthy enough to talk.
        int reconnected = 0;
        foreach (var c in Graph.ConnectionsOf(node.Id))
        {
            var other = Graph.Nodes[c.Other(node.Id)];
            if (other.IsReachable && !c.IsActive)
            {
                c.Status = ConnectionStatus.Active;
                reconnected++;
            }
        }
        Raise(NetworkEventType.NodeRestored, $"{node.Name} RESTORED - {reconnected} LINK(S) RECONNECTED",
            EventSeverity.Success, node.Id, value: reconnected);
    }

    // ------------------------------------------------------------ player actions

    private ActionResult Deny(string message, int nodeId = -1)
    {
        Raise(NetworkEventType.ActionDenied, message, EventSeverity.Warning, nodeId, showInLog: true);
        return ActionResult.Fail(message);
    }

    private bool Spend(float cost)
    {
        if (Energy < cost) return false;
        Energy -= cost;
        return true;
    }

    private bool ValidNode(int id) => id >= 0 && id < Graph.Nodes.Count;

    public ActionResult Scan(int nodeId)
    {
        if (!ValidNode(nodeId)) return ActionResult.Fail("No node selected.");
        var n = Graph.Nodes[nodeId];
        if (n.State is NodeState.Offline or NodeState.Restoring) return Deny($"{n.Name} IS OFFLINE - CANNOT SCAN", nodeId);
        if (n.Scanning) return Deny($"SCAN ALREADY RUNNING ON {n.Name}", nodeId);
        if (!Spend(ScanCost)) return Deny("NOT ENOUGH ENERGY", nodeId);

        n.Scanning = true;
        n.ScanProgress = 0f;
        _actions.Add(new TimedAction { Kind = TimedActionKind.Scan, NodeId = nodeId, Duration = ScanDuration });
        Raise(NetworkEventType.NodeScanStarted, $"SCANNING {n.Name}...", EventSeverity.Info, nodeId);
        return ActionResult.Ok("Scan started.");
    }

    public ActionResult Isolate(int nodeId)
    {
        if (!ValidNode(nodeId)) return ActionResult.Fail("No node selected.");
        var n = Graph.Nodes[nodeId];
        if (n.Type == NodeType.CoreServer) return Deny("CORE SERVER IS CRITICAL AND CANNOT BE ISOLATED", nodeId);
        if (!n.IsReachable) return Deny($"{n.Name} IS ALREADY OFFLINE OR ISOLATED", nodeId);
        if (!Spend(IsolateCost)) return Deny("NOT ENOUGH ENERGY", nodeId);

        CancelActions(nodeId);
        foreach (var c in Graph.ConnectionsOf(nodeId)) c.Status = ConnectionStatus.Disabled;
        n.State = NodeState.Isolated;
        int contained = Threats.Contain(nodeId);

        if (contained > 0)
        {
            CorrectIsolations++;
            Raise(NetworkEventType.NodeIsolated, $"{n.Name} ISOLATED - THREAT CONTAINED", EventSeverity.Success, nodeId,
                value: 1f);
        }
        else
        {
            FalseIsolations++;
            Raise(NetworkEventType.NodeIsolated, $"{n.Name} ISOLATED - NO THREAT FOUND, SERVICE DISRUPTED",
                EventSeverity.Warning, nodeId, value: 0f);
        }
        return ActionResult.Ok("Node isolated.");
    }

    public ActionResult Restore(int nodeId)
    {
        if (!ValidNode(nodeId)) return ActionResult.Fail("No node selected.");
        var n = Graph.Nodes[nodeId];
        bool emergency = n.Type == NodeType.CoreServer && n.State == NodeState.Compromised;
        if (!(n.State is NodeState.Isolated or NodeState.Offline) && !emergency)
            return Deny($"{n.Name} MUST BE ISOLATED BEFORE IT CAN BE RESTORED", nodeId);

        float cost = RestoreCost + (emergency ? EmergencyRestoreExtra : 0f);
        if (!Spend(cost)) return Deny("NOT ENOUGH ENERGY", nodeId);

        CancelActions(nodeId);
        n.State = NodeState.Restoring;
        n.RestoreProgress = 0f;
        _actions.Add(new TimedAction
        {
            Kind = TimedActionKind.Restore,
            NodeId = nodeId,
            Duration = emergency ? EmergencyRestoreDuration : RestoreDuration,
            Emergency = emergency
        });
        Raise(NetworkEventType.NodeRestoreStarted,
            emergency ? $"EMERGENCY RESTORE OF {n.Name} STARTED" : $"RESTORING {n.Name}...",
            EventSeverity.Info, nodeId);
        return ActionResult.Ok("Restore started.");
    }

    public ActionResult SetFirewall(int nodeId, bool active)
    {
        if (!ValidNode(nodeId)) return ActionResult.Fail("No node selected.");
        var n = Graph.Nodes[nodeId];
        if (n.Type != NodeType.Firewall) return Deny("THIS NODE IS NOT A FIREWALL", nodeId);
        if (n.FirewallCooldown > 0f) return Deny("FIREWALL IS COOLING DOWN", nodeId);
        if (n.FirewallActive == active) return ActionResult.Fail("Firewall already in that state.");

        n.FirewallActive = active;
        n.FirewallCooldown = 1f;
        n.FirewallOverloaded = false; // toggling restarts the firewall
        n.FirewallLoad = 0f;
        Raise(NetworkEventType.FirewallToggled, active ? "FIREWALL ACTIVATED" : "FIREWALL DISABLED",
            active ? EventSeverity.Success : EventSeverity.Warning, nodeId, value: active ? 1f : 0f);
        return ActionResult.Ok(active ? "Firewall on." : "Firewall off.");
    }

    public ActionResult SecureConnection(int connectionId)
    {
        if (connectionId < 0 || connectionId >= Graph.Connections.Count) return ActionResult.Fail("Unknown connection.");
        var c = Graph.Connections[connectionId];
        string name = $"{Graph.Nodes[c.SourceId].Name} <-> {Graph.Nodes[c.TargetId].Name}";
        if (c.Secured) return Deny("CONNECTION IS ALREADY SECURED");
        if (!c.IsActive) return Deny("CONNECTION IS DOWN");
        if (!Spend(SecureCost)) return Deny("NOT ENOUGH ENERGY");

        c.Secured = true;
        Raise(NetworkEventType.ConnectionSecured, $"LINK SECURED: {name}", EventSeverity.Success, c.SourceId,
            c.Id, 1f);
        return ActionResult.Ok("Connection secured.");
    }

    public ActionResult InspectPacket(int packetId)
    {
        var p = Packets.FindById(packetId);
        if (p == null) return ActionResult.Fail("Packet is gone.");
        if (p.Inspected) return ActionResult.Fail("Already inspected.");
        p.Inspected = true;
        Inspections++;
        bool hostile = p.IsHostile;
        string route = $"{Graph.Nodes[p.SourceId].Name} -> {Graph.Nodes[p.DestinationId].Name}";
        Raise(NetworkEventType.PacketInspected,
            hostile ? $"PACKET #{p.Id} CONFIRMED HOSTILE ({route})" : $"PACKET #{p.Id} IS CLEAN ({route})",
            hostile ? EventSeverity.Warning : EventSeverity.Info, p.SourceId, p.Id, hostile ? 1f : 0f,
            position: p.Position);
        return ActionResult.Ok("Packet inspected.");
    }

    // ------------------------------------------------------------ packet rules

    public PacketVerdict OnEnterSegment(Packet packet, NetworkConnection connection)
    {
        if (connection.Secured && packet.IsHostile)
        {
            PacketsBlocked++;
            Raise(NetworkEventType.PacketBlocked, "SECURED LINK BLOCKED A HOSTILE PACKET", EventSeverity.Success,
                packet.FromNodeId, packet.Id, 2f, showInLog: _blockLogCounter++ % 6 == 0,
                position: Graph.Nodes[packet.FromNodeId].Position);
            return PacketVerdict.Consumed;
        }
        return PacketVerdict.Continue;
    }

    public PacketVerdict OnShieldContact(Packet packet, NetworkNode shield)
    {
        if (!shield.FirewallActive || shield.FirewallOverloaded) return PacketVerdict.Continue;
        bool block = packet.Type == PacketType.Threat || Rng.NextSingle() < 0.7f;
        if (!block) return PacketVerdict.Continue;

        shield.FirewallLoad += packet.Type == PacketType.Threat ? 10f : 5f;
        PacketsBlocked++;
        Raise(NetworkEventType.PacketBlocked, "FIREWALL BLOCKED HOSTILE TRAFFIC", EventSeverity.Success, shield.Id,
            packet.Id, 1f, showInLog: _blockLogCounter++ % 6 == 0, position: packet.Position);

        if (shield.FirewallLoad >= 100f)
        {
            shield.FirewallOverloaded = true;
            shield.OverloadTimer = 7f;
            shield.FirewallLoad = 100f;
            if (shield.State == NodeState.Secure) shield.State = NodeState.Warning;
            Raise(NetworkEventType.FirewallOverloaded, "FIREWALL OVERLOADED - FILTERING OFFLINE", EventSeverity.Danger,
                shield.Id);
        }
        return PacketVerdict.Consumed;
    }

    public PacketVerdict OnArriveNode(Packet packet, NetworkNode node, bool isFinal)
    {
        node.TrafficLoad = MathF.Min(1f, node.TrafficLoad + 0.35f);
        if (isFinal)
        {
            PacketsDelivered++;
            if (packet.ThreatId >= 0 && packet.Type == PacketType.Threat)
                Threats.OnThreatPacketDelivered(packet, node);
            Raise(NetworkEventType.PacketDelivered, "", EventSeverity.Info, node.Id, packet.Id, (float)packet.Type,
                showInLog: false);
        }
        return PacketVerdict.Continue;
    }

    public void OnPacketDropped(Packet packet)
        => Raise(NetworkEventType.PacketDropped, "", EventSeverity.Info, packet.FromNodeId, packet.Id,
            (float)packet.Type, showInLog: false, position: packet.Position);
}
