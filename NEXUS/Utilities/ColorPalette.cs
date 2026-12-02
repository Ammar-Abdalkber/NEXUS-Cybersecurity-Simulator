using NEXUS.Graphics;
using NEXUS.Network;
using NEXUS.Simulation;

namespace NEXUS.Utilities;

/// <summary>The NEXUS design system: one place for every colour.</summary>
public static class ColorPalette
{
    public static readonly Rgba Background = Rgba.FromHex(0x080D18);
    public static readonly Rgba BackgroundTop = Rgba.FromHex(0x0B1630);
    public static readonly Rgba Secondary = Rgba.FromHex(0x101A2B);
    public static readonly Rgba Panel = Rgba.FromHex(0x121D30);
    public static readonly Rgba PanelDark = Rgba.FromHex(0x0A1322);
    public static readonly Rgba Cyan = Rgba.FromHex(0x00D9FF);
    public static readonly Rgba Blue = Rgba.FromHex(0x448AFF);
    public static readonly Rgba Violet = Rgba.FromHex(0x8B5CF6);
    public static readonly Rgba Magenta = Rgba.FromHex(0xE040FB);
    public static readonly Rgba Green = Rgba.FromHex(0x35E59A);
    public static readonly Rgba Amber = Rgba.FromHex(0xFFBF47);
    public static readonly Rgba Red = Rgba.FromHex(0xFF4D6D);
    public static readonly Rgba Text = Rgba.FromHex(0xEAF2FF);
    public static readonly Rgba TextDim = Rgba.FromHex(0x91A4C2);
    public static readonly Rgba Isolated = Rgba.FromHex(0x9C8CFF);
    public static readonly Rgba Offline = Rgba.FromHex(0x56627A);
    public static readonly Rgba Gold = Rgba.FromHex(0xFFD166);

    public static Rgba ForState(NodeState s) => s switch
    {
        NodeState.Secure => Green,
        NodeState.Warning => Amber,
        NodeState.Compromised => Red,
        NodeState.Isolated => Isolated,
        NodeState.Offline => Offline,
        NodeState.Restoring => Cyan,
        _ => TextDim
    };

    public static Rgba ForType(NodeType t) => t switch
    {
        NodeType.CoreServer => Cyan,
        NodeType.DatabaseServer => Violet,
        NodeType.Firewall => Blue,
        NodeType.Router => Rgba.FromHex(0x5C9DFF),
        NodeType.Workstation => Rgba.FromHex(0x4FC3F7),
        NodeType.CloudNode => Rgba.FromHex(0x8FD3FF),
        NodeType.SecurityGateway => Rgba.FromHex(0x2EE6D6),
        NodeType.BackupServer => Rgba.FromHex(0x7C8CFF),
        NodeType.ExternalNetwork => Magenta,
        _ => Cyan
    };

    public static Rgba ForPacket(PacketType t) => t switch
    {
        PacketType.Normal => Cyan,
        PacketType.Secure => Green,
        PacketType.Suspicious => Amber,
        PacketType.Threat => Red,
        _ => Text
    };

    public static Rgba ForSeverity(EventSeverity s) => s switch
    {
        EventSeverity.Success => Green,
        EventSeverity.Warning => Amber,
        EventSeverity.Danger => Red,
        _ => TextDim
    };

    public static Rgba ForZone(ZoneType z) => z switch
    {
        ZoneType.External => Violet,
        ZoneType.Dmz => Amber,
        ZoneType.Internal => Cyan,
        _ => Blue
    };

    public static Rgba ForThreatLevel(ThreatLevel l) => l switch
    {
        ThreatLevel.Low => Green,
        ThreatLevel.Elevated => Amber,
        ThreatLevel.High => Rgba.FromHex(0xFF8A3D),
        _ => Red
    };

    public static Rgba ForHealth(float h) => h >= 66f ? Green : h >= 33f ? Amber : Red;
}
