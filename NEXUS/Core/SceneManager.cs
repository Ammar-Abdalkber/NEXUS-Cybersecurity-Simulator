using NEXUS.Graphics;
using NEXUS.UI;
using NEXUS.Utilities;

namespace NEXUS.Core;

/// <summary>
/// State machine for the screens with a short fade between them.
/// Playing, Paused and MissionResult all live inside the gameplay screen.
/// </summary>
public sealed class SceneManager
{
    private enum Phase { Idle, FadingOut, FadingIn }

    private const float FadeOut = 0.18f, FadeIn = 0.26f;

    private readonly AppServices _s;
    private readonly Dictionary<GameState, Screen> _screens = new();
    private Phase _phase = Phase.Idle;
    private float _phaseTime;
    private GameState _pending;

    public SceneManager(AppServices services)
    {
        _s = services;
        Gameplay = new GameplayScreen(_s);
        _screens[GameState.MainMenu] = new MainMenuScreen(_s);
        _screens[GameState.MissionSelect] = new MissionSelectScreen(_s);
        _screens[GameState.HowToPlay] = new HowToPlayScreen(_s);
        _screens[GameState.Settings] = new SettingsScreen(_s);
        _screens[GameState.Playing] = Gameplay;
        _screens[GameState.Paused] = Gameplay;
        _screens[GameState.MissionResult] = Gameplay;

        State = GameState.MainMenu;
        ActiveScreen.OnEnter();
    }

    public GameplayScreen Gameplay { get; }
    public GameState State { get; private set; }
    public GameState SettingsReturn { get; set; } = GameState.MainMenu;
    public int SelectedMission { get; set; } = 1;

    private Screen ActiveScreen => _screens[State];
    private float Fade => _phase switch
    {
        Phase.FadingOut => MathUtils.SmoothStep(_phaseTime / FadeOut),
        Phase.FadingIn => 1f - MathUtils.SmoothStep(_phaseTime / FadeIn),
        _ => 0f
    };

    /// <summary>Switch screen. Instant switches are used for pause/resume inside the gameplay screen.</summary>
    public void GoTo(GameState next, bool instant = false)
    {
        if (_phase == Phase.FadingOut) return;
        if (instant)
        {
            State = next;
            return;
        }
        _pending = next;
        _phase = Phase.FadingOut;
        _phaseTime = 0f;
    }

    public void StartMission(int index)
    {
        SelectedMission = index;
        Gameplay.Begin(index);
        GoTo(GameState.Playing);
    }

    public void OpenSettings(GameState returnTo)
    {
        SettingsReturn = returnTo;
        GoTo(GameState.Settings, instant: returnTo == GameState.Paused);
    }

    public void Update(float dt)
    {
        if (_phase != Phase.Idle)
        {
            _phaseTime += dt;
            if (_phase == Phase.FadingOut && _phaseTime >= FadeOut)
            {
                var prev = State;
                State = _pending;
                if (!ReferenceEquals(_screens[prev], ActiveScreen) || prev != State) ActiveScreen.OnEnter();
                _phase = Phase.FadingIn;
                _phaseTime = 0f;
            }
            else if (_phase == Phase.FadingIn && _phaseTime >= FadeIn)
            {
                _phase = Phase.Idle;
            }
        }

        // Ignore clicks while fading so a button cannot fire twice.
        ActiveScreen.Update(dt);
    }

    public void Draw()
    {
        ActiveScreen.Draw();
        float f = Fade;
        if (f > 0.001f)
            _s.Shapes.Rect(0, 0, UiLayout.Width, UiLayout.Height, new Rgba(0.02f, 0.03f, 0.06f, f));
    }
}
