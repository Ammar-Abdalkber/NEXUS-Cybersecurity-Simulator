using NEXUS.Core;
using NEXUS.Graphics;
using NEXUS.Network;
using NEXUS.Simulation;
using NEXUS.Utilities;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace NEXUS.UI;

public sealed class HowToPlayScreen : Screen
{
    private readonly Button _back = new(new Rect(60, 810, 220, 50), "BACK");

    private static readonly (string Key, string Text)[] Controls =
    {
        ("LEFT CLICK", "SELECT A NODE OR INSPECT A PACKET"),
        ("1", "SCAN THE SELECTED NODE"),
        ("2", "ISOLATE THE SELECTED NODE"),
        ("3", "RESTORE AN ISOLATED NODE"),
        ("4", "FIREWALL ON / OFF"),
        ("5", "NODE DETAILS AND LINKS"),
        ("P / ESC", "PAUSE OR RESUME"),
        ("R", "RESTART THE MISSION"),
        ("WHEEL", "ZOOM THE NETWORK VIEW"),
        ("RIGHT DRAG", "PAN THE NETWORK VIEW"),
        ("F", "RESET THE VIEW"),
        ("M", "MUTE / UNMUTE SOUND"),
        ("F11", "FULLSCREEN"),
    };

    private static readonly (string Title, string Text)[] Rules =
    {
        ("SCAN", "REVEALS SECURITY LEVEL, ACTIVITY AND HIDDEN THREATS. COSTS 5 ENERGY."),
        ("ISOLATE", "CUTS ALL LINKS OF A NODE AND CONTAINS ITS THREAT. THE CORE CANNOT BE ISOLATED."),
        ("RESTORE", "REPAIRS AN ISOLATED NODE AND RECONNECTS IT. COSTS 15 ENERGY."),
        ("FIREWALL", "BLOCKS HOSTILE PACKETS AT ITS SHIELD. TOO MUCH TRAFFIC OVERLOADS IT."),
        ("SECURE LINK", "OPEN DETAILS (5) AND SECURE A CONNECTION TO BLOCK HOSTILE PACKETS ON IT."),
    };

    public HowToPlayScreen(AppServices services) : base(services) { }

    public override void Update(float dt)
    {
        base.Update(dt);
        if (_back.Update(S.Time.Delta, S.Input, Age > 0.25f) || S.Input.KeyPressed(Keys.Escape))
            S.Scene.GoTo(GameState.MainMenu);
    }

    public override void Draw()
    {
        var ui = S.Ui;
        var s = S.Shapes;
        float t = S.Time.Time;
        S.Background.Draw(t, S.Store.Settings.AnimatedGrid);
        S.Text.Draw("HOW TO PLAY", 60, 40, 5, ColorPalette.Text, true);
        s.SlantedBar(0, 0, 300, 6, -2.5f, ColorPalette.Cyan.WithAlpha(0.6f));
        S.Text.DrawWrapped("YOU ARE A NETWORK SECURITY OPERATOR. DETECT SIMULATED THREATS, CONTAIN COMPROMISED NODES, RESTORE THEM AND KEEP THE CORE SERVER ALIVE. EVERYTHING IS A LOCAL SIMULATION.",
            62, 100, 2, 1460, ColorPalette.TextDim);

        var left = new Rect(60, 165, 560, 620);
        var mid = new Rect(640, 165, 520, 620);
        var right = new Rect(1180, 165, 360, 620);

        ui.Panel(left, "CONTROLS");
        for (int i = 0; i < Controls.Length; i++)
        {
            float y = left.Y + 46 + i * 41;
            ui.Chip(left.X + 16, y, Controls[i].Key, ColorPalette.Cyan, 1);
            S.Text.DrawWrapped(Controls[i].Text, left.X + 160, y + 4, 2, 390, ColorPalette.Text, 2);
        }

        ui.Panel(mid, "ACTIONS", ColorPalette.Blue);
        float yy = mid.Y + 46;
        foreach (var (title, text) in Rules)
        {
            S.Text.Draw(title, mid.X + 16, yy, 2, ColorPalette.Blue);
            float h = S.Text.DrawWrapped(text, mid.X + 16, yy + 22, 2, 490, ColorPalette.Text);
            yy += 22 + h + 20;
        }

        ui.Panel(right, "LEGEND", ColorPalette.Violet);
        float ly = right.Y + 46;
        S.Text.Draw("PACKETS", right.X + 16, ly, 2, ColorPalette.TextDim);
        ly += 28;
        (PacketType, string)[] packets =
        {
            (PacketType.Normal, "NORMAL DATA"), (PacketType.Secure, "SECURE DATA"),
            (PacketType.Suspicious, "SUSPICIOUS: INSPECT IT"), (PacketType.Threat, "THREAT DATA")
        };
        foreach (var (type, label) in packets)
        {
            var col = ColorPalette.ForPacket(type);
            float cx = right.X + 30, cy = ly + 7;
            s.Additive(true); s.Glow(cx, cy, 14, col.WithAlpha(0.4f), 14); s.Additive(false);
            switch (type)
            {
                case PacketType.Normal: s.Circle(cx, cy, 5, col, 14); break;
                case PacketType.Secure: s.RegularPolygon(cx, cy, 7, 6, 0, col); break;
                case PacketType.Suspicious: s.RegularPolygon(cx, cy, 9, 3, -MathF.PI / 2, col); break;
                default: s.RegularPolygon(cx, cy, 9, 4, 0, col); break;
            }
            S.Text.Draw(label, cx + 24, ly, 2, ColorPalette.Text);
            ly += 34;
        }

        ly += 14;
        S.Text.Draw("NODE STATES", right.X + 16, ly, 2, ColorPalette.TextDim);
        ly += 28;
        foreach (NodeState st in new[] { NodeState.Secure, NodeState.Warning, NodeState.Compromised, NodeState.Isolated, NodeState.Restoring, NodeState.Offline })
        {
            s.Circle(right.X + 30, ly + 7, 6, ColorPalette.ForState(st), 14);
            S.Text.Draw(NetworkLabels.StateLabel(st), right.X + 54, ly, 2, ColorPalette.Text);
            ly += 30;
        }

        _back.Draw(ui);
    }
}
