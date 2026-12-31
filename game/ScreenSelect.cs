using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Champion Selection: everyone moves their own marker at the same time.
public sealed partial class Screens
{
    enum Zone { Rules, Grid, Panels }
    sealed class Marker { public Zone Zone = Zone.Grid; public int Cell = 5, Panel, Target; }
    readonly Dictionary<int, Marker> marks = [];
    const int Cols = 6;

    Slot[] Slots => Game.Slots;
    int SlotOf(int device) => Array.FindIndex(Slots, s => s.On && s.Cpu == 0 && s.Device == device);
    static int CellOf(string f) => Array.IndexOf(Main.Roster, f);
    Marker MarkOf(int slot) { int d = Slots[slot].Device; if (!marks.TryGetValue(d, out var m)) marks[d] = m = new Marker { Cell = CellOf(Slots[slot].Fighter), Target = slot, Panel = slot }; return m; }
    static void Clear(Slot s) { s.On = s.Ready = false; s.Cpu = 0; s.Device = -1; s.Name = ""; s.Who = null; }

    void OpenSelect()
    {
        marks.Clear();
        foreach (var s in Slots) if (s.On && s.Cpu == 0) s.Ready = false;
        for (int i = 0; i < 4; i++) if (Slots[i].On && Slots[i].Cpu == 0) MarkOf(i);
    }

    bool AllReady
    {
        get
        {
            var on = Slots.Where(s => s.On).ToList();
            return on.Count >= 2 && on.All(s => s.Ready) && (!TeamsOn || on.Select(s => s.Team).Distinct().Count() > 1);
        }
    }

    bool TeamsOn => Game.Prefs.Teams && !InTournament;
    string WhyNot => InTournament && Slots.Count(s => s.On) < 2 ? "Both people need to join: press attack" : Slots.Count(s => s.On) < 2 ? "Add a second fighter: press attack on an empty box for a computer player, or join with another keyboard half or controller"
        : Slots.Any(s => s.On && !s.Ready) ? "Waiting for everyone to pick" : "Everyone is on the same team";

    /// What a panel shows: the fighter picked, or the one under the marker.
    string Shown(int slot)
    {
        var s = Slots[slot]; if (s.Ready) return s.Fighter;
        var m = marks.Values.FirstOrDefault(x => x.Target == slot && x.Zone == Zone.Grid) ?? (s.Cpu == 0 ? MarkOf(slot) : null);
        return m != null && m.Target == slot ? Main.Roster[m.Cell] : s.Fighter;
    }
    int SkinOf(int slot) => Enumerable.Range(0, slot).Count(i => Slots[i].On && Shown(i) == Shown(slot));

    int Join(int device)
    {
        if (InTournament) return JoinBout(device);
        int i = Array.FindIndex(Slots, s => !s.On); if (i < 0) { Note("All four places are taken"); return -1; }
        Slots[i].On = true; Slots[i].Ready = false; Slots[i].Cpu = 0; Slots[i].Device = device;
        marks.Remove(device); MarkOf(i); Game.Sfx.Play("back", -8, 0); return i;
    }

    void Begin() { if (AllReady) { Ok(); Game.SaveSettings(); Go(Page.Stage); } else Note(WhyNot); }

    void PressSelect(NavEvent e)
    {
        if (e.Device < 0)
        {
            if (e.Kind == Nav.Start) Begin();
            else if (e.Kind == Nav.Back) Back();
            return;
        }
        int me = SlotOf(e.Device);
        if (me < 0)
        {
            if (e.Kind is Nav.Ok or Nav.Start) Join(e.Device);
            else if (e.Kind == Nav.Back && InTournament) Back();
            else if (e.Kind == Nav.Back && !Slots.Any(s => s.On && s.Cpu == 0)) Back();
            return;
        }
        var m = MarkOf(me); var own = Slots[me];
        if (e.Kind == Nav.Start) { Begin(); return; }
        switch (m.Zone)
        {
            case Zone.Rules:
                if (e.Kind == Nav.Down) m.Zone = own.Ready && m.Target == me ? Zone.Panels : Zone.Grid;
                else if (e.Kind == Nav.Ok) { Ok(); Go(Page.Rules); back.Push(Page.Select); }
                else if (e.Kind == Nav.Back) m.Zone = Zone.Grid;
                break;
            case Zone.Grid:
                switch (e.Kind)
                {
                    case Nav.Left: m.Cell = m.Cell % Cols == 0 ? m.Cell + Cols - 1 : m.Cell - 1; break;
                    case Nav.Right: m.Cell = m.Cell % Cols == Cols - 1 ? m.Cell - Cols + 1 : m.Cell + 1; break;
                    case Nav.Up: if (m.Cell < Cols) m.Zone = Zone.Rules; else m.Cell -= Cols; break;
                    case Nav.Down: if (m.Cell >= Cols) { if (m.Target == me) { m.Zone = Zone.Panels; m.Panel = me; } } else m.Cell += Cols; break;
                    case Nav.Level: m.Cell = Random.Shared.Next(12); break;
                    case Nav.Team: if (m.Target == me) NextName(own); break;
                    case Nav.Ok: Choose(m, me); break;
                    case Nav.Back:
                        if (m.Target != me) { if (!Slots[m.Target].Ready) Clear(Slots[m.Target]); m.Target = me; m.Zone = Zone.Panels; m.Cell = CellOf(own.Fighter); }
                        else { Clear(own); marks.Remove(e.Device); if (!Slots.Any(s => s.On && s.Cpu == 0)) Back(); }
                        break;
                }
                break;
            case Zone.Panels:
                switch (e.Kind)
                {
                    case Nav.Left: m.Panel = (m.Panel + 3) % 4; break;
                    case Nav.Right: m.Panel = (m.Panel + 1) % 4; break;
                    case Nav.Up: if (own.Ready) m.Zone = Zone.Rules; else m.Zone = Zone.Grid; break;
                    case Nav.Ok: PressPanel(m, me); break;
                    case Nav.Back: own.Ready = false; m.Zone = Zone.Grid; m.Cell = CellOf(own.Fighter); break;
                    case Nav.Level: if (Slots[m.Panel] is { On: true, Cpu: > 0 } c) c.Cpu = InTournament ? c.Cpu : c.Cpu = c.Cpu % 9 + 1; else if (m.Panel == me) NextName(own); break;
                    case Nav.Team: if (Slots[m.Panel].On && (Slots[m.Panel].Cpu > 0 || m.Panel == me)) NextTeam(Slots[m.Panel]); break;
                    case Nav.Remove: if (!InTournament && Slots[m.Panel] is { On: true, Cpu: > 0 } r) Clear(r); break;
                }
                break;
        }
    }

    void NextTeam(Slot s) { if (!TeamsOn && s.Cpu == 0) NextName(s); else if (TeamsOn) s.Team = (s.Team + 1) % 4; else Note("Teams are off. Turn them on in the rules at the top"); }

    void Choose(Marker m, int me)
    {
        Ok(); var t = Slots[m.Target]; t.Fighter = Main.Roster[m.Cell]; t.Ready = true;
        m.Target = me; m.Zone = Zone.Panels;
        int empty = Array.FindIndex(Slots, s => !s.On); m.Panel = AllReady || empty < 0 ? me : empty;
    }

    void PressPanel(Marker m, int me)
    {
        var s = Slots[m.Panel];
        if (InTournament && m.Panel != me) return;
        if (!s.On) { s.On = true; s.Cpu = 3; s.Device = -1; s.Ready = false; Pick(m, m.Panel); Ok(); }
        else if (s.Cpu > 0) { Pick(m, m.Panel); Ok(); }
        else if (m.Panel == me) { if (s.Ready) Begin(); else m.Zone = Zone.Grid; }
    }

    void Pick(Marker m, int slot)
    {
        if (marks.Values.Any(x => x != m && x.Target == slot)) return;
        Slots[slot].Ready = false; m.Target = slot; m.Zone = Zone.Grid; m.Cell = CellOf(Slots[slot].Fighter);
    }

    /// The mouse acts for the first person on the keyboard, or joins as them.
    void Click(Action<Marker, int> act)
    {
        int me = Array.FindIndex(Slots, s => s.On && s.Cpu == 0 && s.Device < 2); if (me < 0) me = Array.FindIndex(Slots, s => s.On && s.Cpu == 0);
        if (me < 0) me = Join(0); if (me < 0) return;
        act(MarkOf(me), me);
    }

    static Rect2 CellRect(int i) => new(170 + i % Cols * 212, 158 + i / Cols * 168, 200, 156);
    static Rect2 PanelRect(int i) => new(60 + i * 375, 512, 355, 330);

    void DrawSelect()
    {
        Text(Bold, new(0, 62), bout != null ? $"{Cup!.NameOf(bout.A)} against {Cup.NameOf(bout.B)}" : "Champion Selection", 48, Gold, HorizontalAlignment.Center, 1600, 14);
        var r = Game.Prefs; var bar = new Rect2(330, 84, 940, 50); bool ruled = marks.Values.Any(m => m.Zone == Zone.Rules);
        Plate(bar, ruled || Over(bar) ? new Color("e0602f") : Card, ruled ? 3 : 0);
        string rules = $"{(r.Timed ? "Timed" : $"Stock, {r.Lives} {(r.Lives == 1 ? "life" : "lives")}")}   ·   {r.Minutes} minutes   ·   {(TeamsOn ? "Teams" : InTournament ? "One against one" : "Free for all")}" + (TeamsOn && r.TeamDamage ? "   ·   Team damage" : "") + (r.Items ? "   ·   Items" : "") + (r.Hazards ? "   ·   Hazards" : "") + "      (change)";
        Text(Bold, new(330, 117), rules, 21, Colors.White, HorizontalAlignment.Center, 940, 5);
        hot.Add((bar, () => { Go(Page.Rules); back.Push(Page.Select); }));

        for (int i = 0; i < 12; i++)
        {
            int k = i; var c = CellRect(i); string id = Main.Roster[i]; bool lit = Over(c);
            Plate(c, lit ? new Color("4a3f6b") : Card);
            if (Pics.Face(id, 0) is { } face) DrawTextureRectRegion(face, new(c.Position + new Vector2(20, 2), new(160, 122)), new(10, 10, 236, 180));
            hot.Add((c, () => Click((m, me) => { if (m.Zone != Zone.Grid) { if (m.Target == me) Slots[me].Ready = false; m.Zone = Zone.Grid; } m.Cell = k; Choose(m, me); })));
        }
        // Everyone's marker: a coloured frame with a tab, stacked so shared cells stay readable
        var seen = new int[12];
        foreach (var m in marks.Values)
        {
            if (m.Zone != Zone.Grid) continue;
            int t = m.Target; int layer = seen[m.Cell]++; var c = CellRect(m.Cell).Grow(-layer * 7); var col = Panel(t);
            Plate(c, new(0, 0, 0, 0), 6, col); var tab = new Rect2(CellRect(m.Cell).Position + new Vector2(4 + layer * 48, -8), new(Slots[t].Cpu > 0 ? 66 : 44, 28)); Plate(tab, col, 0, null, 6);
            Text(Bold, tab.Position + new Vector2(0, 21), Slots[t].Cpu > 0 ? "CPU" : $"P{t + 1}", 18, Colors.White, HorizontalAlignment.Center, tab.Size.X, 5);
        }

        for (int i = 0; i < 12; i++) Text(Bold, CellRect(i).Position + new Vector2(0, 143), Game.Data.Fighters[Main.Roster[i]].Name, 20, Colors.White, HorizontalAlignment.Center, 200, 7);
        for (int i = 0; i < (InTournament ? 2 : 4); i++) DrawPanel(i);
        if (AllReady)
        {
            var b = new Rect2(-20, 485, 1640, 62); float p = 0.85f + 0.15f * MathF.Sin(clock * 0.12f); DrawRect(b, new Color("e0602f") with { A = 0.96f }); DrawRect(new(-20, 485, 1640, 5), Gold with { A = p }); DrawRect(new(-20, 542, 1640, 5), Gold with { A = p });
            Text(Bold, new(0, 529), "READY!  Press Enter, Start or attack to choose a stage", 38, Colors.White, HorizontalAlignment.Center, 1600, 12); hot.Add((b, Begin));
        }
        Foot("Join: attack (G or L) or A.   Attack picks, special goes back, jump picks at random, grab changes who you are.   Esc leaves.");
    }

    Color Panel(int i) => TeamsOn ? Overlay.Palette[Slots[i].Team] : Game.SideColours(Slots)[i];

    void DrawPanel(int i)
    {
        var s = Slots[i]; var r = PanelRect(i); int k = i;
        var on = marks.Where(m => m.Value.Zone == Zone.Panels && m.Value.Panel == i).Select(m => SlotOf(m.Key)).Where(x => x >= 0).ToList();
        Plate(r, s.On ? Card : new Color(0.13f, 0.10f, 0.19f, 0.6f), on.Count > 0 ? 6 : s.On ? 3 : 0, on.Count > 0 ? Overlay.Palette[on[0]] : Panel(i));
        hot.Add((r, () => Click((m, me) => { m.Panel = k; if (Slots[k] is { On: true, Cpu: 0 } && k != me) return; if (k == me && Slots[me].Ready) { Slots[me].Ready = false; m.Target = me; m.Zone = Zone.Grid; m.Cell = CellOf(Slots[me].Fighter); return; } m.Zone = Zone.Panels; PressPanel(m, me); })));
        if (!s.On && InTournament)
        {
            Text(Bold, r.Position + new Vector2(0, 140), Cup!.NameOf(reserved[i]), 40, Panel(i), HorizontalAlignment.Center, 355); Text(Body, r.Position + new Vector2(0, 190), "Press attack or A to join", 22, Colors.White, HorizontalAlignment.Center, 355); return;
        }
        if (!s.On)
        {
            Text(Bold, r.Position + new Vector2(0, 150), "+", 90, Faint, HorizontalAlignment.Center, 355); Text(Body, r.Position + new Vector2(0, 205), "Press attack to join", 20, Faint, HorizontalAlignment.Center, 355); Text(Body, r.Position + new Vector2(0, 232), "or pick this box for a computer player", 17, Faint, HorizontalAlignment.Center, 355);
            return;
        }
        var f = Game.Data.Fighters[Shown(i)];
        DrawTextureRect(stands[i].GetTexture(), new(r.Position + new Vector2(118, 12), new(238, 270)), false, s.Ready ? Colors.White : new(1, 1, 1, 0.75f));
        Text(Bold, r.Position + new Vector2(18, 44), s.Cpu > 0 ? "CPU" : $"P{i + 1}", 36, Panel(i));
        if (s.Cpu == 0) { Text(Body, r.Position + new Vector2(18, 70), Controls.DeviceName(s.Device), 15, Colors.White, HorizontalAlignment.Left, 130, 4); DrawName(i, r); }
        else
        {
            Text(Body, r.Position + new Vector2(18, 76), $"Level {s.Cpu}", 20, Colors.White); if (InTournament) Text(Bold, r.Position + new Vector2(18, 110), s.Name, 20, Colors.White);
            if (!InTournament) Button(new(r.Position + new Vector2(18, 88), new(44, 36)), "-", () => s.Cpu = Math.Max(1, s.Cpu - 1)); if (!InTournament) Button(new(r.Position + new Vector2(68, 88), new(44, 36)), "+", () => s.Cpu = Math.Min(9, s.Cpu + 1));
            if (!InTournament) Button(new(r.Position + new Vector2(18, 178), new(94, 32)), "Remove", () => { foreach (var m in marks.Values) if (m.Target == k) { m.Target = SlotOf(marks.First(x => x.Value == m).Key); m.Zone = Zone.Panels; } Clear(s); }, null, 16);
        }
        if (TeamsOn) Button(new(r.Position + new Vector2(18, 142), new(94, 34)), Overlay.TeamNames[s.Team], () => NextTeam(s), Panel(i).Darkened(0.35f), 17);
        DrawRect(new(r.Position + new Vector2(3, 272), new(349, 55)), Panel(i).Darkened(0.45f) with { A = 0.9f });
        Text(Bold, r.Position + new Vector2(14, 308), f.Name, 27, Colors.White); Text(Body, r.Position + new Vector2(200, 306), s.Ready ? f.Class : "choosing...", 17, s.Ready ? Colors.White : Gold, HorizontalAlignment.Right, 140, 4);
        if (on.Count > 0 && s.Cpu > 0) Text(Body, r.Position + new Vector2(14, 264), "Jump: level   Grab: team   Shield: remove", 13, Colors.White, HorizontalAlignment.Left, -1, 4);
    }
}
