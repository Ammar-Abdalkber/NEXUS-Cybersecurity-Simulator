using NEXUS.Core;
using NEXUS.Gameplay;
using NEXUS.Graphics;
using NEXUS.Utilities;

namespace NEXUS.UI;

public sealed class MissionSelectScreen : Screen
{
    private const float CardW = 480, CardH = 580, CardY = 150;

    private readonly IReadOnlyList<Mission> _missions = MissionCatalog.CreateAll();
    private readonly Button[] _start;
    private readonly Button _back;

    public MissionSelectScreen(AppServices services) : base(services)
    {
        _start = new Button[_missions.Count];
        for (int i = 0; i < _start.Length; i++)
            _start[i] = new Button(new Rect(CardX(i) + 30, CardY + CardH - 72, CardW - 60, 50), "START MISSION", ButtonStyle.Primary);
        _back = new Button(new Rect(60, 790, 220, 50), "BACK");
    }

    private static float CardX(int i) => 60 + i * 500;

    public override void Update(float dt)
    {
        base.Update(dt);
        bool input = Age > 0.25f;
        float d = S.Time.Delta;

        for (int i = 0; i < _missions.Count; i++)
        {
            int index = _missions[i].Index;
            bool unlocked = S.Store.IsUnlocked(index);
            _start[i].Enabled = unlocked;
            _start[i].Label = unlocked ? "START MISSION" : "LOCKED";

            var card = new Rect(CardX(i), CardY, CardW, CardH);
            if (unlocked && input && S.Input.LeftPressed && card.Contains(S.Input.Mouse) && !_start[i].Bounds.Contains(S.Input.Mouse))
                S.Scene.SelectedMission = index;

            if (_start[i].Update(d, S.Input, input))
                S.Scene.StartMission(index);
        }

        if (_back.Update(d, S.Input, input) || S.Input.KeyPressed(OpenTK.Windowing.GraphicsLibraryFramework.Keys.Escape))
            S.Scene.GoTo(GameState.MainMenu);
    }

    public override void Draw()
    {
        float t = S.Time.Time;
        var ui = S.Ui;
        S.Background.Draw(t, S.Store.Settings.AnimatedGrid);
        S.Text.Draw("MISSION SELECT", 60, 52, 5, ColorPalette.Text, true);
        S.Text.Draw("CHOOSE YOUR OPERATION. COMPLETE A MISSION TO UNLOCK THE NEXT ONE.", 62, 105, 2, ColorPalette.TextDim);
        S.Shapes.SlantedBar(0, 0, 300, 6, -2.5f, ColorPalette.Cyan.WithAlpha(0.6f));

        for (int i = 0; i < _missions.Count; i++)
        {
            var m = _missions[i];
            float e = Entrance(i, 0.12f, 0.45f);
            float x = CardX(i), y = CardY + (1f - e) * 40f;
            bool unlocked = S.Store.IsUnlocked(m.Index);
            var rec = S.Store.Get(m.Index);
            bool selected = S.Scene.SelectedMission == m.Index;
            var accent = m.Difficulty == 1 ? ColorPalette.Green : m.Difficulty == 2 ? ColorPalette.Amber : ColorPalette.Red;
            if (!unlocked) accent = ColorPalette.Offline;

            var card = new Rect(x, y, CardW, CardH);
            if (selected && unlocked)
            {
                S.Shapes.Additive(true);
                S.Shapes.RoundedRect(card.Inflate(5), 12, accent.WithAlpha(0.1f * e), 5);
                S.Shapes.Additive(false);
            }
            ui.Panel(card, null, accent, e);
            S.Shapes.CornerBrackets(card.Inflate(-6), 18, 2f, accent.WithAlpha((selected ? 0.9f : 0.4f) * e));

            S.Text.Draw($"MISSION {m.Index:00}", x + 30, y + 24, 2, accent.WithAlpha(e));
            S.Text.DrawWrapped(m.Name.ToUpperInvariant(), x + 30, y + 52, 3, 420, ColorPalette.Text.WithAlpha(e), 2);

            S.Text.Draw("DIFFICULTY", x + 30, y + 134, 1, ColorPalette.TextDim.WithAlpha(e));
            ui.Pips(x + 30, y + 148, m.Difficulty, 3, accent.WithAlpha(e));

            S.Text.DrawWrapped(m.Description, x + 30, y + 186, 2, 420, ColorPalette.TextDim.WithAlpha(e), 5);

            S.Text.Draw("OBJECTIVE", x + 30, y + 300, 1, accent.WithAlpha(e));
            S.Text.DrawWrapped(m.ObjectiveSummary, x + 30, y + 316, 2, 420, ColorPalette.Text.WithAlpha(e), 6);

            string status = !unlocked ? "LOCKED" : rec.Completed ? "COMPLETED" : "AVAILABLE";
            var statusCol = !unlocked ? ColorPalette.Offline : rec.Completed ? ColorPalette.Green : ColorPalette.Cyan;
            ui.Chip(x + 30, y + 452, status, statusCol, 2);

            S.Text.Draw(rec.Completed ? $"BEST SCORE {rec.BestScore}" : "BEST SCORE --", x + 30, y + 492, 2, ColorPalette.TextDim.WithAlpha(e));
            ui.Stars(x + 30 + 50, y + 535, rec.Stars, 3, 11f, 34f, t);

            _start[i].Bounds = new Rect(x + 30, y + CardH - 72, CardW - 60, 50);
            _start[i].Draw(ui, e);
        }

        _back.Draw(ui);
    }
}
