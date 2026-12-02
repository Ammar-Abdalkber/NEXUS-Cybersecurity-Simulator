using Vec2 = System.Numerics.Vector2;

namespace NEXUS.Utilities;

/// <summary>
/// Everything is laid out on a fixed 1600 x 900 "virtual screen". The renderer letterboxes it
/// into the real window, so the picture is never stretched.
/// </summary>
public static class UiLayout
{
    public const float Width = 1600f;
    public const float Height = 900f;

    public static readonly Rect TopBar = new(0, 0, 1600, 60);
    public static readonly Rect NetView = new(0, 60, 1200, 660);
    public static readonly Rect Dashboard = new(1208, 68, 384, 220);
    public static readonly Rect NodePanel = new(1208, 296, 384, 270);
    public static readonly Rect ActionPanel = new(1208, 574, 384, 210);
    public static readonly Rect ControlsPanel = new(1208, 792, 384, 100);
    public static readonly Rect ObjectivesPanel = new(8, 726, 420, 168);
    public static readonly Rect EventLog = new(436, 726, 756, 168);

    /// <summary>
    /// Window pixel position (client coordinates) to virtual screen coordinates,
    /// undoing the letterbox that the renderer applies.
    /// </summary>
    public static Vec2 WindowToVirtual(float mouseX, float mouseY, int clientW, int clientH)
    {
        if (clientW <= 0 || clientH <= 0) return new Vec2(-1000, -1000);
        float scale = MathF.Min(clientW / Width, clientH / Height);
        float offX = (clientW - Width * scale) * 0.5f;
        float offY = (clientH - Height * scale) * 0.5f;
        return new Vec2((mouseX - offX) / scale, (mouseY - offY) / scale);
    }
}
