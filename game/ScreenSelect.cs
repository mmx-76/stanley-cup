using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Champion Selection: everyone moves their own marker at the same time.
public sealed partial class Screens
{
    enum Zone { Rules, Grid, Panels }
    sealed class Marker { public Zone Zone = Zone.Grid; public int Cell = 5, Panel, Target, Kind; }      // Kind is what is lit up on an empty box: 0 a person, 1 a computer player
    /// The marker of the mouse, and of keyboard keys that nobody plays with yet. It sets up boxes without being one of the players.
    const int Host = -1;
    readonly Dictionary<int, Marker> marks = [];
    const int Cols = 10;     // 10 over 9; a shorter lower row is centred
    static float RowGap(int i) => i < Cols ? 0 : (Cols - RowLength(i)) / 2f;
    static int RowStart(int c) => c < Cols ? 0 : Cols; static int RowLength(int c) => c < Cols ? Cols : Main.Roster.Length - Cols;
    static int Slide(int c, int d) => RowStart(c) + (c - RowStart(c) + d + RowLength(c)) % RowLength(c);
    /// To the other row, to whichever picture is nearest.
    static int Hop(int c) => c < Cols ? Math.Min(c, RowLength(Cols) - 1) + Cols : c - Cols;

    Slot[] Slots => Game.Slots;
    int SlotOf(int device) => device < 0 ? -1 : Array.FindIndex(Slots, s => s.On && s.Cpu == 0 && s.Device == device);
    public int CellNow(int slot) => Slots[slot].Open ? HostOn(slot)?.Cell ?? CellOf(Slots[slot].Fighter) : MarkOf(slot).Cell;
    Marker? HostOn(int slot) => marks.TryGetValue(Host, out var h) && h.Target == slot ? h : null;
    static int CellOf(string f) => Array.IndexOf(Main.Roster, f);
    Marker MarkOf(int slot) { int d = Slots[slot].Device; if (!marks.TryGetValue(d, out var m)) marks[d] = m = new Marker { Cell = CellOf(Slots[slot].Fighter), Target = slot, Panel = slot }; return m; }
    static void Clear(Slot s) { s.On = s.Ready = s.Loose = false; s.Cpu = 0; s.Device = -1; s.Name = ""; s.Who = null; s.Alt = false; }

    void OpenSelect()
    {
        marks.Clear();
        foreach (var s in Slots)
        {
            if (s.Loose || s.Device >= 0 && Slots.Any(o => o != s && o.On && o.Cpu == 0 && o.Device == s.Device) || !InTournament && s.Device >= 2 && !Controls.Connected(s.Device)) { s.Loose = false; s.Device = -1; }
            if (s.On && s.Cpu == 0) s.Ready = false;
        }
        for (int i = 0; i < 4; i++) if (Slots[i].On && Slots[i].Cpu == 0 && !Slots[i].Open) MarkOf(i);
        HostNext();
        ResetShow();
    }

    bool AllReady
    {
        get
        {
            var on = Slots.Where(s => s.On).ToList();
            return on.Count >= 2 && on.All(s => s.Ready && !s.Open) && (!TeamsOn || on.Select(s => s.Team).Distinct().Count() > 1);
        }
    }

    bool TeamsOn => Game.Prefs.Teams && !InTournament;
    string WhyNot => InTournament && Slots.Count(s => s.On) < 2 ? "Both people need to join: press attack"
        : Slots.Count(s => s.On) < 2 ? "Add a second fighter: choose Person or Computer on an empty box"
        : FirstOpen is >= 0 and var open && Slots.All(s => !s.On || s.Ready || s.Open) ? $"Player {open + 1}: press {JoinKeys} to take your place"
        : Slots.Any(s => s.On && !s.Ready) ? "Waiting for everyone to pick" : "Everyone is on the same team";
    /// The place the next person to press attack gets.
    int FirstOpen => Array.FindIndex(Slots, s => s.Open);
    /// What can be pressed to take a place: only the controls nobody has yet.
    string JoinKeys
    {
        get
        {
            var l = Free.Select(d => d < 2 ? Game.Keys.Cap(d, "attack") : "A").ToList(); return l.Count == 1 ? l[0] : string.Join(", ", l.SkipLast(1)) + " or " + l[^1];
        }
    }
    /// The same again, as whose keys those are.
    string JoinWho => string.Join(", ", Free.Select(d => d == 0 ? "WASD side" : d == 1 ? "arrow side" : "controller"));
    List<int> Free { get { var l = Enumerable.Range(0, 2).Where(d => SlotOf(d) < 0).ToList(); if (l.Count == 0 || Waiting.Count > 0) l.Add(2); return l; } }

    /// What a panel shows: the fighter picked, or the one under the marker.
    string Shown(int slot)
    {
        var s = Slots[slot]; if (s.Ready) return s.Fighter;
        var m = marks.Values.FirstOrDefault(x => x.Target == slot && x.Zone == Zone.Grid) ?? (s.Cpu == 0 && !s.Open ? MarkOf(slot) : null);
        return m != null && m.Target == slot ? Main.Roster[m.Cell] : s.Fighter;
    }
    int SkinOf(int slot) => Enumerable.Range(0, slot).Count(i => Slots[i].On && Shown(i) == Shown(slot)) + (Slots[slot].Alt && Models.HasOther(Shown(slot)) ? Models.Other : 0);
    void OtherLook(int slot) { if (!Models.HasOther(Shown(slot))) return; Slots[slot].Alt = !Slots[slot].Alt; Ok(); turnAt[slot] = clock; }

    /// Somebody new pressed attack: they get the first place waiting for a person, or else an empty box. From then on it is theirs, whatever anybody else presses.
    int Join(int device)
    {
        if (InTournament) return JoinBout(device);
        int i = FirstOpen; if (i < 0) { i = Array.FindIndex(Slots, s => !s.On); if (i >= 0) { Slots[i].On = true; Slots[i].Ready = false; Slots[i].Cpu = 0; } }
        if (i < 0) { Note(Slots.Any(s => s.Cpu > 0) ? "All four places are taken. Change a computer player to a person first" : "All four places are taken"); return -1; }
        var s = Slots[i]; var h = HostOn(i); int cell = h is { Zone: Zone.Grid } ? h.Cell : CellOf(s.Fighter);
        s.Device = device; marks[device] = new Marker { Cell = cell, Target = i, Panel = i, Zone = s.Ready ? Zone.Panels : Zone.Grid };
        if (h != null) { marks.Remove(Host); HostNext(); }
        joinAt[i] = clock; Burst(PanelRect(i).GetCenter(), Panel(i), 16, 9); Game.Sfx.Play("back", -8, 0); Note($"Player {i + 1} is on {Where(device)}"); return i;
    }

    static string Where(int device) => device switch { 0 => "the left side of the keyboard (WASD)", 1 => "the right side of the keyboard (arrow keys)", _ => $"controller {device - 1}" };

    /// The mouse's marker goes to the next box that nobody is choosing for, or away if there is none.
    void HostNext()
    {
        int i = InTournament ? -1 : Array.FindIndex(Slots, s => s.On && !s.Ready && (s.Open || s.Cpu > 0)); if (i >= 0 && marks.Any(m => m.Key != Host && m.Value.Target == i)) i = -1;
        if (i >= 0) Point(i); else marks.Remove(Host);
    }

    /// Points the mouse's marker at a box. A box that belongs to somebody keeps its own marker too.
    Marker Point(int slot)
    {
        foreach (var (d, o) in marks) if (d != Host && o.Target == slot && SlotOf(d) != slot) { o.Target = SlotOf(d); o.Zone = Zone.Panels; o.Panel = slot; }
        var s = Slots[slot]; return marks[Host] = new Marker { Cell = CellOf(s.Fighter), Target = slot, Panel = slot, Zone = (s.Open || s.Cpu > 0) && !s.Ready ? Zone.Grid : Zone.Panels };
    }

    /// A box becomes a person's, waiting for whoever presses attack, or a computer player's.
    void SetKind(int slot, int cpu)
    {
        var s = Slots[slot]; if (InTournament) return;
        if (!s.On) s.Ready = false;
        if (s.Device >= 0) marks.Remove(s.Device);
        s.On = true; s.Cpu = cpu; s.Device = -1; s.Loose = false; if (cpu > 0) { s.Who = null; s.Name = ""; }
    }

    /// Takes the controls away from a place, so that the next person to press attack gets it.
    void LetGo(int slot) { SetKind(slot, 0); Point(slot); Note($"Player {slot + 1}: press {JoinKeys} on the controls you want"); }

    void Empty(int slot)
    {
        foreach (var (d, m) in marks) if (d != Host && m.Target == slot && SlotOf(d) != slot) { m.Target = SlotOf(d); m.Zone = Zone.Panels; }
        if (Slots[slot].Device >= 0) marks.Remove(Slots[slot].Device); bool host = HostOn(slot) != null; Clear(Slots[slot]); if (host) { marks.Remove(Host); HostNext(); }
    }

    public void Tell(string s) { if (Page == Page.None) Game.Overlay.Tell(s); else Note(s); }

    void Begin() { if (AllReady) { Ok(); Game.SaveSettings(); Go(Page.Stage); } else Note(WhyNot); }

    void PressSelect(NavEvent e)
    {
        int me = SlotOf(e.Device); marks.TryGetValue(Host, out var host);
        if (e.Device < 0)
        {
            // Enter chooses with the mouse's marker until everybody is ready. Esc always leaves
            if (e.Kind == Nav.Back) { Back(); return; }
            if (host == null || AllReady || !Slots.Any(s => s.On && !s.Ready) && Slots.Count(s => s.On) > 1) { Begin(); return; }
            Act(host, Host, new(Host, Nav.Ok)); return;
        }
        if (me < 0)
        {
            // Attack takes a place. On a controller X is attack in a fight, so it counts as well
            if (e.Kind is Nav.Ok or Nav.Start || e.Device >= 2 && e.Kind == Nav.Level) { Join(e.Device); return; }
            bool alone = !Slots.Any(s => s.On && s.Cpu == 0 && !s.Open);
            if (e.Kind == Nav.Back) { if (InTournament || alone) Back(); return; }
            // Keys that nobody plays with yet can set things up, whichever side they are on
            if (InTournament || e.Device >= 2) return;
            if (host == null && alone && Slots.Any(s => s.On)) host = Point(Array.FindIndex(Slots, s => s.On));
            if (host != null) Act(host, Host, e); else Note($"Press {Game.Keys.Cap(e.Device, "attack")} to join on {Where(e.Device)}");
            return;
        }
        if (e.Kind == Nav.Start) { Begin(); return; }
        Act(MarkOf(me), me, e);
    }

    /// One press for one marker. me is the place it belongs to, or Host.
    void Act(Marker m, int me, NavEvent e)
    {
        if (me == Host) { if (!Slots[m.Target].On) { HostNext(); return; } me = m.Target; }
        bool hosting = e.Device < 0 || SlotOf(e.Device) < 0; var own = Slots[me];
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
                    case Nav.Ok: if (hosting) HostPick(m, me); else Choose(m, me); break;
                    case Nav.Back:
                        if (m.Target != me) { if (!Slots[m.Target].Ready) Empty(m.Target); m.Target = me; m.Zone = Zone.Panels; m.Cell = CellOf(own.Fighter); }
                        else if (hosting) m.Zone = Zone.Panels;
                        else { Empty(me); if (!Slots.Any(s => s.On && s.Cpu == 0)) Back(); }
                        break;
                }
                break;
            case Zone.Panels:
                switch (e.Kind)
                {
                    case Nav.Left: m.Panel = (m.Panel + Places - 1) % Places; m.Kind = 0; break;
                    case Nav.Right: m.Panel = (m.Panel + 1) % Places; m.Kind = 0; break;
                    case Nav.Down: if (!Slots[m.Panel].On) m.Kind = 1; break;
                    case Nav.Up when !Slots[m.Panel].On && m.Kind == 1: m.Kind = 0; break;
                    case Nav.Up: if (own.Ready) m.Zone = Zone.Rules; else m.Zone = Zone.Grid; break;
                    case Nav.Ok: PressPanel(m, me, hosting); break;
                    case Nav.Back: if (hosting && !own.Open && own.Cpu == 0) { Back(); break; } own.Ready = false; m.Zone = Zone.Grid; m.Cell = CellOf(own.Fighter); break;
                    case Nav.Level: if (Slots[m.Panel] is { On: true, Cpu: > 0 } c) c.Cpu = InTournament ? c.Cpu : c.Cpu = c.Cpu % 9 + 1; else if (m.Panel == me) NextName(own); break;
                    case Nav.Team: if (Slots[m.Panel].On && (Slots[m.Panel].Cpu > 0 || Slots[m.Panel].Open || m.Panel == me)) NextTeam(Slots[m.Panel]); break;
                    case Nav.Remove: if (!InTournament && (m.Panel != me || hosting) && Slots[m.Panel] is { On: true } r && (r.Cpu > 0 || r.Open)) Empty(m.Panel); else if (m.Panel == me) OtherLook(me); break;
                }
                break;
        }
    }

    void NextTeam(Slot s) { if (!TeamsOn && s.Cpu == 0) NextName(s); else if (TeamsOn) s.Team = (s.Team + 1) % 4; else Note("Teams are off. Turn them on in the rules at the top"); }

    void Choose(Marker m, int me)
    {
        Ok(); var t = Slots[m.Target]; t.Fighter = Main.Roster[m.Cell]; t.Ready = true;
        m.Target = me; m.Zone = Zone.Panels; m.Kind = 0;
        // Somebody on their own is taken to the next box to say who they play against
        int empty = Array.FindIndex(Slots, s => !s.On); m.Panel = empty < 0 || Slots.Count(s => s.On) > 1 ? me : empty;
    }

    /// The mouse, or keys that aren't anybody's, picks the fighter for a box.
    void HostPick(Marker m, int slot)
    {
        Ok(); var t = Slots[slot]; t.Fighter = Main.Roster[m.Cell]; t.Ready = true; m.Zone = Zone.Panels; m.Kind = 0;
        if (!t.Open && t.Cpu == 0 && marks.TryGetValue(t.Device, out var theirs)) { theirs.Cell = m.Cell; theirs.Target = theirs.Panel = slot; theirs.Zone = Zone.Panels; marks.Remove(Host); }
        int next = Array.FindIndex(Slots, s => s.On && !s.Ready && (s.Open || s.Cpu > 0)), empty = Array.FindIndex(Slots, s => !s.On);
        if (next >= 0) HostNext(); else m.Panel = empty < 0 || Slots.Count(s => s.On) > 1 ? slot : empty;
    }

    void PressPanel(Marker m, int me, bool hosting)
    {
        var s = Slots[m.Panel]; int k = m.Panel;
        if (InTournament && k != me) return;
        if (!s.On) { Add(k, m.Kind == 1, hosting ? null : m); return; }
        if (s.Cpu > 0) { if (hosting) { s.Ready = false; Point(k); } else Pick(m, k); Ok(); }
        else if (s.Open) { if (hosting) { s.Ready = false; Point(k); Ok(); } else Note($"Player {k + 1}: press {JoinKeys} to take this place"); }
        else if (k == me && !hosting) { if (s.Ready) Begin(); else m.Zone = Zone.Grid; }
    }

    /// Fills an empty box. A player adding a computer player picks its fighter next; a person picks their own once they have taken the place.
    void Add(int slot, bool computer, Marker? by = null)
    {
        SetKind(slot, computer ? 3 : 0); Ok();
        if (by == null) { Point(slot); return; }
        if (computer) Pick(by, slot); else { int me = SlotOf(marks.First(x => x.Value == by).Key); by.Panel = me; by.Zone = Slots[me].Ready ? Zone.Panels : Zone.Grid; HostNext(); }
    }

    void Pick(Marker m, int slot)
    {
        if (marks.Any(x => x.Key != Host && x.Value != m && x.Value.Target == slot)) return;
        if (HostOn(slot) != null) marks.Remove(Host);
        Slots[slot].Ready = false; m.Target = slot; m.Zone = Zone.Grid; m.Cell = CellOf(Slots[slot].Fighter);
    }

    /// A fighter clicked with the mouse goes to the box it points at, then to whichever box still needs one. Clicking never decides who plays with which controls.
    void ClickFighter(int cell)
    {
        int t = marks.TryGetValue(Host, out var h) && Slots[h.Target].On ? h.Target : -1; bool Mine(Slot s) => s.On && s.Cpu == 0 && !s.Open && (s.Device < 2 || InTournament);
        if (t < 0 && !InTournament) t = Array.FindIndex(Slots, s => s.On && !s.Ready && (s.Open || s.Cpu > 0));
        if (t < 0) t = Array.FindIndex(Slots, s => Mine(s) && !s.Ready);
        if (t < 0 && Slots.Count(Mine) == 1) t = Array.FindIndex(Slots, Mine);
        if (t < 0 && (InTournament || Slots.Any(Mine))) { Note(Slots.Any(Mine) ? "Click the box you want to change first" : "Press attack to join first"); return; }
        if (t < 0) { t = Array.FindIndex(Slots, s => !s.On); if (t < 0) { Note("Click the box you want to change first"); return; } SetKind(t, 0); }
        var m = HostOn(t) ?? Point(t); m.Cell = cell; HostPick(m, t);
    }

    void ClickBox(int slot)
    {
        var s = Slots[slot]; if (!s.On) { Note(InTournament ? "Press attack to join" : "Choose Person or Computer"); return; }
        if (InTournament && s.Cpu > 0) return;
        Point(slot); Note(s.Open ? $"Player {slot + 1}: press {JoinKeys} to take this place" : $"Click a fighter for {(s.Cpu > 0 ? "this computer player" : $"Player {slot + 1}")}");
    }
}
