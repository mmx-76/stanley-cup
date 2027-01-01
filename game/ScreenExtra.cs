using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Saved players, their records, and tournament night.
public sealed partial class Screens
{
    Records Rec => Game.Records;
    Tournament? Cup { get => Game.Cup; set => Game.Cup = value; }

    // Lists with something beside them sit on the left
    bool Sided => Page is Page.Players or Page.Player or Page.Cup;
    int top;
    public string At => index < items.Count ? items[index].Label : "";
    const int Fits = 11;

    IEnumerable<Item> ExtraMain() =>
    [
        new("Tournament night", null, () => Go(Page.Cup, true), null, "3 to 16 names, one bracket, one cup"),
        new("Players", null, () => Go(Page.Players, true), null, "Save your name, controls and records"),
    ];

    public string? Tune => Page switch { Page.Trophy => "results", Page.Cup or Page.Bracket => "menu", Page.Select or Page.Stage => "select", _ => null };

    void OpenExtra(Page p)
    {
        top = 0; sure = "";
        items = p switch { Page.Players => PlayerList(), Page.Player => PlayerItems(), Page.Cup => CupItems(), _ => items };
        if (p == Page.Trophy) OpenTrophy(); else trophy?.QueueFree(); if (p != Page.Trophy) trophy = null;
    }

    bool PressExtra(NavEvent e)
    {
        switch (Page)
        {
            case Page.Name: PressName(e); return true;
            case Page.Bracket:
                if (e.Kind is Nav.Ok or Nav.Start) { Ok(); PlayNext(); } else if (e.Kind == Nav.Back) { Game.ToMenu(); }
                return true;
            case Page.Credits: if (e.Kind is Nav.Back or Nav.Ok or Nav.Start) Back(); return true;
            case Page.Trophy: if (clock - opened > 60 && e.Kind is Nav.Ok or Nav.Start or Nav.Back) { Ok(); Game.ToMenu(); } return true;
        }
        return false;
    }

    void DrawExtra()
    {
        switch (Page)
        {
            case Page.Players: Heading("Players", "Saved on this computer only. No accounts or passwords."); DrawItems(); if (index > 0 && index <= Rec.Players.Count) DrawCard(Rec.Players[index - 1]); break;
            case Page.Player: if (Rec.Find(editing) is { } p) { Heading(p.Name); DrawItems(); DrawCard(p); } break;
            case Page.Name: DrawName(); break;
            case Page.Cup: Heading("Tournament night"); DrawItems(); DrawSignUp(); break;
            case Page.Bracket: DrawBracket(); break;
            case Page.Trophy: DrawTrophy(); break;
            case Page.Credits: DrawCredits(); break;
        }
    }

    const string ModelPage = "https://skfb.ly/pvzUO", Licence = "http://creativecommons.org/licenses/by/4.0/";
    void DrawCredits()
    {
        Heading("Credits"); var r = new Rect2(200, 140, 1200, 560); Plate(r, Card);
        if (Pics.Face("bonk", 0) is { } face) DrawTextureRect(face, new(230, 180, 330, 330), false);
        Text(Bold, new(590, 210), "Bonk's main look", 36, Gold);
        Text(Body, new(590, 256), "\"Tung Tung Tung Sahur\" by Eks.Art", 27, Colors.White);
        Text(Body, new(590, 296), "Licensed under Creative Commons Attribution 4.0", 22, Colors.White);
        Text(Body, new(590, 334), "Changed for this game: cut into limbs so it can move, straightened,", 20, Faint); Text(Body, new(590, 362), "made wider, and its colours painted onto the model.", 20, Faint);
        Button(new(590, 392, 370, 50), "Model:  skfb.ly/pvzUO", () => OS.ShellOpen(ModelPage), null, 19); Button(new(980, 392, 390, 50), "Licence:  CC BY 4.0", () => OS.ShellOpen(Licence), null, 19);
        Text(Body, new(590, 474), ModelPage, 17, Faint); Text(Body, new(590, 500), Licence, 17, Faint);
        Text(Bold, new(240, 570), "James", 30, Gold); Text(Body, new(400, 570), "Drawn by hand for Stanley Cup", 22, Colors.White);
        Text(Bold, new(240, 615), "Made with", 30, Gold); Text(Body, new(400, 615), "Godot Engine and Blender", 22, Colors.White); Text(Bold, new(760, 570), "Dances", 30, Gold); Text(Body, new(905, 566), "Movement data from mocap.cs.cmu.edu.", 18, Colors.White); Text(Body, new(905, 590), "Created with funding from NSF EIA-0196217.", 18, Colors.White);
        Text(Bold, new(240, 660), "Starring", 30, Gold); Text(Body, new(400, 660), "The friends", 22, Colors.White);
        Foot("Special or B to go back");
    }

    // ---------------------------------------------------------------- saved players

    string editing = "", sure = "";
    /// Things that can't be undone need a second press.
    bool Sure(string what, string ask) { if (sure == what) { sure = ""; return true; } sure = what; Note(ask); return false; }

    List<Item> PlayerList() =>
    [
        new("New player", null, () => AskName("What's their name?", "", null, n => { var p = Rec.Add(n); Game.SaveRecords(); editing = p.Id; back.Clear(); back.Push(Page.Main); back.Push(Page.Players); Go(Page.Player); }), null),
        .. Rec.Players.Select(p => new Item(p.Name, () => $"{p.People.Wins + p.WithCpu.Wins} wins", () => { editing = p.Id; Go(Page.Player, true); }, null)),
    ];

    List<Item> PlayerItems()
    {
        if (Rec.Find(editing) is not { } p) return [];
        void Save() => Game.SaveRecords();
        return
        [
            new("Name", () => p.Name, () => AskName("What's their name?", p.Name, p, n => { p.Name = n; Save(); Go(Page.Player); }), null),
            new("Colour", () => ColourNames[p.Colour % 12], null, d => { p.Colour = (p.Colour + d + 12) % 12; Save(); }, "Used for your name and panel in a match"),
            new("Favourite", () => Game.Data.Fighters[p.Favourite].Name, null, d => { p.Favourite = Main.Roster[(Array.IndexOf(Main.Roster, p.Favourite) + d + Main.Roster.Length) % Main.Roster.Length]; Save(); }, "Your marker starts here at Champion Selection"),
            new("Right stick", () => p.StickTilts == null ? "Shared" : p.StickTilts == true ? "Tilts" : "Smashes", null, d => { int n = ((p.StickTilts == null ? 0 : p.StickTilts == false ? 1 : 2) + d + 3) % 3; p.StickTilts = n == 0 ? null : n == 2; Save(); }, "Tilts or smashes on a controller's right stick. Shared follows Options"),
            new("Controls", () => p.Controls == null ? "Shared" : "Their own", null, _ => { p.Controls = p.Controls == null ? Game.Keys.Shared() : null; Save(); }, "Their own controls are used whenever they play"),
            new("Change controls", null, () => { p.Controls ??= Game.Keys.Shared(); Game.Keys.Own = p.Controls; Game.Keys.OwnSaved = Save; Save(); Go(Page.Controls, true); }, null),
            new("Remove player", null, () => { if (!Sure("remove " + p.Id, "This deletes their records too. Press again to remove")) return; Rec.Remove(p); Save(); back.Clear(); back.Push(Page.Main); Go(Page.Players); }, null),
            new("Done", null, Back, null),
        ];
    }

    static readonly string[] ColourNames = ["Red", "Blue", "Green", "Yellow", "Purple", "Orange", "Pink", "Teal", "Lime", "Brown", "White", "Indigo"];

    void DrawCard(Profile p)
    {
        var r = new Rect2(810, 150, 740, 690); var col = Overlay.Colours[p.Colour % 12]; Plate(r, Card, 4, col);
        string? best = p.People.BestMove ?? p.WithCpu.BestMove;
        if (Pics.Face(p.People.MostPlayed ?? p.WithCpu.MostPlayed ?? p.Favourite, 0) is { } face) DrawTextureRect(face, new(r.Position + new Vector2(16, 12), new(120, 120)), false);
        Text(Bold, r.Position + new Vector2(150, 64), p.Name, 42, col);
        Text(Body, r.Position + new Vector2(150, 100), p.Cups == 0 ? "No cups yet" : p.Cups == 1 ? "1 tournament cup" : $"{p.Cups} tournament cups", 22, p.Cups > 0 ? Gold : Colors.White);
        Text(Bold, r.Position + new Vector2(300, 162), "With people", 20, Gold, HorizontalAlignment.Center, 210); Text(Bold, r.Position + new Vector2(515, 162), "With CPUs", 20, Gold, HorizontalAlignment.Center, 210);
        (string, Func<PlayerStats, string>)[] rows =
        [
            ("Matches", s => $"{s.Matches}"), ("Wins", s => s.Matches == 0 ? "0" : $"{s.Wins}  ({100f * s.Wins / s.Matches:0}%)"), ("KOs", s => $"{s.Kos}"), ("Falls", s => $"{s.Falls}"), ("Damage dealt", s => $"{s.Damage:0}%"),
            ("Most played", s => s.MostPlayed is { } f ? Game.Data.Fighters[f].Name : "none yet"), ("Best move", s => BestName(s)),
        ];
        for (int i = 0; i < rows.Length; i++)
        {
            float y = r.Position.Y + 196 + i * 33; if (i % 2 == 0) DrawRect(new(r.Position.X + 12, y - 23, r.Size.X - 24, 33), new(1, 1, 1, 0.05f));
            Text(Body, new(r.Position.X + 26, y), rows[i].Item1, 20, Colors.White);
            for (int k = 0; k < 2; k++) { string v = rows[i].Item2(k == 0 ? p.People : p.WithCpu); Text(Bold, new(r.Position.X + 300 + k * 215, y), v, v.Length > 17 ? 14 : 19, Colors.White, HorizontalAlignment.Center, 210, 5); }
        }
        Text(Bold, r.Position + new Vector2(26, 456), "Against each player", 22, Gold);
        var met = Rec.Players.Where(o => o != p).Select(o => (o, b: Rec.Between(p.Id, o.Id))).Where(x => x.b.matches > 0).OrderByDescending(x => x.b.matches).Take(6).ToList();
        if (met.Count == 0) Text(Body, r.Position + new Vector2(26, 492), "Nobody yet. Matches between saved players show up here.", 19, Faint);
        for (int i = 0; i < met.Count; i++)
        {
            var (o, b) = met[i]; float y = r.Position.Y + 490 + i * 32;
            Text(Bold, new(r.Position.X + 26, y), o.Name, 20, Overlay.Colours[o.Colour % 12]); Text(Bold, new(r.Position.X + 250, y), $"{b.a} to {b.b}", 20, Colors.White, HorizontalAlignment.Center, 110);
            Text(Body, new(r.Position.X + 380, y), b.a == b.b ? "All square" : b.a > b.b ? $"{p.Name} leads" : $"{o.Name} keeps winning", 18, Colors.White);
            if (b.matches >= Records.RivalryAt) Text(Bold, new(r.Position.X + 610, y), "RIVALRY", 18, new("ff8a5a"));
        }
    }

    string BestName(PlayerStats s) { if (s.BestMove is not { } b) return "none yet"; var x = b.Split('/'); return Game.Data.Fighters.TryGetValue(x[0], out var f) ? MoveName(f, x[1]) : "none yet"; }

    // ---------------------------------------------------------------- typing a name, on a keyboard or with a controller

    string nameText = "", nameAsk = "", nameBad = ""; Profile? nameOwner; Action<string> nameDone = _ => { }; Func<string, string?>? nameRule; int letterRow, letterCol;
    static readonly string[] Letters = ["ABCDEFGHIJ", "KLMNOPQRST", "UVWXYZ0123", "456789-'.&"];

    void AskName(string ask, string start, Profile? owner, Action<string> done, Func<string, string?>? rule = null) { nameAsk = ask; nameText = start; nameOwner = owner; nameDone = done; nameRule = rule; nameBad = ""; letterRow = letterCol = 0; Go(Page.Name, true); }

    void Type(string s) { nameBad = ""; if (nameText.Length < Records.NameLength && !(s == " " && (nameText == "" || nameText.EndsWith(' ')))) nameText += nameText == "" || nameText.EndsWith(' ') ? s.ToUpper() : s; }
    void Rub() { nameBad = ""; if (nameText.Length > 0) nameText = nameText[..^1]; }

    void NameIn()
    {
        nameBad = (nameRule != null ? nameRule(nameText) : Rec.NameProblem(nameText, nameOwner)) ?? ""; if (nameBad != "") return;
        Ok(); back.TryPop(out _); nameDone(nameText.Trim());
    }

    void PressName(NavEvent e)
    {
        switch (e.Kind)
        {
            case Nav.Left: letterCol = letterRow == 4 ? (letterCol + 2) % 3 : (letterCol + 9) % 10; break;
            case Nav.Right: letterCol = letterRow == 4 ? (letterCol + 1) % 3 : (letterCol + 1) % 10; break;
            case Nav.Up: Row(-1); break;
            case Nav.Down: Row(1); break;
            case Nav.Ok: Letter(letterRow, letterCol); break;
            case Nav.Start: NameIn(); break;
            case Nav.Level: case Nav.Remove: Rub(); break;
            case Nav.Back: Back(); break;
        }
        void Row(int d) { bool was = letterRow == 4; letterRow = (letterRow + d + 5) % 5; if (letterRow == 4 && !was) letterCol = letterCol < 4 ? 0 : letterCol < 7 ? 1 : 2; else if (was && letterRow != 4) letterCol = letterCol * 4 + 1; }
    }

    void Letter(int r, int c) { if (r < 4) { string s = Letters[r][c].ToString(); Type(nameText == "" || nameText.EndsWith(' ') ? s : s.ToLower()); Game.Sfx.Play("tick", -6, 0); } else if (c == 0) Type(" "); else if (c == 1) Rub(); else NameIn(); }

    /// A real keyboard simply types.
    bool TypeName(InputEvent e)
    {
        if (Page != Page.Name || e is not InputEventKey k) return false;
        if (!k.Pressed) return true;
        var key = k.Keycode != Key.None ? k.Keycode : k.PhysicalKeycode;
        if (key is Key.Enter or Key.KpEnter) { if (!k.Echo) NameIn(); }
        else if (key == Key.Escape) Back();
        else if (key == Key.Backspace) Rub();
        else if (k.Unicode >= 32 && k.Unicode < 0x250 && k.Unicode != 127) Type(((char)k.Unicode).ToString());
        return true;
    }

    void DrawName()
    {
        Heading(nameAsk);
        Plate(new(400, 170, 800, 100), Card, 4); Text(Bold, new(400, 240), nameText + (clock % 50 < 28 ? "_" : " "), 56, Colors.White, HorizontalAlignment.Center, 800);
        Text(Body, new(0, 310), nameBad, 26, new("ff9a7a"), HorizontalAlignment.Center, 1600);
        for (int r = 0; r < 4; r++) for (int c = 0; c < 10; c++) { int rr = r, cc = c; Key_(new(400 + c * 81, 350 + r * 82, 71, 72), Letters[r][c].ToString(), r == letterRow && c == letterCol, () => Letter(rr, cc)); }
        string[] last = ["Space", "Delete", "Done"]; for (int c = 0; c < 3; c++) { int cc = c; Key_(new(400 + c * 270, 690, 260, 72), last[c], letterRow == 4 && letterCol == c, () => Letter(4, cc)); }
        Foot($"Type on the keyboard and press Enter, or pick letters with a controller. Up to {Records.NameLength} letters. Esc or B goes back.");
        void Key_(Rect2 r, string s, bool on, Action act) { Plate(r, on || Over(r) ? new("e0602f") : Card, on ? 3 : 0, null, 8); Text(Bold, new(r.Position.X, r.Position.Y + 48), s, 32, Colors.White, HorizontalAlignment.Center, r.Size.X); hot.Add((r, act)); }
    }

    // ---------------------------------------------------------------- tournament: signing up

    readonly List<Seat> sign = [];
    bool twoLives; int cupBest = 1, cupFinal = 3, spare, pickSaved, pickOut;      // spare: 0 for byes, or the level of the computer players

    List<Item> CupItems()
    {
        var l = new List<Item>();
        if (Cup is { Champion: < 0 } on) l.Add(new("Carry on", () => $"{on.Left} left to play", () => Go(Page.Bracket, true), null, "The bracket is saved after every match"));
        if (Cup is { Champion: >= 0 } done) l.Add(new("Last winner", () => done.Seats[done.Champion].Name, () => Go(Page.Trophy, true), null));
        l.Add(new("Add a name", null, () => AskName("Who's playing?", "", null, n => { AddSeat(n); Go(Page.Cup); index = items.FindIndex(i => i.Label == "Add a name"); },
            n => n.Trim() == "" ? "Type a name first" : sign.Any(s => s.Name.Equals(n.Trim(), StringComparison.OrdinalIgnoreCase)) ? "That name is already in" : sign.Count >= Tournament.Most ? "Sixteen names is the most" : null), null, "A saved player's name keeps their records. Anybody else plays as a guest."));
        if (Rec.Players.Count > 0)
        {
            List<Profile> Free() => Rec.Players.Where(p => sign.All(s => s.Profile != p.Id)).ToList();
            l.Add(new("Saved player", () => Free() is { Count: > 0 } f ? f[pickSaved % f.Count].Name : "everyone's in", () => { var f = Free(); if (f.Count > 0 && sign.Count < Tournament.Most) AddSeat(f[pickSaved % f.Count].Name); }, d => { int n = Free().Count; if (n > 0) pickSaved = (pickSaved % n + d + n) % n; }, "Left and right choose, attack adds them"));
        }
        l.Add(new("Take out", () => sign.Count == 0 ? "nobody yet" : sign[pickOut % sign.Count].Name, () => { if (sign.Count > 0) sign.RemoveAt(pickOut % sign.Count); }, d => { if (sign.Count > 0) pickOut = (pickOut % sign.Count + d + sign.Count) % sign.Count; }, "Left and right choose, attack takes them out"));
        l.Add(new("Knockout", () => twoLives ? "Double: out after two losses" : "Single: lose and you're out", null, _ => twoLives = !twoLives));
        l.Add(new("Each meeting", () => $"Best of {cupBest}", null, d => cupBest = Wrap(cupBest, d * 2, 1, 5)));
        l.Add(new("The final", () => $"Best of {cupFinal}", null, d => cupFinal = Wrap(cupFinal, d * 2, 1, 5)));
        l.Add(new("Spare places", () => spare == 0 ? "Byes" : $"CPU players, level {spare}", null, d => spare = Wrap(spare, d, 0, 9), "Brackets have 4, 8 or 16 places. A bye goes straight through to the next round."));
        l.Add(new("Match rules", null, () => Go(Page.Rules, true), null, "Lives, time, items and hazards. Tournament matches are always one against one."));
        l.Add(new("Make the draw", null, Draw, null));
        return l;
    }

    void AddSeat(string name) { var p = Rec.Named(name); sign.Add(new() { Name = p?.Name ?? name, Profile = p?.Id, Fighter = p?.Favourite ?? "" }); }

    new void Draw()
    {
        if (sign.Count < Tournament.Fewest) { Note($"Add at least {Tournament.Fewest} names first"); return; }
        if (Cup is { Champion: < 0 } && !Sure("draw", "This replaces the tournament you haven't finished. Press again")) return;
        Cup = Tournament.Create(sign.Select(s => new Seat { Name = s.Name, Profile = s.Profile, Fighter = s.Fighter }), twoLives, cupBest, cupFinal, spare > 0, spare, new Random());
        sign.Clear(); Game.SaveCup(); back.Clear(); Go(Page.Bracket); Game.Sfx.Play("cheer", -4, 0);
    }

    void DrawSignUp()
    {
        Plate(new(810, 150, 740, 690), Card, 3); int size = sign.Count <= 4 ? 4 : sign.Count <= 8 ? 8 : 16;
        Text(Bold, new(840, 200), $"{sign.Count} signed up", 30, Gold); Text(Body, new(1170, 198), sign.Count < 3 ? "3 to 16 names" : size == sign.Count ? "A full bracket" : $"{size - sign.Count} spare {(size - sign.Count == 1 ? "place" : "places")}", 20, Colors.White, HorizontalAlignment.Right, 350);
        for (int i = 0; i < sign.Count; i++)
        {
            int k = i; var r = new Rect2(840 + i / 8 * 345, 226 + i % 8 * 74, 335, 64); var p = Rec.Find(sign[i].Profile); bool on = index < items.Count && items[index].Label == "Take out" && pickOut % sign.Count == i;
            Plate(r, on || Over(r) ? new("a83232") : new("2c2442"), 2, p != null ? Overlay.Colours[p.Colour % 12] : new("6b6675"));
            Text(Bold, r.Position + new Vector2(18, 41), sign[i].Name, 24, Colors.White); if (p == null) Text(Body, r.Position + new Vector2(230, 40), "guest", 17, Faint, HorizontalAlignment.Right, 90);
            hot.Add((r, () => sign.RemoveAt(k)));
        }
    }

    // ---------------------------------------------------------------- tournament: the bracket

    void DrawBracket()
    {
        if (Cup is not { } t) return;
        var next = t.Next; Heading(t.Double ? "Double knockout" : "The bracket", next == null ? "" : $"Next: {t.NameOf(next.A)} against {t.NameOf(next.B)}  ·  {t.Title(next)}, best of {next.BestOf}");
        var win = t.Bouts.Where(b => b.Part == "winners" || b.Part == "final" && !t.Double).GroupBy(b => b.Round).OrderBy(g => g.Key).Select(g => g.ToList()).ToList();
        var low = t.Bouts.Where(b => b.Part == "losers").GroupBy(b => b.Round).OrderBy(g => g.Key).Select(g => g.ToList()).ToList();
        int cols = Math.Max(win.Count, low.Count) + (t.Double ? 1 : 0); float colW = MathF.Min(330, 1500f / cols), x0 = (1600 - cols * colW) / 2, boxW = colW - 34;
        float topH = t.Double ? 380 : 630, y0 = 172; var at = new Dictionary<Bout, Rect2>();
        void Column(List<Bout> l, int c, float y, float h) { float step = h / l.Count, bh = MathF.Min(62, step - 6); for (int i = 0; i < l.Count; i++) at[l[i]] = new(x0 + c * colW + 17, y + step * (i + 0.5f) - bh / 2, boxW, bh); }
        for (int c = 0; c < win.Count; c++) Column(win[c], t.Double && c > 0 ? c * 2 - 1 : c, y0, topH);
        for (int c = 0; c < low.Count; c++) Column(low[c], c, y0 + topH + 26, 236);
        if (t.Double) { var f = t.Bouts.First(b => b.Part == "final"); at[f] = new(x0 + (cols - 1) * colW + 17, 460, boxW, 62); var d = t.Bouts.First(b => b.Part == "decider"); if (d.A >= 0) at[d] = new(x0 + (cols - 1) * colW + 17, 560, boxW, 62); Text(Bold, new(60, y0 + topH + 18), "Second chance", 18, Gold); }
        foreach (var (b, r) in at)
        {
            if (b.WinTo < 0 || !at.TryGetValue(t.Bouts[b.WinTo], out var to)) continue;
            var a = new Vector2(r.End.X, r.GetCenter().Y); var z = new Vector2(to.Position.X, to.GetCenter().Y); float mx = z.X - 14; var c = b.Done ? Gold with { A = 0.7f } : new Color(1, 1, 1, 0.28f);
            DrawLine(a, new(mx, a.Y), c, 3); DrawLine(new(mx, a.Y), new(mx, z.Y), c, 3); DrawLine(new(mx, z.Y), z, c, 3);
        }
        foreach (var (b, r) in at)
        {
            bool now = b == next, quiet = b.A == Bout.Bye || b.B == Bout.Bye; Plate(r, now ? new("e0602f") : Card with { A = quiet ? 0.45f : 0.94f }, now ? 4 : 0, null, 8);
            for (int s = 0; s < 2; s++)
            {
                int who = s == 0 ? b.A : b.B; float h = r.Size.Y / 2, y = r.Position.Y + h * s + h * 0.5f + 6; string n = who == Bout.Bye ? "bye" : who < 0 ? "..." : t.NameOf(who); int size = r.Size.Y < 45 ? 14 : 18;
                var c = who < 0 ? new Color(1, 1, 1, 0.4f) : b.Done && b.Winner == who ? Gold : b.Done ? new Color(1, 1, 1, 0.45f) : Colors.White;
                Text(Bold, new(r.Position.X + 12, y), n, n.Length * size * 0.62f > r.Size.X - 45 ? size - 4 : size, c, HorizontalAlignment.Left, r.Size.X - 40, 4); if (b.WinsA + b.WinsB > 0) Text(Bold, new(r.End.X - 34, y), $"{(s == 0 ? b.WinsA : b.WinsB)}", size, c, HorizontalAlignment.Right, 24, 4);
            }
            DrawLine(new(r.Position.X + 8, r.GetCenter().Y), new(r.End.X - 8, r.GetCenter().Y), new(1, 1, 1, 0.14f), 1);
        }
        if (next != null) Button(new(600, 826, 400, 42), Both(next) ? "See how it goes" : next.WinsA + next.WinsB > 0 ? "Play the next match" : "Play this one", PlayNext, new("e0602f"), 22);
        Foot("Saved after every match, so you can stop and carry on another day. Esc or B leaves.");
        bool Both(Bout b) => t.Seats[b.A].Cpu > 0 && t.Seats[b.B].Cpu > 0;
    }

    Bout? bout; readonly int[] reserved = [-1, -1, -1, -1];
    public bool InTournament => bout != null;

    void PlayNext()
    {
        if (Cup is not { } t) return;
        if (t.Next is not { } b) { if (t.Champion >= 0) Go(Page.Trophy); return; }
        int[] seats = [b.A, b.B];
        if (seats.All(s => t.Seats[s].Cpu > 0))
        {
            // Two computer players settle it themselves
            while (!b.Done)
            {
                var m = new Match(Game.Data, Game.Rules(), Main.StageIds[Random.Shared.Next(Main.Arenas)], "balanced", seats.Select(s => new Entrant { Fighter = t.Seats[s].Fighter = Main.Roster[Random.Shared.Next(12)], Name = t.NameOf(s), Cpu = t.Seats[s].Cpu }).ToArray(), Random.Shared.Next()); m.Rules.Teams = false;
                while (m.Phase != Phase.Over) m.Step([]);
                t.Report(b, m.Tallies[0].Place == 1 ? 0 : 1);
            }
            Game.SaveCup(); Note($"{t.NameOf(b.Winner)} beat {t.NameOf(b.Winner == b.A ? b.B : b.A)}"); if (t.Champion >= 0) Go(Page.Trophy); return;
        }
        bout = b;
        for (int i = 0; i < 4; i++) { Clear(Game.Slots[i]); reserved[i] = i < 2 ? seats[i] : -1; if (i < 2 && t.Seats[seats[i]] is { Cpu: > 0 } c) { var s = Game.Slots[i]; s.On = s.Ready = true; s.Cpu = c.Cpu; s.Name = c.Name; s.Fighter = Main.Roster[Random.Shared.Next(12)]; } }
        Go(Page.Select);
    }

    /// In a tournament the two places belong to the two people playing.
    int JoinBout(int device)
    {
        for (int i = 0; i < 2; i++)
        {
            var s = Game.Slots[i]; if (s.On || Cup!.Seats[reserved[i]] is not { Cpu: 0 } seat) continue;
            s.On = true; s.Ready = false; s.Cpu = 0; s.Device = device; s.Name = seat.Name; s.Who = seat.Profile; if (Main.Roster.Contains(seat.Fighter)) s.Fighter = seat.Fighter;
            marks.Remove(device); MarkOf(i); Game.Sfx.Play("back", -8, 0); return i;
        }
        Note("Both places in this one are taken"); return -1;
    }

    void EndBout() { bout = null; foreach (var s in Game.Slots) { Clear(s); s.Fighter = "perfect_tom"; } }

    bool LeaveTournamentMatch()
    {
        if (bout == null) return false;
        EndBout(); Game.ToMenu(); Go(Page.Bracket); return true;
    }

    void AfterResults()
    {
        if (bout is not { } b) { Game.ToMenu(); Go(Page.Select); return; }
        if (!b.Done) { Game.ToMenu(); Go(Page.Select); return; }        // the next match of the same meeting, same people
        EndBout(); Game.ToMenu(); Go(Cup!.Champion >= 0 ? Page.Trophy : Page.Bracket);
    }

    // ---------------------------------------------------------------- after a match

    string history = "";

    void Record(Match m)
    {
        var ids = Game.Playing.Select(s => s.Cpu == 0 ? s.Who : null).ToArray(); history = "";
        if (ids.Any(i => Rec.Find(i) != null)) { Rec.Add(m, ids); Game.SaveRecords(); }
        var known = Enumerable.Range(0, ids.Length).Where(i => Rec.Find(ids[i]) != null).ToList();
        if (known.Count == 2 && m.Entrants.All(e => e.Cpu == 0))
        {
            var (a, z) = (Rec.Find(ids[known[0]])!, Rec.Find(ids[known[1]])!); var (n, x, y) = Rec.Between(a.Id, z.Id);
            history = x == y ? $"{a.Name} and {z.Name} are level at {x} each" : x > y ? $"{a.Name} leads {z.Name} {x} to {y}" : $"{z.Name} leads {a.Name} {y} to {x}"; if (n == Records.RivalryAt) history += ".  A rivalry is born!";
        }
        if (bout is not { } b || Cup is not { } t) return;
        t.Seats[b.A].Fighter = m.Entrants[0].Fighter; t.Seats[b.B].Fighter = m.Entrants[1].Fighter;
        t.Report(b, m.Tallies[0].Place == 1 ? 0 : 1);
        if (!b.Done) history = $"{t.NameOf(b.A)} {b.WinsA}, {t.NameOf(b.B)} {b.WinsB}.  First to {Tournament.Needed(b)}";
        if (t.Champion >= 0 && !t.CupGiven) { t.CupGiven = true; if (Rec.Find(t.Seats[t.Champion].Profile) is { } p) { p.Cups++; Game.SaveRecords(); } }
        Game.SaveCup();
    }

    void Launch(string stage) => Game.StartMatch(stage);

    // ---------------------------------------------------------------- who is playing, at Champion Selection

    void NextName(Slot s)
    {
        if (InTournament) { Note("Names come from the bracket"); return; }
        if (Rec.Players.Count == 0) { Note("No saved players yet. Add one under Players on the main menu"); return; }
        var free = Rec.Players.Where(p => p.Id == s.Who || Game.Slots.All(o => o == s || !o.On || o.Who != p.Id)).ToList();
        int i = free.FindIndex(p => p.Id == s.Who) + 1;
        if (i >= free.Count) { s.Who = null; s.Name = ""; return; }
        s.Who = free[i].Id; s.Name = free[i].Name;
        int slot = Array.IndexOf(Game.Slots, s); if (!s.Ready) { s.Fighter = free[i].Favourite; if (!s.Open) MarkOf(slot).Cell = CellOf(s.Fighter); else if (HostOn(slot) is { } h) h.Cell = CellOf(s.Fighter); }
    }

    void DrawName(int i, Rect2 r)
    {
        var s = Game.Slots[i]; var p = Rec.Find(s.Who); var b = new Rect2(r.Position + new Vector2(14, 82), new(128, 40)); string n = s.Name != "" ? s.Name : "Guest";
        Plate(b, Over(b) ? new("e0602f") : new("3b3352"), p != null ? 2 : 0, p != null ? Overlay.Colours[p.Colour % 12] : null, 8);
        Text(Bold, b.Position + new Vector2(0, 27), n, n.Length > 9 ? 13 : 18, Colors.White, HorizontalAlignment.Center, 128, 5); hot.Add((b, () => NextName(s)));
        if (!InTournament && !s.Open) Text(Body, r.Position + new Vector2(18, 140), "Grab: change", 13, Faint, HorizontalAlignment.Left, -1, 4);
    }

    // ---------------------------------------------------------------- the trophy

    Stand? trophy; readonly List<(Vector2 p, Vector2 v, Color c, float s)> paper = [];

    void OpenTrophy()
    {
        trophy?.QueueFree(); trophy = null; if (Cup is not { Champion: >= 0 } t) return;
        var seat = t.Seats[t.Champion]; string f = Main.Roster.Contains(seat.Fighter) ? seat.Fighter : "perfect_tom";
        AddChild(trophy = new Stand(new(1000, 1000))); trophy.Put(Game, f, 0); trophy.LiftCup(Game, seat.Name); trophy.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
        paper.Clear(); var r = new Random(); for (int i = 0; i < 150; i++) paper.Add((new((float)r.NextDouble() * 1700 - 50, (float)r.NextDouble() * -900), new((float)r.NextDouble() * 2 - 1, 2 + (float)r.NextDouble() * 3), Overlay.Colours[r.Next(8)], 6 + (float)r.NextDouble() * 9));
        Game.Sfx.Play("cheer", 0, 0); Game.Sfx.Play("dazzle", -2, 0);
    }

    void DrawTrophy()
    {
        if (Cup is not { Champion: >= 0 } t || trophy == null) return;
        var seat = t.Seats[t.Champion];
        for (int i = 0; i < 12; i++) { float a = i * MathF.Tau / 12 + clock * 0.004f, b = a + 0.26f; var c = new Vector2(800, 430); DrawColoredPolygon([c, c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 1300, c + new Vector2(MathF.Cos(b), MathF.Sin(b)) * 1300], new(1, 0.85f, 0.4f, 0.10f)); }
        DrawTextureRect(trophy.GetTexture(), new(410, 95, 780, 780), false);
        Text(Bold, new(0, 86), $"{seat.Name} wins the cup!", 64, Gold, HorizontalAlignment.Center, 1600, 18);
        var last = t.Bouts.Where(b => b.Played && b.Winner == t.Champion).MaxBy(b => b.Order); string how = last == null ? "" : $"Beat {t.NameOf(last.A == t.Champion ? last.B : last.A)} {Math.Max(last.WinsA, last.WinsB)} to {Math.Min(last.WinsA, last.WinsB)} in the final";
        Text(Body, new(0, 122), $"{how}{(Main.Roster.Contains(seat.Fighter) ? $" as {Game.Data.Fighters[seat.Fighter].Name}" : "")}", 24, Colors.White, HorizontalAlignment.Center, 1600);
        for (int i = 0; i < paper.Count; i++)
        {
            var (p, v, c, s) = paper[i]; p += v + new Vector2(MathF.Sin(clock * 0.05f + i) * 0.8f, 0); if (p.Y > 920) p.Y = -20; paper[i] = (p, v, c, s);
            DrawSetTransform(Shift + p * Fit, clock * 0.05f + i, new Vector2(1, MathF.Abs(MathF.Sin(clock * 0.09f + i))) * Fit); DrawRect(new(-s / 2, -s / 2, s, s * 0.6f), c);
        }
        DrawSetTransform(Shift, 0, Vector2.One * Fit); Foot("Attack, A or Enter to carry on");
        hot.Add((new(0, 0, 1600, 900), () => { if (clock - opened > 60) Game.ToMenu(); }));
    }

    /// Kept moving while its screen is open.
    void TickExtra() => trophy?.Draw(1 / 60f);
}
