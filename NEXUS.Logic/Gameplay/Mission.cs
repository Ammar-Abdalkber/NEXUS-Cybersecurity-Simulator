using NEXUS.Network;
using NEXUS.Simulation;

namespace NEXUS.Gameplay;

/// <summary>
/// Base class for missions. A mission builds its network, schedules scripted threats,
/// reacts to simulation events and decides when the player has won or lost.
/// It never touches rendering code.
/// </summary>
public abstract class Mission
{
    private sealed class Scheduled
    {
        public float Time;
        public Action Run = () => { };
        public bool Done;
    }

    private readonly List<Scheduled> _schedule = new();

    public abstract int Index { get; }
    public abstract string Name { get; }
    public abstract string Description { get; }
    public abstract string ObjectiveSummary { get; }
    public abstract int Difficulty { get; }

    /// <summary>Score needed for the 2nd and 3rd star.</summary>
    public abstract int[] StarThresholds { get; }

    public virtual int Seed => 1000 + Index;
    public virtual float TimeLimit => 0f;
    protected virtual float MinNetworkHealth => 25f;

    public List<Objective> Objectives { get; } = new();
    public string Hint { get; protected set; } = "";
    public bool IsWon { get; private set; }
    public bool IsFailed { get; private set; }
    public string FailReason { get; private set; } = "";
    public float Elapsed { get; private set; }

    protected SimulationManager Sim { get; private set; } = null!;

    public abstract NetworkGraph CreateNetwork();
    protected abstract void OnStart();
    protected virtual void OnUpdate(float dt) { }
    public virtual void OnEvent(NetworkEvent e) { }

    public float Progress
    {
        get
        {
            var required = Objectives.Where(o => !o.Optional).ToList();
            if (required.Count == 0) return 0f;
            return required.Sum(o => o.Completed ? 1f : o.Progress * 0.9f) / required.Count;
        }
    }

    public void Start(SimulationManager sim)
    {
        Sim = sim;
        Elapsed = 0f;
        IsWon = IsFailed = false;
        FailReason = "";
        Objectives.Clear();
        _schedule.Clear();
        OnStart();
        Sim.Raise(NetworkEventType.MissionStarted, $"MISSION {Index:00} STARTED: {Name.ToUpperInvariant()}");
    }

    public void Update(float dt)
    {
        if (IsWon || IsFailed) return;
        Elapsed += dt;

        foreach (var s in _schedule)
        {
            if (s.Done || Elapsed < s.Time) continue;
            s.Done = true;
            s.Run();
        }

        OnUpdate(dt);
        EvaluateFailure();
        if (!IsFailed && Objectives.Where(o => !o.Optional).All(o => o.Completed))
            IsWon = true;
    }

    private void EvaluateFailure()
    {
        var core = Sim.Core;
        if (core == null || core.Health <= 0f || core.State == NodeState.Offline)
            Fail("THE CORE SERVER WENT OFFLINE");
        else if (Sim.NetworkHealth < MinNetworkHealth)
            Fail("NETWORK INTEGRITY COLLAPSED");
        else if (TimeLimit > 0f && Elapsed >= TimeLimit)
            Fail("TIME EXPIRED");
    }

    protected void Fail(string reason)
    {
        if (IsFailed || IsWon) return;
        IsFailed = true;
        FailReason = reason;
    }

    protected void At(float time, Action action) => _schedule.Add(new Scheduled { Time = time, Run = action });

    protected Objective Add(Objective o)
    {
        Objectives.Add(o);
        return o;
    }

    protected void Complete(Objective o)
    {
        if (o.Completed) return;
        o.Completed = true;
        o.Progress = 1f;
        Sim.Raise(NetworkEventType.ObjectiveCompleted, $"OBJECTIVE COMPLETE: {o.Title.ToUpperInvariant()}",
            EventSeverity.Success);
    }

    protected NetworkNode Node(string name) => Sim.Graph.FindByName(name)
        ?? throw new InvalidOperationException($"Mission node '{name}' does not exist.");
}
