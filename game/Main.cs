using System.Text.Json;
using Godot;
using StanleyCup.Core;

namespace StanleyCup;

public enum Mode { Menu, Fight, Practice }

/// One of the four places on the Champion Selection screen.
public sealed class Slot
{
    public bool On, Ready;
    public bool Loose;           // in training or the tutorial without having said which controls, so the first thing pressed decides
    public bool Open => On && Cpu == 0 && Device < 0;      // a person's place that is waiting for whoever presses attack
    public int Device = -1;      // which controls a person is using, or -1
    public int Cpu;              // 0 for a person, 1 to 9 for a computer player
    public string Fighter = "perfect_tom";
    public int Team;
    public string Name = "";     // shown in the match, or empty for "Player 1" and so on
    public string? Who;          // the saved player using this place
    public bool Alt;             // wearing the fighter's other look, for those who have one
}

public sealed class Settings
{
    public string Feel { get; set; } = "Balanced";
    public bool SmoothMotion { get; set; }
    public bool FightTheme { get; set; } = true;      // the sung theme in every fight, or each stage's own tune
    public bool FullLighting { get; set; } = true;
    public bool PadEmotes { get; set; } = true;      // the direction pad does emotes in a fight; off, it moves like the left stick
    public bool StickTilts { get; set; }             // the right stick does tilts instead of smashes
    public float Volume { get; set; } = 0.8f;
    public float Music { get; set; } = 0.6f;
    public bool Timed { get; set; }
    public bool Teams { get; set; }
    public bool TeamDamage { get; set; }
    public bool Items { get; set; }
    public bool Hazards { get; set; }
    public int Lives { get; set; } = 3;
    public int Minutes { get; set; } = 8;
}

/// Runs the game: menus on top of a background fight, matches, and the practice yard.
public sealed partial class Main : Node3D
{
    public static readonly string[] Roster = ["cal", "mr_pog", "bonk", "glug", "gog", "perfect_tom", "arun", "foxy", "luc", "freddy", "james", "ajay", "zogggy", "marcus", "ethan", "hannah", "dan", "amelia", "kieran", "alex"];
    public static readonly string[] StageIds = ["snowy_mountain", "village_fete", "night_dockyard", "sky_ruins", "practice_yard"];
    /// How many of them are for matches; the practice yard comes after.
    public const int Arenas = 4;

    public World World = null!;
    public Match? Match;
    public GameData Data = null!;
    public Controls Keys = null!;
    public Practice Practice = new();
    public Camera3D Cam = null!;
    public Sfx Sfx = null!;
    public Music Music = null!;
    public FeelDef Feel = null!;
    public Settings Prefs = new();
    public Records Records = new();
    public Tournament? Cup;
    public Mode Mode;
    public readonly Slot[] Slots = [new(), new() { Team = 1 }, new(), new() { Team = 1 }];
    public Slot[] Playing = [];          // the slots in the current match, in fighter order
    public string StageId = "practice_yard";
    public bool ShowBoxes, Paused;
    public int SlowBy = 1;
    public string DataDir = "", SaveDir = "";
    public Dictionary<string, Bio> Bios = [];
    public Dictionary<string, Dictionary<string, Look>> Looks = [];
    public event Action? FeelChanged;

    StageView? stage;
    /// Shows the versus screen before a match. The self-tests go straight to the countdown unless they ask for it.
    public bool Intro; public Versus Versus = null!;
    Fx fx = null!; public Fx Fx => fx;
    public Finisher Finisher = null!;
    public Ui Ui = null!;
    public Overlay Overlay = null!;
    public Screens Screens = null!;
    readonly Dictionary<string, PoseBook> books = [];
    public readonly List<FighterView> Views = [];
    readonly InputFrame[] inputs = new InputFrame[4];
    int slowCount;
    bool stepOnce;
    float shake, tilt, time;
    int koFrames, endHold;
    Vector3 koAt, camPos = new(0, 2.6f, 20), lastCam = new(0, 2.6f, 20);
    SelfTest? test;
    readonly Random rng = new();
    public (Vector3 from, Vector3 to)? CloseUp;   // used by the self-test for portraits
    public bool Testing => test != null;

    public override void _Ready()
    {
        bool editor = OS.HasFeature("editor");
        string home = editor ? ProjectSettings.GlobalizePath("res://") : Path.GetDirectoryName(OS.GetExecutablePath())!;
        DataDir = Path.Combine(home, "data");
        var args = OS.GetCmdlineUserArgs();
        int t = Array.IndexOf(args, "--selftest");
        // The self-test never touches real saves
        SaveDir = t >= 0 ? Path.Combine(t + 1 < args.Length ? args[t + 1] : home, "saves_" + (t + 2 < args.Length ? args[t + 2] == "reopen" ? "night" : args[t + 2].Split(':')[0] : "all")) : Path.Combine(home, "saves");
        Engine.MaxFps = 60;
        if (t >= 0)
        {
            // Nobody using the PC should see or feel a self-test: it starts minimised, never takes the keyboard, and is opened only once it is far off every screen (a minimised window is not drawn, so it cannot stay so)
            GetWindow().SetFlag(Window.Flags.NoFocus, true); var size = DisplayServer.WindowGetSize(); for (int i = 0; i + 1 < OS.GetCmdlineArgs().Length; i++) if (OS.GetCmdlineArgs()[i] == "--resolution" && OS.GetCmdlineArgs()[i + 1].Split('x') is [var w, var h]) size = new(w.ToInt(), h.ToInt());
            Hide(size); if (DisplayServer.GetName() != "headless") { DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed); Hide(size); }
            static void Hide(Vector2I size) { DisplayServer.WindowSetSize(size); DisplayServer.WindowSetPosition(new(-12000, 200)); }
        }
        Input.UseAccumulatedInput = false;

        Cam = new Camera3D { Fov = 36, Position = new(0, 2.6f, 20), Current = true }; AddChild(Cam);
        AddChild(Sfx = new Sfx()); AddChild(Music = new Music());
        try { ReadData(); Sfx.LoadVoices(Path.Combine(DataDir, "sounds.json")); Music.Load(Path.Combine(DataDir, "music.json")); Music.Folder = t >= 0 ? Path.Combine(SaveDir, "music") : Path.Combine(OS.GetSystemDir(OS.SystemDir.Music), "Stanley Cup"); Music.Look(); }
        catch (Exception e)
        {
            GD.PrintErr(e.Message);
            if (t < 0) OS.Alert("A data file could not be read:\n\n" + e.Message, "Stanley Cup");
            GetTree().Quit(1); SetProcess(false); SetPhysicsProcess(false); return;
        }
        LoadSaved();
        AddChild(fx = new Fx { Game = this }); AddChild(Finisher = new Finisher());
        var layer = new CanvasLayer(); AddChild(layer);
        // Slightly darker corners draw the eye to the fight
        var corners = new ColorRect { Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/vignette.gdshader") }, MouseFilter = Control.MouseFilterEnum.Ignore }; layer.AddChild(corners); corners.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(Overlay = new Overlay { Game = this });
        layer.AddChild(Versus = new Versus { Game = this });
        layer.AddChild(Screens = new Screens { Game = this });
        layer.AddChild(Ui = new Ui { Game = this });
        Input.JoyConnectionChanged += PadChanged;
        if (t >= 0) AddChild(test = new SelfTest { Game = this, OutDir = t + 1 < args.Length ? args[t + 1] : SaveDir, Part = t + 2 < args.Length ? args[t + 2] : "all" });
        Intro = test == null; ToMenu();
        if (test?.Part != "faces") Models.WarmUp(Slots.Select(s => s.Fighter).Concat(Roster));
        if (saveNote != "") Ui.Toast(saveNote, 600);
    }

    public override void _ExitTree() => Models.StopWarming();

    void ReadData()
    {
        Data = GameData.Load(DataDir); Sfx.Know(Data); Lettering.Read(DataDir);
        Keys = new Controls(Path.Combine(DataDir, "controls.json"), Path.Combine(SaveDir, "controls.json"));
        Bios = GameData.Read<Dictionary<string, Bio>>(Path.Combine(DataDir, "bios.json"));
        Looks = GameData.Read<Dictionary<string, Dictionary<string, Look>>>(Path.Combine(DataDir, "looks.json"));
        books.Clear(); dances = StanleyCup.Dance.ReadSets(DataDir, StanleyCup.Dance.Read(DataDir));
        foreach (var id in Roster) books[id] = new PoseBook(Path.Combine(DataDir, "poses"), id);
    }

    public PoseBook Book(string fighter) => books[fighter];
    Dictionary<string, Dance.Set> dances = [];
    public Dance Dance(string fighter) => dances[fighter].Win;
    public Dance[] Emotes(string fighter) => dances[fighter].Emotes;

    // ---------------------------------------------------------------- settings and presets

    string SettingsPath => Path.Combine(SaveDir, "settings.json");
    string CustomDir => Path.Combine(SaveDir, "feel");

    void LoadSaved()
    {
        Feel = Data.Feels["balanced"].Clone();
        try
        {
            if (Directory.Exists(CustomDir))
                foreach (var f in Directory.GetFiles(CustomDir, "*.json")) Data.Feels["custom/" + Path.GetFileNameWithoutExtension(f)] = GameData.Read<FeelDef>(f);
            if (File.Exists(SettingsPath)) Prefs = GameData.ReadSaved<Settings>(SettingsPath);
            Feel = (Data.Feels.Values.FirstOrDefault(f => f.Name == Prefs.Feel) ?? Feel).Clone();
        }
        catch (Exception e) { GD.PrintErr("Saved settings ignored: " + e.Message); Prefs = new(); }
        Records = SafeFile.Load<Records>(PlayersPath, out saveNote);
        var cup = SafeFile.Load<Tournament>(CupPath, out var cupNote); Cup = cup.Seats.Count >= Tournament.Fewest ? cup : null; if (saveNote == "") saveNote = cupNote;
        ApplySettings();
    }

    string PlayersPath => Path.Combine(SaveDir, "players.json");
    string CupPath => Path.Combine(SaveDir, "tournament.json");
    string saveNote = "";
    public void SaveRecords() => Keep(() => SafeFile.Save(PlayersPath, Records));
    public void SaveCup() { if (Cup != null) Keep(() => SafeFile.Save(CupPath, Cup)); }
    void Keep(Action save) { try { save(); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { GD.PrintErr(e.Message); Ui.Toast("Could not save. " + e.Message, 420); } }

    public void ApplySettings() { Engine.MaxFps = Prefs.SmoothMotion ? 0 : 60; Sfx.Volume = Prefs.Volume; Music.Volume = Prefs.Music; }

    public void SaveSettings()
    {
        Prefs.Feel = Feel.Name; ApplySettings();
        Directory.CreateDirectory(SaveDir);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(Prefs, GameData.Json));
    }

    public MatchRules Rules() => new() { Timed = Prefs.Timed, Teams = Prefs.Teams && !Screens.InTournament, TeamDamage = Prefs.TeamDamage, Items = Prefs.Items, Hazards = Prefs.Hazards, Lives = Prefs.Lives, Minutes = Prefs.Minutes };

    public void PickFeel(string id) { Feel = Data.Feels[id].Clone(); World.Feel = Feel; FeelChanged?.Invoke(); SaveSettings(); }

    public string? SaveCustom(string name)
    {
        name = name.Trim();
        if (name == "") return "Type a name first";
        if (Data.Feels.Any(f => !f.Key.StartsWith("custom/") && f.Value.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) return "That name belongs to a built-in preset";
        string file = string.Concat(name.ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) ? c : '_'));
        Feel.Name = name;
        Directory.CreateDirectory(CustomDir);
        File.WriteAllText(Path.Combine(CustomDir, file + ".json"), JsonSerializer.Serialize(Feel, GameData.Json));
        Data.Feels["custom/" + file] = Feel.Clone();
        FeelChanged?.Invoke(); SaveSettings();
        return null;
    }

    public void ToggleTheme() { Prefs.FightTheme = !Prefs.FightTheme; SaveSettings(); }
    public void ToggleSmooth() { Prefs.SmoothMotion = !Prefs.SmoothMotion; SaveSettings(); }
    public void ToggleLighting() { Prefs.FullLighting = !Prefs.FullLighting; stage?.Quality(Prefs.FullLighting); SaveSettings(); }
    public static void ToggleFullScreen() => DisplayServer.WindowSetMode(DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen ? DisplayServer.WindowMode.Windowed : DisplayServer.WindowMode.Fullscreen);

    // ---------------------------------------------------------------- starting things

    /// Main menu, with four computer players fighting behind it.
    public void ToMenu()
    {
        Mode = Mode.Menu; Lesson = null; Paused = false; SlowBy = 1; ShowBoxes = false;
        Demo();
        Screens.Go(Page.Main);
        Ui.Refresh();
    }

    void Demo()
    {
        var pick = Roster.OrderBy(_ => rng.Next()).Take(4).Select((f, i) => new Slot { On = true, Cpu = 7, Fighter = f, Team = i }).ToArray();
        Begin(pick, new MatchRules(), StageIds[rng.Next(Arenas)], rng.Next());
        while (Match!.Phase == Phase.Countdown) Match.Step(default);
    }

    int seed;
    void Begin(Slot[] slots, MatchRules rules, string stageId, int seed)
    {
        this.seed = seed; ForgetTape();
        Playing = slots;
        Match = new Match(Data, rules, stageId, "balanced", slots.Select((s, i) => new Entrant { Fighter = s.Fighter, Name = NameOf(s, i), Team = s.Team, Cpu = s.Cpu }).ToArray(), seed);
        World = Match.World; World.Feel = Feel;
        ShowWorld(stageId, slots, rules.Teams);
    }

    public string NameOf(Slot s, int i) => s.Cpu > 0 ? $"CPU {s.Cpu}" : s.Name != "" ? s.Name : $"Player {Array.IndexOf(Slots, s) switch { -1 => i, var k => k } + 1}";

    /// Which colours somebody wears, so that two of the same fighter differ, and which look.
    public static int SkinOf(Slot[] slots, int i) => slots.Take(i).Count(s => s.Fighter == slots[i].Fighter) + (slots[i].Alt && Models.HasOther(slots[i].Fighter) ? Models.Other : 0);

    /// Everybody's colour: their saved one, unless somebody else has it already.
    public Color[] SideColours(Slot[] slots)
    {
        var c = (Color[])Overlay.Palette.Clone(); var taken = new HashSet<int>(); var mine = new int[4]; Array.Fill(mine, -1);
        for (int i = 0; i < slots.Length && i < 4; i++) if (slots[i].On && Records.Find(slots[i].Who) is { } p && taken.Add(p.Colour % 12)) mine[i] = p.Colour % 12;
        for (int i = 0; i < 4; i++) c[i] = Overlay.Colours[mine[i] >= 0 ? mine[i] : Enumerable.Range(0, 12).Select(k => (k + i) % 12).First(taken.Add)];
        return c;
    }

    /// Everyone's own controls, unless two people on the keyboard would share a key.
    const int SideSwitch = 4;      // presses in a row on the free side of the keyboard before somebody is moved to it

    /// In training and the tutorial there is nobody else, so somebody who keeps using the other side of the keyboard is moved to it. In a fight a place never changes hands.
    void FollowKeyboard()
    {
        if (Ui.Blocking || Mode != Mode.Practice || Screens.Page != Page.None || Lesson == null && Practice.Mode == DummyMode.Player2) return;
        for (int side = 0; side < 2; side++)
        {
            if (Keys.SideRun(side) < SideSwitch) continue;
            var s = Slots[0]; Keys.ForgetSides();
            if (s.Cpu > 0 || s.Device is not (0 or 1) || s.Device == side) return;
            s.Device = side; s.Loose = false;
            GiveControls(Playing);
            Screens.Tell($"{(s.Name != "" ? s.Name : $"Player {Array.IndexOf(Slots, s) + 1}")} is now on the {(side == 0 ? "left side of the keyboard (WASD)" : "right side of the keyboard (arrow keys)")}"); Sfx.Play("ready", -10, 0); return;
        }
    }

    public void GiveControls(IEnumerable<Slot> slots)
    {
        for (int d = 0; d < Controls.Devices; d++) Keys.SetOwn(d, null);
        var people = slots.Where(s => s.Cpu == 0 && s.Device >= 0).ToList();
        Keys.PadEmotes = Prefs.PadEmotes; for (int d = 0; d < Controls.Devices; d++) Keys.StickTilts[d] = Prefs.StickTilts;
        foreach (var s in people) Keys.StickTilts[s.Device] = Records.Find(s.Who)?.StickTilts ?? Prefs.StickTilts;
        foreach (var s in people) if (!Keys.SetOwn(s.Device, Records.Find(s.Who)?.Controls)) Ui.Toast($"{s.Name}'s own controls could not be read, so the shared ones are used", 300);
        if (people.Any(s => s.Device == 0) && people.Any(s => s.Device == 1) && Keys.KeysClash) { Keys.SetOwn(0, null); Keys.SetOwn(1, null); Ui.Toast("Two players' own keys clash, so the shared ones are used", 300); }
    }

    void ShowWorld(string stageId, Slot[] slots, bool teams)
    {
        if (stage == null || stage.Id != stageId || stage.Def != World.Stage || stage.Home != (Mode == Mode.Menu)) { stage?.QueueFree(); AddChild(stage = new StageView { Home = Mode == Mode.Menu }); stage.Build(stageId, World.Stage); stage.Quality(Prefs.FullLighting); }
        StageId = stageId;
        foreach (var v in Views) v.QueueFree();
        Views.Clear(); fx.Clear(); Finisher.Stop(); dancing = -1; if (loading == null) Versus.End(); koFrames = endHold = 0;
        for (int i = 0; i < 4; i++) Overlay.Side[i] = teams && i < slots.Length ? Overlay.Palette[slots[i].Team] : SideColours(slots)[i];
        for (int i = 0; i < slots.Length; i++)
        {
            int skin = SkinOf(slots, i);
            var v = new FighterView(); AddChild(v);
            v.Setup(World.Fighters[i], slots[i].Fighter, books[slots[i].Fighter], Dance(slots[i].Fighter), Looks.GetValueOrDefault(slots[i].Fighter) ?? [], skin, Overlay.Side[i]);
            Views.Add(v);
        }
        fx.Colours = Views.Select(v => v.R.Swoosh).ToList();
        Overlay.NewFight(slots.Select((s, i) => (s.Fighter, SkinOf(slots, i))).ToArray());
        for (int i = 0; i < 200; i++) MoveCamera();
        lastCam = camPos;
    }

    public void StartMatch(string stageId)
    {
        if (!Intro) { Load(stageId); return; }
        // The versus screen comes first and the match is made ready behind it, once it has stopped moving
        var who = Slots.Where(s => s.On).ToArray(); Paused = false; loading = stageId; loadIn = Versus.Settled; GiveControls(who);
        for (int i = 0; i < 4; i++) Overlay.Side[i] = Prefs.Teams && !Screens.InTournament && i < who.Length ? Overlay.Palette[who[i].Team] : SideColours(who)[i];
        Overlay.Rivals = Records.BiggestRivalry(who.Select(s => s.Cpu == 0 ? s.Who : null).ToArray());
        Screens.Go(Page.None); Keys.Clear(); Ui.Refresh(); Versus.Begin(who, Rules()); if (Overlay.Rivals != null) Sfx.Play("cheer", -4, 0);
    }

    string? loading; int loadIn;
    /// The versus screen is up and the match behind it isn't there yet.
    public bool Loading => loading != null;

    void Load(string stageId)
    {
        Mode = Mode.Fight; Paused = false;
        Begin(Slots.Where(s => s.On).ToArray(), Rules(), stageId, test != null ? 12345 : rng.Next());
        GiveControls(Playing);
        Overlay.Rivals = Records.BiggestRivalry(Playing.Select(s => s.Cpu == 0 ? s.Who : null).ToArray());
        if (Versus.Showing) Match!.Frame = -Versus.Steps + Versus.Settled;
        Screens.Go(Page.None); Keys.Clear(); Ui.Refresh();
    }

    public void Rematch() => StartMatch(StageId);

    /// The practice yard: slot 1 against a dummy that uses slot 2's fighter.
    public void StartPractice()
    {
        Mode = Mode.Practice; Lesson = null; Paused = false; Match = null;
        if (Slots[0].Device < 0) { Slots[0].Device = 0; Slots[0].Loose = true; }
        GiveControls([Slots[0]]); NewWorld(); Screens.Go(Page.None); Keys.Clear(); Ui.Refresh();
    }

    /// The tutorial, or null.
    public Lesson? Lesson { get; private set; }

    /// Player 1 alone with a training bot, going through every move their fighter has.
    public void StartLesson()
    {
        Mode = Mode.Practice; Paused = false; SlowBy = 1; ShowBoxes = false; Match = null;
        if (Slots[0].Device < 0) { Slots[0].Device = 0; Slots[0].Loose = true; }
        var body = Data.Fighters["bonk"]; var me = Data.Fighters[Slots[0].Fighter]; Lesson = new Lesson(me);
        // The bot is the wooden stump, at an ordinary weight
        var bot = new FighterDef { Name = "Training bot", Weight = 95, Height = body.Height, Width = body.Width, Moves = body.Moves, Projectiles = body.Projectiles };
        World = new World(Data.Rules, Feel, Data.Stages["practice_yard"], me, bot);
        Playing = [Slots[0], new Slot { On = true, Cpu = 1, Fighter = "bonk", Alt = true, Name = "Training bot" }]; Practice.Combo.Clear();
        World.Fighters[0].Place(new(-2, 0), 1); World.Fighters[1].Place(new(1, 0), -1);
        GiveControls([Slots[0]]); ShowWorld("practice_yard", Playing, false); Screens.Go(Page.None); Keys.Clear(); Ui.Refresh();
    }

    public string PracticeStage = "practice_yard";      // the self-test takes pictures of single moves on the real stages
    public void NewWorld()
    {
        if (Mode != Mode.Practice || Lesson != null) return;
        bool plats = World?.PlatformsOn ?? false;
        World = new World(Data.Rules, Feel, Data.Stages[PracticeStage], Data.Fighters[Slots[0].Fighter], Data.Fighters[Slots[1].Fighter]) { PlatformsOn = plats };
        Playing = [Slots[0], Slots[1]]; Practice.Combo.Clear();
        if (Practice.HoldDamage is float d) World.Fighters[1].Damage = d;
        ShowWorld(PracticeStage, Playing, false);
    }

    public void SetPlatforms(bool on)
    {
        World.PlatformsOn = on;
        if (!on) foreach (var f in World.Fighters) if (f.OnPlatform != null) f.Place(f.Pos + new System.Numerics.Vector2(0, 0.01f), f.Facing);
    }

    public void Reload()
    {
        var (d, k, l) = (Data, Keys, Looks);
        try
        {
            ReadData();
            foreach (var (id, f) in d.Feels) if (id.StartsWith("custom/")) Data.Feels[id] = f;
            var same = Data.Feels.Values.FirstOrDefault(f => f.Name == Feel.Name); if (same != null) Feel = same.Clone();
            NewWorld(); FeelChanged?.Invoke(); Ui.Toast("Data files reloaded");
        }
        catch (Exception e) { (Data, Keys, Looks) = (d, k, l); foreach (var id in Roster) if (!books.ContainsKey(id)) books[id] = new PoseBook(Path.Combine(DataDir, "poses"), id); Ui.Toast("Not reloaded. " + e.Message, 420); }
    }

    // ---------------------------------------------------------------- input

    /// What the controllers did, for finding out why one dropped out: saves/controllers.txt
    void PadLog(string s) { try { Directory.CreateDirectory(SaveDir); var f = Path.Combine(SaveDir, "controllers.txt"); if (File.Exists(f) && new FileInfo(f).Length > 200_000) File.Delete(f); File.AppendAllText(f, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}  {s}\n"); } catch (IOException) { } }

    /// A controller stopped answering in the middle of a push. Everything it held was let go already, so a fight only has to wait for it.
    void PadSilent(int joy, bool gone)
    {
        PadLog($"controller {joy + 1} {(gone ? $"fell silent while pushed, noticed after {Keys.SilentAfter(joy)} frames" : "answers again")}");
        if (gone) LosePad(joy); else Screens.PadChanged(joy + 2, true);
    }
    void LosePad(int joy)
    {
        if (Mode == Mode.Menu || Screens.Page != Page.None || !Playing.Any(s => s.Cpu == 0 && s.Device == joy + 2)) return;
        Screens.Go(Page.Pause); Screens.LostPad = joy + 2;
    }

    void PadChanged(long device, bool connected)
    {
        PadLog($"controller {device + 1} {(connected ? "connected: " + Input.GetJoyName((int)device) : "disconnected")}");
        if (!connected) Keys.Unplugged((int)device);
        Screens.PadChanged((int)device + 2, connected);
        if (!connected) LosePad((int)device);
    }

    /// The self-test pretends to pull a cable out.
    public void FakePad(int device, bool connected) { if (connected) Controls.Fake.Add(device); else Controls.Fake.Remove(device); PadChanged(device, connected); }

    public bool Stranger(InputEvent e) => test != null && !e.HasMeta(SelfTest.Mark);

    public override void _Input(InputEvent e)
    {
        if (Keys == null) return;
        if (Stranger(e)) { GetViewport().SetInputAsHandled(); return; }
        if (Screens.Capture(e)) { GetViewport().SetInputAsHandled(); return; }
        if (Mode == Mode.Practice && Screens.Page == Page.None && e is InputEventJoypadButton { Pressed: true } jb)
        {
            if (jb.ButtonIndex == JoyButton.Back) NewWorld(); else if (jb.ButtonIndex == JoyButton.RightStick && Paused) stepOnce = true;
        }
        if (e is InputEventJoypadButton or InputEventJoypadMotion) { Keys.OnPad(e); return; }
        if (e is not InputEventKey k) return;
        if (Ui.Typing) { Keys.Clear(); return; }
        Keys.OnKey(k);
        if (!k.Pressed || k.Echo) return;
        var key = k.PhysicalKeycode != Key.None ? k.PhysicalKeycode : k.Keycode;
        if (key == Key.F11) ToggleFullScreen();
        if (key == Key.F4) Ui.ToggleKeyTester();
        if (Mode != Mode.Practice || Lesson != null || Screens.Page != Page.None) return;
        switch (key)
        {
            case Key.F1: Screens.Go(Page.Moves); break;
            case Key.F2: Ui.TogglePanel(); break;
            case Key.F3: ShowBoxes = !ShowBoxes; break;
            case Key.F5: NewWorld(); break;
            case Key.F6: Reload(); break;
            case Key.F7: Practice.Mode = (DummyMode)(((int)Practice.Mode + 1) % Ui.DummyNames.Length); Ui.Refresh(); Ui.Toast("Dummy: " + Ui.DummyNames[(int)Practice.Mode]); break;
            case Key.F8: ToggleSmooth(); Ui.Refresh(); break;
            case Key.F9: SlowBy = SlowBy == 1 ? 2 : SlowBy == 2 ? 4 : 1; Ui.Refresh(); break;
            case Key.F10: Paused = !Paused; break;
            case Key.F12: if (Paused) stepOnce = true; break;
        }
    }

    public override void _Notification(int what) { if (what == NotificationWMWindowFocusIn && test == null && Music?.Folder is not (null or "")) Music.Look(); if (what == NotificationWMWindowFocusOut && test == null) { Keys?.Clear(); if (Mode == Mode.Fight && Screens.Page == Page.None && Match?.Phase != Phase.Over) Screens.Go(Page.Pause); } }

    // ---------------------------------------------------------------- one fight frame

    public override void _PhysicsProcess(double delta)
    {
        if (World == null) return;
        lastCam = camPos;
        Keys.Silent ??= PadSilent; Keys.Sync = test == null || test.Part == "dropout"; Keys.Watch();
        var nav = Keys.TakeNav();
        FollowKeyboard();
        // A controller that comes back can be given another number. Whoever presses something on a controller nobody is using takes the lost one's place
        if (Screens.Page == Page.Pause && Screens.LostPad >= 2 && nav.FirstOrDefault(n => n.Device >= 2 && !Playing.Any(s => s.Cpu == 0 && s.Device == n.Device)) is { Device: >= 2 } back && Playing.FirstOrDefault(s => s.Cpu == 0 && s.Device == Screens.LostPad) is { } owner)
        { owner.Device = back.Device; GiveControls(Playing); Screens.PadChanged(Screens.LostPad, true); PadLog($"controller {back.Device - 1} took over the lost place"); nav.Clear(); }
        if (Slots[0].Loose && Mode != Mode.Menu && nav.FirstOrDefault(n => n.Device >= 0) is { } first && nav.Any(n => n.Device >= 0) && !Playing.Skip(1).Any(s => s.On && s.Cpu == 0 && s.Device == first.Device))
        { Slots[0].Loose = false; if (Slots[0].Device != first.Device) { Slots[0].Device = first.Device; GiveControls(Playing); } }
        if (Ui.Blocking) { if (nav.Any(n => n.Device < 0 && n.Kind == Nav.Back)) Ui.ToggleKeyTester(); }
        else if (Screens.Page != Page.None) foreach (var n in nav) Screens.Press(n);
        else if (loading != null) { Versus.Tick(); if (--loadIn <= 0) { Load(loading); loading = null; } Keys.EndFrame(); Overlay.Clock++; test?.Tick(); return; }
        else if (Versus.Showing && nav.Count > 0) { if (Match!.Frame > -Versus.Steps + 24 && Match.Frame < -Versus.Lead - 14) Match.Frame = -Versus.Lead - 14; }
        else if (nav.Any(n => n.Device < 0 && n.Kind == Nav.Back || n.Device >= 2 && n.Kind == Nav.Start)) Screens.Go(Page.Pause);

        bool run = Mode == Mode.Menu ? Screens.Demo : Screens.Page == Page.None && !Ui.Blocking && (!Paused || stepOnce);
        if (run && SlowBy > 1 && ++slowCount % SlowBy != 0 && !stepOnce) run = false;
        if (endHold > 0 && --endHold % 3 != 0) run = false;      // slow motion on the last KO
        bool held = run && Finisher.Skip && !stepOnce;            // slow motion on a hit that is sure to be a KO
        stepOnce = false;
        if (run) { Finisher.Tick(); if (Finisher.Slow && Finisher.Blown == 0) { shake = 1.1f; Sfx.Play("blastoff", 2, 0); Sfx.Play("slam", 3, 0); } }
        if (run && !held) StepFight();
        if (!held) Keys.EndFrame();                              // a quick tap during the slow motion still counts
        MoveCamera();
        Ui.Tick(); Screens.Tick(); Overlay.Clock++;
        test?.Tick();
    }

    void StepFight()
    {
        for (int i = 0; i < Playing.Length; i++) inputs[i] = Playing[i].Cpu == 0 ? Keys.Read(Playing[i].Device) : default;
        if (Match != null)
        {
            var was = Match.Phase;
            if (Mode == Mode.Fight) KeepInputs(was);
            Match.Step(inputs.AsSpan(0, Playing.Length));
            if (Mode == Mode.Fight && was != Phase.Countdown) KeepKos();
            if (Match.Phase == Phase.Over && was != Phase.Over)
            {
                endHold = 60;
                for (int i = 0; i < Views.Count; i++) { Views[i].Won = Match.Tallies[i].Place == 1; Views[i].Lost = !Views[i].Won; }
            }
            if (Mode == Mode.Fight) Overlay.Phase(was, Match);
        }
        else if (Lesson != null)
        {
            int praise = Lesson.Praise; inputs[1] = Lesson.Bot(World.Fighters[1]); World.Step(inputs.AsSpan(0, 2)); Lesson.Step(World);
            if (Lesson.Praise > praise) Sfx.Play(Lesson.Finale ? "dazzle" : "ready", -5, 0);
            if (Lesson.Done) { Screens.Go(Page.Learned); return; }
        }
        else
        {
            if (Practice.Mode != DummyMode.Player2) inputs[1] = Practice.Think(World, World.Fighters[1]);
            else inputs[1] = Keys.Read(Slots[0].Device == 1 ? 0 : 1);
            World.Step(inputs.AsSpan(0, 2));
            Practice.AfterStep(World, World.Fighters[1]);
        }
        ShowStep();
        if (Mode != Mode.Menu) Sfx.OnEvents(World);
        Overlay.Tick(World); Versus.Tick();
        // The finish screen follows soon after the last knockout; behind the menu the next fight simply begins
        if (Match is { Phase: Phase.Over } && Mode == Mode.Fight ? Match.Frame > 90 : Match is { Done: true }) { if (Mode == Mode.Menu) Demo(); else Screens.Finished(Match!); }
    }

    /// What one step of the fight does to the picture.
    void ShowStep()
    {
        if (Match == null || Match.Phase != Phase.Over)
            for (int i = 0; i < Playing.Length && i < Views.Count; i++) if (Playing[i].Cpu == 0 && Keys.Emote(Playing[i].Device) is >= 0 and var emote) Views[i].Emote(Emotes(Playing[i].Fighter)[emote]);
        DanceInTurn(); foreach (var v in Views) v.Tick(World.Events);
        fx.OnEvents(World); fx.Puffs(World, Views); fx.Steps(World, Views);
        foreach (var e in World.Events)
        {
            if (e.Type == Ev.Hit) shake = MathF.Max(shake, e.Value * 0.011f);
            if (e.Type == Ev.Item && e.Text == "burst") shake = MathF.Max(shake, 0.35f);
            if (e.Type == Ev.ShieldBreak) shake = MathF.Max(shake, 0.4f);
            if (e.Type == Ev.Finisher && Mode != Mode.Menu && Screens.Page == Page.None)      // not in the replays at the end
                { Finisher.Start(World, e, Match); shake = MathF.Max(shake, 0.3f); }
            if (e.Type == Ev.Ko) { shake = 0.85f; koFrames = 30; koAt = new(e.Pos.X, e.Pos.Y, 0); }
        }
        // Every match ends with it: whoever is about to go out for the last time without a clean hit gets it at the edge
        if (Match != null && Mode != Mode.Menu && Screens.Page == Page.None && !Finisher.Holding)
            foreach (var f in World.Fighters)
                if (f.AboutToLeave(3) && Finisher.Ends(World, Match, f) && !Finisher.Shown(World, f))
                { var go = f.Vel + f.Launch; Finisher.Start(World, new GameEvent(Ev.Finisher, f.Pos + new System.Numerics.Vector2(0, f.Def.Height / 2), f.Id, MathF.Atan2(go.Y, go.X), "late", f.LastHitBy), Match); shake = MathF.Max(shake, 0.3f); break; }
        if (World.Hazards && (World.HazardWarning > 0 || World.HazardOn) && World.Stage.Hazard?.Kind == "avalanche") shake = MathF.Max(shake, 0.09f);
    }

    /// How long the view stays with each fighter: a second, or three quarters of one with four.
    int VisitLong => Playing.Length > 3 ? 45 : 60;
    int Visited(int t) => Math.Clamp(t / VisitLong, 0, Playing.Length - 1);
    /// The countdown, while the view is close to one fighter after another.
    public bool Visiting => Mode == Mode.Fight && Match is { Phase: Phase.Countdown } m && m.Frame + Versus.Lead < VisitLong * Playing.Length;
    int dancing = -1;
    void DanceInTurn()
    {
        int now = Visiting && Match!.Frame + Versus.Lead >= 0 ? Visited(Match.Frame + Versus.Lead) : -1; if (now == dancing) return;
        if (dancing >= 0 && dancing < Views.Count) Views[dancing].Calm();
        if (now >= 0) Views[now].Emote(Dance(Playing[now].Fighter)); dancing = now;
    }

    void MoveCamera()
    {
        var s = World.Stage;
        Vector2 lo = new(1e9f, 1e9f), hi = new(-1e9f, -1e9f);
        foreach (var f in World.Fighters)
        {
            if (f.State is State.Dead or State.Out) continue;
            // Look slightly ahead of fast movement so launched fighters stay in view
            var ahead = f.Pos + (f.Vel + f.Launch) * 0.06f;
            float x = Math.Clamp(ahead.X, s.BlastLeft + 2.5f, s.BlastRight - 2.5f), y = Math.Clamp(ahead.Y + 1, s.BlastBottom + 3, s.BlastTop - 2);
            lo = new(MathF.Min(lo.X, x), MathF.Min(lo.Y, y)); hi = new(MathF.Max(hi.X, x), MathF.Max(hi.Y, y));
        }
        if (lo.X > hi.X) { lo = new(-3, 1); hi = new(3, 2); }
        var mid = (lo + hi) / 2; var size = hi - lo;
        const float aspect = 16f / 9f;
        float height = Math.Clamp(MathF.Max((size.X + 7.5f) / aspect, size.Y + 5.2f), 7.4f, MathF.Max(24, (s.BlastRight - s.BlastLeft) / aspect));
        if (Mode == Mode.Menu) height = s.Right > 10 ? 18.5f : 15;
        float dist = height / (2 * MathF.Tan(Mathf.DegToRad(Cam.Fov / 2)));
        // The number panels cover the bottom of the picture, so the view sits a little low
        var want = new Vector3(mid.X * 0.9f, MathF.Max(mid.Y * 0.85f + 0.75f - height * 0.035f, -2.5f), dist);
        float speed = want.Z > camPos.Z ? 0.16f : 0.07f;
        // Before the fight the view calls on everybody in turn while they dance, and is back in its place in time for GO!
        if (Visiting)
        {
            int t = Match!.Frame + Versus.Lead, i = Visited(t); var v = World.Fighters[i]; const float near = 4.2f;
            want = new Vector3(v.Pos.X, v.Pos.Y + 1.38f, near / (2 * MathF.Tan(Mathf.DegToRad(Cam.Fov / 2)))); speed = t <= 1 ? 1 : 0.24f;
        }
        else if (Match is { Phase: Phase.Countdown } && Mode == Mode.Fight) speed = 0.2f;
        if (koFrames > 0)
        {
            koFrames--;
            if (koFrames > 8 && World.Fighters.Count(f => f.State != State.Out) <= 2) { want = new Vector3(Mathf.Lerp(want.X, koAt.X, 0.5f), Mathf.Lerp(want.Y, koAt.Y, 0.35f), want.Z * 0.72f); speed = 0.2f; }
        }
        if (Finisher.Holding) { want = new Vector3(Finisher.At.X, Finisher.At.Y, Finisher.Tall / (2 * MathF.Tan(Mathf.DegToRad(Cam.Fov / 2)))); speed = 0.26f; }
        else if (Finisher.Slow && Finisher.Blown is >= 0 and < 5) { want = camPos; speed = 0; }      // they leave the picture before the view goes after them
        else if (Finisher.Age >= 0 && !Finisher.Duel) want.Z *= 0.9f;      // with more people fighting, only a nudge
        tilt = Mathf.Lerp(tilt, Finisher.Holding ? Finisher.Lean * (Finisher.Slow ? 0.10f : 0.06f) : 0, 0.2f);
        camPos = camPos.Lerp(want, speed);
        shake *= 0.86f;
    }

    public override void _Process(double delta)
    {
        if (World == null || Views.Count == 0) return;
        time += (float)delta;
        float k = Prefs.SmoothMotion && !Paused && SlowBy == 1 && Screens.Page == Page.None ? (float)Engine.GetPhysicsInterpolationFraction() : 1;
        float still = Finisher.Holding ? 1 : k;      // nothing slides back and forth while the fight is held
        foreach (var v in Views) v.Draw(still, time);
        stage?.Follow(World, still); stage?.Focus(Cam.Position.Z);
        fx.DrawEntities(World, still, time);
        var c = lastCam.Lerp(camPos, k);
        var jolt = shake > 0.01f && Mode != Mode.Menu ? new Vector3(MathF.Sin(time * 91) * shake, MathF.Cos(time * 113) * shake, 0) : default;
        Cam.Position = c + jolt + new Vector3(0, 0.5f, 0);
        Cam.LookAt(new Vector3(c.X, c.Y, 0) + jolt * 0.7f, Vector3.Up.Rotated(Vector3.Back, tilt));
        if (CloseUp is var (from, to)) { Cam.Position = from; Cam.LookAt(to, Vector3.Up); }
        // Leave room for the feel panel, so it never covers the fight
        float room = Ui.PanelOpen ? c.Z * MathF.Tan(Mathf.DegToRad(Cam.Fov / 2)) * 0.42f : 0;
        Cam.HOffset = Mathf.Lerp(Cam.HOffset, room, Math.Clamp((float)delta * 9, 0, 1));
        Overlay.QueueRedraw(); Screens.QueueRedraw();
        bool fighting = Mode == Mode.Fight, over = fighting && Match is { Phase: Phase.Over, Frame: > 20 };
        string tune = Mode == Mode.Menu ? "menu" : Screens.Page == Page.Results ? "results" : Screens.Page == Page.Finish || over ? "victory" : Screens.Halted ? "pause" : fighting && (Prefs.FightTheme || Music.Has("theme")) && !Music.Has(StageId.Replace("_big", "")) ? "theme" : StageId.Replace("_big", "");
        Music.Want(Screens.Tune ?? tune, Music.Playing == "pause");
        Music.Duck = Mathf.Lerp(Music.Duck, Screens.Page == Page.Pause ? 0.8f : koFrames > 0 || Finisher.Holding ? Finisher.Slow ? 0.25f : 0.6f : 1, 0.1f); Music.Tick((float)delta);
    }
}
