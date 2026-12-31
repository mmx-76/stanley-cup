using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// The tutorial's two screens: who to learn, and what to do afterwards.
public sealed partial class Screens
{
    int learnPick;
    public int LearnPick => learnPick;

    void PressLearn(NavEvent e)
    {
        switch (e.Kind)
        {
            case Nav.Left: learnPick = (learnPick + Main.Roster.Length - 1) % Main.Roster.Length; break;
            case Nav.Right: learnPick = (learnPick + 1) % Main.Roster.Length; break;
            case Nav.Up: case Nav.Down: learnPick = Hop(learnPick); break;
            case Nav.Back: Back(); break;
            case Nav.Ok: case Nav.Start: if (e.Device >= 0) { Slots[0].Device = e.Device; Slots[0].Loose = false; } Learn(); break;
        }
    }

    void Learn() { Ok(); Slots[0].Fighter = Main.Roster[learnPick]; Game.StartLesson(); }

    void DrawLearn()
    {
        Heading("Tutorial", "Pick a fighter. You will try every move they have, then knock a training bot off the stage.");
        for (int i = 0; i < Main.Roster.Length; i++)
        {
            int k = i; string id = Main.Roster[i]; var r = new Rect2((i < Cols ? 66 : 158) + (i < Cols ? i : i - Cols) * 184, 170 + i / Cols * 320, 172, 296); if (Over(r)) learnPick = i; bool on = learnPick == i;
            Plate(r, on ? new Color("e0602f") : Card, on ? 5 : 0);
            if (Pics.Face(id, 0) is { } face) DrawTextureRect(face, new(r.Position + new Vector2(2, 30), new(168, 168)), false);
            Lettering.Name(this, id, Game.Data.Fighters[id].Name, r.Position + new Vector2(10, 262), 30, HorizontalAlignment.Center, 152);
            hot.Add((r, () => { learnPick = k; Learn(); }));
        }
        Foot("Attack or A to start, special or B to go back.");
    }

    List<Item> LearnedItems() =>
    [
        new("Learn another fighter", null, () => { Game.ToMenu(); FirstDevice(); Go(Page.Learn); }, null),
        new("Fight", null, () => { Game.ToMenu(); back.Clear(); FirstDevice(); Go(Page.Select); }, null),
        new("Main menu", null, () => Game.ToMenu(), null),
    ];
}
