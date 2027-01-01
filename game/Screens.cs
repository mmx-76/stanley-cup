using Godot;
using StanleyCup.Core;

namespace StanleyCup;

public enum Page { None, Main, Select, Rules, Stage, Results, Pause, Controls, Options, Moves, Players, Player, Name, Cup, Bracket, Trophy, Credits, Finish, Learn, Learned }

/// Every menu. Drawn by hand so that keyboards, controllers and the mouse can all use the same screens.
public sealed partial class Screens : Control
{
    public Main Game = null!;
    public Portraits Pics = null!;
    public Page Page { get; private set; }
    public int LostPad = -1;
    public bool Demo => Page is not (Page.Select or Page.Stage or Page.Results or Page.Moves) && Game.Mode == Mode.Menu;
    public bool HideHud => Page is Page.Results or Page.Controls or Page.Moves or Page.Finish or Page.Learned;

    static readonly Color Dark = new(0.08f, 0.05f, 0.1f), Card = new(0.13f, 0.10f, 0.19f, 0.94f), Gold = new("ffd86b"), Faint = new(1, 1, 1, 0.72f);
    static Font Bold => Overlay.Bold;
    static Font Body => Overlay.Body;
    readonly List<(Rect2 r, Action act)> hot = [];
    readonly Stand[] stands = new Stand[4];
    readonly Stack<Page> back = new();
    Vector2 mouse; bool mouseUsed; Vector2I? rest;
    int index, clock, opened;
    string note = ""; int noteLeft;

    sealed record Item(string Label, Func<string>? Value, Action? Ok, Action<int>? Change, string Hint = "");
    List<Item> items = [];

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore;
        AddChild(Pics = new Portraits { Game = Game });
        for (int i = 0; i < 4; i++) AddChild(stands[i] = new Stand());
    }

    // ---------------------------------------------------------------- moving between pages

    public void Go(Page p, bool remember = false)
    {
        if (remember) back.Push(Page); else if (p is Page.None or Page.Main) back.Clear();
        if (Page == Page.Finish && p != Page.Finish) CloseFinish();
        Page = p; index = 0; hot.Clear(); buttons.Clear(); listening = false; opened = clock; note = "";
        if (p != Page.Pause) LostPad = -1;
        Game.Keys?.Clear();
        items = p switch { Page.Main => MainItems(), Page.Rules => RuleItems(), Page.Pause => PauseItems(), Page.Options => OptionItems(), Page.Learned => LearnedItems(), _ => [] };
        OpenExtra(p); if (p != Page.Controls && Game.Keys != null) Game.Keys.Own = null;
        bool live = p is Page.Select or Page.Results;
        foreach (var s in stands) s.RenderTargetUpdateMode = live ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        if (p == Page.Select) OpenSelect();
        if (p == Page.Stage) OpenVote();
        if (p == Page.Moves) moveFighter = Array.IndexOf(Main.Roster, Game.Mode == Mode.Menu ? "perfect_tom" : Game.Slots[0].Fighter);
    }

    /// Paused, or reading something opened from the pause menu.
    public bool Halted => Game.Mode != Mode.Menu && Page is Page.Pause or Page.Controls or Page.Moves && Game.Mode != Mode.Menu;

    void Back()
    {
        Game.Sfx.Play("land", -4);
        if (back.TryPop(out var p)) { Go(p); return; }
        switch (Page)
        {
            case Page.Pause: Go(Page.None); break;
            case Page.Stage: Go(Page.Select); break;
            case Page.Select when InTournament: LeaveTournamentMatch(); break;
            case Page.Select: case Page.Results: Game.ToMenu(); break;
            case Page.Main: index = items.Count - 1; break;
            // Whatever page it is and however it was opened, there is always a way out
            default: if (Game.Mode == Mode.Menu) Game.ToMenu(); else Go(Page.None); break;
        }
    }

    void Note(string s) { note = s; noteLeft = 150; }

    public void Tick()
    {
        clock++;
        if (noteLeft > 0 && --noteLeft == 0) sure = "";
        TickExtra(); if (Page == Page.Finish) TickFinish(); if (Page == Page.Stage) TickVote();
        if (Sided && items.Count > Fits) top = Math.Clamp(top, Math.Max(0, index - Fits + 1), Math.Min(index, items.Count - Fits)); else top = 0;
        if (Page == Page.Select) for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; if (!s.On) continue; stands[i].Put(Game, Shown(i), SkinOf(i)); stands[i].Pose = s.Ready ? "win" : "guard"; }
        if (Page == Page.Select) TickShow();
        if (Page is Page.Select or Page.Results) foreach (var s in stands) s.Draw(1 / 60f);
    }

    public void Press(NavEvent e)
    {
        mouseUsed = false;
        if (e.Kind is Nav.Left or Nav.Right or Nav.Up or Nav.Down) Game.Sfx.Play("tick", -8, 0);
        switch (Page)
        {
            case Page.Select: PressSelect(e); return;
            case Page.Stage: PressVote(e); return;
            case Page.Learn: PressLearn(e); return;
            case Page.Results: if (clock - opened > 40 && e.Kind is Nav.Ok or Nav.Start or Nav.Back) { Ok(); AfterResults(); } return;
            case Page.Finish: if (clock - finishAt > Watch && e.Kind is Nav.Ok or Nav.Start or Nav.Back) { Ok(); EndFinish(); } return;
            case Page.Controls: PressControls(e); return;
            case Page.Moves:
                if (e.Kind == Nav.Left) moveFighter = (moveFighter + Main.Roster.Length - 1) % Main.Roster.Length; else if (e.Kind == Nav.Right) moveFighter = (moveFighter + 1) % Main.Roster.Length; else if (e.Kind is Nav.Back or Nav.Ok or Nav.Start) Back();
                return;
        }
        if (PressExtra(e)) return;
        if (items.Count == 0) return;
        var it = items[index];
        switch (e.Kind)
        {
            case Nav.Up: index = (index + items.Count - 1) % items.Count; break;
            case Nav.Down: index = (index + 1) % items.Count; break;
            case Nav.Left: it.Change?.Invoke(-1); break;
            case Nav.Right: it.Change?.Invoke(1); break;
            case Nav.Ok: case Nav.Start:
                if (Page == Page.Pause && e.Kind == Nav.Start && e.Device >= 2) { Go(Page.None); return; }
                Ok(); who = e.Device; if (it.Ok != null) it.Ok(); else it.Change?.Invoke(1); break;
            case Nav.Back: Back(); break;
        }
    }

    int who;      // the device that pressed last
    void Ok() => Game.Sfx.Play("yes", -8, 0.02f);

    public override void _Input(InputEvent e)
    {
        if (Page == Page.None || Game.Ui.Blocking || Game.Stranger(e)) return;
        if (e is InputEventMouseMotion m)
        {
            // The window opening or a picture changing under a resting mouse is not somebody moving it
            var at = DisplayServer.MouseGetPosition(); if (rest == null || ((Vector2)rest.Value).DistanceTo(at) < 3) { rest ??= at; return; }
            rest = at; mouse = ToPage(m.Position); mouseUsed = true;
            if (items.Count > 0) for (int i = 0; i < items.Count; i++) if (i >= top && (!Sided || i < top + Fits) && ItemRect(i).HasPoint(mouse)) index = i;
        }
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } b)
        {
            ClickAt(ToPage(b.Position));
            GetViewport().SetInputAsHandled();
        }
    }

    public void ClickAt(Vector2 at)
    {
        mouse = at; mouseUsed = true;
        for (int i = hot.Count - 1; i >= 0; i--) if (hot[i].r.HasPoint(mouse)) { Ok(); who = -1; hot[i].act(); break; }
    }
    public Rect2 FightButton => ItemRect(0);

    // ---------------------------------------------------------------- lists

    List<Item> MainItems() =>
    [
        new("Fight", null, () => { back.Clear(); FirstPlace(); Go(Page.Select); }, null, "2 to 4 players, any mix of people and computer players"),
        .. ExtraMain(),
        new("Tutorial", null, () => { FirstDevice(); learnPick = Array.IndexOf(Main.Roster, Game.Slots[0].Fighter); Go(Page.Learn, true); }, null, "Learn every move of one fighter, one at a time"),
        new("Training", null, () => { FirstDevice(); Game.StartPractice(); }, null, "Try moves on a dummy, count combos, and tune how the game feels"),
        new("Move lists", null, () => Go(Page.Moves, true), null, "Every move of every fighter"),
        new("Controls", null, () => Go(Page.Controls, true), null, "See and change every key and button"),
        new("Options", null, () => Go(Page.Options, true), null, "Sound, screen and feel"),
        new("Credits", null, () => Go(Page.Credits, true), null, "Who made what"),
        new("Quit", null, () => Game.GetTree().Quit(), null),
    ];

    /// Whoever chose from the menu holds player 1's place.
    void FirstDevice()
    {
        if (Game.Slots.Any(s => s.On)) return;
        Game.Slots[0].On = true; Game.Slots[0].Device = Math.Max(0, who); Game.Slots[0].Cpu = 0; Game.Slots[0].Loose = who < 0;
    }

    /// A controller that chose Fight is player 1. From the keyboard or the mouse it could be anyone, so the place waits for whoever presses attack.
    void FirstPlace()
    {
        if (Game.Slots.Any(s => s.On)) return;
        var s = Game.Slots[0]; s.On = true; s.Ready = s.Loose = false; s.Cpu = 0; s.Device = who >= 2 ? who : -1;
    }

    static string OnOff(bool b) => b ? "On" : "Off";
    static int Wrap(int v, int d, int lo, int hi) => v + d > hi ? lo : v + d < lo ? hi : v + d;

    List<Item> RuleItems()
    {
        var s = Game.Prefs;
        var l = new List<Item>
        {
            new("Mode", () => s.Timed ? "Timed" : "Stock", null, _ => { s.Timed = !s.Timed; }, "Stock: last one with lives wins. Timed: most KOs when the clock runs out wins."),
            new("Lives", () => $"{s.Lives}", null, d => s.Lives = Wrap(s.Lives, d, 1, 9), "Used in Stock matches"),
            new("Time limit", () => $"{s.Minutes} minutes", null, d => s.Minutes = Wrap(s.Minutes, d, 3, 8), "In Stock, most lives then least damage wins when time runs out"),
            new("Sides", () => s.Teams ? "Teams" : "Free for all", null, _ => s.Teams = !s.Teams),
            new("Team damage", () => OnOff(s.TeamDamage), null, _ => s.TeamDamage = !s.TeamDamage, "Whether you can hit your own side"),
        };
        if (Game.Data.Items.Count > 0)
        {
            l.Add(new("Items", () => OnOff(s.Items), null, _ => s.Items = !s.Items, "Five single-use items drop in now and then"));
            l.Add(new("Hazards", () => OnOff(s.Hazards), null, _ => s.Hazards = !s.Hazards, "Avalanche, runaway cheese and swinging crane hook"));
        }
        l.Add(new("Done", null, () => { Game.SaveSettings(); Back(); }, null));
        return l;
    }

    List<Item> OptionItems()
    {
        var s = Game.Prefs;
        List<Item> l =
        [
            new("Sound", () => $"{s.Volume * 100:0}%", null, d => { s.Volume = Math.Clamp(MathF.Round(s.Volume * 10 + d) / 10, 0, 1); Game.SaveSettings(); Game.Sfx.Play("hit_mid"); }),
            new("Full screen", () => OnOff(DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen), null, _ => Main.ToggleFullScreen(), "F11 does this at any time"),
            new("Fight music", () => s.FightTheme ? "The theme" : "Stage tunes", null, _ => Game.ToggleTheme(), "The theme plays in every fight, or each stage plays its own tune."),
            new("Smooth motion", () => OnOff(s.SmoothMotion), null, _ => Game.ToggleSmooth(), "Draws in-between frames on a fast monitor. The fight itself always runs at 60."),
            new("Right stick", () => s.StickTilts ? "Tilts" : "Smashes", null, _ => { s.StickTilts = !s.StickTilts; Game.SaveSettings(); }, "What the right stick does on a controller. A saved player can have their own choice, under Players."),
            new("Direction pad", () => s.PadEmotes ? "Emotes" : "Moves", null, _ => { s.PadEmotes = !s.PadEmotes; Game.SaveSettings(); Game.Keys.PadEmotes = s.PadEmotes; }, "In a fight: four emotes, or moving like the left stick. On the keyboard, 1 to 4 and 7 to 0 do the emotes."),
            new("Light attack flash", () => OnOff(s.HitFlash), null, _ => { s.HitFlash = !s.HitFlash; Game.SaveSettings(); }, "Lights up the exact area a light attack hits, once for every hit"),
            new("Lighting", () => s.FullLighting ? "Full" : "Simple", null, _ => Game.ToggleLighting(), "Simple turns off glow, soft corners and the blurred distance, for a slower computer"),
            new("Feel", () => Game.Feel.Name, null, d => { var ids = Game.Data.Feels.Keys.OrderBy(x => x).ToList(); int i = ids.FindIndex(k => Game.Data.Feels[k].Name == Game.Feel.Name); Game.PickFeel(ids[(i + d + ids.Count) % ids.Count]); }, "Make your own in the practice yard with F2"),
            new("Done", null, Back, null),
        ];
        if (Game.Sfx.HasMusic) l.Insert(1, new("Music", () => $"{s.Music * 100:0}%", null, d => { s.Music = Math.Clamp(MathF.Round(s.Music * 10 + d) / 10, 0, 1); Game.SaveSettings(); }));
        l.Insert(2, new("Your own music", () => Game.Music.OwnCount is > 0 and var n ? $"{n} {(n == 1 ? "file" : "files")}" : "Open folder", () => Game.Music.Open(), null, Game.Music.Odd.Count > 0 ? $"Not used, check the name: {Game.Music.Odd[0]}" : "Opens a folder for MP3s: menu, select, fight, village fete, night dockyard, snowy mountain, practice, victory, results, pause"));
        return l;
    }

    List<Item> PauseItems()
    {
        List<Item> l = [new("Resume", null, () => Go(Page.None), null)];
        if (Game.Lesson != null) l.Add(new("Start again", null, () => Game.StartLesson(), null));
        else if (Game.Mode == Mode.Practice)
        {
            l.Add(new("Your fighter", () => Game.Data.Fighters[Game.Slots[0].Fighter].Name, null, d => { Turn(Game.Slots[0], d); Game.NewWorld(); }));
            l.Add(new("Dummy", () => Game.Data.Fighters[Game.Slots[1].Fighter].Name, null, d => { Turn(Game.Slots[1], d); Game.NewWorld(); }));
            l.Add(new("Dummy damage", () => Game.Practice.HoldDamage is float h ? $"{h:0}%" : "Builds up", null, d => { float v = (Game.Practice.HoldDamage ?? -10) + d * 10; Game.Practice.HoldDamage = v < 0 ? d < 0 && Game.Practice.HoldDamage == null ? 200 : null : v > 200 ? null : v; if (Game.Practice.HoldDamage is float s) Game.World.Fighters[1].Damage = s; }));
            l.Add(new("Speed", () => Game.Paused ? "Frame by frame" : Game.SlowBy == 1 ? "Normal" : Game.SlowBy == 2 ? "Half" : "Quarter", null, d => { int n = (Game.Paused ? 3 : Game.SlowBy == 4 ? 2 : Game.SlowBy - 1) + d; n = (n + 4) % 4; Game.Paused = n == 3; Game.SlowBy = n == 3 ? 1 : 1 << n; Game.Ui.Refresh(); }, "Frame by frame: press F12, or push in the right stick, for each step"));
            l.Add(new("Hitboxes", () => OnOff(Game.ShowBoxes), null, _ => Game.ShowBoxes = !Game.ShowBoxes));
            l.Add(new("Reset", null, () => { Game.NewWorld(); Go(Page.None); }, null, "F5, or the View button, does this at any time"));
            l.Add(new("Dummy does", () => Ui.DummyNames[(int)Game.Practice.Mode] + (Game.Practice.Mode == DummyMode.Cpu ? $", level {Game.Practice.Level}" : ""), null, d => { int n = Ui.DummyNames.Length; if (Game.Practice.Mode == DummyMode.Cpu && (d > 0 ? Game.Practice.Level < 9 : Game.Practice.Level > 1)) { Game.Practice.Level += d; return; } Game.Practice.Level = d > 0 ? 1 : 9; Game.Practice.Mode = (DummyMode)(((int)Game.Practice.Mode + d + n) % n); Game.Ui.Refresh(); }));
        }
        else l.Add(new("Leave battle", null, LeaveMatch, null, InTournament ? "Back to the bracket. This match can be played later" : "Back to the main menu. This battle won't count"));
        l.Add(new("Move lists", null, () => Go(Page.Moves, true), null));
        l.Add(new("Controls", null, () => Go(Page.Controls, true), null));
        if (Game.Mode == Mode.Practice) l.Add(new(Game.Lesson != null ? "Leave tutorial" : "Leave training", null, LeaveMatch, null));
        return l;
    }

    static void Turn(Slot s, int d) => s.Fighter = Main.Roster[(Array.IndexOf(Main.Roster, s.Fighter) + d + Main.Roster.Length) % Main.Roster.Length];

    void LeaveMatch()
    {
        if (Game.Mode == Mode.Practice) { Game.ToMenu(); return; }
        if (LeaveTournamentMatch()) return;
        Game.ToMenu();
    }

    public void PadChanged(int device, bool connected)
    {
        if (Page == Page.Pause && LostPad == device && connected) { LostPad = -2; }
        if (Page == Page.Select && !connected) foreach (var s in Game.Slots) if (s.On && s.Cpu == 0 && s.Device == device) { marks.Remove(device); if (InTournament) Clear(s); else { s.Device = -1; Note($"Player {Array.IndexOf(Game.Slots, s) + 1} lost their controller. Press A on it to take the place again"); } }
    }

    Rect2 ItemRect(int i)
    {
        if (Sided) return new(50, 150 + (i - top) * 63, 730, 55);
        float h = Page == Page.Main ? 55 : 60, y0 = Page == Page.Main ? 300 : 450 - items.Count * h / 2 + 30;
        return Page == Page.Main ? new(120, y0 + i * h, 430, h - 8) : new(430, y0 + i * h, 740, h - 8);
    }

    void DrawItems()
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (Sided && (i < top || i >= top + Fits)) continue;
            var it = items[i]; var r = ItemRect(i); bool on = i == index; int k = i; float vx = r.Position.X + (Sided ? 240 : 280), vw = r.End.X - vx - 50;
            Plate(r, on ? new Color("e0602f") : Card, on ? 3 : 0);
            Text(Bold, r.Position + new Vector2(26, 37), it.Label, 26, Colors.White);
            if (it.Value != null)
            {
                string v = it.Value(); Text(Bold, new(vx, r.Position.Y + 37), v, v.Length > 26 ? 18 : 24, on ? Colors.White : Gold, HorizontalAlignment.Center, vw);
                if (on && it.Change != null) { Text(Bold, new(vx - 18, r.Position.Y + 37), "<", 26, Colors.White); Text(Bold, new(r.End.X - 40, r.Position.Y + 37), ">", 26, Colors.White); }
                hot.Add((r, () => { index = k; if (it.Change == null || it.Ok != null && mouse.X > vx + 60 && mouse.X < r.End.X - 80 || it.Ok != null && mouse.X < vx - 30) it.Ok?.Invoke(); else it.Change(mouse.X < vx + vw * 0.4f && mouse.X > vx - 30 ? -1 : 1); }));
            }
            else hot.Add((r, () => { index = k; it.Ok?.Invoke(); }));
        }
        string hint = index < items.Count ? items[index].Hint : "";
        if (hint != "") Text(Body, new(Page == Page.Main ? 120 : 0, Page == Page.Main || Sided ? 872 : ItemRect(items.Count - 1).End.Y + 46), hint, 22, Colors.White, Page == Page.Main ? HorizontalAlignment.Left : HorizontalAlignment.Center, Page == Page.Main ? -1 : 1600);
    }

    // ---------------------------------------------------------------- drawing helpers, all in a 1600 x 900 picture

    float Fit => MathF.Min(Size.X / 1600, Size.Y / 900);
    Vector2 Shift => (Size - new Vector2(1600, 900) * Fit) / 2;
    Vector2 ToPage(Vector2 p) => (p - Shift) / Fit;
    bool Over(Rect2 r) => mouseUsed && r.HasPoint(mouse);

    void Text(Font f, Vector2 at, string s, int size, Color c, HorizontalAlignment a = HorizontalAlignment.Left, float width = -1, int line = 7)
    {
        DrawStringOutline(f, at, s, a, width, size, line, Dark with { A = c.A });
        DrawString(f, at, s, a, width, size, c);
    }

    void Plate(Rect2 r, Color c, int border = 0, Color? edge = null, int round = 12) => DrawStyleBox(new StyleBoxFlat
    {
        BgColor = c, BorderColor = edge ?? Gold, BorderWidthBottom = border, BorderWidthLeft = border, BorderWidthRight = border, BorderWidthTop = border,
        CornerRadiusBottomLeft = round, CornerRadiusBottomRight = round, CornerRadiusTopLeft = round, CornerRadiusTopRight = round,
    }, r);

    void Button(Rect2 r, string label, Action act, Color? c = null, int size = 20)
    {
        Plate(r, Over(r) ? new("e0602f") : c ?? new("3b3352"), 0, null, 8);
        Text(Bold, new(r.Position.X, r.GetCenter().Y + size * 0.36f), label, size, Colors.White, HorizontalAlignment.Center, r.Size.X, 5);
        hot.Add((r, act)); buttons.Add((r, label));
    }
    readonly List<(Rect2 r, string label)> buttons = [];
    /// The button with these words inside a champion box, for the self-test.
    public Rect2 ButtonIn(int panel, string label) => buttons.FirstOrDefault(b => b.label == label && PanelRect(panel).Grow(20).HasPoint(b.r.GetCenter())).r;

    void Heading(string s, string under = "") { Text(Bold, new(0, 74), s, 52, Gold, HorizontalAlignment.Center, 1600, 14); if (under != "") Text(Body, new(0, 108), under, 20, Colors.White, HorizontalAlignment.Center, 1600); }
    void Foot(string s) => Text(Body, new(0, 884), s, 18, Faint, HorizontalAlignment.Center, 1600, 5);

    public override void _Draw()
    {
        if (Page == Page.None) return;
        hot.Clear(); buttons.Clear(); if (Page == Page.Finish) { DrawFinish(); DrawSetTransform(Vector2.Zero, 0, Vector2.One); return; }
        float shade = Page switch { Page.Main => 0.18f, Page.Results => 0.62f, Page.Pause => 0.5f, _ => 0.78f };
        DrawRect(new(Vector2.Zero, Size), new(0.09f, 0.07f, 0.2f, shade));
        DrawSetTransform(Shift, 0, Vector2.One * Fit);
        switch (Page)
        {
            case Page.Main:
                DrawRect(new(-Shift.X / Fit, -Shift.Y / Fit, 640, Size.Y / Fit), new(0.09f, 0.07f, 0.2f, 0.55f));
                Text(Bold, new(112, 168), "STANLEY", 104, Gold, HorizontalAlignment.Left, -1, 24); Text(Bold, new(112, 262), "CUP", 104, Colors.White, HorizontalAlignment.Left, -1, 24);
                DrawItems(); break;
            case Page.Rules: Heading("Match rules"); DrawItems(); Foot("Left and right change a rule. Back when you are done."); break;
            case Page.Options: Heading("Options"); DrawItems(); break;
            case Page.Pause:
                Heading("Paused"); DrawItems();
                if (LostPad >= 2) { Plate(new(350, 150, 900, 74), new("a83232")); Text(Bold, new(0, 197), $"{Controls.DeviceName(LostPad)} lost its connection. Reconnect it, or press A on it.", 28, Colors.White, HorizontalAlignment.Center, 1600); }
                if (LostPad == -2) { Plate(new(350, 150, 900, 74), new("2f8f4e")); Text(Bold, new(0, 197), "Controller is back. Press Start to resume.", 28, Colors.White, HorizontalAlignment.Center, 1600); }
                break;
            case Page.Select: DrawSelect(); break;
            case Page.Stage: DrawVote(); break;
            case Page.Learn: DrawLearn(); break;
            case Page.Learned: Heading("Tutorial complete!", $"That was every move {Game.Data.Fighters[Slots[0].Fighter].Name} has."); DrawItems(); break;
            case Page.Results: DrawResults(); break;
            case Page.Controls: DrawControls(); break;
            case Page.Moves: DrawMoves(); break;
            default: DrawExtra(); break;
        }
        if (Page is not (Page.Main or Page.Pause or Page.Results or Page.Trophy or Page.Learned)) Button(ExitAt, "Exit", Back, new("a8431c"), 22);
        if (noteLeft > 0 && note != "") { float ny = Page == Page.Bracket ? 112 : Page == Page.Select ? 846 : 770; Plate(new(400, ny, 800, 54), new("a83232")); Text(Bold, new(0, ny + 35), note, 22, Colors.White, HorizontalAlignment.Center, 1600); }
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    // ---------------------------------------------------------------- results

    Match? over;
    public void Finished(Match m)
    {
        Record(m); Go(Page.Finish); OpenFinish(m);
    }

    void ShowResults(Match m)
    {
        for (int i = 0; i < m.Entrants.Length; i++) { stands[i].Put(Game, m.Entrants[i].Fighter, Main.SkinOf(Game.Playing, i)); stands[i].Pose = m.Tallies[i].Place == 1 ? "dance" : "clap"; }
        Game.Sfx.Play("dazzle", -2, 0);
    }

    void DrawResults()
    {
        if (over is not { } m) return;
        string won = m.Rules.Teams ? $"{Overlay.TeamNames[m.Entrants[Array.FindIndex(m.Tallies, t => t.Place == 1)].Team]} team wins!" : $"{m.Winner} wins!";
        Heading(won);
        int n = m.Entrants.Length; float w = 350, gap = 26, x0 = (1600 - n * w - (n - 1) * gap) / 2;
        var order = Enumerable.Range(0, n).OrderBy(i => m.Tallies[i].Place).ToArray();
        for (int c = 0; c < n; c++)
        {
            int i = order[c]; var t = m.Tallies[i]; float x = x0 + c * (w + gap), y = 140 + (t.Place - 1) * 14;
            Plate(new(x, y, w, 690 - (t.Place - 1) * 14), Card, t.Place == 1 ? 5 : 3, t.Place == 1 ? Gold : Overlay.Side[i]);
            DrawTextureRectRegion(stands[i].GetTexture(), new(x + 25, y + 10, 300, 340), new(147, 0, 406, 460));
            Text(Bold, new(x + 20, y + 62), t.Place switch { 1 => "1st", 2 => "2nd", 3 => "3rd", _ => "4th" }, 46, t.Place == 1 ? Gold : Colors.White);
            Text(Bold, new(x, y + 384), m.Entrants[i].Name, 28, Overlay.Side[i], HorizontalAlignment.Center, w);
            Lettering.Name(this, m.Entrants[i].Fighter, m.World.Fighters[i].Def.Name, new(x, y + 418), 32, HorizontalAlignment.Center, w - 30);
            string fav = t.Hits.Count == 0 ? "none" : t.Hits.MaxBy(h => h.Value).Key; fav = MoveName(m.World.Fighters[i].Def, fav);
            (string, string)[] rows = [("KOs", $"{t.Kos}"), ("Times KO'd", $"{t.Falls}"), ("Damage dealt", $"{t.Dealt:0}%"), ("Damage taken", $"{t.Taken:0}%"), ("Longest combo", $"{t.BestCombo} hits"), ("Favourite move", fav)];
            for (int k = 0; k < rows.Length; k++) { Text(Body, new(x + 22, y + 450 + k * 34), rows[k].Item1, 19, Faint, HorizontalAlignment.Left, -1, 4); Text(Bold, new(x + 130, y + 450 + k * 34), rows[k].Item2, rows[k].Item2.Length > 16 ? 15 : 19, Colors.White, HorizontalAlignment.Right, w - 152, 4); }
        }
        if (history != "") { Plate(new(300, 812, 1000, 50), new("e0602f")); Text(Bold, new(300, 846), history, 26, Colors.White, HorizontalAlignment.Center, 1000); }
        Foot("Attack, A or Enter to carry on");
        hot.Add((new(0, 0, 1600, 900), () => { if (clock - opened > 40) AfterResults(); }));
    }

    public static string MoveName(FighterDef d, string id) => d.Moves.TryGetValue(id, out var m) && m.Name != "" ? m.Name : string.Concat(id[..1].ToUpper(), id.Replace('_', ' ').AsSpan(1));

    // ---------------------------------------------------------------- move lists

    int moveFighter;
    static readonly (string id, string how)[] MoveKeys =
    [
        ("jab1", "Attack"), ("dash_attack", "Attack while running"), ("tilt_side", "Gentle side + attack"), ("tilt_up", "Hold up, attack"), ("tilt_down", "Hold down, attack"),
        ("smash_side", "Tap side with attack"), ("smash_up", "Tap up with attack"), ("smash_down", "Tap down with attack"),
        ("air_neutral", "In the air: attack"), ("air_forward", "In the air: forward + attack"), ("air_back", "In the air: back + attack"), ("air_up", "In the air: up + attack"), ("air_down", "In the air: down + attack"),
        ("special_neutral", "Special"), ("special_side", "Side + special"), ("special_up", "Up + special"), ("special_down", "Down + special"),
        ("grab", "Grab"), ("pummel", "Attack while holding"), ("throw_forward", "Holding: forward"), ("throw_back", "Holding: back"), ("throw_up", "Holding: up"), ("throw_down", "Holding: down"),
        ("ledge_attack", "Attack on a ledge"), ("getup_attack", "Attack lying down"),
    ];

    static readonly Rect2 ExitAt = new(1420, 26, 150, 54);

    void DrawMoves()
    {
        string id = Main.Roster[moveFighter]; var f = Game.Data.Fighters[id];
        Lettering.Name(this, id, f.Name, new(380, 78), 66, HorizontalAlignment.Center, 840); Heading("", $"{f.Class}     weight {f.Weight:0}     speed {f.Speed:0}     damage {f.Damage:0}");
        if (Pics.Face(id, 0) is { } face) DrawTextureRect(face, new(110, 6, 130, 130), false);
        Button(new(300, 34, 60, 56), "<", () => moveFighter = (moveFighter + Main.Roster.Length - 1) % Main.Roster.Length); Button(new(1240, 34, 60, 56), ">", () => moveFighter = (moveFighter + 1) % Main.Roster.Length);
        for (int i = 0; i < MoveKeys.Length; i++)
        {
            var (mid, how) = MoveKeys[i]; var m = f.Moves[mid]; int col = i < 13 ? 0 : 1; float x = 70 + col * 740, y = 158 + (col == 0 ? i : i - 13) * 53;
            Plate(new(x, y, 720, 47), Card, 0, null, 8);
            Text(Bold, new(x + 16, y + 31), m.Name, m.Name.Length > 19 ? 16 : 20, Gold, HorizontalAlignment.Left, 236, 5); Text(Body, new(x + 252, y + 31), how, 18, Colors.White, HorizontalAlignment.Left, 260, 4);
            var chain = new List<MoveDef> { m }; while (chain[^1].Next is { } nx && f.Moves.TryGetValue(nx, out var more) && chain.Count < 6) chain.Add(more);
            float dmg = chain.Sum(c => c.Hits.Where(h => h.Effect is not ("grab" or "wind")).GroupBy(h => h.Group).Sum(g => g.Max(h => h.Damage)) + (c.Spawn != null && f.Projectiles.TryGetValue(c.Spawn, out var p) ? p.Hit.Damage : 0)) * f.Damage / 100;
            Text(Body, new(x + 500, y + 31), dmg > 0 ? $"{dmg:0.0}%" : "", 18, Colors.White, HorizontalAlignment.Right, 90, 4); Text(Body, new(x + 596, y + 31), $"{m.Startup + 1 + (m.Hits.Count > 0 ? m.Hits.Min(h => h.From) : 0)} / {m.Total}", 18, Faint, HorizontalAlignment.Right, 108, 4);
        }
        Foot("Left and right change fighter. The last numbers are the frame it hits on and how many it takes in all: 60 is one second. Esc, B or Exit leaves.");
    }

    // ---------------------------------------------------------------- controls

    int conRow, conCol; bool listening; int listenFrom;
    static readonly (string id, string name)[] Rows = [("left", "Left"), ("right", "Right"), ("up", "Up"), ("down", "Down"), ("jump", "Jump"), ("attack", "Attack"), ("special", "Special"), ("shield", "Shield and dodge"), ("grab", "Grab"), ("gentle", "Gentle (hold)")];
    bool CanBind(int row, int col) => col < 2 || row is >= 4 and <= 8;

    void PressControls(NavEvent e)
    {
        switch (e.Kind)
        {
            case Nav.Up: conRow = (conRow + 10) % 11; break;
            case Nav.Down: conRow = (conRow + 1) % 11; break;
            case Nav.Left: conCol = (conCol + 2) % 3; break;
            case Nav.Right: conCol = (conCol + 1) % 3; break;
            case Nav.Ok: case Nav.Start: PickControl(); break;
            case Nav.Back: Back(); break;
        }
    }

    void PickControl()
    {
        if (conRow == 10) { Game.Keys.ResetSection(conCol); Note("Back to the original controls"); return; }
        if (CanBind(conRow, conCol)) { listening = true; listenFrom = clock; }
    }

    /// While waiting for a new key or button, takes the next one pressed.
    public bool Capture(InputEvent e)
    {
        if (TypeName(e)) return true;
        if (!listening || Page != Page.Controls) return false;
        if (clock - listenFrom < 3) return e is InputEventKey or InputEventJoypadButton;
        if (e is InputEventKey { Pressed: true } esc && (esc.PhysicalKeycode == Key.Escape || esc.Keycode == Key.Escape)) { listening = false; return true; }
        string? name = null;
        if (conCol < 2 && e is InputEventKey { Pressed: true, Echo: false } k)
        {
            var key = k.PhysicalKeycode != Key.None ? k.PhysicalKeycode : k.Keycode;
            if (key is Key.Enter or >= Key.F1 and <= Key.F12) { Note("That key is used by the menus"); listening = false; return true; }
            name = key.ToString();
        }
        else if (conCol == 2 && e is InputEventJoypadButton { Pressed: true } b)
        {
            if (b.ButtonIndex is JoyButton.Start or JoyButton.DpadLeft or JoyButton.DpadRight or JoyButton.DpadUp or JoyButton.DpadDown) { Note("That button is used by the menus"); listening = false; return true; }
            name = b.ButtonIndex.ToString();
        }
        else if (conCol == 2 && e is InputEventJoypadMotion { AxisValue: > 0.6f } m && m.Axis is JoyAxis.TriggerLeft or JoyAxis.TriggerRight) name = ((InputEventJoypadMotion)e).Axis == JoyAxis.TriggerLeft ? "LeftTrigger" : "RightTrigger";
        if (name == null) return e is InputEventKey or InputEventJoypadButton;
        Game.Keys.Bind(conCol, Rows[conRow].id, name); listening = false; Ok();
        return true;
    }

    void DrawControls()
    {
        Heading(Game.Keys.Own != null && Rec.Find(editing) is { } mine ? $"{mine.Name}'s controls" : "Controls", "Pick a box, then press the new key or button. Whatever had it before swaps over.");
        string[] cols = ["Keyboard left", "Keyboard right", "Controllers"];
        for (int c = 0; c < 3; c++) Text(Bold, new(470 + c * 350, 165), cols[c], 26, c < 2 ? Overlay.Palette[c] : Colors.White, HorizontalAlignment.Center, 330);
        for (int r = 0; r < 11; r++)
        {
            float y = 185 + r * 60;
            if (r < 10) Text(Bold, new(130, y + 37), Rows[r].name, 24, Colors.White);
            for (int c = 0; c < 3; c++)
            {
                int rr = r, cc = c; var box = new Rect2(470 + c * 350, y, 330, 52); bool on = r == conRow && c == conCol; bool can = r == 10 || CanBind(r, c);
                Plate(box, on ? new Color("e0602f") : r == 10 ? new Color("3b3352") : Card, on ? 3 : 0, null, 8);
                string s = r == 10 ? "Original" : !can ? r < 4 ? Game.Keys.PadEmotes ? "Left stick" : "Left stick or D-pad" : "Push the stick gently" : on && listening ? "Press it now" : Game.Keys.Show(c, Rows[r].id);
                Text(Bold, box.Position + new Vector2(0, 35), s, can ? 22 : 17, can ? Colors.White : Faint, HorizontalAlignment.Center, 330, 5);
                hot.Add((box, () => { conRow = rr; conCol = cc; PickControl(); }));
            }
        }
        Foot("Emotes: the D-pad, or 1 2 3 4 and 7 8 9 0. Right stick does smash attacks. F4 tests how many keys your keyboard reports at once. Esc or B goes back.");
    }
}
