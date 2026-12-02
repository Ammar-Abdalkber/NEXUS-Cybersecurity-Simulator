using NEXUS.Audio;
using NEXUS.Gameplay;
using NEXUS.Simulation;
using NEXUS.Graphics;
using NEXUS.Utilities;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace NEXUS.Core;

/// <summary>
/// The application window. Owns the OpenGL context and drives the loop:
/// input -> update (deltaTime) -> render. Named NexusWindow to avoid clashing with OpenTK's GameWindow.
/// </summary>
public sealed class NexusWindow : GameWindow, IWindowControl
{
    private AppServices? _services;
    private ProgressStore? _store;
    private int _errorCount;
    private AudioEngine? _audio;
    private AudioOutput? _audioOutput;

    public NexusWindow(GameWindowSettings gws, NativeWindowSettings nws) : base(gws, nws) { }

    protected override void OnLoad()
    {
        base.OnLoad();
        try
        {
            Logger.FilePath = Path.Combine(AppContext.BaseDirectory, "nexus.log");
            Logger.Info($"OpenGL {GL.GetString(StringName.Version)} | GLSL {GL.GetString(StringName.ShadingLanguageVersion)} | {GL.GetString(StringName.Renderer)} | {GL.GetString(StringName.Vendor)}");

            _store = new ProgressStore(ProgressStore.DefaultPath());
            _store.Load();

            var renderer = new Renderer();
            renderer.Resize(FramebufferSize.X, FramebufferSize.Y);
            _services = new AppServices(renderer, _store, this);
            ApplyWindowSettings();

            // Sound is optional: if the device fails the game just stays silent.
            _audio = new AudioEngine();
            AudioService.Engine = _audio;
            _audioOutput = new AudioOutput();
            _audioOutput.Start(_audio);
            Logger.Info("NEXUS started.");
        }
        catch (Exception ex)
        {
            Logger.Error("Startup failed", ex);
            ErrorDialog.Show("NEXUS could not start", ex.Message + "\n\nDetails are in nexus.log next to NEXUS.exe.");
            Close();
        }
    }

    public void RequestExit() => Close();

    public void ApplyWindowSettings()
    {
        if (_store == null) return;
        VSync = _store.Settings.VSync ? VSyncMode.On : VSyncMode.Off;
        var desired = _store.Settings.Fullscreen ? WindowState.Fullscreen : WindowState.Normal;
        if (WindowState != desired) WindowState = desired;
    }

    protected override void OnResize(ResizeEventArgs e)
    {
        base.OnResize(e);
        _services?.Renderer.Resize(FramebufferSize.X, FramebufferSize.Y);
    }

    protected override void OnUpdateFrame(FrameEventArgs args)
    {
        base.OnUpdateFrame(args);
        if (_services == null || _store == null) return;
        try
        {
            _services.Time.Update(args.Time);
            _services.Input.Update(MouseState, KeyboardState, ClientSize.X, ClientSize.Y, IsFocused);

            if (KeyboardState.IsKeyPressed(Keys.F11))
            {
                _store.Settings.Fullscreen = !_store.Settings.Fullscreen;
                _store.Save();
                ApplyWindowSettings();
            }
            if (KeyboardState.IsKeyPressed(Keys.M))
            {
                _store.Settings.Muted = !_store.Settings.Muted;
                _store.Save();
            }
            _services.Scene.Update(_services.Time.Delta);
            UpdateAudio();
        }
        catch (Exception ex)
        {
            ReportFrameError("update", ex);
        }
    }

    protected override void OnRenderFrame(FrameEventArgs args)
    {
        base.OnRenderFrame(args);
        if (_services == null || _store == null) return;
        try
        {
            _services.Renderer.BeginFrame();
            _services.Scene.Draw();
            if (_store.Settings.ShowFps)
            {
                _services.Text.Draw($"FPS {_services.Time.Fps:0}  DRAWS {_services.Renderer.DrawCalls}", 1380, 872, 1,
                    ColorPalette.Green, true);
            }
        }
        catch (Exception ex)
        {
            ReportFrameError("render", ex);
        }
        finally
        {
            try { _services.Renderer.EndFrame(); }
            catch (Exception ex) { ReportFrameError("end frame", ex); }
        }
        SwapBuffers();
    }

    /// <summary>Chooses the music track and intensity from the game state and applies the volume settings.</summary>
    private void UpdateAudio()
    {
        if (_audio == null || _services == null || _store == null) return;
        var state = _services.Scene.State;
        bool inGame = state is GameState.Playing or GameState.Paused;
        var gc = _services.Scene.Gameplay.Controller;

        _audio.SetTrack(inGame && gc != null ? MusicTrack.Game : MusicTrack.Menu);
        if (inGame && gc != null)
        {
            _audio.SetIntensity(gc.Status != GameStatus.Running ? 0.2f : gc.Sim.ThreatLevel switch
            {
                ThreatLevel.Low => 0.12f,
                ThreatLevel.Elevated => 0.42f,
                ThreatLevel.High => 0.72f,
                _ => 1f
            });
        }
        _audio.Duck = state == GameState.Paused ? 0.35f : 1f;
        _audio.MusicVolume = _store.Settings.MusicVolume;
        _audio.SfxVolume = _store.Settings.SfxVolume;
        _audio.Muted = _store.Settings.Muted;
    }

    private void ReportFrameError(string stage, Exception ex)
    {
        // Log the first few errors only; a broken frame must not flood the log or crash the app.
        if (_errorCount++ < 5) Logger.Error($"Error during {stage}", ex);
    }

    protected override void OnUnload()
    {
        _store?.Save();
        AudioService.Engine = null;
        _audioOutput?.Dispose();
        _services?.Renderer.Dispose();
        base.OnUnload();
    }
}
