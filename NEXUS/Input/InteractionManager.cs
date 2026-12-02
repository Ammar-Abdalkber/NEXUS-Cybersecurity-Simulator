using NEXUS.Gameplay;
using NEXUS.Graphics;
using NEXUS.Utilities;
using Vec2 = System.Numerics.Vector2;

namespace NEXUS.Input;

/// <summary>
/// Mouse picking and camera control inside the network view.
/// Screen -> world conversion is done by the camera (it inverts the view transform and the letterbox
/// has already been removed by <see cref="UiLayout.WindowToVirtual"/>). Picking uses point-in-circle tests.
/// </summary>
public sealed class InteractionManager
{
    public int HoverNodeId { get; private set; } = -1;
    public int HoverPacketId { get; private set; } = -1;

    public void Reset()
    {
        HoverNodeId = -1;
        HoverPacketId = -1;
    }

    public void Update(InputManager input, GameController gc, Camera2D camera)
    {
        HoverNodeId = -1;
        HoverPacketId = -1;

        bool inside = UiLayout.NetView.Contains(input.Mouse);
        if (!inside) return;

        // Pan with right or middle mouse drag; zoom with the wheel around the cursor.
        if (input.RightDown || input.MiddleDown) camera.PanBy(input.MouseDelta.X, input.MouseDelta.Y);
        if (MathF.Abs(input.Scroll) > 0.01f) camera.ZoomAt(input.Mouse, MathF.Pow(1.15f, input.Scroll));

        Vec2 world = camera.ScreenToWorld(input.Mouse);

        // Packets are small, so they get priority and a generous pick radius.
        float best = 15f / camera.Zoom;
        var pool = gc.Sim.Packets.Pool;
        for (int i = 0; i < pool.Count; i++)
        {
            var p = pool[i];
            if (!p.Active) continue;
            float d = Vec2.Distance(world, p.Position);
            if (d <= best)
            {
                best = d;
                HoverPacketId = p.Id;
            }
        }

        if (HoverPacketId < 0)
        {
            foreach (var n in gc.Graph.Nodes)
            {
                if (Collision.PointInCircle(world, n.Position, n.Radius + 6f))
                {
                    HoverNodeId = n.Id;
                    break;
                }
            }
        }

        if (input.LeftPressed && !input.RightDown)
        {
            if (HoverPacketId >= 0) gc.InspectPacket(HoverPacketId);
            else gc.SelectNode(HoverNodeId); // -1 clears the selection
        }
    }
}
