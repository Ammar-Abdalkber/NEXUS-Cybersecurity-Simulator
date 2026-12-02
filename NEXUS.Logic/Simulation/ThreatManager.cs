using NEXUS.Network;

namespace NEXUS.Simulation;

/// <summary>Owns every threat and runs its (simulated) behaviour each tick.</summary>
public sealed class ThreatManager
{
    private readonly SimulationManager _sim;
    private readonly List<Threat> _threats = new();
    private int _nextId = 1;

    public ThreatManager(SimulationManager sim) => _sim = sim;

    public IReadOnlyList<Threat> Threats => _threats;

    public Threat Spawn(ThreatType type, int targetNodeId, int severity, ThreatOrigin origin, float activationDelay)
    {
        var t = new Threat
        {
            Id = _nextId++,
            Type = type,
            Severity = Math.Clamp(severity, 1, 3),
            TargetNodeId = targetNodeId,
            Origin = origin,
            ActivationDelay = activationDelay
        };
        _threats.Add(t);
        _sim.Raise(NetworkEventType.ThreatSpawned, $"{t.Label} created on {_sim.Graph.Nodes[targetNodeId].Name}",
            EventSeverity.Info, targetNodeId, t.Id, (float)type, showInLog: false);
        return t;
    }

    public Threat? Get(int id) => _threats.FirstOrDefault(t => t.Id == id);

    public IEnumerable<Threat> ForNode(int nodeId) => _threats.Where(t => t.TargetNodeId == nodeId);

    public int LiveCount => _threats.Count(t => t.IsLive);

    public bool HasLiveThreat(int nodeId) => _threats.Any(t => t.TargetNodeId == nodeId && t.IsLive);

    public bool HasActiveThreat(int nodeId) => _threats.Any(t => t.TargetNodeId == nodeId && t.IsLive && t.Activated);

    private bool HasLiveInfection(int nodeId) => _threats.Any(t => t.TargetNodeId == nodeId && t.IsLive &&
        t.Type is ThreatType.MalwareInfection or ThreatType.CompromisedNode);

    // ---------- per-tick update ----------

    public void Update(float dt)
    {
        for (int i = 0; i < _threats.Count; i++)
        {
            var t = _threats[i];
            if (!t.IsLive) continue;
            var node = _sim.Graph.Nodes[t.TargetNodeId];
            if (!t.Activated) UpdateDormant(t, node, dt);
            else UpdateActivated(t, node, dt);
        }
    }

    private void UpdateDormant(Threat t, NetworkNode node, float dt)
    {
        t.Timer += dt;

        if (t.Origin == ThreatOrigin.Internal)
        {
            if (t.Timer >= t.ActivationDelay && node.IsReachable) Activate(t, node);
            return;
        }

        // External: a wave of hostile packets travels in from the external network.
        if (!t.Launched)
        {
            if (t.Timer < t.ActivationDelay) return;
            t.Launched = true;
            t.WaveRemaining = 4 + 2 * t.Severity;
            t.WaveTimer = 0f;
            _sim.Raise(NetworkEventType.Info, "INBOUND TRAFFIC SURGE FROM EXTERNAL NETWORK", EventSeverity.Warning);
            return;
        }

        if (!t.WaveFinished)
        {
            t.WaveTimer -= dt;
            if (t.WaveTimer <= 0f)
            {
                t.WaveTimer = 0.5f;
                var ext = _sim.Graph.FindFirst(NodeType.ExternalNetwork);
                if (ext != null) _sim.Packets.Spawn(ext.Id, t.TargetNodeId, PacketType.Threat, t.Id);
                t.WaveRemaining--;
                if (ext == null || t.WaveRemaining <= 0) t.WaveFinished = true;
            }
        }
        else if (!_sim.Packets.AnyActiveForThreat(t.Id))
        {
            // The whole wave was stopped before reaching the target.
            t.State = ThreatState.Resolved;
            _sim.Raise(NetworkEventType.ThreatRepelled, $"ATTACK ON {node.Name} REPELLED", EventSeverity.Success,
                node.Id, t.Id);
        }
    }

    private void Activate(Threat t, NetworkNode node)
    {
        t.Activated = true;
        t.ActiveTime = 0f;
        if (t.State == ThreatState.Hidden) t.State = ThreatState.Active;

        if (t.Type == ThreatType.DenialOfService)
        {
            if (node.State == NodeState.Secure) node.State = NodeState.Warning;
            t.WarnShown = true;
            _sim.Raise(NetworkEventType.NodeWarning, $"DENIAL-OF-SERVICE FLOOD AGAINST {node.Name}",
                EventSeverity.Danger, node.Id, t.Id);
        }
    }

    private static float DrainRate(ThreatType t) => t switch
    {
        ThreatType.MalwareInfection => 1.1f,
        ThreatType.CompromisedNode => 1.3f,
        ThreatType.DataBreachAttempt => 2.0f,
        _ => 0f
    };

    private static float WarnAfter(ThreatType t) => t switch
    {
        ThreatType.MalwareInfection => 12f,
        ThreatType.CompromisedNode => 10f,
        ThreatType.SuspiciousTraffic => 12f,
        ThreatType.DataBreachAttempt => 5f,
        _ => 0f
    };

    private static float EscalateAfter(ThreatType t) => t switch
    {
        ThreatType.MalwareInfection => 30f,
        ThreatType.CompromisedNode => 26f,
        ThreatType.DataBreachAttempt => 20f,
        _ => 0f
    };

    private void UpdateActivated(Threat t, NetworkNode node, float dt)
    {
        t.ActiveTime += dt;
        if (!node.IsReachable) return;

        float drain = DrainRate(t.Type) * t.Severity;
        if (drain > 0f)
        {
            node.Health = MathF.Max(0f, node.Health - drain * dt * (1f - 0.1f * (node.SecurityLevel - 1)));
            if (node.Health <= 0f)
            {
                TakeOffline(node);
                return;
            }
        }

        if (t.State == ThreatState.Active) UpdateStages(t, node);

        switch (t.Type)
        {
            case ThreatType.MalwareInfection:
            case ThreatType.CompromisedNode:
                t.SpreadTimer += dt;
                if (t.SpreadTimer >= 45f / t.Severity)
                {
                    t.SpreadTimer = 0f;
                    TrySpread(t, node);
                }
                break;

            case ThreatType.SuspiciousTraffic:
                t.EmitTimer += dt;
                if (t.EmitTimer >= 1.8f)
                {
                    t.EmitTimer = 0f;
                    var core = _sim.Graph.FindFirst(NodeType.CoreServer);
                    if (core != null && core.Id != node.Id)
                        _sim.Packets.Spawn(node.Id, core.Id, PacketType.Suspicious, t.Id);
                }
                break;

            case ThreatType.DataBreachAttempt:
                t.EmitTimer += dt;
                if (t.EmitTimer >= 2.5f)
                {
                    t.EmitTimer = 0f;
                    var ext = _sim.Graph.FindFirst(NodeType.ExternalNetwork);
                    if (ext != null) _sim.Packets.Spawn(node.Id, ext.Id, PacketType.Threat, t.Id);
                }
                break;

            case ThreatType.DenialOfService:
                UpdateFlood(t, node, dt);
                break;
        }
    }

    private void UpdateStages(Threat t, NetworkNode node)
    {
        float warn = WarnAfter(t.Type);
        float esc = EscalateAfter(t.Type);

        if (!t.WarnShown && t.ActiveTime >= warn)
        {
            t.WarnShown = true;
            if (node.State == NodeState.Secure)
            {
                node.State = NodeState.Warning;
                string msg = t.Type switch
                {
                    ThreatType.DataBreachAttempt => $"DATA BREACH ATTEMPT SUSPECTED ON {node.Name}",
                    ThreatType.SuspiciousTraffic => $"SUSPICIOUS TRAFFIC SOURCE: {node.Name}",
                    _ => $"ANOMALY DETECTED ON {node.Name}: ABNORMAL BEHAVIOUR"
                };
                _sim.Raise(NetworkEventType.NodeWarning, msg, EventSeverity.Warning, node.Id, t.Id);
            }
        }

        if (esc > 0f && !t.EscalateShown && t.ActiveTime >= esc)
        {
            t.EscalateShown = true;
            if (node.State is NodeState.Secure or NodeState.Warning)
            {
                node.State = NodeState.Compromised;
                _sim.Raise(NetworkEventType.NodeCompromised, $"NODE COMPROMISED: {node.Name}",
                    EventSeverity.Danger, node.Id, t.Id);
            }
        }
    }

    private void UpdateFlood(Threat t, NetworkNode node, float dt)
    {
        var ext = _sim.Graph.FindFirst(NodeType.ExternalNetwork);
        var conn = ext == null ? null : _sim.Graph.GetConnection(ext.Id, node.Id);
        if (ext == null || !ext.IsReachable || (conn != null && (conn.Secured || !conn.IsActive)))
        {
            Contain(t, "DENIAL-OF-SERVICE FLOOD CONTAINED", log: true);
            RecomputeVisualState(node);
            return;
        }

        t.EmitTimer += dt;
        if (t.EmitTimer >= 0.45f)
        {
            t.EmitTimer = 0f;
            _sim.Packets.Spawn(ext.Id, node.Id, PacketType.Threat, t.Id);
        }
    }

    private void TrySpread(Threat t, NetworkNode node)
    {
        if (_threats.Count >= 24) return;
        var candidates = new List<NetworkNode>(4);
        foreach (int cid in node.ConnectionIds)
        {
            var c = _sim.Graph.Connections[cid];
            if (!c.IsActive || c.Secured) continue;
            var o = _sim.Graph.Nodes[c.Other(node.Id)];
            if (!o.IsReachable) continue;
            if (o.Type is NodeType.ExternalNetwork or NodeType.CloudNode) continue;
            if (o.Type == NodeType.Firewall && o.FirewallActive && !o.FirewallOverloaded) continue;
            if (HasLiveInfection(o.Id)) continue;
            candidates.Add(o);
        }
        if (candidates.Count == 0) return;
        var target = candidates[_sim.Rng.Next(candidates.Count)];
        Spawn(ThreatType.MalwareInfection, target.Id, t.Severity, ThreatOrigin.Internal, 4f);
    }

    // ---------- reactions called by the simulation ----------

    /// <summary>A packet that belongs to a threat arrived at its destination.</summary>
    public void OnThreatPacketDelivered(Packet p, NetworkNode node)
    {
        var t = Get(p.ThreatId);
        if (t == null || !t.IsLive || node.Id != t.TargetNodeId) return;

        if (!t.Activated)
        {
            Activate(t, node);
        }
        else if (t.Type == ThreatType.DenialOfService)
        {
            node.Health = MathF.Max(0f, node.Health - 0.8f * t.Severity * (1f - 0.1f * (node.SecurityLevel - 1)));
            if (node.Health <= 0f) TakeOffline(node);
        }
    }

    /// <summary>Scan result: reveals every live threat on the node. Returns how many were found.</summary>
    public int Detect(int nodeId)
    {
        var node = _sim.Graph.Nodes[nodeId];
        int found = 0;
        foreach (var t in _threats)
        {
            if (t.TargetNodeId != nodeId || !t.IsLive || t.State == ThreatState.Detected) continue;
            t.State = ThreatState.Detected;
            found++;
            if (node.State is NodeState.Secure or NodeState.Warning)
            {
                bool mild = t.Type is ThreatType.SuspiciousTraffic or ThreatType.DenialOfService;
                if (!mild) node.State = NodeState.Compromised;
                else if (node.State == NodeState.Secure) node.State = NodeState.Warning;
            }
            _sim.Raise(NetworkEventType.ThreatDetected, $"THREAT DETECTED ON {node.Name}: {t.Label}",
                EventSeverity.Danger, nodeId, t.Id, (float)t.Type);
        }
        return found;
    }

    /// <summary>Stops every live threat on the node (used by isolation). Returns how many were contained.</summary>
    public int Contain(int nodeId)
    {
        int n = 0;
        foreach (var t in _threats)
        {
            if (t.TargetNodeId != nodeId || !t.IsLive) continue;
            Contain(t, $"{t.Label} CONTAINED", log: false);
            n++;
        }
        return n;
    }

    private void Contain(Threat t, string message, bool log)
    {
        if (!t.IsLive) return;
        t.State = ThreatState.Contained;
        _sim.Raise(NetworkEventType.ThreatContained, message, EventSeverity.Success, t.TargetNodeId, t.Id,
            (float)t.Type, showInLog: log);
    }

    /// <summary>Marks every non-resolved threat on the node as resolved (restore completed).</summary>
    public int Resolve(int nodeId)
    {
        int n = 0;
        foreach (var t in _threats)
        {
            if (t.TargetNodeId != nodeId || t.State == ThreatState.Resolved) continue;
            t.State = ThreatState.Resolved;
            n++;
            _sim.Raise(NetworkEventType.ThreatResolved, $"{t.Label} RESOLVED", EventSeverity.Success, nodeId, t.Id,
                (float)t.Type, showInLog: false);
        }
        return n;
    }

    public void RecomputeVisualState(NetworkNode node)
    {
        if (node.State is NodeState.Warning or NodeState.Compromised && !HasLiveThreat(node.Id))
            node.State = NodeState.Secure;
    }

    public void TakeOffline(NetworkNode node)
    {
        if (node.State == NodeState.Offline) return;
        node.State = NodeState.Offline;
        node.Health = 0f;
        foreach (int cid in node.ConnectionIds) _sim.Graph.Connections[cid].Status = ConnectionStatus.Disabled;
        Contain(node.Id);
        _sim.CancelActions(node.Id);
        _sim.Raise(NetworkEventType.NodeCompromised, $"NODE OFFLINE: {node.Name}", EventSeverity.Danger, node.Id,
            value: -1f);
    }
}
