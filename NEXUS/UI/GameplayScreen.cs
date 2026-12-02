using NEXUS.Audio;
using NEXUS.Core;
using NEXUS.Effects;
using NEXUS.Gameplay;
using NEXUS.Graphics;
using NEXUS.Input;
using NEXUS.Network;
using NEXUS.Simulation;
using NEXUS.Utilities;
using OpenTK.Windowing.GraphicsLibraryFramework;
using Matrix4 = OpenTK.Mathematics.Matrix4;

namespace NEXUS.UI;

/// <summary>
/// The simulation screen. Each frame follows the same order:
/// input -> game controller / simulation update -> animation update -> render network -> render effects -> render UI.
/// Rendering never changes game state.
/// </summary>
public sealed class GameplayScreen : Screen
{
    private readonly Camera2D _camera = new(UiLayout.NetView, NetworkFactory.WorldWidth, NetworkFactory.WorldHeight);
    private readonly NetworkSceneRenderer _scene;
    private readonly EffectsManager _fx = new();
    private readonly InteractionManager _interaction = new();
    private readonly Hud _hud;
    private readonly PauseOverlay _pause;
    private readonly ResultOverlay _result;

    private GameController? _gc;
    private float _animTime;
    private float _endTimer;
    private bool _resultQueued;
    private string _banner = "";
    private float _bannerAge = 99f;
    private Rgba _bannerColor = ColorPalette.Green;
    private float _alert;

    public GameplayScreen(AppServices services) : base(services)
    {
        _scene = new NetworkSceneRenderer(S.Shapes, S.Text);
        _hud = new Hud(S.Ui);
        _pause = new PauseOverlay(S)
        {
            OnResume = Resume,
            OnRestart = () => { if (_gc != null) S.Scene.StartMission(_gc.Mission.Index); },
            OnSettings = () => S.Scene.OpenSettings(GameState.Paused),
            OnMenu = () => S.Scene.GoTo(GameState.MainMenu)
        };
        _result = new ResultOverlay(S)
        {
            OnNext = () => { if (_gc != null) S.Scene.StartMission(_gc.Mission.Index + 1); },
            OnRetry = () => { if (_gc != null) S.Scene.StartMission(_gc.Mission.Index); },
            OnMenu = () => S.Scene.GoTo(GameState.MainMenu)
        };
    }

    public GameController? Controller => _gc;

    /// <summary>Create a fresh game for the given mission.</summary>
    public void Begin(int missionIndex)
    {
        if (_gc != null) _gc.EventProcessed -= OnGameEvent;
        _gc = new GameController(missionIndex, S.Store);
        _gc.EventProcessed += OnGameEvent;
        _fx.Clear();
        _scene.Reset();
        _camera.Reset(true);
        _interaction.Reset();
        _hud.ShowDetails = false;
        _animTime = 0f;
        _endTimer = 0f;
        _resultQueued = false;
        _bannerAge = 99f;
        _alert = 0f;
    }

    private void OnGameEvent(NetworkEvent e)
    {
        if (_gc == null) return;
        _fx.Handle(e, _gc.Graph);
        PlaySound(e);
        if (e.Type == NetworkEventType.ObjectiveCompleted)
        {
            _banner = e.Message;
            _bannerAge = 0f;
            _bannerColor = ColorPalette.Green;
        }
        else if (e.Type == NetworkEventType.MissionFailed)
        {
            _banner = "MISSION FAILED";
            _bannerAge = 0f;
            _bannerColor = ColorPalette.Red;
        }
        if (e.ShowInLog && e.Severity == EventSeverity.Danger) _alert = 1f;
    }

    private float _lastBlockSound = -1f;

    /// <summary>Maps simulation events to sound effects.</summary>
    private void PlaySound(NetworkEvent e)
    {
        switch (e.Type)
        {
            case NetworkEventType.NodeSelected: AudioService.Play(Sfx.Select); break;
            case NetworkEventType.NodeScanStarted: AudioService.Play(Sfx.ScanStart); break;
            case NetworkEventType.NodeScanned: AudioService.Play(Sfx.ScanDone); break;
            case NetworkEventType.ThreatDetected: AudioService.Play(Sfx.ThreatDetected); break;
            case NetworkEventType.NodeWarning: AudioService.Play(Sfx.Warning); break;
            case NetworkEventType.NodeCompromised: AudioService.Play(Sfx.Compromised); break;
            case NetworkEventType.NodeIsolated: AudioService.Play(Sfx.Isolate); break;
            case NetworkEventType.NodeRestored: AudioService.Play(Sfx.Restore); break;
            case NetworkEventType.FirewallToggled: AudioService.Play(e.Value > 0.5f ? Sfx.FirewallOn : Sfx.FirewallOff); break;
            case NetworkEventType.FirewallOverloaded: AudioService.Play(Sfx.Overload); break;
            case NetworkEventType.ConnectionSecured: AudioService.Play(Sfx.LinkSecured); break;
            case NetworkEventType.ThreatRepelled: AudioService.Play(Sfx.LinkSecured); break;
            case NetworkEventType.PacketInspected: AudioService.Play(Sfx.Inspect); break;
            case NetworkEventType.ObjectiveCompleted: AudioService.Play(Sfx.Objective); break;
            case NetworkEventType.ActionDenied: AudioService.Play(Sfx.Denied); break;
            case NetworkEventType.MissionWon: AudioService.Play(Sfx.Win); break;
            case NetworkEventType.MissionFailed: AudioService.Play(Sfx.Lose); break;
            case NetworkEventType.PacketBlocked:
                // Blocks can come in bursts: at most one sound every 0.12 s.
                if (S.Time.Time - _lastBlockSound > 0.12f)
                {
                    _lastBlockSound = S.Time.Time;
                    AudioService.Play(Sfx.Blocked);
                }
                break;
        }
    }

    private void Pause()
    {
        AudioService.Play(Sfx.Pause);
        S.Scene.GoTo(GameState.Paused, instant: true);
        _pause.Show();
    }

    private void Resume()
    {
        AudioService.Play(Sfx.Resume);
        S.Scene.GoTo(GameState.Playing, instant: true);
    }

    private void Execute(NodeAction action)
    {
        if (_gc == null) return;
        if (action == NodeAction.ViewDetails) _hud.ShowDetails = !_hud.ShowDetails;
        else _gc.Perform(action);
    }

    private void HotKey(NodeAction action)
    {
        if (_gc?.SelectedNode == null) return;
        if (action == NodeAction.ActivateFirewall && _gc.SelectedNode.FirewallActive) action = NodeAction.DisableFirewall;
        Execute(action);
    }

    // ------------------------------------------------------------------ update

    public override void Update(float dt)
    {
        base.Update(dt);
        if (_gc == null) return;

        var input = S.Input;
        var state = S.Scene.State;
        bool playing = state == GameState.Playing;
        _fx.ParticlesEnabled = S.Store.Settings.Particles;
        _gc.Paused = !playing;

        // 1. Input
        if (playing)
        {
            if (input.KeyPressed(Keys.P) || input.KeyPressed(Keys.Escape)) Pause();
            else if (input.KeyPressed(Keys.R)) S.Scene.StartMission(_gc.Mission.Index);
            else
            {
                if (input.KeyPressed(Keys.D1) || input.KeyPressed(Keys.KeyPad1)) HotKey(NodeAction.Scan);
                if (input.KeyPressed(Keys.D2) || input.KeyPressed(Keys.KeyPad2)) HotKey(NodeAction.Isolate);
                if (input.KeyPressed(Keys.D3) || input.KeyPressed(Keys.KeyPad3)) HotKey(NodeAction.Restore);
                if (input.KeyPressed(Keys.D4) || input.KeyPressed(Keys.KeyPad4)) HotKey(NodeAction.ActivateFirewall);
                if (input.KeyPressed(Keys.D5) || input.KeyPressed(Keys.KeyPad5)) HotKey(NodeAction.ViewDetails);
                if (input.KeyPressed(Keys.F)) _camera.Reset();
            }
        }
        else if (state == GameState.Paused)
        {
            if (input.KeyPressed(Keys.P) || input.KeyPressed(Keys.Escape)) Resume();
            else if (input.KeyPressed(Keys.R)) S.Scene.StartMission(_gc.Mission.Index);
            _pause.Update(S.Time.Delta);
        }
        else if (state == GameState.MissionResult)
        {
            _result.Update(S.Time.Delta);
        }

        // 2. Simulation (controller ignores the call while paused or finished)
        _gc.Update(dt);

        // 3. Animation
        if (playing || state == GameState.MissionResult)
        {
            _fx.Update(dt);
            _animTime += dt;
        }
        _camera.Update(S.Time.Delta);
        _scene.Update(playing ? dt : 0f, _gc, _interaction.HoverNodeId);
        _bannerAge += S.Time.Delta;
        _alert = MathF.Max(0f, _alert - S.Time.Delta * 1.1f);

        // 4. Picking and HUD
        if (playing) _interaction.Update(input, _gc, _camera);
        else _interaction.Reset();

        _hud.Update(S.Time.Delta, input, _gc, playing, Execute);
        if (playing && _hud.PauseClicked) Pause();
        else if (playing && _hud.SettingsClicked)
        {
            Pause();
            S.Scene.OpenSettings(GameState.Paused);
        }

        // Mission over: let the player see the last moments, then show the result.
        if (playing && _gc.Status != GameStatus.Running && !_resultQueued)
        {
            _endTimer += S.Time.Delta;
            if (_endTimer > 1.4f)
            {
                _resultQueued = true;
                _result.Show(_gc);
                S.Scene.GoTo(GameState.MissionResult, instant: true);
            }
        }
    }

    // ------------------------------------------------------------------ draw

    public override void Draw()
    {
        if (_gc == null) return;
        var r = S.Renderer;
        var s = S.Shapes;

        S.Background.Draw(S.Time.Time, S.Store.Settings.AnimatedGrid);

        // Network view: darker backdrop, then the world drawn through the camera and clipped to the view.
        s.Rect(UiLayout.NetView, ColorPalette.PanelDark.WithAlpha(0.5f));
        r.SetClip(UiLayout.NetView);
        r.SetView(_camera.View);
        _scene.Draw(_gc, _animTime, _interaction.HoverNodeId, _interaction.HoverPacketId);
        _fx.Draw(s);
        r.SetView(Matrix4.Identity);
        r.ClearClip();

        s.RoundedRectOutline(UiLayout.NetView, 4, 1.5f, ColorPalette.Cyan.WithAlpha(0.25f), 3);
        s.CornerBrackets(UiLayout.NetView.Inflate(-4), 26, 2.5f, ColorPalette.Cyan.WithAlpha(0.7f));

        _hud.DrawAlertFlash(_alert);
        _hud.Draw(_gc, S.Time.Time, _interaction.HoverPacketId, S.Input.Mouse);
        _hud.DrawBanner(_banner, _bannerAge, _bannerColor);

        if (S.Scene.State == GameState.Playing) _hud.DrawOverlays(_gc, _interaction.HoverPacketId, S.Input.Mouse);
        if (S.Scene.State == GameState.Paused) _pause.Draw();
        if (S.Scene.State == GameState.MissionResult) _result.Draw();
    }
}
