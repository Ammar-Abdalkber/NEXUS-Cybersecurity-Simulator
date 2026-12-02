using NEXUS.Audio;
using NEXUS.Graphics;
using NEXUS.Input;
using NEXUS.Utilities;

namespace NEXUS.UI;

public enum ButtonStyle { Normal, Primary, Danger }

/// <summary>A clickable button with animated hover and press feedback.</summary>
public sealed class Button
{
    public Button(Rect bounds, string label, ButtonStyle style = ButtonStyle.Normal)
    {
        Bounds = bounds;
        Label = label;
        Style = style;
    }

    public Rect Bounds { get; set; }
    public string Label { get; set; }
    public string Hotkey { get; set; } = "";
    public string Tooltip { get; set; } = "";
    public ButtonStyle Style { get; set; }
    public bool Enabled { get; set; } = true;
    public bool Visible { get; set; } = true;
    public int Tag { get; set; }
    public int LabelScale { get; set; } = 2;

    public float Hover { get; private set; }
    public float Press { get; private set; }
    public bool IsHovered { get; private set; }
    private bool _wasHovered;

    /// <summary>Returns true on the frame the button is clicked.</summary>
    public bool Update(float dt, InputManager input, bool allowInput = true)
    {
        IsHovered = Visible && allowInput && Bounds.Contains(input.Mouse);
        Hover = MathUtils.Approach(Hover, IsHovered && Enabled ? 1f : 0f, dt * 9f);
        Press = MathUtils.Approach(Press, 0f, dt * 6f);

        bool hot = IsHovered && Enabled;
        if (hot && !_wasHovered) AudioService.Play(Sfx.Hover);
        _wasHovered = hot;

        if (hot && input.LeftPressed)
        {
            Press = 1f;
            AudioService.Play(Sfx.Click);
            return true;
        }
        return false;
    }

    public void Draw(Ui ui, float alpha = 1f, float offsetX = 0f)
    {
        if (!Visible) return;
        var s = ui.S;
        var accent = Style switch
        {
            ButtonStyle.Primary => ColorPalette.Cyan,
            ButtonStyle.Danger => ColorPalette.Red,
            _ => ColorPalette.Blue
        };
        float a = (Enabled ? 1f : 0.4f) * alpha;
        var b = Bounds.Offset(offsetX, Press * 1.5f);

        if (Hover > 0.01f)
        {
            s.Additive(true);
            s.RoundedRect(b.Inflate(4 * Hover), 10, accent.WithAlpha(0.12f * Hover * alpha), 5);
            s.Additive(false);
        }

        var top = ColorPalette.Panel.Lerp(accent, 0.10f + 0.28f * Hover).WithAlpha(0.95f * a);
        var bottom = ColorPalette.PanelDark.Lerp(accent, 0.05f + 0.16f * Hover).WithAlpha(0.95f * a);
        s.RoundedRectGradient(b.X, b.Y, b.W, b.H, 7, top, bottom, 5);
        s.RoundedRectOutline(b, 7, 1.6f, accent.WithAlpha((0.45f + 0.5f * Hover) * a), 5);
        s.Rect(b.X + 1, b.Y + 8, 3, b.H - 16, accent.WithAlpha(a));

        var text = Enabled ? ColorPalette.Text : ColorPalette.TextDim;
        float ty = b.Y + b.H * 0.5f - 3.5f * LabelScale;
        ui.T.DrawCentered(Label, b.CenterX - (Hotkey.Length > 0 ? 6f : 0f), ty, LabelScale, text.MulAlpha(a), true);

        if (Hotkey.Length > 0)
        {
            float w = TextRenderer.Measure(Hotkey, 1) + 10;
            float hx = b.Right - w - 8, hy = b.Y + b.H * 0.5f - 8;
            s.RoundedRect(hx, hy, w, 16, 3, new Rgba(1, 1, 1, 0.1f * a), 3);
            ui.T.Draw(Hotkey, hx + 5, hy + 4.5f, 1, ColorPalette.TextDim.MulAlpha(a));
        }
    }
}
