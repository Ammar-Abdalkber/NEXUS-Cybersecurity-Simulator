using NEXUS.Gameplay;
using NEXUS.Graphics;
using NEXUS.Input;
using NEXUS.UI;

namespace NEXUS.Core;

/// <summary>Window actions that screens may request without knowing about the window class.</summary>
public interface IWindowControl
{
    void RequestExit();
    void ApplyWindowSettings();
}

/// <summary>Everything a screen needs. Created once by the window.</summary>
public sealed class AppServices
{
    public AppServices(Renderer renderer, ProgressStore store, IWindowControl window)
    {
        Renderer = renderer;
        Store = store;
        Window = window;
        Primitives = new PrimitiveRenderer(renderer);
        Shapes = new ShapeRenderer(Primitives);
        Text = new TextRenderer(Primitives);
        Ui = new Ui(Shapes, Text);
        Background = new BackgroundRenderer(Shapes);
        Input = new InputManager();
        Time = new TimeManager();
        Scene = new SceneManager(this);
    }

    public Renderer Renderer { get; }
    public PrimitiveRenderer Primitives { get; }
    public ShapeRenderer Shapes { get; }
    public TextRenderer Text { get; }
    public Ui Ui { get; }
    public BackgroundRenderer Background { get; }
    public InputManager Input { get; }
    public TimeManager Time { get; }
    public ProgressStore Store { get; }
    public IWindowControl Window { get; }
    public SceneManager Scene { get; }
}
