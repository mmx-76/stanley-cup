using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Champion Selection: everyone moves their own marker at the same time.
public sealed partial class Screens
{
    enum Zone { Rules, Grid, Panels }
    sealed class Marker { public Zone Zone = Zone.Grid; public int Cell = 5, Panel, Target; }
    readonly Dictionary<int, Marker> marks = [];
    const int Cols = 10;     // 10 over 9; a shorter lower row is centred
    static float RowGap(int i) => i < Cols ? 0 : (Cols - RowLength(i)) / 2f;
    static int RowStart(int c) => c < Cols ? 0 : Cols; static int RowLength(int c) => c < Cols ? Cols : Main.Roster.Length - Cols;
    static int Slide(int c, int d) => RowStart(c) + (c - RowStart(c) + d + RowLength(c)) % RowLength(c);
    /// To the other row, to whichever picture is nearest.
    static int Hop(int c) => c < Cols ? Math.Min(c, RowLength(Cols) - 1) + Cols : c - Cols;

    Slot[] Slots => Game.Slots;
    int SlotOf(int device) => Array.FindIndex(Slots, s => s.On && s.Cpu == 0 && s.Device == device);
    public int CellNow(int slot) => MarkOf(slot).Cell;
    static int CellOf(string f) => Array.IndexOf(Main.Roster, f);
    Marker MarkOf(int slot) { int d = Slots[slot].Device; if (!marks.TryGetValue(d, out var m)) marks[d] = m = new Marker { Cell = CellOf(Slots[slot].Fighter), Target = slot, Panel = slot }; return m; }
    static void Clear(Slot s) { s.On = s.Ready = s.Loose = s.Used = false; s.Cpu = 0; s.Device = -1; s.Name = ""; s.Who = null; s.Alt = false; }

    void OpenSelect()
    {
        marks.Clear(); foreach (var s in Slots) s.Used = false;
        foreach (var s in Slots) if (s.On && s.Cpu == 0) s.Ready = false;
        for (int i = 0; i < 4; i++) if (Slots[i].On && Slots[i].Cpu == 0) MarkOf(i);
        ResetShow();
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
    int SkinOf(int slot) => Enumerable.Range(0, slot).Count(i => Slots[i].On && Shown(i) == Shown(slot)) + (Slots[slot].Alt && Models.HasOther(Shown(slot)) ? Models.Other : 0);
    void OtherLook(int slot) { if (!Models.HasOther(Shown(slot))) return; Slots[slot].Alt = !Slots[slot].Alt; Ok(); turnAt[slot] = clock; }

    int Join(int device)
    {
        if (InTournament) return JoinBout(device);
        int i = Array.FindIndex(Slots, s => !s.On); if (i < 0) { Note("All four places are taken"); return -1; }
        Slots[i].On = true; Slots[i].Ready = false; Slots[i].Cpu = 0; Slots[i].Device = device;
        marks.Remove(device); MarkOf(i); Game.Sfx.Play("back", -8, 0); return i;
    }

    /// Somebody's keys moved to the other side of the keyboard, so their marker goes with them.
    public void Moved(int from, int to) { if (marks.Remove(from, out var m)) marks[to] = m; }
    public void Tell(string s) { if (Page == Page.None) Game.Overlay.Tell(s); else Note(s); }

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
        // Whoever opened this with the mouse or Enter hasn't said how they play. The first person to press anything takes that place
        int loose = InTournament ? -1 : Array.FindIndex(Slots, s => s.On && s.Loose && s.Cpu == 0);
        if (loose >= 0 && e.Kind != Nav.Back && (me < 0 || me == loose))
        {
            var s = Slots[loose]; s.Loose = false; bool taken = me < 0;
            if (taken) { marks.Remove(s.Device, out var had); s.Device = e.Device; if (had != null) marks[e.Device] = had; s.Used = true; if (e.Kind is Nav.Ok or Nav.Start) { Game.Sfx.Play("back", -8, 0); return; } me = loose; }
        }
        if (me >= 0) Slots[me].Used = true;
        if (me < 0)
        {
            if (e.Kind is Nav.Ok or Nav.Start) Join(e.Device);
            else if (e.Kind == Nav.Back && InTournament) Back();
            else if (e.Kind == Nav.Back && !Slots.Any(s => s.On && s.Cpu == 0 && !s.Loose)) Back();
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
                    case Nav.Left: m.Cell = Slide(m.Cell, -1); break;
                    case Nav.Right: m.Cell = Slide(m.Cell, 1); break;
                    case Nav.Up: if (m.Cell < Cols) m.Zone = Zone.Rules; else m.Cell = Hop(m.Cell); break;
                    case Nav.Down: if (m.Cell >= Cols) { if (m.Target == me) { m.Zone = Zone.Panels; m.Panel = me; } } else m.Cell = Hop(m.Cell); break;
                    case Nav.Level: m.Cell = Random.Shared.Next(Main.Roster.Length); break;
                    case Nav.Team: if (m.Target == me) NextName(own); break;
                    case Nav.Remove: OtherLook(m.Target); break;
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
                    case Nav.Remove: if (!InTournament && m.Panel != me && Slots[m.Panel] is { On: true } r && (r.Cpu > 0 || !r.Used && !r.Ready)) { marks.Remove(r.Device); Clear(r); } else if (m.Panel == me) OtherLook(me); break;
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

    /// The mouse acts for the first person on the keyboard, and picking a fighter with it makes that place theirs, so a controller that joins later gets its own.
    /// With only controllers here, picking a fighter joins as somebody new, unless a controller is choosing for a computer player.
    void Click(Action<Marker, int> act, bool pick = false)
    {
        int me = Array.FindIndex(Slots, s => s.On && s.Cpu == 0 && s.Device < 2);
        if (me < 0) { int pad = Array.FindIndex(Slots, s => s.On && s.Cpu == 0); if (pad >= 0 && (InTournament || !pick || MarkOf(pad).Target != pad)) me = pad; }
        if (me < 0) me = Join(0); if (me < 0) return;
        Slots[me].Loose = false; Slots[me].Used = true;
        act(MarkOf(me), me);
    }
}
