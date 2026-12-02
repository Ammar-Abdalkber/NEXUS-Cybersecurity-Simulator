using NEXUS.Gameplay;
using NEXUS.Graphics;
using NEXUS.Simulation;
using NEXUS.Utilities;

namespace NEXUS.UI;

public sealed class EventLogPanel
{
    public void Draw(Ui ui, GameController gc)
    {
        var r = UiLayout.EventLog;
        ui.Panel(r, "EVENT LOG", ColorPalette.Cyan);
        var log = gc.Log;
        const int rows = 7;
        int start = Math.Max(0, log.Count - rows);

        // Alert indicator: red dot if something dangerous happened in the last 8 seconds.
        bool alert = false;
        for (int i = log.Count - 1; i >= 0 && i >= log.Count - 10; i--)
            if (log[i].Severity == EventSeverity.Danger && gc.Sim.Time - log[i].Time < 8f) { alert = true; break; }
        ui.T.DrawRight(alert ? "ALERT" : "NOMINAL", r.Right - 16, r.Y + 9, 2, alert ? ColorPalette.Red : ColorPalette.Green);

        for (int i = start; i < log.Count; i++)
        {
            var e = log[i];
            float y = r.Y + 38 + (i - start) * 18;
            float age = gc.Sim.Time - e.Time;
            float fade = i == log.Count - 1 ? 1f : 0.85f;
            ui.T.Draw(Ui.Clock(e.Time), r.X + 14, y, 2, ColorPalette.TextDim.WithAlpha(0.8f));
            var col = ColorPalette.ForSeverity(e.Severity);
            if (e.Severity == EventSeverity.Info) col = ColorPalette.Text.WithAlpha(0.8f);
            ui.T.Draw(TextRenderer.Truncate(e.Message, 2, (int)(r.W - 100)), r.X + 84, y, 2, col.MulAlpha(fade));
            if (age < 1.2f) ui.S.Rect(r.X + 4, y, 3, 14, col);
        }
    }
}

public sealed class ObjectivesPanel
{
    public void Draw(Ui ui, GameController gc, float t)
    {
        var r = UiLayout.ObjectivesPanel;
        var m = gc.Mission;
        ui.Panel(r, "OBJECTIVES", ColorPalette.Green);
        int done = m.Objectives.Count(o => o.Completed);
        ui.T.DrawRight($"{done}/{m.Objectives.Count}", r.Right - 16, r.Y + 9, 2, ColorPalette.Green);

        float y = r.Y + 38;
        foreach (var o in m.Objectives)
        {
            var col = o.Completed ? ColorPalette.Green : o.Optional ? ColorPalette.TextDim : ColorPalette.Text;
            ui.Checkbox(r.X + 14, y, 16, o.Completed, ColorPalette.Green);
            string title = o.Optional ? o.Title + " (OPT)" : o.Title;
            ui.T.Draw(TextRenderer.Truncate(title, 2, o.Target > 1 ? 300 : 360), r.X + 40, y + 1, 2, col);
            if (o.Target > 1 && !o.Completed)
                ui.T.DrawRight(o.ProgressLabel, r.Right - 14, y + 1, 2, ColorPalette.Cyan);
            if (!o.Completed && o.Progress > 0.01f && o.Target == 1)
                ui.S.Rect(r.X + 40, y + 17, (r.W - 60) * o.Progress, 2, ColorPalette.Cyan.WithAlpha(0.7f));
            y += 21;
        }
    }
}
