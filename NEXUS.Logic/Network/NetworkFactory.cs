using System.Numerics;

namespace NEXUS.Network;

/// <summary>Builds the standard NEXUS topology. World size is about 1200 x 660.</summary>
public static class NetworkFactory
{
    public const float WorldWidth = 1200f;
    public const float WorldHeight = 660f;

    private static readonly (string Name, Vector2 Pos)[] WorkstationSlots =
    {
        ("WS-A", new Vector2(240, 520)),
        ("WS-B", new Vector2(430, 520)),
        ("WS-C", new Vector2(330, 140)),
        ("WS-D", new Vector2(700, 520)),
    };

    /// <param name="workstationCount">1..4. A, B, C hang off the gateway, D off the router.</param>
    public static NetworkGraph CreateStandard(int workstationCount = 4)
    {
        workstationCount = Math.Clamp(workstationCount, 1, 4);
        var g = new NetworkGraph();

        var ext = g.AddNode("EXTERNAL NET", NodeType.ExternalNetwork, new Vector2(70, 330), ZoneType.External);
        var cloud = g.AddNode("CLOUD SERVICES", NodeType.CloudNode, new Vector2(110, 130), ZoneType.External);
        var gw = g.AddNode("SEC GATEWAY", NodeType.SecurityGateway, new Vector2(330, 330), ZoneType.Dmz);
        var fw = g.AddNode("FIREWALL", NodeType.Firewall, new Vector2(520, 330), ZoneType.Dmz);
        var router = g.AddNode("MAIN ROUTER", NodeType.Router, new Vector2(700, 330), ZoneType.Internal);
        var core = g.AddNode("CORE SERVER", NodeType.CoreServer, new Vector2(900, 330), ZoneType.Internal);
        var db = g.AddNode("DATABASE", NodeType.DatabaseServer, new Vector2(1080, 180), ZoneType.Internal);
        var backup = g.AddNode("BACKUP SRV", NodeType.BackupServer, new Vector2(1080, 480), ZoneType.Internal);

        fw.FirewallActive = true;

        g.Connect(ext.Id, gw.Id);
        g.Connect(cloud.Id, gw.Id);
        g.Connect(gw.Id, fw.Id);
        g.Connect(fw.Id, router.Id);
        g.Connect(router.Id, core.Id);
        g.Connect(core.Id, db.Id);
        g.Connect(core.Id, backup.Id);
        g.Connect(db.Id, backup.Id);

        for (int i = 0; i < workstationCount; i++)
        {
            var slot = WorkstationSlots[i];
            ZoneType zone = i == 3 ? ZoneType.Internal : ZoneType.Dmz;
            var ws = g.AddNode(slot.Name, NodeType.Workstation, slot.Pos, zone);
            ws.SecurityLevel = i >= 2 ? 3 : 2;
            g.Connect(i == 3 ? router.Id : gw.Id, ws.Id);
        }

        g.AddZone(new SecurityZone("EXTERNAL ZONE", ZoneType.External, 10, 60, 200, 380));
        g.AddZone(new SecurityZone("DMZ // USER ZONE", ZoneType.Dmz, 220, 60, 390, 540));
        g.AddZone(new SecurityZone("INTERNAL CORE ZONE", ZoneType.Internal, 620, 60, 570, 540));
        return g;
    }
}
