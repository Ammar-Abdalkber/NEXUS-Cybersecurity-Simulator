using NEXUS.Audio;
using NEXUS.Gameplay;
using NEXUS.Network;
using NEXUS.Simulation;
using NEXUS.Text;
using NEXUS.Utilities;

// Headless self-tests for everything that does not need OpenGL.
// Run:  dotnet run --project NEXUS.SelfTests
Logger.EchoToConsole = false;
int passed = 0, failed = 0;

void Check(bool condition, string name)
{
    if (condition) { passed++; Console.WriteLine($"  PASS  {name}"); }
    else { failed++; Console.WriteLine($"  FAIL  {name}"); }
}

void Step(GameController g, float seconds, float dt = 1f / 60f)
{
    for (float t = 0; t < seconds && g.Status == GameStatus.Running; t += dt) g.Update(dt);
}

void StepSim(SimulationManager s, float seconds, float dt = 1f / 60f)
{
    for (float t = 0; t < seconds; t += dt) { s.Update(dt); while (s.TryDequeueEvent(out _)) { } }
}

NetworkNode N(GameController g, string name) => g.Graph.FindByName(name)!;

// ------------------------------------------------------------------ font
Console.WriteLine("Font");
Check(PixelFont.HasGlyph('A') && PixelFont.HasGlyph('z') && PixelFont.HasGlyph('7') && PixelFont.HasGlyph('%'), "glyphs load, lower case maps");
Check(PixelFont.Measure("AB", 2) == 2 * 6 * 2 - 2, "measure");
Check(PixelFont.Wrap("ONE TWO THREE FOUR", 1, PixelFont.Measure("ONE TWO", 1)).Count == 3, "word wrap");
foreach (char c in "NEXUS")
{
    var rows = new char[7][];
    for (int y = 0; y < 7; y++) rows[y] = "     ".ToCharArray();
    foreach (var r in PixelFont.GetRuns(c))
        for (int i = 0; i < r.Width; i++) rows[r.Y][r.X + i] = '#';
    Console.WriteLine($"    '{c}'");
    foreach (var row in rows) Console.WriteLine("    " + new string(row));
}

// ------------------------------------------------------------------ graph
Console.WriteLine("Graph");
var graph = NetworkFactory.CreateStandard();
Check(graph.Nodes.Count == 12, "12 nodes");
Check(graph.Connections.Count == 12, "12 connections (not fully meshed)");
Check(graph.Nodes.All((n) => n.Position.X > 0 && n.Position.X < NetworkFactory.WorldWidth), "nodes inside the world");
var ext = graph.FindFirst(NodeType.ExternalNetwork)!;
var coreNode = graph.FindFirst(NodeType.CoreServer)!;
var fwNode = graph.FindFirst(NodeType.Firewall)!;
var path = graph.FindPath(ext.Id, coreNode.Id);
Check(path != null && path.Count == 5 && path.Contains(fwNode.Id), "external -> core goes through the firewall");
fwNode.State = NodeState.Isolated;
Check(graph.FindPath(ext.Id, coreNode.Id) == null, "no path when the firewall is isolated");
fwNode.State = NodeState.Secure;
Check(NetworkFactory.CreateStandard(2).Nodes.Count == 10, "workstation count is configurable");
Check(graph.IncomingCount(coreNode.Id) + graph.OutgoingCount(coreNode.Id) == 3, "core has 3 links");
Check(graph.ComputeHealth() > 99.9f, "fresh network health is 100%");

// ------------------------------------------------------------------ packets
Console.WriteLine("Packets");
{
    var sim = new SimulationManager(NetworkFactory.CreateStandard(), 7);
    StepSim(sim, 20f);
    Check(sim.PacketsDelivered > 10, $"packets get delivered ({sim.PacketsDelivered})");
    Check(sim.Packets.ActiveCount >= 0 && sim.Packets.ActiveCount < PacketManager.PoolSize, "pool never overflows");
    Check(PacketManager.BaseSpeed(PacketType.Threat) > PacketManager.BaseSpeed(PacketType.Normal) &&
          PacketManager.BaseSpeed(PacketType.Normal) > PacketManager.BaseSpeed(PacketType.Secure), "packet types have different speeds");
    var c = sim.Graph.FindFirst(NodeType.CoreServer)!;
    var w = sim.Graph.FindByName("WS-A")!;
    var p = sim.Packets.Spawn(w.Id, c.Id, PacketType.Normal)!;
    int id1 = p.Id;
    StepSim(sim, 0.3f);
    sim.Graph.FindByName("SEC GATEWAY")!.State = NodeState.Isolated;
    foreach (var cn in sim.Graph.ConnectionsOf(sim.Graph.FindByName("SEC GATEWAY")!.Id)) cn.Status = ConnectionStatus.Disabled;
    StepSim(sim, 0.2f);
    Check(!p.Active || p.Id != id1, "packet is dropped when its link is isolated");
}

// ------------------------------------------------------------------ threat lifecycle + actions
Console.WriteLine("Threats and actions");
{
    var g = new GameController(3);
    var ws = N(g, "WS-A");
    Step(g, 12f);
    var th = g.Sim.Threats.Threats.First(t => t.Type == ThreatType.CompromisedNode);
    Check(th.Activated && th.State == ThreatState.Active, "internal threat activates after its delay");
    Check(ws.State == NodeState.Secure, "infection is hidden at first");
    Step(g, 12f);
    Check(ws.State == NodeState.Warning, "node shows a warning after a while");

    g.SelectNode(ws.Id);
    Check(g.Perform(NodeAction.Scan).Success, "scan starts");
    Step(g, 1f);
    Check(ws.Scanning && ws.ScanProgress > 0.2f && ws.ScanProgress < 0.7f, "scan progress advances");
    Step(g, 2f);
    Check(ws.Scanned && th.State == ThreatState.Detected && ws.State == NodeState.Compromised, "scan detects the threat");

    Check(!g.Perform(NodeAction.Restore).Success, "cannot restore a node that is not isolated");
    Check(g.Perform(NodeAction.Isolate).Success && ws.State == NodeState.Isolated, "isolate works");
    Check(th.State == ThreatState.Contained, "threat becomes contained");
    Check(g.Graph.ConnectionsOf(ws.Id).All(c => !c.IsActive), "all links of the node are down");
    Check(g.Graph.FindPath(ws.Id, g.Sim.Core!.Id) == null, "isolated node has no route");

    Check(g.Perform(NodeAction.Restore).Success && ws.State == NodeState.Restoring, "restore starts");
    Step(g, 6f);
    Check(ws.State == NodeState.Secure && ws.Health >= 99.9f, "node is secure after restore");
    Check(th.State == ThreatState.Resolved, "threat becomes resolved");
    Check(g.Graph.ConnectionsOf(ws.Id).All(c => c.IsActive), "links come back");

    g.SelectNode(g.Sim.Core!.Id);
    Check(!g.Perform(NodeAction.Isolate).Success, "core server cannot be isolated");
}
{
    var g = new GameController(1);
    var ws = N(g, "WS-C");
    g.SelectNode(ws.Id);
    g.Perform(NodeAction.Isolate);
    Check(g.Sim.FalseIsolations == 1 && g.Score.Score < 0 + 1, "isolating a clean node is penalised");
}
{
    var sim = new SimulationManager(NetworkFactory.CreateStandard(), 3);
    sim.Scan(0); sim.Scan(1); sim.Scan(2); sim.Scan(3);
    var r = new[] { sim.Scan(4), sim.Scan(5), sim.Scan(6) };
    StepSim(sim, 0.1f);
    Check(sim.Energy < 100f, "actions cost energy");
    for (int i = 0; i < 30; i++) sim.SecureConnection(i % sim.Graph.Connections.Count);
    Check(sim.Energy >= 0f, "energy never goes negative");
}

// ------------------------------------------------------------------ firewall and secured links
Console.WriteLine("Firewall");
{
    var on = new SimulationManager(NetworkFactory.CreateStandard(), 11);
    var coreOn = on.Core!;
    on.Threats.Spawn(ThreatType.MalwareInfection, coreOn.Id, 2, ThreatOrigin.External, 0f);
    StepSim(on, 25f);
    Check(on.Threats.Threats[0].State == ThreatState.Resolved && on.PacketsBlocked >= 8, $"firewall ON repels the wave ({on.PacketsBlocked} blocked)");

    var g = NetworkFactory.CreateStandard();
    g.FindFirst(NodeType.Firewall)!.FirewallActive = false;
    var off = new SimulationManager(g, 11);
    off.Threats.Spawn(ThreatType.MalwareInfection, off.Core!.Id, 2, ThreatOrigin.External, 0f);
    StepSim(off, 25f);
    Check(off.Threats.Threats[0].Activated && off.Core.Health < 100f, "firewall OFF lets the malware reach the core");

    var sec = new SimulationManager(NetworkFactory.CreateStandard(), 11);
    sec.Graph.FindFirst(NodeType.Firewall)!.FirewallActive = false;
    sec.SecureConnection(sec.Graph.GetConnection(sec.Graph.FindFirst(NodeType.Router)!.Id, sec.Core!.Id)!.Id);
    sec.Threats.Spawn(ThreatType.MalwareInfection, sec.Core.Id, 2, ThreatOrigin.External, 0f);
    StepSim(sec, 25f);
    Check(!sec.Threats.Threats[0].Activated, "a secured link blocks hostile packets too");

    var ov = new SimulationManager(NetworkFactory.CreateStandard(), 5);
    for (int i = 0; i < 5; i++) ov.Threats.Spawn(ThreatType.MalwareInfection, ov.Core!.Id, 3, ThreatOrigin.External, 0f);
    bool overloaded = false;
    for (float t = 0; t < 20f; t += 1f / 60f)
    {
        ov.Update(1f / 60f);
        while (ov.TryDequeueEvent(out var e)) overloaded |= e.Type == NetworkEventType.FirewallOverloaded;
    }
    Check(overloaded, "a heavy attack can overload the firewall");
}

// ------------------------------------------------------------------ determinism / frame-rate independence
Console.WriteLine("Timing");
{
    float Activation(float dt)
    {
        var s = new SimulationManager(NetworkFactory.CreateStandard(), 1);
        s.Threats.Spawn(ThreatType.CompromisedNode, 2, 2, ThreatOrigin.Internal, 6f);
        float t = 0;
        while (!s.Threats.Threats[0].Activated && t < 20f) { s.Update(dt); t += dt; }
        return t;
    }
    float a30 = Activation(1f / 30f), a144 = Activation(1f / 144f);
    Check(MathF.Abs(a30 - 6f) < 0.1f && MathF.Abs(a144 - 6f) < 0.1f, $"timers are frame-rate independent (30fps {a30:0.00}s, 144fps {a144:0.00}s)");

    int Delivered(int seed) { var s = new SimulationManager(NetworkFactory.CreateStandard(), seed); StepSim(s, 15f); return s.PacketsDelivered; }
    Check(Delivered(42) == Delivered(42), "same seed gives the same run");
}

// ------------------------------------------------------------------ missions played by bots
Console.WriteLine("Missions (bot playthroughs)");
{
    var g = new GameController(1);
    var core = g.Sim.Core!;
    g.SelectNode(core.Id); Step(g, 0.2f);
    g.SelectNode(N(g, "FIREWALL").Id); g.Perform(NodeAction.Scan); Step(g, 3f);
    g.Perform(NodeAction.ActivateFirewall); Step(g, 1.2f);
    g.SelectNode(N(g, "MAIN ROUTER").Id); g.Perform(NodeAction.Scan); Step(g, 3f);
    while (g.Elapsed < 18f) Step(g, 0.5f);
    g.SelectNode(N(g, "WS-B").Id); g.Perform(NodeAction.Scan); Step(g, 3f);
    Step(g, 300f);
    Check(g.Status == GameStatus.Won, $"mission 1 can be won (score {g.Result?.Score}, stars {g.Result?.Stars}, t={g.Elapsed:0}s)");
    Check(g.Mission.Objectives.All(o => o.Completed), "mission 1: every objective completed");
    Check(g.Score.Score > 0 && g.Result!.Stars >= 1, "mission 1 gives score and stars");
    Console.WriteLine($"    M1 score {g.Result!.Score}, stars {g.Result.Stars}, core {core.Health:0}%");
}
{
    var g = new GameController(1);
    Step(g, 260f);
    Check(g.Status == GameStatus.Failed, $"mission 1 fails when the player does nothing ({g.Mission.FailReason})");
    Check(g.Result != null && g.Result.Stars == 0, "failed mission has 0 stars");
}
{
    var g = new GameController(2);
    int safety = 0;
    bool scanned = false, defended = false, secured = false;
    while (g.Status == GameStatus.Running && safety++ < 6000)
    {
        Step(g, 0.1f);
        foreach (var p in g.Sim.Packets.Pool)
            if (p.Active && p.Type == PacketType.Suspicious && !p.Inspected && g.Mission.Objectives[0].Count < 3)
                g.InspectPacket(p.Id);
        var ws = N(g, "WS-C");
        if (!scanned && g.Elapsed > 9f && g.Mission.Objectives[0].Completed)
        { g.SelectNode(ws.Id); scanned = g.Perform(NodeAction.Scan).Success; }
        if (scanned && !defended && g.Mission.Objectives[1].Completed)
        { g.SelectNode(ws.Id); defended = g.Perform(NodeAction.Isolate).Success; }
        if (!secured && g.Sim.Threats.Threats.Any(t => t.Type == ThreatType.DenialOfService && t.Activated))
        {
            var c = g.Graph.GetConnection(N(g, "EXTERNAL NET").Id, N(g, "SEC GATEWAY").Id)!;
            secured = g.SecureConnection(c.Id).Success;
        }
    }
    Check(g.Status == GameStatus.Won, $"mission 2 can be won (score {g.Result?.Score}, stars {g.Result?.Stars}, t={g.Elapsed:0}s)");
    Console.WriteLine($"    M2 score {g.Result?.Score}, stars {g.Result?.Stars}");
}
{
    var g = new GameController(3);
    int safety = 0;
    while (g.Status == GameStatus.Running && safety++ < 9000)
    {
        Step(g, 0.2f);
        foreach (var ws in g.Graph.OfType(NodeType.Workstation))
        {
            if (ws.State == NodeState.Warning && !ws.Scanning) { g.SelectNode(ws.Id); g.Perform(NodeAction.Scan); }
            else if (ws.State == NodeState.Compromised) { g.SelectNode(ws.Id); g.Perform(NodeAction.Isolate); }
            else if (ws.State == NodeState.Isolated) { g.SelectNode(ws.Id); g.Perform(NodeAction.Restore); }
        }
    }
    Check(g.Status == GameStatus.Won, $"mission 3 can be won (score {g.Result?.Score}, stars {g.Result?.Stars}, t={g.Elapsed:0}s)");
    Console.WriteLine($"    M3 score {g.Result?.Score}, stars {g.Result?.Stars}");
}
{
    var g = new GameController(3);
    Step(g, 400f);
    Check(g.Status == GameStatus.Failed, $"mission 3 fails when ignored ({g.Mission.FailReason})");
}

// ------------------------------------------------------------------ audio
Console.WriteLine("Audio");
{
    float[] RenderAudio(AudioEngine e, double seconds)
    {
        int frames = (int)(seconds * AudioEngine.SampleRate);
        var buf = new float[frames * 2];
        for (int pos = 0; pos < frames; pos += 700)
            e.Render(buf, pos * 2, Math.Min(700, frames - pos));
        return buf;
    }
    (double Peak, double Rms, bool Finite) Measure(float[] b, int skip = 0)
    {
        double peak = 0, sum = 0; bool ok = true; int n = 0;
        for (int i = skip; i < b.Length; i++)
        {
            if (!float.IsFinite(b[i])) { ok = false; continue; }
            peak = Math.Max(peak, Math.Abs(b[i])); sum += b[i] * b[i]; n++;
        }
        return (peak, Math.Sqrt(sum / Math.Max(1, n)), ok);
    }

    var menu = new AudioEngine(); menu.SetTrack(MusicTrack.Menu);
    var m = Measure(RenderAudio(menu, 30), 44100 * 4);
    Check(m.Finite && m.Peak < 1.0 && m.Rms > 0.01, $"menu music is audible and clean (peak {m.Peak:0.00})");

    double RmsAt(float intensity)
    {
        var e = new AudioEngine(); e.SetTrack(MusicTrack.Game); e.SetIntensity(intensity);
        var r = Measure(RenderAudio(e, 24), 44100 * 10);
        return r.Finite && r.Peak < 1.0 ? r.Rms : -1;
    }
    double calm = RmsAt(0.05f), tense = RmsAt(0.55f), critical = RmsAt(1f);
    Check(calm > 0.01 && calm < tense && tense <= critical * 1.05, $"game music gets fuller with intensity (rms {calm:0.000} < {tense:0.000} <= {critical:0.000})");

    var mute = new AudioEngine(); mute.SetTrack(MusicTrack.Game); mute.SetIntensity(1f); mute.Muted = true;
    var mb = RenderAudio(mute, 3);
    Check(Measure(mb, 44100 * 2).Rms < 1e-4, "mute silences everything");
    var zero = new AudioEngine(); zero.SetTrack(MusicTrack.Game); zero.MusicVolume = 0f;
    Check(Measure(RenderAudio(zero, 3), 44100).Rms < 1e-4, "music volume 0 is silent");

    var sw = new AudioEngine(); sw.SetTrack(MusicTrack.Menu);
    var all = new List<float>(); all.AddRange(RenderAudio(sw, 5)); sw.SetTrack(MusicTrack.Game); sw.SetIntensity(0.8f); all.AddRange(RenderAudio(sw, 5)); sw.SetTrack(MusicTrack.None); all.AddRange(RenderAudio(sw, 3));
    var swm = Measure(all.ToArray());
    Check(swm.Finite && swm.Peak < 1.0, "switching tracks is clean (no NaN, no clipping)");

    bool allSfxOk = true; string badSfx = "";
    foreach (var sfx in Enum.GetValues<Sfx>())
    {
        var e = new AudioEngine(); e.Play(sfx);
        var b = RenderAudio(e, 3.5);
        var r = Measure(b);
        double tail = 0; for (int i = 3 * 44100 * 2; i < b.Length; i++) tail = Math.Max(tail, Math.Abs(b[i]));
        if (!r.Finite || r.Peak < 0.02 || r.Peak >= 1.0 || tail > 1e-6) { allSfxOk = false; badSfx += sfx + " "; }
    }
    Check(allSfxOk, "every sound effect is audible, finite, below clipping and ends in silence" + (badSfx.Length > 0 ? ": " + badSfx : ""));

    var spam = new AudioEngine();
    for (int i = 0; i < 500; i++) spam.Play(Sfx.Blocked);
    var sp = Measure(RenderAudio(spam, 2));
    Check(sp.Finite && sp.Peak < 1.0, "sound spam is limited and does not clip");
}

// ------------------------------------------------------------------ progress store
Console.WriteLine("Progress");
{
    string file = Path.Combine(Path.GetTempPath(), $"nexus_test_{Guid.NewGuid():N}.json");
    var store = new ProgressStore(file);
    Check(store.IsUnlocked(1) && !store.IsUnlocked(2) && !store.IsUnlocked(3), "only mission 1 is unlocked at the start");
    store.Record(1, 800, 2);
    store.Settings.ShowFps = true;
    store.Save();
    var again = new ProgressStore(file);
    again.Load();
    Check(again.IsUnlocked(2) && !again.IsUnlocked(3) && again.Get(1).Stars == 2 && again.Settings.ShowFps, "progress survives a save/load round trip");
    again.Settings.UnlockAll = true;
    Check(again.IsUnlocked(3), "unlock-all setting works");
    File.WriteAllText(file, "{ not json");
    var broken = new ProgressStore(file);
    broken.Load();
    Check(broken.IsUnlocked(1), "a corrupt save file does not crash");
    File.Delete(file);
}

Console.WriteLine();
Console.WriteLine($"{passed} passed, {failed} failed");
return failed == 0 ? 0 : 1;
