using NEXUS.Simulation;

namespace NEXUS.Gameplay;

public sealed record ResultSummary(
    bool Won, string FailReason, int Score, int Stars, float TimeSeconds, float NetworkHealth,
    int Detections, int CorrectIsolations, int FalseIsolations, int Restores, int PacketsBlocked,
    int Inspections, int ObjectivesDone, int ObjectivesTotal);

/// <summary>Turns simulation events into points. Pure logic, easy to unit test.</summary>
public sealed class ScoreManager
{
    private readonly HashSet<int> _scannedNodes = new();
    private bool _firewallBonusGiven;

    public int Score { get; private set; }

    /// <summary>Last awarded amount and how long ago (for a HUD pop-up).</summary>
    public int LastDelta { get; private set; }
    public float LastDeltaAge { get; private set; } = 99f;
    public string LastReason { get; private set; } = "";

    public event Action<int, string>? Awarded;

    public void Tick(float dt) => LastDeltaAge += dt;

    public void Award(int points, string reason)
    {
        if (points == 0) return;
        int before = Score;
        Score = Math.Max(0, Score + points);
        LastDelta = Score - before;
        LastDeltaAge = 0f;
        LastReason = reason;
        Awarded?.Invoke(points, reason);
    }

    public void OnEvent(NetworkEvent e)
    {
        switch (e.Type)
        {
            case NetworkEventType.NodeScanned:
                if (_scannedNodes.Add(e.NodeId)) Award(10, "FIRST SCAN");
                break;
            case NetworkEventType.ThreatDetected:
                Award(50, "THREAT DETECTED");
                break;
            case NetworkEventType.NodeIsolated:
                if (e.Value > 0.5f) Award(75, "THREAT CONTAINED");
                else Award(-40, "UNNECESSARY ISOLATION");
                break;
            case NetworkEventType.NodeRestored:
                Award(100, "NODE RESTORED");
                break;
            case NetworkEventType.FirewallToggled:
                if (e.Value > 0.5f && !_firewallBonusGiven)
                {
                    _firewallBonusGiven = true;
                    Award(20, "FIREWALL ACTIVE");
                }
                break;
            case NetworkEventType.PacketBlocked:
                Award(e.Value > 1.5f ? 3 : 5, "PACKET BLOCKED");
                break;
            case NetworkEventType.PacketInspected:
                if (e.Value > 0.5f) Award(20, "HOSTILE PACKET CONFIRMED");
                else Award(-5, "CLEAN PACKET WASTED");
                break;
            case NetworkEventType.ObjectiveCompleted:
                Award(100, "OBJECTIVE COMPLETE");
                break;
            case NetworkEventType.ConnectionSecured:
                Award(15, "LINK SECURED");
                break;
            case NetworkEventType.ThreatRepelled:
                Award(40, "ATTACK REPELLED");
                break;
            case NetworkEventType.NodeCompromised:
                Award(-30, "NODE LOST");
                break;
        }
    }

    public static int StarsFor(Mission mission, int score, bool won)
    {
        if (!won) return 0;
        int stars = 1;
        if (score >= mission.StarThresholds[0]) stars++;
        if (score >= mission.StarThresholds[1]) stars++;
        return stars;
    }

    public ResultSummary Finish(Mission mission, SimulationManager sim, bool won)
    {
        if (won)
        {
            Award((int)sim.NetworkHealth * 3, "NETWORK HEALTH BONUS");
            if (mission.TimeLimit > 0f)
                Award(Math.Max(0, (int)(mission.TimeLimit - mission.Elapsed)), "TIME BONUS");
        }

        int done = mission.Objectives.Count(o => o.Completed);
        return new ResultSummary(won, mission.FailReason, Score, StarsFor(mission, Score, won), mission.Elapsed,
            sim.NetworkHealth, sim.Detections, sim.CorrectIsolations, sim.FalseIsolations, sim.Restores,
            sim.PacketsBlocked, sim.Inspections, done, mission.Objectives.Count);
    }
}
