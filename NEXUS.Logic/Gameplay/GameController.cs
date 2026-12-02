using NEXUS.Network;
using NEXUS.Simulation;

namespace NEXUS.Gameplay;

public enum GameStatus { Running, Won, Failed }

/// <summary>
/// Glue between input/UI and the simulation. The UI calls commands here and reads state back.
/// It also routes every simulation event to the log, the score, the mission and (via
/// <see cref="EventProcessed"/>) the visual effects.
/// </summary>
public sealed class GameController
{
    private readonly List<NetworkEvent> _log = new();

    public GameController(int missionIndex, ProgressStore? store = null)
    {
        Mission = MissionCatalog.Create(missionIndex);
        Store = store;
        Sim = new SimulationManager(Mission.CreateNetwork(), Mission.Seed);
        Score = new ScoreManager();
        Mission.Start(Sim);
        Drain();
    }

    public Mission Mission { get; }
    public SimulationManager Sim { get; }
    public ScoreManager Score { get; }
    public ProgressStore? Store { get; }
    public GameStatus Status { get; private set; } = GameStatus.Running;
    public ResultSummary? Result { get; private set; }
    public bool Paused { get; set; }
    public int SelectedNodeId { get; private set; } = -1;
    public float Elapsed => Mission.Elapsed;
    public IReadOnlyList<NetworkEvent> Log => _log;
    public NetworkGraph Graph => Sim.Graph;

    public NetworkNode? SelectedNode => SelectedNodeId >= 0 ? Graph.Nodes[SelectedNodeId] : null;

    public event Action<NetworkEvent>? EventProcessed;

    public string NetworkStatus
    {
        get
        {
            float h = Sim.NetworkHealth;
            if (h >= 85f && Sim.Threats.Threats.All(t => !(t.IsLive && t.Activated))) return "SECURE";
            if (h >= 60f) return "DEGRADED";
            if (h >= 35f) return "AT RISK";
            return "CRITICAL";
        }
    }

    public void Update(float dt)
    {
        if (Paused || Status != GameStatus.Running) return;
        if (dt > 0.1f) dt = 0.1f;

        Sim.Update(dt);
        Mission.Update(dt);
        Score.Tick(dt);
        Drain();

        if (Mission.IsFailed) Finish(false);
        else if (Mission.IsWon) Finish(true);
    }

    private void Finish(bool won)
    {
        Result = Score.Finish(Mission, Sim, won);
        Status = won ? GameStatus.Won : GameStatus.Failed;
        Sim.Raise(won ? NetworkEventType.MissionWon : NetworkEventType.MissionFailed,
            won ? "MISSION COMPLETE" : $"MISSION FAILED: {Mission.FailReason}",
            won ? EventSeverity.Success : EventSeverity.Danger);
        Drain();
        if (won) Store?.Record(Mission.Index, Result.Score, Result.Stars);
    }

    private void Drain()
    {
        while (Sim.TryDequeueEvent(out var e))
        {
            if (e.ShowInLog)
            {
                _log.Add(e);
                if (_log.Count > 300) _log.RemoveAt(0);
            }
            Score.OnEvent(e);
            Mission.OnEvent(e);
            EventProcessed?.Invoke(e);
        }
    }

    private bool CanAct => Status == GameStatus.Running && !Paused;

    public void SelectNode(int id)
    {
        if (!CanAct || id == SelectedNodeId) return;
        if (SelectedNodeId >= 0) Graph.Nodes[SelectedNodeId].Selected = false;
        SelectedNodeId = id >= 0 && id < Graph.Nodes.Count ? id : -1;
        if (SelectedNodeId >= 0)
        {
            Graph.Nodes[SelectedNodeId].Selected = true;
            Sim.Raise(NetworkEventType.NodeSelected, $"SELECTED {Graph.Nodes[SelectedNodeId].Name}",
                EventSeverity.Info, SelectedNodeId, showInLog: false);
        }
        Drain();
    }

    public void ClearSelection()
    {
        if (SelectedNodeId >= 0) Graph.Nodes[SelectedNodeId].Selected = false;
        SelectedNodeId = -1;
    }

    public ActionResult Perform(NodeAction action)
    {
        if (!CanAct) return ActionResult.Fail("Game is not running.");
        int id = SelectedNodeId;
        var result = action switch
        {
            NodeAction.Scan => Sim.Scan(id),
            NodeAction.Isolate => Sim.Isolate(id),
            NodeAction.Restore => Sim.Restore(id),
            NodeAction.ActivateFirewall => Sim.SetFirewall(id, true),
            NodeAction.DisableFirewall => Sim.SetFirewall(id, false),
            _ => ActionResult.Ok("")
        };
        Drain();
        return result;
    }

    public ActionResult SecureConnection(int connectionId)
    {
        if (!CanAct) return ActionResult.Fail("Game is not running.");
        var r = Sim.SecureConnection(connectionId);
        Drain();
        return r;
    }

    public ActionResult InspectPacket(int packetId)
    {
        if (!CanAct) return ActionResult.Fail("Game is not running.");
        var r = Sim.InspectPacket(packetId);
        Drain();
        return r;
    }
}
