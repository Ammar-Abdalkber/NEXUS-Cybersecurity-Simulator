using NEXUS.Utilities;
using OpenTK.Windowing.GraphicsLibraryFramework;
using Vec2 = System.Numerics.Vector2;

namespace NEXUS.Input;

/// <summary>Per-frame snapshot of mouse and keyboard, with the mouse already converted to virtual screen units.</summary>
public sealed class InputManager
{
    private KeyboardState? _keyboard;

    public Vec2 Mouse { get; private set; } = new(-1000, -1000);
    public Vec2 MouseDelta { get; private set; }
    public bool LeftPressed { get; private set; }
    public bool LeftDown { get; private set; }
    public bool LeftReleased { get; private set; }
    public bool RightDown { get; private set; }
    public bool MiddleDown { get; private set; }
    public float Scroll { get; private set; }

    public void Update(MouseState mouse, KeyboardState keyboard, int clientW, int clientH, bool focused)
    {
        _keyboard = keyboard;
        Mouse = UiLayout.WindowToVirtual(mouse.Position.X, mouse.Position.Y, clientW, clientH);

        float scale = MathF.Max(0.0001f, MathF.Min(clientW / UiLayout.Width, clientH / UiLayout.Height));
        MouseDelta = new Vec2(mouse.Delta.X, mouse.Delta.Y) / scale;

        if (!focused)
        {
            LeftPressed = LeftDown = LeftReleased = RightDown = MiddleDown = false;
            Scroll = 0f;
            return;
        }

        LeftPressed = mouse.IsButtonPressed(MouseButton.Left);
        LeftDown = mouse.IsButtonDown(MouseButton.Left);
        LeftReleased = mouse.IsButtonReleased(MouseButton.Left);
        RightDown = mouse.IsButtonDown(MouseButton.Right);
        MiddleDown = mouse.IsButtonDown(MouseButton.Middle);
        Scroll = mouse.ScrollDelta.Y;
    }

    /// <summary>True only on the frame the key went down.</summary>
    public bool KeyPressed(Keys key) => _keyboard != null && _keyboard.IsKeyPressed(key);

    public bool KeyDown(Keys key) => _keyboard != null && _keyboard.IsKeyDown(key);
}
