using NEXUS.Utilities;
using OpenTK.Mathematics;
using Vec2 = System.Numerics.Vector2;

namespace NEXUS.Graphics;

/// <summary>Pan and zoom for the network view. All values are in virtual screen units.</summary>
public sealed class Camera2D
{
    public const float MinZoom = 0.6f, MaxZoom = 2.5f;

    private readonly float _worldW, _worldH;

    public Camera2D(Rect viewport, float worldW, float worldH)
    {
        Viewport = viewport;
        _worldW = worldW;
        _worldH = worldH;
        Reset(true);
    }

    public Rect Viewport { get; }
    public float X { get; private set; }
    public float Y { get; private set; }
    public float Zoom { get; private set; } = 1f;
    public float TargetX { get; private set; }
    public float TargetY { get; private set; }
    public float TargetZoom { get; private set; } = 1f;

    /// <summary>World -> screen: move the camera centre to the origin, zoom, then move to the viewport centre.</summary>
    public Matrix4 View
        => Transform.Translation(-X, -Y) * Transform.Scale(Zoom) * Transform.Translation(Viewport.CenterX, Viewport.CenterY);

    public Vec2 ScreenToWorld(Vec2 s)
        => new((s.X - Viewport.CenterX) / Zoom + X, (s.Y - Viewport.CenterY) / Zoom + Y);

    public Vec2 WorldToScreen(Vec2 w)
        => new((w.X - X) * Zoom + Viewport.CenterX, (w.Y - Y) * Zoom + Viewport.CenterY);

    public void Reset(bool instant = false)
    {
        TargetX = _worldW * 0.5f;
        TargetY = _worldH * 0.5f;
        TargetZoom = 1f;
        if (instant) { X = TargetX; Y = TargetY; Zoom = 1f; }
    }

    public void PanBy(float dxScreen, float dyScreen)
    {
        TargetX -= dxScreen / Zoom;
        TargetY -= dyScreen / Zoom;
        ClampTarget();
        X = TargetX;
        Y = TargetY;
    }

    /// <summary>Zoom keeping the world point under the cursor fixed on screen.</summary>
    public void ZoomAt(Vec2 screenPoint, float factor)
    {
        Vec2 w = ScreenToWorld(screenPoint);
        TargetZoom = MathUtils.Clamp(TargetZoom * factor, MinZoom, MaxZoom);
        TargetX = w.X - (screenPoint.X - Viewport.CenterX) / TargetZoom;
        TargetY = w.Y - (screenPoint.Y - Viewport.CenterY) / TargetZoom;
        ClampTarget();
    }

    private void ClampTarget()
    {
        TargetX = MathUtils.Clamp(TargetX, 0f, _worldW);
        TargetY = MathUtils.Clamp(TargetY, 0f, _worldH);
    }

    public void Update(float dt)
    {
        float t = MathUtils.Damp(12f, dt);
        X += (TargetX - X) * t;
        Y += (TargetY - Y) * t;
        Zoom += (TargetZoom - Zoom) * t;
    }
}
