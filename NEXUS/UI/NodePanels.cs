using NEXUS.Gameplay;
using NEXUS.Graphics;
using NEXUS.Input;
using NEXUS.Network;
using NEXUS.Simulation;
using NEXUS.Utilities;

namespace NEXUS.UI;

/// <summary>Side panel with selected-node information (overview page and links page).</summary>
public sealed class NodeDetailsPanel
{
    private readonly Button[] _secure = new Button[6];

    public NodeDetailsPanel()
    {
        for (int i = 0; i < _secure.Length; i++)
            _secure[i] = new Button(new Rect(0, 0, 92, 26), "SECURE", ButtonStyle.Primary) { LabelScale = 1 };
    }

    public bool ShowDetails { get; set; }

    private static Rect RowRect(int i) => new(UiLayout.NodePanel.X + 12, UiLayout.NodePanel.Y + 40 + i * 33, UiLayout.NodePanel.W - 24, 28);

    public void Update(float dt, InputManager input, GameController gc)
    {
        var n = gc.SelectedNode;
        foreach (var b in _secure) b.Visible = false;
        if (n == null || !ShowDetails) return;

        int row = 0;
        foreach (var c in gc.Graph.ConnectionsOf(n.Id))
        {
            if (row >= _secure.Length) break;
            var rr = RowRect(row);
            var b = _secure[row];
            b.Bounds = new Rect(rr.Right - 96, rr.Y, 92, 26);
            b.Tag = c.Id;
            b.Visible = c.IsActive && !c.Secured;
            b.Enabled = gc.Sim.Energy >= SimulationManager.SecureCost;
            b.Tooltip = $"SECURE THIS LINK - {SimulationManager.SecureCost:0} ENERGY. BLOCKS HOSTILE PACKETS ON IT.";
            if (b.Update(dt, input)) gc.SecureConnection(c.Id);
            row++;
        }
    }

    public string HoveredTooltip()
    {
        foreach (var b in _secure) if (b.Visible && b.IsHovered) return b.Tooltip;
        return "";
    }

    public void Draw(Ui ui, GameController gc, float t)
    {
        var r = UiLayout.NodePanel;
        var n = gc.SelectedNode;
        ui.Panel(r, ShowDetails ? "LINKS AND INTEL" : "SELECTED NODE");
        var s = ui.S;
        var tx = ui.T;
        float x0 = r.X + 16;

        if (n == null)
        {
            tx.DrawCentered("NO NODE SELECTED", r.CenterX, r.Y + 100, 2, ColorPalette.TextDim);
            tx.DrawWrapped("CLICK A NODE IN THE NETWORK VIEW TO INSPECT IT AND SEE WHAT YOU CAN DO.", x0, r.Y + 140, 2, (int)(r.W - 32), ColorPalette.TextDim.WithAlpha(0.8f));
            return;
        }

        var typeCol = ColorPalette.ForType(n.Type);
        if (!ShowDetails)
        {
            tx.Draw(n.Name, x0, r.Y + 38, 3, typeCol, true);
            tx.Draw(n.TypeLabel, x0, r.Y + 66, 2, ColorPalette.TextDim);

            float y = r.Y + 94;
            const float pitch = 24, vx = 150;
            string stateText = n.Scanning ? "SCANNING..." : NetworkLabels.StateLabel(n.State);
            Row(ui, x0, y, "STATUS"); tx.Draw(stateText, x0 + vx, y, 2, ColorPalette.ForState(n.State)); y += pitch;

            Row(ui, x0, y, "HEALTH");
            ui.Bar(new Rect(x0 + vx, y + 2, 140, 10), n.Health / 100f, ColorPalette.ForHealth(n.Health));
            tx.Draw($"{n.Health:0}%", x0 + vx + 150, y, 2, ColorPalette.Text); y += pitch;

            Row(ui, x0, y, "SECURITY");
            if (n.Scanned) ui.Pips(x0 + vx, y + 1, n.SecurityLevel, 5, ColorPalette.Cyan, 12);
            else tx.Draw("UNKNOWN", x0 + vx, y, 2, ColorPalette.TextDim);
            y += pitch;

            Row(ui, x0, y, "INCOMING"); tx.Draw(gc.Graph.IncomingCount(n.Id).ToString(), x0 + vx, y, 2, ColorPalette.Text); y += pitch;
            Row(ui, x0, y, "OUTGOING"); tx.Draw(gc.Graph.OutgoingCount(n.Id).ToString(), x0 + vx, y, 2, ColorPalette.Text); y += pitch;

            Row(ui, x0, y, "ACTIVITY");
            string act = n.Scanned ? n.Activity : "SCAN REQUIRED";
            tx.Draw(TextRenderer.Truncate(act, 2, (int)(r.W - vx - 24)), x0 + vx, y, 2, n.Scanned ? ColorPalette.Text : ColorPalette.TextDim);
            return;
        }

        tx.Draw(n.Name, x0, r.Y + 36, 2, typeCol);
        int row = 0;
        foreach (var c in gc.Graph.ConnectionsOf(n.Id))
        {
            if (row >= 6) break;
            var rr = RowRect(row);
            var other = gc.Graph.Nodes[c.Other(n.Id)];
            s.RoundedRect(rr.X, rr.Y + 22 - 22, rr.W, rr.H, 4, new Rgba(1, 1, 1, 0.04f), 3);
            string dir = c.SourceId == n.Id ? "OUT" : "IN";
            tx.Draw(TextRenderer.Truncate($"{dir} {other.Name}", 2, 190), rr.X + 8, rr.Y + 7, 2, ColorPalette.Text);

            string status = !c.IsActive ? "DOWN" : c.Secured ? "SECURED" : "OPEN";
            var col = !c.IsActive ? ColorPalette.Red : c.Secured ? ColorPalette.Green : ColorPalette.Cyan;
            if (c.IsActive && !c.Secured) tx.Draw(status, rr.X + 208, rr.Y + 10, 1, col);
            else ui.Chip(rr.X + 200, rr.Y + 3, status, col, 1);
            row++;
        }
        foreach (var b in _secure) b.Draw(ui);

        // Threat intel is only shown for threats the player has already found.
        var threats = gc.Sim.Threats.Threats;
        for (int i = 0; i < threats.Count; i++)
        {
            var th = threats[i];
            if (th.TargetNodeId != n.Id || !th.IsLive || th.State != ThreatState.Detected) continue;
            tx.Draw(TextRenderer.Truncate($"THREAT: {th.Label} SEV {th.Severity}", 2, (int)(r.W - 32)), x0, r.Bottom - 26, 2, ColorPalette.Red);
            break;
        }
    }

    private static void Row(Ui ui, float x, float y, string label) => ui.T.Draw(label, x, y, 2, ColorPalette.TextDim);
}

/// <summary>Contextual action buttons: only actions that make sense for the selected node are shown.</summary>
public sealed class ActionPanel
{
    private readonly Button[] _slots = new Button[6];
    private readonly NodeAction[] _actions = new NodeAction[6];

    public ActionPanel()
    {
        for (int i = 0; i < _slots.Length; i++)
            _slots[i] = new Button(new Rect(0, 0, 181, 46), "");
    }

    private static (string Label, string Key, string Tip, float Cost) Describe(NodeAction a, bool detailsOpen) => a switch
    {
        NodeAction.Scan => ("SCAN", "1", $"SCAN NODE - {SimulationManager.ScanCost:0} ENERGY. REVEALS SECURITY LEVEL, ACTIVITY AND HIDDEN THREATS.", SimulationManager.ScanCost),
        NodeAction.Isolate => ("ISOLATE", "2", $"ISOLATE NODE - {SimulationManager.IsolateCost:0} ENERGY. CUTS ALL LINKS AND CONTAINS ITS THREAT. ISOLATING A CLEAN NODE COSTS POINTS.", SimulationManager.IsolateCost),
        NodeAction.Restore => ("RESTORE", "3", $"RESTORE NODE - {SimulationManager.RestoreCost:0} ENERGY. REPAIRS AN ISOLATED NODE AND RECONNECTS IT.", SimulationManager.RestoreCost),
        NodeAction.ActivateFirewall => ("ACTIVATE FIREWALL", "4", "BLOCKS HOSTILE PACKETS AT ITS SHIELD. USES 0.5 ENERGY PER SECOND.", 0f),
        NodeAction.DisableFirewall => ("DISABLE FIREWALL", "4", "TURNS THE FIREWALL OFF. HOSTILE TRAFFIC WILL PASS.", 0f),
        _ => (detailsOpen ? "OVERVIEW" : "VIEW DETAILS", "5", "SHOW LINKS, SECURE A CONNECTION AND SEE THREAT INTEL.", 0f)
    };

    public void Update(float dt, InputManager input, GameController gc, bool detailsOpen, Action<NodeAction> request)
    {
        foreach (var b in _slots) b.Visible = false;
        var n = gc.SelectedNode;
        if (n == null) return;

        var list = n.GetAvailableActions();
        var panel = UiLayout.ActionPanel;
        int col = 0, row = 0, used = 0;
        for (int i = 0; i < list.Count && used < _slots.Length; i++)
        {
            var a = list[i];
            bool full = a is NodeAction.ActivateFirewall or NodeAction.DisableFirewall;
            if (full && col == 1) { col = 0; row++; }

            var b = _slots[used];
            var d = Describe(a, detailsOpen);
            float w = full ? panel.W - 20 : 181;
            float x = panel.X + 10 + (full ? 0 : col * 187);
            b.Bounds = new Rect(x, panel.Y + 38 + row * 52, w, 46);
            b.Label = d.Label;
            b.Hotkey = d.Key;
            b.Tooltip = d.Tip;
            b.Tag = used;
            b.Visible = true;
            b.Enabled = gc.Sim.Energy >= d.Cost;
            b.Style = a == NodeAction.Isolate ? ButtonStyle.Danger : a == NodeAction.Restore ? ButtonStyle.Primary : ButtonStyle.Normal;
            _actions[used] = a;
            if (b.Update(dt, input)) request(a);
            used++;

            if (full) { col = 0; row++; }
            else if (++col == 2) { col = 0; row++; }
        }
    }

    public string HoveredTooltip()
    {
        foreach (var b in _slots) if (b.Visible && b.IsHovered) return b.Tooltip;
        return "";
    }

    public void Draw(Ui ui, GameController gc)
    {
        ui.Panel(UiLayout.ActionPanel, "ACTIONS", ColorPalette.Blue);
        if (gc.SelectedNode == null)
        {
            ui.T.DrawWrapped("SELECT A NODE TO SEE THE ACTIONS YOU CAN TAKE.", UiLayout.ActionPanel.X + 16, UiLayout.ActionPanel.Y + 48, 2,
                (int)(UiLayout.ActionPanel.W - 32), ColorPalette.TextDim);
            return;
        }
        foreach (var b in _slots) b.Draw(ui);
    }
}
