using System.Text;
using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Plays the real game with simulated keys and controllers, saves screenshots and writes a report.
/// Start with: StanleyCup.exe -- --selftest <folder> <part>
public sealed partial class SelfTest : Node
{
    public Main Game = null!;
    public string OutDir = "", Part = "all";
    readonly StringBuilder log = new();
    IEnumerator<int>? script;
    int wait, fails, shots;
    readonly List<double> frames = [];
    ulong lastUsec;

    void Say(string s) { log.AppendLine(s); GD.Print(s); }
    void Check(bool ok, string s) { if (!ok) fails++; Say((ok ? "ok    " : "FAIL  ") + s); }

    /// The game ignores every other key, button and mouse while a self-test runs, so somebody using the PC can't upset it.
    static void Feed(InputEvent e) { e.SetMeta(Mark, true); Input.ParseInputEvent(e); }
    public static readonly StringName Mark = "selftest";
    static void Send(Key k, bool down) => Feed(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = down });
    static void Pad(int d, JoyButton b, bool down) => Feed(new InputEventJoypadButton { Device = d, ButtonIndex = b, Pressed = down });
    static void Stick(int d, float x, float y) { Feed(new InputEventJoypadMotion { Device = d, Axis = JoyAxis.LeftX, AxisValue = x }); Feed(new InputEventJoypadMotion { Device = d, Axis = JoyAxis.LeftY, AxisValue = -y }); }
    static readonly Key[] All = [Key.A, Key.D, Key.W, Key.S, Key.F, Key.G, Key.H, Key.R, Key.T, Key.Shift, Key.Left, Key.Right, Key.Up, Key.Down, Key.K, Key.L, Key.Semicolon, Key.I, Key.O];
    static void Release() { foreach (var k in All) Send(k, false); }

    public override void _Process(double delta)
    {
        ulong now = Time.GetTicksUsec();
        if (lastUsec != 0) frames.Add((now - lastUsec) / 1000.0);
        lastUsec = now;
    }

    public void Tick()
    {
        script ??= Run().GetEnumerator();
        if (wait > 0) { wait--; return; }
        try { if (script.MoveNext()) wait = script.Current - 1; }
        catch (Exception e) { Say("FAIL  the test stopped: " + e); fails++; Finish(); }
    }

    void Finish()
    {
        Say($"{Part}: {shots} screenshots, {fails} failures"); File.WriteAllText(Path.Combine(OutDir, $"report_{Part}.txt"), log.ToString());
        GetTree().Quit(fails == 0 ? 0 : 1);
    }

    void Shot(string name)
    {
        shots++;
        string path = Path.Combine(OutDir, name + ".png");
        // Wait for this frame to be drawn before copying it
        RenderingServer.Singleton.Connect(RenderingServer.SignalName.FramePostDraw, Callable.From(() => GetViewport().GetTexture().GetImage().SavePng(path)), (uint)ConnectFlags.OneShot);
    }

    IEnumerable<int> Tap(Key k) { Send(k, true); yield return 2; Send(k, false); yield return 2; }
    IEnumerable<int> TapPad(int d, JoyButton b) { Pad(d, b, true); yield return 2; Pad(d, b, false); yield return 2; }

    /// Two fighters on the practice yard.
    void Yard(string a, string b, float xa, float xb, float dmg = 0)
    {
        Release(); Game.Keys.Clear(); Game.Practice.HoldDamage = null; Game.Practice.Mode = DummyMode.Stand;
        Game.Slots[0].Fighter = a; Game.Slots[1].Fighter = b; Game.Slots[0].Device = 0;
        Game.StartPractice();
        Game.World.Fighters[0].Place(new(xa, 0), 1); Game.World.Fighters[1].Place(new(xb, 0), -1); Game.World.Fighters[1].Damage = dmg;
    }

    IEnumerable<int> Run()
    {
        Directory.CreateDirectory(OutDir);
        yield return 30;
        var part = Part switch { "menus" => Menus(), "open" => Opening(), "opennow" => Opening(true), _ when Part.StartsWith("stageopen:") => StageOpening(Part[10..]), "faces" => Faces(), "keys" => KeyRun(), _ when Part.StartsWith("emotes:") => EmoteSheets(Part[7..]), _ when Part.StartsWith("race") => Race(Part == "race"), _ when Part.StartsWith("cost:") => Cost(Part[5..]), _ when Part.StartsWith("combos") => Combos(Part.Length > 7 ? Part[7..].Split(',') : [.. Main.Roster]), _ when Part.StartsWith("bodies") => WriteBodies(Part[6..].Trim(':')), _ when Part.StartsWith("rolls") => RollFilm(Part[5..].Trim(':')), _ when Part.StartsWith("film:") => Film(Part[5..]), _ when Part.StartsWith("strikes:") => StrikeSheets(Part[8..]), "speed" => Speed(), "panels" => Panels(), "intro" => Intros(), "blast" => Blasts(), "hits" => Hits(), "fps" => Fps(), "stages" => Stages(), "extras" => Extras(), "sound" => Sound(), "night" => Night(), "reopen" => Reopen(), "training" => Train(), "skis" => Skis(), "pops" => PopLook(), "select" => Select(), "bonk" => BonkLooks(), "bat" => Bat(), "finish" => Finishes(), "moment" => FinishLook(), "shield" => ShieldLook(), "join" => Joining(), "mixed" => Mixed(), "dropout" => Dropout(), "emote" => EmotePads(), "flash" => Flashes(), "lesson" => Lessons(), "knife" => Knife(), "vote" => Voting(), "homer" => Homer(), _ when Part.StartsWith("beauty:") => Beauty(Part[7..]), _ when Part.StartsWith("dance") => Dances(Part[5..]), _ when Part.StartsWith("close:") => CloseMoves(Part[6..]), _ when Part.StartsWith("mood:") => Look(Part[5..], moods: true), _ when Part.StartsWith("yell") => Look(Part[4..].Trim(':'), true, true), _ when Part.StartsWith("face") => Look(Part[4..].Trim(':'), true), _ when Part.StartsWith("look") => Look(Part[4..].Trim(':')), _ when Part.StartsWith("poses") => Poses(int.Parse(Part[5..])), _ => Menus().Concat(KeyRun()) };
        foreach (var x in part) yield return x;
        yield return 10;
        Finish();
        yield return 1000;
    }

    /// Not a test: draws the faces that the build keeps, into the folder given.
    IEnumerable<int> Faces()
    {
        var pics = new Portraits { Game = Game, Fresh = true }; AddChild(pics);
        foreach (string id in Main.Roster)
        {
            for (int i = 0; i < 60 && pics.Face(id, 0) == null; i++) yield return 1;
            Check(pics.Face(id, 0)?.GetImage() is { } image && image.GetUsedRect().Size.X > 60 && image.SavePng(Path.Combine(OutDir, id + ".png")) == Error.Ok, $"a face for {id}");
        }
        foreach (string id in Main.StageIds) foreach (int people in new[] { 2, 4 })
        {
            for (int i = 0; i < 60 && pics.Stage(id, people) == null; i++) yield return 1;
            string name = "stage_" + (Game.Data.StageFor(id, people).Right > 10 ? id + "_big" : id) + ".png"; Check(pics.Stage(id, people)?.GetImage() is { } image && image.SavePng(Path.Combine(OutDir, name)) == Error.Ok, $"a picture of {id} for {people}");
        }
    }

    // ---------------------------------------------------------------- how long Champion Selection takes to appear

    IEnumerable<int> Opening(bool now = false)
    {
        string Worst(int from) { var l = frames.Skip(from).DefaultIfEmpty().ToList(); return $"{l.Count} frames in {l.Sum():0} ms, longest {l.Max():0} ms, {l.Count(f => f > 25)} over 25 ms"; }
        Say($"the game was running {Time.GetTicksMsec()} ms after it was started"); Say("first half second of the menu: " + Worst(0)); int at = frames.Count; yield return now ? 1 : 200; Say("on the main menu: " + Worst(at)); Say($"{Models.Warmed} of {Main.Roster.Length} fighters were ready");
        at = frames.Count; ulong t = Time.GetTicksMsec(); Game.Screens.Go(Page.Select); int n = 0; while (n < 300 && (n < 4 || Main.Roster.Any(id => Game.Screens.Pics.Face(id, 0) == null))) { n++; yield return 1; }
        ulong took = Time.GetTicksMsec() - t; Say($"every face was there after {took} ms: {Worst(at)}"); Say("  one by one: " + string.Join(" ", frames.Skip(at).Select(f => $"{f:0}"))); yield return 12; Shot(Part + "_1"); Check(took < 300, "Champion Selection is complete within a third of a second"); yield return 30;
        foreach (string id in Main.Roster) { at = frames.Count; Game.Slots[0].On = true; Game.Slots[0].Cpu = 1; Game.Slots[0].Ready = true; Game.Slots[0].Fighter = id; yield return 6; Say($"  to {id}: {Worst(at)}"); }
        at = frames.Count; Game.Screens.Go(Page.Main); yield return 10; Game.Screens.Go(Page.Select); yield return 40; Say("opened again: " + Worst(at)); Check(Game.Screens.Page == Page.Select, "it is still open");
        at = frames.Count; Game.Screens.Go(Page.Stage); yield return 30; Say("stage choice: " + Worst(at));
    }

    /// How long the stage choice and the start of a match on one stage take, for four fighters. "stage" or "stage fresh", which draws the pictures as the game used to.
    IEnumerable<int> StageOpening(string what)
    {
        string id = what.Split('+')[0]; Game.Screens.Pics.Fresh = what.EndsWith("+fresh"); yield return 200; int n = 0;
        foreach (var s in Game.Slots) { s.On = s.Ready = true; s.Cpu = 3; s.Fighter = Main.Roster[n++ * 4]; }
        Game.Screens.Go(Page.Select); yield return 60; ulong t = Time.GetTicksMsec(); Game.Screens.Go(Page.Stage);
        for (n = 0; n < 300 && (n < 4 || Main.StageIds.Any(x => Game.Screens.Pics.Stage(x, 4) == null)); n++) yield return 1;
        ulong took = Time.GetTicksMsec() - t; Say($"every stage picture was there after {took} ms"); if (!Game.Screens.Pics.Fresh) Check(took < 300, "the stage choice is complete within a third of a second"); yield return 20; Shot("stageopen"); yield return 10;
        int at = frames.Count; t = Time.GetTicksMsec(); Game.StartMatch(id); yield return 3; Say($"the match on {id} was up after {Time.GetTicksMsec() - t} ms"); yield return 60; var l = frames.Skip(at).ToList(); Say($"its first {l.Count} frames: longest {l.Max():0} ms, {l.Count(f => f > 25)} over 25 ms");
    }

    // ---------------------------------------------------------------- a whole match, menu to results, with two keyboards and two controllers

    IEnumerable<int> Menus()
    {
        Shot("menu_1_main"); yield return 20;
        Controls.Fake.Add(0); Controls.Fake.Add(1);
        Check(Game.Screens.Page == Page.Main, "the game opens on the main menu");
        foreach (var x in Tap(Key.G)) yield return x;
        Check(Game.Screens.Page == Page.Select && Game.Slots[0].Open, "attack on Fight opens Champion Selection, and player 1's place waits");
        foreach (var x in Tap(Key.G)) yield return x; Check(Game.Slots[0].Device == 0 && !Game.Slots[0].Ready, "attack takes it");
        foreach (var x in Tap(Key.L)) yield return x;
        foreach (var x in TapPad(0, JoyButton.A)) yield return x;
        foreach (var x in TapPad(1, JoyButton.A)) yield return x;
        Check(Game.Slots.All(s => s.On && s.Cpu == 0) && Game.Slots.Select(s => s.Device).SequenceEqual([0, 1, 2, 3]), "a second keyboard half and two controllers join");
        foreach (var x in Tap(Key.D)) yield return x;
        foreach (var x in Tap(Key.Down)) yield return x;
        Stick(0, 1, 0); yield return 3; Stick(0, 0, 0); yield return 3; Stick(1, 0, -1); yield return 3; Stick(1, 0, 0); yield return 60;
        Shot("menu_2_selecting"); yield return 5;
        foreach (var k in new[] { Key.G, Key.L }) foreach (var x in Tap(k)) yield return x;
        for (int d = 0; d < 2; d++) foreach (var x in TapPad(d, JoyButton.A)) yield return x;
        Check(Game.Slots.All(s => s.Ready), "all four have picked: " + string.Join(", ", Game.Slots.Select(s => s.Fighter)));
        yield return 40; Shot("menu_3_ready"); yield return 5;
        foreach (var x in TapPad(1, JoyButton.Start)) yield return x;
        Check(Game.Screens.Page == Page.Stage, "Start goes to the stage choice"); yield return 20;
        foreach (var x in Tap(Key.D)) yield return x; Shot("menu_4_stage"); yield return 5;
        foreach (var x in Tap(Key.G)) yield return x; Check(Game.Screens.VotesIn == 1 && Game.Screens.Page == Page.Stage, "one vote is in, and it waits for the others");
        foreach (var x in Tap(Key.L)) yield return x; foreach (var x in TapPad(0, JoyButton.A)) yield return x; foreach (var x in TapPad(0, JoyButton.B)) yield return x; Check(Game.Screens.VotesIn == 2, "a vote can be taken back");
        Stick(0, -1, 0); yield return 3; Stick(0, 0, 0); yield return 3; foreach (var x in TapPad(0, JoyButton.A)) yield return x; Stick(1, -1, 0); yield return 3; Stick(1, 0, 0); yield return 3; foreach (var x in TapPad(1, JoyButton.A)) yield return x;
        Check(Game.Screens.VotesIn == 4, "all four votes are in"); Shot("menu_5_votes"); for (int g = 0; g < 200 && Game.Mode != Mode.Fight; g++) yield return 1;
        Check(Game.Mode == Mode.Fight && Game.StageId == "village_fete", "the match starts on the stage picked"); yield return 30; Shot("match_1_countdown"); yield return 170;
        // Everyone jumps, to prove all four controls reach their own fighter
        Send(Key.F, true); Send(Key.K, true); Pad(0, JoyButton.A, true); Pad(1, JoyButton.A, true); yield return 10;
        Check(Game.World.Fighters.All(f => !f.Grounded), "all four players control their own fighter"); Shot("match_2_all_jump"); yield return 3;
        Release(); Pad(0, JoyButton.A, false); Pad(1, JoyButton.A, false); yield return 60;
        // Shield, and a controller pulled out
        Send(Key.R, true); yield return 12; Check(Game.World.Fighters[0].State == State.Shield, "R shields"); Shot("match_3_shield"); yield return 2; Send(Key.R, false); yield return 20;
        Game.FakePad(1, false); yield return 3; Check(Game.Screens.Page == Page.Pause, "unplugging a controller in a match pauses it"); Shot("match_4_unplugged"); int tick = Game.World.Tick; yield return 20;
        Check(Game.World.Tick == tick, "nothing moves while paused"); Game.FakePad(1, true); yield return 5; Shot("match_5_back"); yield return 3;
        foreach (var x in TapPad(1, JoyButton.Start)) yield return x;
        Check(Game.Screens.Page == Page.None, "plugging it back in and pressing Start resumes"); yield return 5;
        // Finish the match by dropping three players off the side
        for (int life = 0; life < 3; life++)
        {
            for (int i = 1; i < 4; i++) if (Game.World.Fighters[i].State != State.Out) { var f = Game.World.Fighters[i]; f.Place(new(Game.World.Stage.BlastRight - 0.4f, 2), 1); f.Vel = new(30, 0); }
            for (int g = 0; g < 400 && (Game.World.Fighters.Skip(1).Any(f => f.State is State.Dead or State.Respawn) || g < 20); g++) yield return 1;
        }
        for (int g = 0; g < 700 && !AtResults(); g++) { if (g == 40) Shot("match_6_finished"); yield return 1; }
        Check(Game.Screens.Page == Page.Results && Game.Match!.Tallies[0].Place == 1, "the last player standing wins and the results appear"); yield return 60; Shot("results"); yield return 5;
        foreach (var x in Tap(Key.G)) yield return x;
        Check(Game.Screens.Page == Page.Select, "the results lead back to Champion Selection"); yield return 5;
        foreach (var x in Tap(Key.Escape)) yield return x;
        Check(Game.Screens.Page == Page.Main, "Esc goes back to the main menu");
        // One person against a computer player, on their own
        foreach (var s in Game.Slots) { s.On = s.Ready = false; s.Cpu = 0; s.Device = -1; }
        foreach (var k in new[] { Key.G, Key.G, Key.G, Key.S, Key.G, Key.D, Key.G }) foreach (var x in Tap(k)) yield return x;
        Check(Game.Slots[1] is { On: true, Cpu: 3, Ready: true } && Game.Slots[0].Ready, "one person can add a computer player using only their keys");
        foreach (var x in Tap(Key.W)) yield return x;
        foreach (var x in Tap(Key.G)) yield return x;
        Check(Game.Screens.Page == Page.Rules, "the rules open from the top of the screen"); yield return 3; Shot("menu_5_rules"); yield return 3;
        foreach (var k in new[] { Key.D, Key.S, Key.S, Key.S, Key.D }) foreach (var x in Tap(k)) yield return x;
        Check(Game.Prefs.Timed && Game.Prefs.Teams, "rules change with left and right"); foreach (var x in Tap(Key.Escape)) yield return x;
        yield return 30; Shot("menu_6_teams"); yield return 3; Game.Prefs.Timed = Game.Prefs.Teams = false; Game.ToMenu(); yield return 10;
        // Controls: change a key, use it, put it back
        Game.Screens.Go(Page.Controls); yield return 5; foreach (var k in new[] { Key.S, Key.S, Key.S, Key.S, Key.G }) foreach (var x in Tap(k)) yield return x;
        yield return 4; Shot("menu_7_controls"); yield return 2; foreach (var x in Tap(Key.Q)) yield return x;
        Check(Game.Keys.Keys[0]["jump"] == Key.Q, "jump moves to Q"); Game.Keys.Bind(0, "attack", "Q");
        Check(Game.Keys.Keys[0]["attack"] == Key.Q && Game.Keys.Keys[0]["jump"] == Key.G, "a key already in use swaps over"); Game.Keys.ResetSection(0); Check(Game.Keys.Keys[0]["jump"] == Key.F, "Original puts the keys back");
        Game.Screens.Go(Page.Moves); yield return 10; Shot("menu_8_moves"); yield return 3; Game.Screens.Go(Page.Options); yield return 4; Shot("menu_9_options"); yield return 3;
    }

    // ---------------------------------------------------------------- key response and every input, through the real input path

    IEnumerable<int> KeyRun()
    {
        foreach (var (name, key) in new[] { ("run", Key.D), ("jump", Key.F), ("jab", Key.G), ("special", Key.H), ("shield", Key.R), ("grab", Key.T) })
        {
            Yard("perfect_tom", "perfect_tom", -3, 3); yield return 30;
            var me = Game.World.Fighters[0]; var s0 = me.State; Send(key, true); int n = 0;
            while (n < 12) { yield return 1; n++; if (name == "jump" ? !me.Grounded : me.State != s0) break; }
            Send(key, false);
            Check(n <= 3, $"{name}: responds on fight frame {n} after the key press (limit 3)");
        }
        Yard("perfect_tom", "perfect_tom", -3, 3); yield return 20; Send(Key.G, true); Send(Key.G, false); yield return 2;
        Check(Game.World.Fighters[0].Move?.Id == "jab1", "a tap shorter than one frame still jabs"); yield return 30;
        var moves = new (string id, Key[] keys, bool air)[]
        {
            ("jab1", [Key.G], false), ("smash_side", [Key.D, Key.G], false), ("smash_up", [Key.W, Key.G], false), ("smash_down", [Key.S, Key.G], false), ("tilt_side", [Key.Shift, Key.D, Key.G], false), ("tilt_up", [Key.Shift, Key.W, Key.G], false), ("tilt_down", [Key.Shift, Key.S, Key.G], false),
            ("air_neutral", [Key.G], true), ("air_forward", [Key.D, Key.G], true), ("air_back", [Key.A, Key.G], true), ("air_up", [Key.W, Key.G], true), ("air_down", [Key.S, Key.G], true), ("special_neutral", [Key.H], false), ("special_side", [Key.D, Key.H], false), ("special_up", [Key.W, Key.H], false), ("special_down", [Key.S, Key.H], false), ("grab", [Key.T], false),
        };
        foreach (var (id, keys, air) in moves)
        {
            Yard("perfect_tom", "foxy", -1, 5); yield return 20; var me = Game.World.Fighters[0];
            if (air) { Send(Key.F, true); yield return 14; }
            foreach (var k in keys) Send(k, true);
            yield return 2; Release(); string got = me.Move?.Id ?? "none"; Check(got == id, $"keys for {id} gave {got}"); yield return 2;
        }
        foreach (var id in new[] { "floaty", "fast", "balanced" }) { Game.PickFeel(id); Check(Game.World.Feel.Gravity == Game.Data.Feels[id].Gravity, id + " preset applies to the fight at once"); yield return 2; }
        Game.Ui.TogglePanel(); yield return 20; Shot("yard_panel"); yield return 3; Game.Ui.TogglePanel(); Game.Ui.ToggleKeyTester(); Send(Key.D, true); Send(Key.L, true); yield return 4; Shot("yard_key_tester"); yield return 3; Release(); Game.Ui.ToggleKeyTester();
        Yard("perfect_tom", "cal", -1.2f, 0.2f, 40); Game.ShowBoxes = true; yield return 30; Send(Key.Shift, true); Send(Key.D, true); Send(Key.G, true); yield return 13; Shot("yard_hitboxes"); Release(); yield return 20; Game.ShowBoxes = false;
        Yard("perfect_tom", "cal", -1f, 0.1f, 105); yield return 30; Send(Key.T, true); yield return 14; Shot("yard_hold"); Release(); yield return 3; Send(Key.D, true); yield return 14; Shot("yard_throw"); Release(); yield return 60;
        Yard("perfect_tom", "foxy", 0, 4); var o = Game.World.Fighters[0]; o.Place(new(-9.3f, -1.4f), 1); Send(Key.D, true); for (int g = 0; g < 60 && o.State != State.Ledge; g++) yield return 1; Release(); yield return 8; Check(o.State == State.Ledge, "falling beside the edge grabs the ledge"); Shot("yard_ledge"); yield return 3;
        o.Damage = 0; Send(Key.W, true); yield return 60; Release(); Check(o.Grounded, "up climbs back");
        // Running, a full charge that KOs, dizzy and tripped
        Yard("perfect_tom", "foxy", -1.2f, 0, 105); yield return 40; int kos = Game.World.Fighters[0].Kos; Send(Key.D, true); Send(Key.G, true); yield return 60; Shot("yard_charge");
        for (int g = 0; g < 60 && Game.World.Fighters[1].Hitstop == 0; g++) yield return 1; yield return 24; Shot("yard_launch"); for (int g = 0; g < 90 && Game.World.Fighters[0].Kos == kos; g++) yield return 1; Check(Game.World.Fighters[0].Kos == kos + 1, "a full charge KOs at 105%"); yield return 6; Shot("yard_ko"); Release(); yield return 5;
    }

    // ---------------------------------------------------------------- every move of three fighters, close up

    /// The comic-book pops, the damage flash, the flag and the pause menu, as they look in a fight.
    IEnumerable<int> PopLook()
    {
        void Look() { var at = Game.World.Fighters[0].Pos; Game.CloseUp = (new(at.X, at.Y + 1.6f, 7), new(at.X, at.Y + 1.3f, 0)); }
        void Close(float y = 1.9f) => Game.CloseUp = (new(0.6f, y + 0.4f, 11.5f), new(0.5f, y, 0));
        Yard("perfect_tom", "bonk", 0, 0.7f); Close(); yield return 5; var a = Game.World.Fighters[0]; var b = Game.World.Fighters[1];
        var dazzle = a.Def.Moves["special_neutral"]; a.StartMove(dazzle); yield return dazzle.Startup - 11; b.Place(new(0.4f, 1.6f), -1); yield return 14; Check(Game.Overlay.Pops.Count > 0, "Dazzle pops"); Check(b.State == State.Stunned, "Dazzle catches a rival overhead"); Shot("pop_dazzle"); yield return 40; Check(Game.Overlay.Pops.Count == 0, "and the pop is soon gone");
        Yard("foxy", "bonk", 0, 1.1f); Close(); yield return 5; a = Game.World.Fighters[0]; b = Game.World.Fighters[1]; a.StartMove(a.Def.Moves["grab"]); for (int g = 0; g < 40 && Game.Overlay.Pops.Newest == ""; g++) yield return 1; Check(Game.Overlay.Pops.Newest != "", "a grab pops"); yield return 5; Shot("pop_grab"); yield return 5;
        Yard("bonk", "perfect_tom", 0, 1.8f); Close(); Game.Practice.Mode = DummyMode.Shield; yield return 30; a = Game.World.Fighters[0]; a.StartMove(a.Def.Moves["smash_side"]); for (int g = 0; g < 70 && Game.Overlay.Pops.Newest == ""; g++) yield return 1; Check(Game.Overlay.Pops.Newest != "", "a blocked hit pops"); yield return 5; Shot("pop_block"); yield return 5;
        foreach (float dmg in new[] { 20f, 70f, 140f })
        {
            Yard("bonk", "foxy", 0, 1.8f); Close(); Game.Practice.Mode = DummyMode.Stand; yield return 20; a = Game.World.Fighters[0]; b = Game.World.Fighters[1]; b.Damage = dmg; a.StartMove(a.Def.Moves["tilt_side"]); for (int g = 0; g < 40 && b.Damage == dmg; g++) yield return 1; yield return 1; Shot($"flash_{dmg:0}"); yield return 3;
        }
        Yard("foxy", "bonk", -3, 3); Game.CloseUp = (new(-2, 4.2f, 13f), new(-2, 3.6f, 0)); yield return 5; a = Game.World.Fighters[0]; a.Place(new(-2, 2), 1); a.StartMove(a.Def.Moves["special_up"]); yield return 18; Look(); yield return 2; Shot("flag_1"); yield return 10; Look(); yield return 2; Shot("flag_2"); for (int g = 0; g < 60 && a.State != State.Helpless; g++) yield return 1; yield return 12; Check(a.State == State.Helpless && a.Vel.Y > -a.Def.FallSpeed / 100 * Game.Feel.FallSpeed * 0.6f, "Foxy glides under her flag"); Look(); yield return 2; Shot("flag_3"); yield return 3;
        foreach (var x in Tap(Key.Escape)) yield return x; yield return 3;
    }

    /// A hit that is sure to be a KO: one in training, then the last one of a match.
    IEnumerable<int> FinishLook()
    {
        Yard("cal", "perfect_tom", 5, 6.7f, 40); yield return 40; var a = Game.World.Fighters[0]; a.StartMove(a.Def.Moves["tilt_side"]); for (int g = 0; g < 40; g++) { yield return 1; if (Game.Finisher.Age >= 0) break; } Check(Game.Finisher.Age < 0, "a weak hit is just a hit");
        Yard("cal", "perfect_tom", 5, 6.7f, 170); yield return 40; Shot("ko_0"); yield return 2; a = Game.World.Fighters[0]; float far = Game.Cam.Position.Z; a.StartMove(a.Def.Moves["smash_side"]);
        for (int g = 0; g < 80 && Game.Finisher.Age < 0; g++) yield return 1;
        Check(Game.Finisher is { Age: >= 0, Duel: true, Last: false }, "a KO hit in training strikes blue"); int real = 0, fight = Game.World.Tick, ko = 0;
        while (Game.Finisher.Age >= 0 && real < 100) { real++; int at = Game.Finisher.Age; if (at is 1 or 4 or 12 or 24 or 38) Shot($"ko_blue_{at:00}"); if (at == 24) Check(Game.Cam.Position.Z < far * 0.75f, $"the view closes in, {far:0.0} to {Game.Cam.Position.Z:0.0}"); yield return 1; if (Game.Finisher.Holding == false && ko == 0) ko = Game.World.Tick - fight; }
        Say($"held {real} frames in all, while the fight moved {ko}"); Check(ko is > 5 and < 13, "the fight is slowed while it is held");
        for (int g = 0; g < 90 && Game.World.Fighters[1].State != State.Dead; g++) yield return 1; Check(Game.World.Fighters[1].State == State.Dead, "and it really is a KO"); Shot("ko_ko"); yield return 3;
        foreach (var (stage, people) in new[] { ("snowy_mountain", 2), ("night_dockyard", 2), ("village_fete", 4) })
        {
            for (int i = 0; i < 4; i++) { Game.Slots[i].On = i < people; Game.Slots[i].Cpu = 0; Game.Slots[i].Device = -1; Game.Slots[i].Fighter = new[] { "foxy", "cal", "gog", "luc" }[i]; }
            Game.Prefs.Lives = 1; Game.Prefs.Teams = Game.Prefs.Timed = Game.Prefs.Items = Game.Prefs.Hazards = false; Game.StartMatch(stage); while (Game.Match!.Phase == Phase.Countdown) yield return 1;
            var w = Game.World; w.Fighters[0].Place(new(3, 0), 1); w.Fighters[1].Place(new(4.4f, 0), -1); w.Fighters[1].Damage = 220; if (people == 4) { w.Fighters[2].Place(new(-5, 0), 1); w.Fighters[3].Place(new(-3, 0), -1); } yield return 30;
            w.Fighters[0].StartMove(w.Fighters[0].Def.Moves["smash_side"]); for (int g = 0; g < 80 && Game.Finisher.Age < 0; g++) yield return 1;
            Check(Game.Finisher.Age >= 0 && Game.Finisher.Last == (people == 2) && Game.Finisher.Duel == (people == 2), $"{stage}: {(people == 2 ? "the last hit strikes red" : "four players get a small one")}");
            float wide = Game.Cam.Position.Z; int held = 0;
            while (Game.Finisher.Age >= 0)
            {
                int at = Game.Finisher.Age, gone = Game.Finisher.Blown; if (Game.Finisher.Holding) held++; if (gone < 0 && at is 4 or 16 or 40 or 75) Shot($"ko_{stage}_{at:00}"); if (gone is 2 or 8 or 16 or 28) Shot($"ko_{stage}_gone_{gone:00}");
                if (at == 75 && people == 2) Check(Game.Finisher.Holding && Game.Cam.Position.Z < wide * 0.6f, $"the last hit is held and seen close, {wide:0.0} to {Game.Cam.Position.Z:0.0}"); yield return 1;
            }
            if (people == 2) { Check(held is > 70 and < 145, $"the last hit was held {held} frames"); for (int g = 0; g < 150 && w.Fighters[1].State is not (State.Dead or State.Out); g++) yield return 1; Check(w.Fighters[1].State is State.Dead or State.Out, "and it really ends the match"); }
            yield return 60; Check(!Game.Finisher.Holding, "the fight goes on");
        }
        // However the last life goes, the moment is shown: a fall, a jump off the side, and a hit that only just reaches
        foreach (var how in new[] { "fall", "side", "nudge" })
        {
            for (int i = 0; i < 4; i++) Game.Slots[i].On = i < 2; Game.Prefs.Lives = 1; Game.StartMatch("night_dockyard"); while (Game.Match!.Phase == Phase.Countdown) yield return 1;
            var w = Game.World; var f = w.Fighters[1]; w.Fighters[0].Place(new(0, 0), 1); f.Place(how == "fall" ? new(w.Stage.Right + 4, -2) : how == "side" ? new(w.Stage.BlastRight - 3, 1) : new(w.Stage.Right - 1, 0), 1); f.Grounded = how == "nudge"; if (!f.Grounded) f.Set(State.Air); if (how == "side") f.Vel = new(14, 6);
            if (how == "nudge") { f.Damage = 95; w.Fighters[0].Place(new(w.Stage.Right - 2.4f, 0), 1); yield return 5; w.Fighters[0].StartMove(w.Fighters[0].Def.Moves["smash_side"]); }
            int seen = 0; bool red = false; for (int g = 0; g < 900 && Game.Match!.Phase != Phase.Over; g++) { if (Game.Finisher.Slow && Game.Finisher.Holding) { red = true; if (++seen == 40) Shot($"ko_{how}_held"); } if (Game.Finisher.Slow && Game.Finisher.Blown == 10) Shot($"ko_{how}_gone"); yield return 1; }
            Say($"{how}: out: {Game.Match!.Phase == Phase.Over}, shown for {seen}"); Check(red == (Game.Match.Phase == Phase.Over), $"{how}: a match never ends without the last hit being shown"); yield return 5;
        }
        Game.ToMenu(); yield return 5;
    }

    IEnumerable<int> Poses(int group)
    {
        foreach (var id in Main.Roster.Where((_, i) => i % 5 == group))
        {
            var cells = new List<Image>(); var d = Game.Data.Fighters[id];
            void Grab() => RenderingServer.Singleton.Connect(RenderingServer.SignalName.FramePostDraw, Callable.From(() => { var im = GetViewport().GetTexture().GetImage(); int h = im.GetHeight(); im = im.GetRegion(new((im.GetWidth() - h) / 2, 0, h, h)); im.Resize(300, 300, Image.Interpolation.Bilinear); cells.Add(im); }), (uint)ConnectFlags.OneShot);
            Yard(id, id == "perfect_tom" ? "foxy" : "perfect_tom", 0, 6); Game.Practice.Mode = DummyMode.Stand; Game.CloseUp = (new(0.6f, 1.7f, 9.0f), new(0.5f, 1.35f, 0)); Game.Ui.Hide(); Game.Overlay.Hide();
            yield return 20; Grab(); yield return 2;
            Send(Key.D, true); yield return 12; Game.World.Fighters[0].Place(new(0, 0), 1); yield return 3; Grab(); yield return 2; Release();
            foreach (var slot in new[] { "jab1", "jab2", "jab3", "dash_attack", "tilt_side", "tilt_up", "tilt_down", "smash_side", "smash_up", "smash_down", "air_neutral", "air_forward", "air_back", "air_up", "air_down", "special_neutral", "special_side", "special_up", "special_down", "grab", "throw_forward", "throw_back", "throw_up", "throw_down", "pummel", "ledge_attack", "getup_attack", "shield", "ledge", "win" })
            {
                Yard(id, id == "perfect_tom" ? "foxy" : "perfect_tom", 0, slot.StartsWith("throw") || slot == "pummel" ? 0.9f : 6); yield return 3;
                var f = Game.World.Fighters[0]; var t = Game.World.Fighters[1];
                if (slot == "shield") { Send(Key.R, true); yield return 12; Grab(); yield return 2; Release(); continue; }
                if (slot == "win") { Game.Views[0].Won = true; yield return 20; Grab(); yield return 2; continue; }
                if (slot == "ledge") { f.Place(new(-9.3f, -1.4f), 1); Send(Key.D, true); for (int g = 0; g < 60 && f.State != State.Ledge; g++) yield return 1; Release(); Game.CloseUp = (new(-8f, 0.5f, 9f), new(-8, 0.2f, 0)); yield return 6; Grab(); yield return 2; Game.CloseUp = (new(0.6f, 1.7f, 9.0f), new(0.5f, 1.35f, 0)); continue; }
                if (!d.Moves.TryGetValue(slot, out var m)) continue;
                if (slot.StartsWith("throw") || slot == "pummel") { f.StartMove(d.Moves["grab"]); for (int g = 0; g < 40 && f.State != State.Holding; g++) yield return 1; }
                if (slot.StartsWith("air")) f.Place(new(0, 0.8f), 1);
                if (slot.StartsWith("air")) { f.Grounded = false; f.Set(State.Air); f.Vel = new(0, 5); yield return 2; f.Vel = new(0, 2); }
                f.StartMove(m); int until = m.Startup + Math.Min(3, m.Active);
                for (int g = 0; g < 70 && f.MoveFrame < until && f.Move == m; g++) { if (slot is "special_side" or "dash_attack" or "special_up" or "special_down" || slot.StartsWith("air")) { f.Pos = new(slot == "special_side" ? 0 : Math.Clamp(f.Pos.X, -0.6f, 0.6f), Math.Clamp(f.Pos.Y, 0, 1.4f)); } yield return 1; }
                Grab(); yield return 2;
            }
            const int cols = 8; var sheet = Image.CreateEmpty(cols * 300, (cells.Count + cols - 1) / cols * 300, false, cells[0].GetFormat());
            for (int i = 0; i < cells.Count; i++) sheet.BlitRect(cells[i], new(0, 0, 300, 300), new(i % cols * 300, i / cols * 300));
            sheet.SavePng(Path.Combine(OutDir, $"poses_{id}.png")); shots++; Check(cells.Count >= 28, $"{id}: {cells.Count} poses drawn");
        }
    }

    /// Big pictures of a few moves. close:ajay,jab1,smash_side
    IEnumerable<int> CloseMoves(string what)
    {
        var bits = what.Split(','); var id = bits[0]; var d = Game.Data.Fighters[id];
        foreach (var slot in bits.Skip(1))
        {
            bool near = slot.EndsWith("!"), early = slot.EndsWith("~"), late = slot.EndsWith("+"); var m = d.Moves[slot.TrimEnd('!', '~', '+')];
            Yard(id, id == "perfect_tom" ? "foxy" : "perfect_tom", late ? -3.4f : -1.2f, near ? 1.4f : 6); Game.Practice.Mode = DummyMode.Stand; Game.Ui.Hide(); Game.Overlay.Hide(); Game.CloseUp = (new(0, 1.7f, 5.6f), new(0, 1.35f, 0)); yield return 20;
            var f = Game.World.Fighters[0]; if (m.Id.StartsWith("air")) { f.Place(new(-1.2f, 0.8f), 1); f.Grounded = false; f.Set(State.Air); f.Vel = new(0, 5); }
            f.StartMove(m); int until = late ? m.Startup + m.Active - 2 : early ? m.Startup - 3 : m.Startup + (m.Spawn != null ? near ? 16 : 7 : Math.Min(3, m.Active)); for (int g = 0; g < 90 && f.MoveFrame < until && f.Move == m; g++) yield return 1;
            Shot($"close_{id}_{slot.TrimEnd('!', '~', '+')}{(near ? "_hit" : early ? "_early" : late ? "_late" : "")}"); yield return 3;
        }
        Game.CloseUp = null;
    }

    /// Pictures of one fighter on a real stage, always from the same places, to compare one look with another: beauty:perfect_tom,luc,village_fete
    IEnumerable<int> Beauty(string what)
    { StageView.Studio = !Part.Contains("old");
        var bits = what.Split(','); string a = bits[0], b = bits[1]; Game.PracticeStage = bits[2]; Yard(a, b, -1.1f, 1.5f, 40); Game.World.PlatformsOn = true; Game.Ui.Hide(); Game.Overlay.Hide(); yield return 40;
        (string name, Vector3 from, Vector3 to)[] places = [("wide", new(0, 3.6f, 15.5f), new(0, 2.6f, 0)), ("fight", new(0, 2.0f, 7.2f), new(0.1f, 1.5f, 0)), ("body", new(-0.2f, 1.5f, 3.4f), new(-1.05f, 1.05f, 0)), ("face", new(-0.1f, 1.75f, 1.7f), new(-1.05f, 1.62f, 0)), ("near", new(-0.45f, 1.78f, 0.85f), new(-1.0f, 1.72f, 0)), ("ground", new(3.4f, 0.9f, 5.0f), new(-1.5f, 0.8f, -2))];
        foreach (var (name, from, to) in places) { Game.CloseUp = (from, to); yield return 6; Shot($"beauty_{bits[2]}_{name}"); yield return 3; }
        Game.CloseUp = (new(0.2f, 1.8f, 5.0f), new(0.1f, 1.35f, 0));
        foreach (var slot in bits.Skip(3))
        {
            var f = Game.World.Fighters[0]; var m = f.Def.Moves[slot]; f.Set(State.Idle); f.Place(new(-0.9f, 0), 1); Game.World.Fighters[1].Place(new(6, 0), -1); yield return 12;
            if (slot.StartsWith("air")) { f.Place(new(-0.9f, 0.9f), 1); f.Grounded = false; f.Set(State.Air); f.Vel = new(0, 5); }
            f.StartMove(m); for (int g = 0; g < 90 && f.MoveFrame < m.Startup - 2 && f.Move == m; g++) yield return 1;
            for (int i = 0; i < 4; i++) { Shot($"beauty_{slot}_{i}"); yield return 2; }
            for (int g = 0; g < 60 && f.Move == m; g++) yield return 1;
        }
        Game.CloseUp = null; Game.PracticeStage = "practice_yard";
    }

    /// Every light attack of some fighters in the new look, caught just after it lands: strikes:cal,glug. One sheet each.
    IEnumerable<int> StrikeSheets(string who)
    {
        StageView.Studio = true; string[] slots = ["jab1", "jab2", "jab3", "dash_attack", "tilt_side", "tilt_up", "tilt_down", "air_neutral", "air_forward", "air_back", "air_up", "air_down", "ledge_attack", "getup_attack", "smash_side", "smash_up", "smash_down", "special_neutral", "special_side", "special_up", "special_down"];
        bool oldLook = who.StartsWith("old+"); if (oldLook) { StageView.Studio = false; who = who[4..]; } bool boxes = who.StartsWith("box+"); if (boxes) who = who[4..];
        foreach (var id in who.Split(','))
        {
            var cells = new List<Image>(); Game.PracticeStage = "village_fete"; Yard(id, id == "perfect_tom" ? "foxy" : "perfect_tom", 0, 9, 40); Game.Ui.Hide(); if (!boxes) Game.Overlay.Hide(); Game.World.PlatformsOn = false; Game.CloseUp = (new(0, 1.7f, 7.4f), new(0, 1.35f, 0)); yield return 30; var f = Game.World.Fighters[0]; int want = 0;
            foreach (var slot in slots.Where(f.Def.Moves.ContainsKey))
            {
                var m = f.Def.Moves[slot]; f.Set(State.Idle); f.Place(new(0, 0), 1); Game.World.Fighters[1].Place(new(9, 0), -1); yield return 8; if (slot.StartsWith("air")) { f.Place(new(0, 0.5f), 1); f.Grounded = false; f.Set(State.Air); f.Vel = new(0, 4); }
                f.StartMove(m); int first = m.Hits.Count > 0 ? m.Hits[0].From : 0; for (int g = 0; g < 150 && f.Move == m && f.MoveFrame < m.Startup + first + 2; g++) yield return 1; want++; if (boxes) Game.ShowBoxes = true;
                foreach (var (tr, hi) in f.Move == m ? Game.Views[0].TrailNow.Zip(m.Hits) : []) if (tr.R > 0) { float hit = MathF.Max(tr.A.Dot(tr.Along), tr.B.Dot(tr.Along)) + tr.R, drawn = tr.Points.Count > 0 ? tr.Points.Max(p => p.o.Dot(tr.Along)) : hit; string what = $"{id} {slot}: {tr.Kind}, {tr.Limb}, drawn to {drawn:0.00}, hits to {hit:0.00}"; if (MathF.Abs(drawn - hit) > 0.12f) Check(false, what); else Say(what); }
                RenderingServer.Singleton.Connect(RenderingServer.SignalName.FramePostDraw, Callable.From(() => { var im = GetViewport().GetTexture().GetImage(); int h = im.GetHeight(); var r = im.GetRegion(new((im.GetWidth() - h * 5 / 4) / 2, 0, h * 5 / 4, h)); r.Resize(600, 480); cells.Add(r); }), (uint)ConnectFlags.OneShot); yield return 2;
                for (int g = 0; g < 60 && f.Move == m; g++) yield return 1; Game.ShowBoxes = false; Game.World.Entities.Clear();
            }
            Check(cells.Count == want, $"{id}: {want} attacks drawn"); var sheet = Image.CreateEmpty(600 * 5, 480 * 5, false, cells[0].GetFormat()); for (int i = 0; i < cells.Count; i++) sheet.BlitRect(cells[i], new(0, 0, 600, 480), new(i % 5 * 600, i / 5 * 480)); sheet.SavePng(Path.Combine(OutDir, $"strikes_{id}.png")); shots++;
        }
        Game.CloseUp = null; Game.PracticeStage = "practice_yard";
    }

    /// Seven moments of each move, one row a move. film:ethan,tilt_side,tilt_side< (the second one facing left)
    /// Writes data/bodies from the models. scripts/bodies.ps1 runs it.
    IEnumerable<int> WriteBodies(string who)
    {
        StageView.Studio = true; string dir = Path.Combine(ProjectSettings.GlobalizePath("res://"), "data", "bodies"); Directory.CreateDirectory(dir); int n = 0;
        foreach (var id in who == "" ? Main.Roster : who.Split(','))
        {
            Yard(id, id == "perfect_tom" ? "foxy" : "perfect_tom", 0, 7); yield return 8; File.WriteAllText(Path.Combine(dir, id + ".json"), Game.Views[0].Skeleton()); n++; yield return 1;
        }
        Check(n > 0, $"{n} skeletons written");
    }

    /// A dodge both ways, in twelve pictures each, with the camera standing still.
    IEnumerable<int> RollFilm(string who)
    {
        const int Wide = 520, Tall = 240, N = 12;
        foreach (var id in (who == "" ? "perfect_tom,luc,cal" : who).Split(','))
        {
            var cells = new List<Image>(); string other = id == "perfect_tom" ? "foxy" : "perfect_tom";
            foreach (int way in new[] { 1, -1 })
            {
                Yard(id, other, -1.9f * way, 9); Game.Ui.Hide(); Game.Overlay.Hide(); Game.World.PlatformsOn = false; Game.CloseUp = (new(0, 1.5f, 6.6f), new(0, 1.05f, 0)); yield return 30;
                var f = Game.World.Fighters[0]; f.Place(new(-1.9f * way, 0), 1); yield return 10; Send(Key.Q, true); yield return 1; float from = f.Pos.X; f.TestRoll(way); Send(Key.Q, false);
                for (int i = 0; i < N; i++)
                {
                    int cell = i;
                    RenderingServer.Singleton.Connect(RenderingServer.SignalName.FramePostDraw, Callable.From(() => { var im = GetViewport().GetTexture().GetImage(); int h = im.GetHeight() * 4 / 5, w = h * Wide / Tall; im = im.GetRegion(new((im.GetWidth() - w) / 2, im.GetHeight() / 10, w, h)); im.Resize(Wide, Tall, Image.Interpolation.Bilinear); if (cell >= 0) cells.Add(im); }), (uint)ConnectFlags.OneShot); yield return 3;
                }
                Check(MathF.Abs(MathF.Abs(f.Pos.X - from) - f.Rules.DodgeRollDistance * 21 / 22) < 0.03f, $"{id} rolls {MathF.Abs(f.Pos.X - from):0.00} m"); yield return 2;
            }
            var sheet = Image.CreateEmpty(4 * Wide, (cells.Count + 3) / 4 * Tall, false, cells[0].GetFormat()); for (int i = 0; i < cells.Count; i++) sheet.BlitRect(cells[i], new(0, 0, Wide, Tall), new(i % 4 * Wide, i / 4 * Tall));
            sheet.SavePng(Path.Combine(OutDir, $"roll_{id}.png")); shots++; Game.CloseUp = null;
        }
    }

    IEnumerable<int> Film(string what)
    {
        bool boxes = what.StartsWith("box+"); if (boxes) what = what[4..];
        var bits = what.Split(','); var id = bits[0]; var d = Game.Data.Fighters[id]; var cells = new List<Image>(); const int Wide = 340, Tall = 300;
        foreach (var slot in bits.Skip(1))
        {
            var m = d.Moves[slot.TrimEnd('<')]; int face = slot.EndsWith('<') ? -1 : 1; bool thrown = m.Id.StartsWith("throw") || m.Id == "pummel";
            Yard(id, id == "perfect_tom" ? "foxy" : "perfect_tom", 0, thrown ? 0.9f : 7); Game.Practice.Mode = DummyMode.Stand; Game.Ui.Hide(); if (!boxes) Game.Overlay.Hide(); Game.ShowBoxes = boxes; Game.CloseUp = (new(0.3f * face, 1.6f, 7.2f), new(0.3f * face, 1.3f, 0)); yield return 20;
            var f = Game.World.Fighters[0]; if (thrown) { if (face < 0) { Game.World.Fighters[1].Place(new(-0.9f, 0), 1); f.Place(new(0, 0), -1); } f.StartMove(d.Moves["grab"]); for (int g = 0; g < 40 && f.State != State.Holding; g++) yield return 1; } else f.Place(new(0, m.Id.StartsWith("air") ? 0.6f : 0), face);
            if (m.Id.StartsWith("air")) { f.Grounded = false; f.Set(State.Air); f.Vel = new(0, 5); }
            f.StartMove(m); int seen = 0; foreach (int want in new[] { m.Startup - 4, m.Startup - 1, m.Startup, m.Startup + 1, m.Startup + m.Active / 2 + 1, m.Startup + m.Active + 2, m.Startup + m.Active + m.Recovery / 2 })
            {
                int at = seen = Math.Max(seen + 1, want);      // a quick move has no frames that early
                for (int g = 0; g < 90 && f.MoveFrame < at && f.Move == m; g++) yield return 1;
                RenderingServer.Singleton.Connect(RenderingServer.SignalName.FramePostDraw, Callable.From(() => { var im = GetViewport().GetTexture().GetImage(); int h = im.GetHeight(), w = h * Wide / Tall; im = im.GetRegion(new((im.GetWidth() - w) / 2, 0, w, h)); im.Resize(Wide, Tall, Image.Interpolation.Bilinear); cells.Add(im); }), (uint)ConnectFlags.OneShot); yield return 1;
            }
            yield return 2;
        }
        var sheet = Image.CreateEmpty(7 * Wide, (cells.Count + 6) / 7 * Tall, false, cells[0].GetFormat()); for (int i = 0; i < cells.Count; i++) sheet.BlitRect(cells[i], new(0, 0, Wide, Tall), new(i % 7 * Wide, i / 7 * Tall));
        sheet.SavePng(Path.Combine(OutDir, $"film_{id}{(boxes ? "_box" : "")}.png")); shots++; Check(cells.Count == 7 * (bits.Length - 1), $"{id}: {bits.Length - 1} moves filmed"); Game.CloseUp = null; Game.ShowBoxes = false;
    }

    /// Large pictures of a model from the front, the side and behind. look:luc,cal for some of them.
    IEnumerable<int> Look(string who, bool face = false, bool yell = false, bool moods = false)
    {
        foreach (var id in who == "" ? Main.Roster : who.Split(','))
        {
            var cells = new List<Image>(); Yard(id, id == "perfect_tom" ? "foxy" : "perfect_tom", 0, 7); Game.Ui.Hide(); Game.Overlay.Hide(); Game.Views[0].R.Yell = yell; yield return 20;
            float eye = Game.Data.Fighters[id].Height * 0.86f; int turn = 0; foreach (var from in moods ? new Vector3[] { new(1.45f, eye + 0.05f, 0.95f), new(1.45f, eye + 0.05f, 0.95f), new(1.45f, eye + 0.05f, 0.95f) } : face ? new Vector3[] { new(1.75f, eye + 0.1f, 0.25f), new(1.25f, eye + 0.1f, 1.25f), new(0.1f, eye + 0.1f, 1.8f) } : [new(3.6f, 1.5f, 2.6f), new(0, 1.4f, 4.4f), new(-3.4f, 1.8f, 2.8f)])
            {
                if (moods) { Game.Views[0].R.Only = new[] { "shout", "hurt", "blink" }[turn++]; yield return 20; }
                Game.CloseUp = (from, face || moods ? new(0.05f, eye, 0) : new(0, 0.98f, 0)); yield return 3;
                RenderingServer.Singleton.Connect(RenderingServer.SignalName.FramePostDraw, Callable.From(() => { var im = GetViewport().GetTexture().GetImage(); int h = im.GetHeight(); cells.Add(im.GetRegion(new((im.GetWidth() - h) / 2, 0, h, h))); }), (uint)ConnectFlags.OneShot); yield return 2;
            }
            int n = cells[0].GetHeight(); var sheet = Image.CreateEmpty(n * 3, n, false, cells[0].GetFormat()); for (int i = 0; i < 3; i++) sheet.BlitRect(cells[i], new(0, 0, n, n), new(i * n, 0));
            sheet.SavePng(Path.Combine(OutDir, $"{(moods ? "mood" : yell ? "yell" : face ? "face" : "look")}_{id}.png")); shots++;
        }
        Game.CloseUp = null;
    }

    /// Every winning dance, eight pictures each.
    IEnumerable<int> Dances(string which)
    {
        // "dance" is everyone, "dance0" to "dance3" a quarter of them each, "dance:zogggy" one of them
        foreach (var id in which == "" ? Main.Roster : which[0] == ':' ? which[1..].Split(',') : Main.Roster.Where((_, i) => i % 4 == int.Parse(which)))
        {
            Yard(id, id == "perfect_tom" ? "foxy" : "perfect_tom", 0, 7); Game.Ui.Hide(); Game.Overlay.Hide(); yield return 20; Game.Views[0].Won = true; Game.CloseUp = (new(0, 1.5f, 5.2f), new(0, 1.15f, 0)); yield return 240;
            var cells = new List<Image>(); int gap = 34; for (int i = 0; i < 8; i++)
            {
                RenderingServer.Singleton.Connect(RenderingServer.SignalName.FramePostDraw, Callable.From(() => { var im = GetViewport().GetTexture().GetImage(); int h = im.GetHeight(); var r = im.GetRegion(new((im.GetWidth() - h) / 2, 0, h, h)); r.Resize(400, 400); cells.Add(r); }), (uint)ConnectFlags.OneShot); yield return gap;
            }
            Check(cells.Count == 8 && Game.Views[0].F.State == State.Idle, id + " dances");
            var sheet = Image.CreateEmpty(3200, 400, false, cells[0].GetFormat()); for (int i = 0; i < cells.Count; i++) sheet.BlitRect(cells[i], new(0, 0, 400, 400), new(i * 400, 0)); sheet.SavePng(Path.Combine(OutDir, $"dance_{id}.png")); shots++;
        }
        Game.CloseUp = null;
    }

    /// Every emote of some fighters, a row of pictures each: emotes:cal,glug
    IEnumerable<int> EmoteSheets(string who)
    {
        foreach (var id in who.Split(','))
        {
            var cells = new List<Image>(); Yard(id, id == "perfect_tom" ? "foxy" : "perfect_tom", 0, 9); Game.Ui.Hide(); Game.Overlay.Hide(); Game.CloseUp = (new(0, 1.5f, 5.2f), new(0, 1.15f, 0)); yield return 20; var v = Game.Views[0]; var all = Game.Emotes(id); Key[] keys = [Key.Key1, Key.Key2, Key.Key3, Key.Key4];
            for (int e = 0; e < 4; e++)
            {
                foreach (var x in Tap(keys[e])) yield return x; yield return 2; Check(v.Emoting && v.F.State == State.Idle, $"{id}: {all[e].Name}, {all[e].Seconds:0.0}s"); int gap = (int)(MathF.Min(all[e].Seconds, 7) * 60 / 9); yield return 8;
                for (int i = 0; i < 8; i++) { int want = cells.Count + 1; RenderingServer.Singleton.Connect(RenderingServer.SignalName.FramePostDraw, Callable.From(() => { var im = GetViewport().GetTexture().GetImage(); int h = im.GetHeight(); var r = im.GetRegion(new((im.GetWidth() - h) / 2, 0, h, h)); r.Resize(300, 300); cells.Add(r); }), (uint)ConnectFlags.OneShot); while (cells.Count < want) yield return 1; yield return gap; }
                Send(Key.D, true); yield return 4; Send(Key.D, false); yield return 6; Check(!v.Emoting, "moving ends it"); v.F.Place(new(0, 0), 1); yield return 25;
            }
            var sheet = Image.CreateEmpty(2400, 1200, false, cells[0].GetFormat()); for (int i = 0; i < cells.Count; i++) sheet.BlitRect(cells[i], new(0, 0, 300, 300), new(i % 8 * 300, i / 8 * 300)); sheet.SavePng(Path.Combine(OutDir, $"emotes_{id}.png")); shots++;
        }
        Game.CloseUp = null;
    }

    /// Fight chosen with the mouse or Enter, then played with controllers only.
    IEnumerable<int> Joining()
    {
        yield return 20; for (int i = 0; i < 3; i++) Controls.Fake.Add(i);
        foreach (var x in Tap(Key.Enter)) yield return x; Check(Game.Screens.Page == Page.Select, "Enter opens Champion Selection"); yield return 5;
        foreach (var x in TapPad(0, JoyButton.A)) yield return x; Check(Game.Slots[0].On && Game.Slots[0].Device == 2 && !Game.Slots[1].On, "the first controller becomes player 1");
        foreach (var x in TapPad(1, JoyButton.A)) yield return x; foreach (var x in TapPad(2, JoyButton.A)) yield return x;
        Check(Game.Slots.Take(3).Select(s => s.Device).SequenceEqual([2, 3, 4]) && !Game.Slots[3].On, "the next two are players 2 and 3");
        var was = Enumerable.Range(0, 3).Select(i => Game.Screens.CellNow(i)).ToArray();
        for (int i = 0; i < 3; i++) { Stick(i, 1, 0); yield return 3; Stick(i, 0, 0); yield return 3; }
        Check(Enumerable.Range(0, 3).All(i => Game.Screens.CellNow(i) != was[i]), "all three markers move"); yield return 40; Shot("join"); yield return 5;
        Game.ToMenu(); foreach (var s in Game.Slots) { s.On = s.Ready = false; s.Device = -1; } yield return 10;
        foreach (var x in Tap(Key.Enter)) yield return x; int cell = Game.Screens.CellNow(0); Stick(0, 1, 0); yield return 3; Stick(0, 0, 0); yield return 3;
        Check(Game.Slots[0].Open && Game.Screens.CellNow(0) == cell, "only moving the stick takes nothing");
        foreach (var x in TapPad(0, JoyButton.X)) yield return x; Check(Game.Slots[0].Device == 2, "X, attack in a fight, takes a place too");
        foreach (var x in TapPad(0, JoyButton.B)) yield return x; Check(Game.Screens.Page == Page.Main, "and B goes back");
        foreach (var x in Couch()) yield return x;
    }

    string Places() => string.Join(", ", Game.Slots.Where(s => s.On).Select(s => $"{(s.Cpu > 0 ? "CPU" : s.Open ? "open" : s.Device.ToString())}{(s.Ready ? "+" : "")}"));
    void Nobody() { Game.ToMenu(); foreach (var s in Game.Slots) { s.On = s.Ready = s.Loose = false; s.Cpu = 0; s.Device = -1; s.Fighter = "perfect_tom"; } }

    /// Two people on one keyboard and two on controllers, set up in several ways.
    IEnumerable<int> Couch()
    {
        int tom = Array.IndexOf(Main.Roster, "perfect_tom"); void Is(string want, string what) => Check(Places() == want, $"{what} ({Places()})"); IEnumerable<int> Press(int box, string label) { var r = Game.Screens.ButtonIn(box, label); Check(r.Size.X > 0, $"box {box + 1} has {label}"); return ClickOn(r); }
        // All with the mouse first, then everyone presses attack
        Nobody(); yield return 10; foreach (var x in ClickOn(Game.Screens.FightButton)) yield return x; yield return 40; Is("open", "the mouse opens it with player 1 waiting"); Shot("couch_1_open"); yield return 3;
        for (int i = 1; i < 4; i++) { foreach (var x in Press(i, "Person")) yield return x; yield return 20; } Is("open, open, open, open", "four people, nobody on any controls yet"); Shot("couch_2_four_waiting"); yield return 3;
        foreach (var x in Tap(Key.L)) yield return x; foreach (var x in TapPad(1, JoyButton.A)) yield return x; foreach (var x in Tap(Key.G)) yield return x; foreach (var x in TapPad(0, JoyButton.X)) yield return x; Is("1, 3, 0, 2", "places go in the order people press attack");
        foreach (var x in Presses(Key.Right, Key.D, Key.D)) yield return x; Stick(0, 1, 0); yield return 3; Stick(0, 0, 0); yield return 3; yield return 30; Shot("couch_3_claimed"); yield return 3; Is("1, 3, 0, 2", "moving changes nobody's place"); Check(Game.Screens.CellNow(0) == tom + 1 && Game.Screens.CellNow(2) == tom + 2 && Game.Screens.CellNow(1) == tom, "each only moves their own marker");
        foreach (var x in Presses(Key.L, Key.G)) yield return x; for (int i = 0; i < 2; i++) foreach (var x in TapPad(i, JoyButton.A)) yield return x; Is("1+, 3+, 0+, 2+", "everyone picks");
        Game.StartMatch("village_fete"); yield return 230; Send(Key.K, true); yield return 8; Check(!Game.World.Fighters[0].Grounded && Game.World.Fighters.Skip(1).All(f => f.Grounded), "the arrow side is player 1 in the fight"); Send(Key.K, false); yield return 60; Send(Key.F, true); yield return 8; Check(!Game.World.Fighters[2].Grounded && Game.World.Fighters[0].Grounded, "and WASD is player 3"); Send(Key.F, false);
        Game.ToMenu(); Game.Screens.Go(Page.Select); yield return 20; Is("1, 3, 0, 2", "the next game keeps everyone's places");
        // Somebody wants other controls
        foreach (var x in Press(0, "Change controls")) yield return x; Is("open, 3, 0, 2", "Change controls lets go of one place only"); foreach (var x in Tap(Key.L)) yield return x; Is("1, 3, 0, 2", "and attack takes it again"); foreach (var x in TapPad(2, JoyButton.A)) yield return x; Is("1, 3, 0, 2", "a fifth person can't push in");
        Game.FakePad(1, false); yield return 3; Is("1, open, 0, 2", "a controller that drops out leaves its place waiting"); Game.FakePad(1, true); foreach (var x in TapPad(1, JoyButton.A)) yield return x; Is("1, 3, 0, 2", "and takes it again");
        // The mouse picks the fighters, a person and a computer player change places, and the match waits until the people are there
        Nobody(); yield return 10; foreach (var x in ClickOn(Game.Screens.FightButton)) yield return x; yield return 20; foreach (var x in ClickOn(Game.Screens.CellAt(3))) yield return x; foreach (var x in ClickOn(Game.Screens.CellAt(4))) yield return x; Is("open+", "clicking again changes the same fighter"); Check(Game.Slots[0].Fighter == Main.Roster[4], "to the last one clicked");
        foreach (var x in Press(1, "Computer")) yield return x; foreach (var x in ClickOn(Game.Screens.CellAt(5))) yield return x; Is("open+, CPU+", "a computer player"); foreach (var x in Tap(Key.Enter)) yield return x; Check(Game.Screens.Page == Page.Select, "it waits for player 1 to press attack"); yield return 30; Shot("couch_4_waiting"); yield return 3;
        foreach (var x in Press(1, "Make person")) yield return x; Is("open+, open+", "a computer player becomes a person"); foreach (var x in Press(0, "Make computer")) yield return x; Is("CPU+, open+", "and a person a computer player"); foreach (var x in Press(0, "Make person")) yield return x;
        foreach (var x in Tap(Key.G)) yield return x; foreach (var x in Tap(Key.L)) yield return x; Is("0+, 1+", "two people on one keyboard, with the fighters already picked"); Check(Game.Slots[1].Fighter == Main.Roster[5], "and they keep them"); foreach (var x in Tap(Key.G)) yield return x; Check(Game.Screens.Page == Page.Stage, "attack goes on to the stages");
        // Keys only, before anybody has said which side they are on
        foreach (bool right in new[] { false, true })
        {
            var (go, down, atk) = right ? (Key.Right, Key.Down, Key.L) : (Key.D, Key.S, Key.G); Nobody(); yield return 10; foreach (var x in Presses(Key.Enter, go, go, Key.Enter)) yield return x; Is("open+", "Enter picks for the waiting place"); Check(Game.Slots[0].Fighter == Main.Roster[tom + 2], "the one the arrows or WASD moved to");
            foreach (var x in Presses(down, Key.Enter, go, Key.Enter)) yield return x; Is("open+, CPU+", "and adds a computer player"); foreach (var x in Tap(atk)) yield return x; Is((right ? "1" : "0") + "+, CPU+", "then attack takes the place"); foreach (var x in Tap(Key.Enter)) yield return x; Check(Game.Screens.Page == Page.Stage, "and Enter goes on");
        }
        // Without adding boxes first: each just presses attack
        Nobody(); yield return 10; foreach (var x in Presses(Key.Enter, Key.G, Key.L)) yield return x; for (int i = 0; i < 2; i++) foreach (var x in TapPad(i, JoyButton.A)) yield return x; Is("0, 1, 2, 3", "everyone can simply press attack");
        // Somebody alone who adds a second person with their own keys
        Nobody(); yield return 10; foreach (var x in Presses(Key.G, Key.G, Key.G, Key.G)) yield return x; Is("0+, open", "a player can add a person"); foreach (var x in Tap(Key.L)) yield return x; Is("0+, 1", "who then takes the place"); Nobody(); yield return 5;
    }

    /// The direction pad does emotes or moves, as the option says, and a hit ends an emote.
    IEnumerable<int> EmotePads()
    {
        Yard("cal", "luc", 0, 1.2f); Controls.Fake.Add(0); Game.Playing[0].Device = 2; yield return 20; var v = Game.Views[0]; float x = v.F.Pos.X;
        foreach (var b in new[] { JoyButton.DpadUp, JoyButton.DpadLeft, JoyButton.DpadRight, JoyButton.DpadDown }) { foreach (var y in TapPad(0, b)) yield return y; yield return 12; Check(v.Emoting && MathF.Abs(v.F.Pos.X - x) < 0.01f && v.F.State == State.Idle, $"{b} does an emote and nobody moves"); }
        Stick(0, 1, 0); yield return 4; Stick(0, 0, 0); yield return 2; Check(!v.Emoting, "the stick ends it"); yield return 30;
        Game.Keys.PadEmotes = false; x = v.F.Pos.X; Pad(0, JoyButton.DpadRight, true); yield return 15; Pad(0, JoyButton.DpadRight, false); yield return 10; Check(!v.Emoting && v.F.Pos.X > x + 0.2f, "set to Moves, it walks"); Game.Keys.PadEmotes = true;
        v.F.Place(new(0, 0), 1); yield return 20; foreach (var y in TapPad(0, JoyButton.DpadUp)) yield return y; yield return 10; bool on = v.Emoting; v.F.Damage = 0; Pad(0, JoyButton.X, true); yield return 2; Pad(0, JoyButton.X, false); yield return 3; Check(on && !v.Emoting, "an attack ends it at once"); Shot("emote_pad"); yield return 3;
    }

    /// A wireless controller that goes silent with the stick held must let go and pause, one that is only held steady must not, and one that comes back under another number still works.
    IEnumerable<int> Dropout()
    {
        Yard("foxy", "luc", 0, 1.2f); Controls.Fake.Add(0); Game.Playing[0].Device = 2; yield return 20; var f = Game.Views[0].F; var k = Game.Keys;
        // As a real one does: tiny changes all the time while it is held, first one way, then the other
        for (int s = 0; s < 6; s++) for (int i = 0; i < 100; i++) { Stick(0, (s % 2 == 0 ? 0.9f : -0.9f) + i % 5 * 0.004f, 0.01f * (i % 3)); yield return 1; }
        Check(k.SilentAfter(0) == 12, $"learnt: silent after {k.SilentAfter(0)} frames"); Check(Game.Screens.Page == Page.None, "ordinary play never pauses");
        Stick(0, 0, 0); f.Place(new(0, 0), 1); yield return 30; for (int i = 0; i < 20; i++) { Stick(0, 0.9f + i % 5 * 0.004f, 0); yield return 1; } Pad(0, JoyButton.A, true); yield return 2; float x = f.Pos.X; int t = 0; while (Game.Screens.Page == Page.None && t < 200) { t++; yield return 1; }
        Check(t < 20 && Game.Screens.Page == Page.Pause && Game.Screens.LostPad == 2, $"silent in the middle of a run: paused after {t} frames, {MathF.Abs(f.Pos.X - x):0.0} m further"); Check(k.Read(2).Equals(default(InputFrame)), "nothing is held any more"); yield return 5; Shot("dropout"); yield return 3;
        Stick(0, 0.5f, 0.1f); yield return 2; Stick(0, 0, 0); Pad(0, JoyButton.A, false); yield return 3; Check(Game.Screens.LostPad == -2, "it answers again"); foreach (var y in TapPad(0, JoyButton.Start)) yield return y; yield return 5; Check(Game.Screens.Page == Page.None, "Start carries on");
        x = f.Pos.X; for (int i = 0; i < 20; i++) { Stick(0, -0.9f + i % 5 * 0.004f, 0); yield return 1; } Check(f.Pos.X < x - 0.3f, "and it works again"); Stick(0, 0, 0); yield return 10;
        // One that reports nothing while it is held still never trips it
        Game.FakePad(0, false); Game.Screens.Go(Page.None); Game.FakePad(0, true); yield return 5; f.Place(new(0, 0), 1);
        for (int s = 0; s < 12; s++) { Stick(0, s % 2 == 0 ? 1 : -1, 0); yield return 55; } Check(Game.Screens.Page == Page.None && k.SilentAfter(0) is 0 or > 200, $"a controller that is steady by nature is left alone ({k.SilentAfter(0)})"); Stick(0, 0, 0); yield return 5;
        // Lost and back as another number
        Game.FakePad(0, false); yield return 5; Check(Game.Screens.Page == Page.Pause && Game.Screens.LostPad == 2, "a lost connection pauses"); Controls.Fake.Add(1); foreach (var y in TapPad(1, JoyButton.A)) yield return y; Check(Game.Playing[0].Device == 3 && Game.Screens.Page == Page.Pause, "back under another number, it takes its place again");
        foreach (var y in TapPad(1, JoyButton.Start)) yield return y; yield return 5; x = f.Pos.X; Stick(1, 1, 0); yield return 25; Check(Game.Screens.Page == Page.None && f.Pos.X > x + 0.3f, "and moves its fighter"); Stick(1, 0, 0); yield return 5;
    }

    IEnumerable<int> ClickOn(Rect2 r)
    {
        Game.Screens.ClickAt(r.GetCenter()); yield return 5;      // a mouse event loses its mark on the way through the window, so this goes straight to the menu
    }

    /// One person on the keyboard and mouse and a friend on a controller, every way round.
    IEnumerable<int> Mixed()
    {
        yield return 20; string Who() => string.Join(", ", Game.Slots.Where(s => s.On).Select(s => $"{(s.Cpu > 0 ? "CPU" : s.Open ? "nobody" : s.Device < 2 ? "keyboard" : "controller")} {(s.Ready ? "ready" : "choosing")}"));
        foreach (bool early in new[] { true, false }) foreach (string how in new[] { "mouse", "enter", "left keys", "right keys" })
        {
            Game.ToMenu(); foreach (var s in Game.Slots) { s.On = s.Ready = s.Loose = false; s.Cpu = 0; s.Device = -1; } Controls.Fake.Clear(); if (early) Controls.Fake.Add(0); yield return 10; string name = $"{how}, controller {(early ? "there first" : "plugged in later")}";
            if (how == "mouse") foreach (var x in ClickOn(Game.Screens.FightButton)) yield return x; else foreach (var x in Tap(Key.Enter)) yield return x;
            Check(Game.Screens.Page == Page.Select, name + ": Champion Selection opens"); yield return 20;
            if (how is "mouse" or "enter") { foreach (var x in ClickOn(Game.Screens.CellAt(2))) yield return x; foreach (var x in Tap(Key.G)) yield return x; }
            else { foreach (var x in Tap(how == "left keys" ? Key.D : Key.Right)) yield return x; foreach (var x in Tap(how == "left keys" ? Key.G : Key.L)) yield return x; foreach (var x in Tap(how == "left keys" ? Key.G : Key.L)) yield return x; }
            Check(Game.Slots[0].Ready && Game.Slots[0].Device < 2, name + ": the keyboard has player 1"); if (!early) Controls.Fake.Add(0); yield return 10; string pick = Game.Slots[0].Fighter;
            Stick(0, 1, 0); yield return 3; Stick(0, 0, 0); yield return 3; foreach (var x in TapPad(0, JoyButton.A)) yield return x; Check(Who() == "keyboard ready, controller choosing", $"{name}: the friend joins as player 2 ({Who()})");
            Stick(0, 1, 0); yield return 3; Stick(0, 0, 0); yield return 3; foreach (var x in TapPad(0, JoyButton.A)) yield return x; Check(Who() == "keyboard ready, controller ready" && Game.Slots[0].Fighter == pick, $"{name}: and picks their own fighter ({Who()})");
            if (early && how == "mouse") { yield return 30; Shot("mixed_ready"); yield return 3; }
            Game.StartMatch("village_fete"); yield return 230; float a = Game.World.Fighters[0].Pos.X, b = Game.World.Fighters[1].Pos.X; Stick(0, -1, 0); yield return 25; Stick(0, 0, 0); yield return 5;
            Check(Game.World.Fighters[1].Pos.X < b - 0.3f && MathF.Abs(Game.World.Fighters[0].Pos.X - a) < 0.05f, $"{name}: the controller moves only player 2"); a = Game.World.Fighters[0].Pos.X; var k = how == "right keys" ? Key.Right : Key.D; Send(k, true); yield return 25; Send(k, false); yield return 5; Check(Game.World.Fighters[0].Pos.X > a + 0.3f, $"{name}: the keyboard moves player 1");
        }
        // The friend is quicker, or opened the game: whoever then uses the mouse is somebody else
        foreach (bool opened in new[] { false, true })
        {
            Game.ToMenu(); foreach (var s in Game.Slots) { s.On = s.Ready = s.Loose = false; s.Cpu = 0; s.Device = -1; } yield return 10; if (opened) foreach (var x in TapPad(0, JoyButton.A)) yield return x; else { foreach (var x in Tap(Key.Enter)) yield return x; foreach (var x in TapPad(0, JoyButton.A)) yield return x; }
            yield return 5; foreach (var x in ClickOn(Game.Screens.CellAt(3))) yield return x; Check(Who() == "controller choosing, nobody ready", $"controller first: the mouse picks for player 2 ({Who()})");
            foreach (var x in TapPad(0, JoyButton.A)) yield return x; foreach (var x in Tap(Key.L)) yield return x; Check(Who() == "controller ready, keyboard ready", $"and the controller for player 1 ({Who()})");
        }
        // Alone on a controller, the mouse can still set up a computer player
        Game.ToMenu(); foreach (var s in Game.Slots) { s.On = s.Ready = s.Loose = false; s.Cpu = 0; s.Device = -1; } yield return 10; foreach (var x in TapPad(0, JoyButton.A)) yield return x; yield return 5; foreach (var x in TapPad(0, JoyButton.A)) yield return x;
        yield return 40; foreach (var x in ClickOn(Game.Screens.ButtonIn(1, "Computer"))) yield return x; foreach (var x in ClickOn(Game.Screens.CellAt(4))) yield return x; Check(Who() == "controller ready, CPU ready", $"alone on a controller, the mouse adds a computer player ({Who()})");
    }

    /// Three people vote for different stages, then time runs out on two of them. After that, one person changes sides of the keyboard.
    IEnumerable<int> Voting()
    {
        for (int i = 0; i < 3; i++) Controls.Fake.Add(i);
        for (int round = 0; round < 2; round++)
        {
            for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; s.On = s.Ready = i < 3; s.Cpu = 0; s.Device = i + 2; s.Fighter = Main.Roster[i]; }
            Game.Screens.Go(Page.Select); for (int i = 0; i < 3; i++) Game.Slots[i].Ready = true; yield return 5; foreach (var x in TapPad(0, JoyButton.Start)) yield return x; Check(Game.Screens.Page == Page.Stage, "the vote opens"); yield return 20;
            if (round == 0)
            {
                foreach (var x in TapPad(0, JoyButton.A)) yield return x; foreach (var x in TapPad(1, JoyButton.A)) yield return x; Shot("vote_1"); yield return 5; foreach (var x in TapPad(2, JoyButton.A)) yield return x;
                for (int g = 0; g < 60 && !Game.Screens.Drawing; g++) yield return 1; Check(Game.Screens.Drawing, "the draw starts once everyone is in"); yield return 40; Shot("vote_2_draw"); yield return 85; Shot("vote_3_won"); yield return 5;
            }
            else
            {
                Stick(2, 0, -1); yield return 3; Stick(2, 0, 0); yield return 3; int left = Game.Screens.VoteNow.left; Check(left is > 800 and < 900, "fifteen seconds to vote");
                yield return left + 5; Check(Game.Screens.Drawing, "time runs out and the draw goes ahead");
            }
            int ticket = Game.Screens.VoteNow.ticket, stage = Game.Screens.VoteNow.stage; Check(round == 0 ? ticket == stage && ticket is >= 0 and <= 2 : ticket == Main.StageIds.Length, $"a vote that was cast wins ({ticket})");
            for (int g = 0; g < 200 && Game.Mode != Mode.Fight; g++) yield return 1; Check(Game.Mode == Mode.Fight && Game.StageId == Main.StageIds[stage], "and the match starts there"); yield return 20; Game.ToMenu(); yield return 10;
        }
        foreach (bool shared in new[] { false, true })
        {
            for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; s.On = s.Ready = i < 2; s.Cpu = i == 1 && !shared ? 1 : 0; s.Device = i == 0 ? 0 : shared ? 1 : -1; }
            Game.StartMatch("village_fete"); yield return 230; foreach (var x in Presses(Key.Left, Key.Right, Key.Left, Key.Right)) yield return x; yield return 2;
            Check(Game.Slots[0].Device == 0, shared ? "two people on the keyboard are never moved" : "pressing the other side never moves anybody in a fight");
            Game.ToMenu(); yield return 10;
        }
        Yard("cal", "luc", 0, 4); yield return 20; foreach (var x in Presses(Key.Left, Key.Right, Key.Left, Key.Right)) yield return x; yield return 2; Check(Game.Slots[0].Device == 1, "in training, where nobody has chosen a side, the controls still follow you"); Game.ToMenu(); Game.Screens.Go(Page.Select); yield return 3; Check(Game.Slots[0].Open && Game.Slots[1].Device == 1, "and that never leaves two places on the same keys"); Game.ToMenu(); yield return 5;
    }

    /// Perfect Tom's down air, both ways round, from the windup to the landing, and onto somebody.
    IEnumerable<int> Knife()
    {
        foreach (int face in new[] { 1, -1 })
        {
            Yard("perfect_tom", "foxy", 0, 1.5f); Game.Practice.Mode = DummyMode.Stand; Game.CloseUp = (new(0.9f, 2.4f, 10.0f), new(0.9f, 2.3f, 0)); yield return 20; var f = Game.World.Fighters[0]; f.Place(new(face > 0 ? 1.4f : 0, 4.2f), face); f.StartMove(f.Def.Moves["air_down"]);
            int n = 0; foreach (int at in new[] { 5, 10, 14, 19 }) { while (f.MoveFrame < at && f.State == State.Attack) yield return 1; Shot($"knife_{(face > 0 ? "r" : "l")}_{++n}"); yield return 1; }
            yield return 60; Check(face < 0 || Game.World.Fighters[1].Damage > 0, "it hits somebody underneath");
        }
    }

    /// The tutorial from the main menu to the end: pictures of the prompts on the keyboard and on a controller.
    IEnumerable<int> Lessons()
    {
        Controls.Fake.Add(0); Shot("lesson_0_menu"); yield return 3; foreach (var x in Tap(Key.S)) yield return x; foreach (var x in Tap(Key.S)) yield return x; foreach (var x in Tap(Key.S)) yield return x; foreach (var x in Tap(Key.G)) yield return x;
        Check(Game.Screens.Page == Page.Learn, "the main menu opens the tutorial"); while (Game.Screens.LearnPick != 0) foreach (var x in Tap(Key.D)) yield return x; yield return 20; Shot("lesson_1_pick"); yield return 4; foreach (var x in Tap(Key.G)) yield return x;
        Check(Game.Lesson != null && Game.Slots[0].Fighter == Main.Roster[0] && Game.Slots[0].Device == 0, "it starts with that fighter, on that keyboard side"); yield return 40;
        Check(Game.Lesson!.At == 0, "it waits"); Shot("lesson_2_run"); yield return 3; Send(Key.D, true); for (int g = 0; g < 60 && Game.Lesson.Praise == 0; g++) yield return 1; Send(Key.D, false); Check(Game.Lesson.Praise > 0, "running moves it on"); Shot("lesson_3_nice"); yield return 80;
        Check(Game.Lesson.At == 1, "the next prompt comes"); foreach (var x in Tap(Key.G)) yield return x; yield return 8; Shot("lesson_4_wrong"); yield return 3; Check(Game.Lesson.At == 1 && Game.Lesson.Instead != "", "the wrong move says so and stays"); yield return 40;
        foreach (int to in new[] { 4, 5, 8, 11, 13, 21, 26, 27, 28 })
        {
            if (to == 11) Game.Slots[0].Device = 2;
            Game.World.Fighters[0].Place(new(0, 0), 1); Game.World.Fighters[0].Set(State.Idle); Game.Lesson.Jump(to); yield return 45; Shot($"lesson_p{to}"); yield return 3; Check(Game.Lesson.At == to, Game.Lesson.Now.Title);
        }
        Game.World.Fighters[1].Place(new(Game.World.Stage.BlastRight - 0.4f, 2), 1); Game.World.Fighters[1].Vel = new(30, 0);
        for (int g = 0; g < 300 && Game.Screens.Page != Page.Learned; g++) yield return 1; Check(Game.Screens.Page == Page.Learned, "knocking the bot off finishes it"); yield return 30; Shot("lesson_9_done"); yield return 4;
        foreach (var x in TapPad(0, JoyButton.A)) yield return x; Check(Game.Screens.Page == Page.Learn && Game.Lesson == null, "and offers another fighter"); yield return 3;
    }

    /// Light attacks light up, a tilt comes off the right stick, and a fast fall comes from a press on the way up.
    IEnumerable<int> Flashes()
    {
        Controls.Fake.Add(0); int n = 0;
        foreach (var (who, id) in new[] { ("perfect_tom", "jab1"), ("cal", "tilt_side"), ("foxy", "air_neutral"), ("bonk", "tilt_up"), ("ajay", "air_forward"), ("luc", "tilt_down"), ("gog", "dash_attack"), ("james", "air_back") })
        {
            Yard(who, "perfect_tom", 0, 5); yield return 15; var f = Game.World.Fighters[0]; if (id.StartsWith("air_")) f.Place(new(0, 2), 1); var m = f.Def.Moves[id]; f.StartMove(m); int at = m.Startup + 2 + m.Hits.Min(h => h.From); while (f.MoveFrame < at && f.State == State.Attack) yield return 1; Shot($"flash_{++n}"); yield return 2;
        }
        foreach (bool tilts in new[] { false, true })
        {
            Yard("cal", "perfect_tom", 0, 5); Game.Slots[0].Device = 2; Game.Prefs.StickTilts = tilts; Game.GiveControls([Game.Slots[0]]); yield return 15; Feed(new InputEventJoypadMotion { Device = 0, Axis = JoyAxis.RightX, AxisValue = 1 }); yield return 3; Check(Game.World.Fighters[0].Move?.Id == (tilts ? "tilt_side" : "smash_side"), $"right stick set to {(tilts ? "tilts" : "smashes")}: {Game.World.Fighters[0].Move?.Id}"); Feed(new InputEventJoypadMotion { Device = 0, Axis = JoyAxis.RightX, AxisValue = 0 }); yield return 60;
        }
        Game.Prefs.StickTilts = false; Game.GiveControls([Game.Slots[0]]); Yard("cal", "perfect_tom", 0, 5); yield return 10; Send(Key.F, true); yield return 12; foreach (var x in Tap(Key.S)) yield return x; Send(Key.F, false); int g = 0; while (!Game.World.Fighters[0].FastFalling && g++ < 30) yield return 1; Check(g < 14, $"a tap of down on the way up falls fast after {g} frames");
        Game.ToMenu(); Game.Screens.Go(Page.Options); yield return 10; Shot("flash_9_options"); yield return 3;
    }

    /// Bonk's timed charge, let go in each colour.
    IEnumerable<int> Homer()
    {
        foreach (var (hold, what) in new[] { (12, "soon"), (30, "nearly"), (43, "perfect"), (60, "late") })
        {
            Yard("bonk", "perfect_tom", 0, 1.3f, 30); yield return 30; var a = Game.World.Fighters[0]; float was = Game.World.Fighters[1].Damage;
            Send(Key.H, true); while (a.ChargeFrames < hold && a.State == State.Attack || a.State != State.Attack && a.Frame < 90) yield return 1; Check(a.Charging, what + ": holding it"); Shot($"homer_{what}_1"); yield return 1; Send(Key.H, false);
            for (int t = 0; t < 40 && Game.World.Fighters[1].Damage == was; t++) yield return 1; yield return 3; Shot($"homer_{what}_2"); Check(Game.World.Fighters[1].Damage > was, $"{what}: {Game.World.Fighters[1].Damage - was:0.0}%"); Check(Game.Overlay.Pops.Newest == "HOME RUN!" == (what == "perfect"), what + ": the right word"); yield return 60;
        }
    }

    /// The shield on all three stages, at rest, moving, just hit and nearly used up.
    IEnumerable<int> ShieldLook()
    {
        foreach (var stage in Main.StageIds.Take(Main.Arenas))
        {
            Game.Slots[0] = new() { On = true, Fighter = "perfect_tom", Device = 0, Ready = true }; Game.Slots[1] = new() { On = true, Fighter = "luc", Device = 1, Ready = true }; Game.Slots[2] = new(); Game.Slots[3] = new(); Game.StartMatch(stage); yield return 230;
            Send(Key.R, true); yield return 12; Check(Game.World!.Fighters[0].Shielding, "shield is up"); Shot($"shield_{stage}_1"); yield return 7; Shot($"shield_{stage}_2"); yield return 60; Shot($"shield_{stage}_3"); yield return 2; Send(Key.R, false); yield return 20;
        }
    }

    /// Champion Selection with nobody, one, two and four people, and the picking animation frame by frame.
    IEnumerable<int> Select()
    {
        yield return 20; foreach (var x in Presses(Key.G, Key.G)) yield return x; yield return 40; Shot("select_1_alone"); yield return 3;
        Controls.Fake.Add(0); Controls.Fake.Add(1); yield return 50; Shot("select_2_controllers_found"); yield return 3;
        foreach (var x in TapPad(0, JoyButton.A)) yield return x; yield return 4; Shot("select_3_joining"); yield return 50;
        Stick(0, 1, 0); yield return 3; Stick(0, 0, 0); yield return 30; Shot("select_4_two"); yield return 3;
        Send(Key.G, true); yield return 1; Send(Key.G, false); foreach (int t in new[] { 3, 4, 4, 5, 7, 12 }) { yield return t; Shot($"select_5_pick_{clockShots++}"); }
        yield return 50; Shot("select_6_picked"); yield return 3; Check(Game.Slots[0].Ready, "picked");
        foreach (var x in TapPad(1, JoyButton.A)) yield return x; foreach (var x in Tap(Key.L)) yield return x; yield return 40;
        foreach (var x in Tap(Key.Left)) yield return x; foreach (var x in Tap(Key.L)) yield return x; for (int d = 0; d < 2; d++) { Stick(d, 0, -1); yield return 3; Stick(d, 0, 0); yield return 8; foreach (var x in TapPad(d, JoyButton.A)) yield return x; }
        yield return 4; Shot("select_7_all_ready"); yield return 100; Shot("select_8_four"); Check(Game.Slots.All(s => s.Ready), "all four picked"); yield return 5;
    }
    int clockShots;

    /// Presses past the finish screen, as somebody in a hurry would.
    int waited;
    bool AtResults() { if (Game.Screens.Page == Page.Finish) { if (++waited > 225) Game.Screens.Press(new(0, Nav.Ok)); } else waited = 0; return Game.Screens.Page == Page.Results; }

    /// Real fights between computer players, hurried along, and then the whole finish screen: 2, 3 and 4 players, and teams.
    IEnumerable<int> Finishes()
    {
        (string[] who, bool teams, string stage)[] fights = [(["ajay", "luc"], false, "village_fete"), (["bonk", "glug", "mr_pog"], false, "snowy_mountain"), (["james", "gog", "foxy", "cal"], false, "night_dockyard"), (["perfect_tom", "arun", "freddy", "ajay"], true, "village_fete")];
        int n = 0;
        foreach (var (who, teams, stage) in fights)
        {
            n++; Game.Prefs.Lives = 2; Game.Prefs.Teams = teams;
            for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; s.On = s.Ready = i < who.Length; s.Alt = false; s.Device = -1; s.Cpu = 6 + i % 3; if (i < who.Length) s.Fighter = who[i]; s.Team = i % 2; }
            Game.StartMatch(stage); for (int g = 0; g < 4000 && Game.Match!.Phase != Phase.Over; g++) { Game.Hurry(40); yield return 1; }
            Check(Game.Match!.Phase == Phase.Over, $"fight {n} ends after {Game.Match.World.Tick} steps"); var watch = System.Diagnostics.Stopwatch.StartNew(); double worst = 0, opening = 0; bool drew = false; int clips = 0; bool was = false;
            for (int g = 0; g < 300 && Game.Screens.Page != Page.Finish; g++) yield return 1; Check(Game.Screens.Page == Page.Finish, "the finish screen opens"); int shots = 0; watch.Restart();
            for (int t = 0; t < 2800 && Game.Screens.Page == Page.Finish; t++)
            {
                if (t == 1) opening = watch.Elapsed.TotalMilliseconds; if (t > 3 && !drew) worst = Math.Max(worst, watch.Elapsed.TotalMilliseconds); drew = false; watch.Restart(); if (Game.ClipPlaying && !was) clips++; was = Game.ClipPlaying;
                if (t is 8 or 30 or 80 or 150 or 210 or 300 or 380 or 470 or 520 or 640) { Shot($"finish_{n}_{shots++}"); drew = true; }
                yield return 1; if (drew) { yield return 1; }
            }
            Check(Game.ClipCount > 0 && Game.ClipsHonest, $"{Game.ClipCount} knockouts replay exactly as they happened"); Check(clips >= Game.ClipCount, $"all of them were shown ({clips})"); Check(Game.Screens.Page == Page.Results, "the results follow by themselves"); GD.Print($"      opening {opening:0} ms, then the longest frame {worst:0} ms");
            yield return 40; if (n == 1) { Shot("finish_results"); yield return 3; } Game.ToMenu(); yield return 5;
        }
    }

    /// Bonk's bat has to stay clear of his face: choosing, ready, standing, walking and running, in both looks.
    IEnumerable<int> Bat()
    {
        Game.Screens.Go(Page.Select, true); yield return 10; var s = Game.Slots[0];
        foreach (bool alt in new[] { false, true }) foreach (bool ready in new[] { false, true }) { s.On = true; s.Fighter = "bonk"; s.Alt = alt; s.Ready = ready; yield return 100; Shot($"bat_{(alt ? "stump" : "main")}_{(ready ? "ready" : "choosing")}"); yield return 3; }
        foreach (bool alt in new[] { false, true })
        {
            s.Alt = alt; Yard("bonk", "perfect_tom", 0, 8); Game.Ui.Hide(); Game.Overlay.Hide(); var f = Game.World.Fighters[0];
            Game.CloseUp = (new(0, 1.7f, 6.4f), new(0, 1.3f, 0)); yield return 60; Shot($"bat_{(alt ? "stump" : "main")}_stand"); yield return 3;
            Game.CloseUp = (new(5.6f, 1.7f, 3.0f), new(0, 1.3f, 0)); yield return 10; Shot($"bat_{(alt ? "stump" : "main")}_stand_front"); yield return 3; Game.CloseUp = (new(0.4f, 2.0f, 8.5f), new(0.4f, 1.3f, 0));
            for (int i = 0; i < 4; i++) { f.Place(new(-1.5f, 0), 1); Send(Key.D, true); yield return 14 + i * 5; Shot($"bat_{(alt ? "stump" : "main")}_run_{i}"); yield return 2; Send(Key.D, false); yield return 20; }
            Game.CloseUp = null;
        }
    }

    /// Both of Bonk's looks: chosen from the grid and from the panel, carried into a fight, and named on the Credits page.
    IEnumerable<int> BonkLooks()
    {
        Check(Game.Screens.At == "Fight", "the main menu is open"); Shot("bonk_1_menu"); yield return 3;
        Game.Screens.Go(Page.Credits, true); yield return 60; Shot("bonk_2_credits"); yield return 3; foreach (var x in Tap(Key.H)) yield return x; Check(Game.Screens.Page == Page.Main, "Back leaves the credits");
        foreach (var x in Presses(Key.G, Key.G)) yield return x; yield return 10; var s = Game.Slots[0];
        s.Fighter = "bonk"; s.Ready = true; yield return 60; Shot("bonk_3_main_look"); yield return 3; Check(!s.Alt && Main.SkinOf(Game.Slots, 0) == 0, "Bonk starts in his main look");
        Game.Screens.Press(new(0, Nav.Down)); Game.Screens.Press(new(0, Nav.Remove)); yield return 60; Shot("bonk_4_other_look"); yield return 3;
        if (!s.Alt) { Game.Screens.Press(new(0, Nav.Remove)); yield return 3; }
        Check(s.Alt && Main.SkinOf(Game.Slots, 0) == Models.Other, "the shield button switches to the stump");
        Game.Slots[1].On = Game.Slots[1].Ready = true; Game.Slots[1].Cpu = 3; Game.Slots[1].Fighter = "bonk"; Game.StartMatch("village_fete"); yield return 240; Shot("bonk_5_both"); yield return 3;
        Check(Game.Views[0].R.Look == Game.Views[1].R.Look, "both looks fight");
    }

    /// Every frame of every one of Gog's ground moves: do the skis stay above the floor?
    IEnumerable<int> Skis()
    {
        foreach (var (id, m) in Game.Data.Fighters["gog"].Moves.Where(x => !x.Key.StartsWith("air") && !x.Key.StartsWith("throw") && x.Key != "pummel").Append(new("walk", null!)))
        {
            Yard("gog", "foxy", -2, 6); yield return 4; var f = Game.World.Fighters[0]; float low = 9, high = 0; if (m == null) Send(Key.D, true); else f.StartMove(m);
            for (int g = 0; g < 110 && (m == null ? g < 40 : f.Move == m || g < 4); g++) { yield return 1; low = MathF.Min(low, Game.Views[0].LowestSki); high = MathF.Max(high, Game.Views[0].LowestSki == 9 ? 0 : Game.Views[0].LowestSki); if (g == (m?.Startup + 1 ?? 20)) Shot("skis_" + id); }
            Release(); Check(low > -0.02f, $"skis in {id}: lowest {low:0.00} m above the ground, highest {high:0.00}");
        }
    }

    IEnumerable<int> Stages()
    {
        foreach (var st in Main.StageIds.Take(Main.Arenas))
        {
            var pick = Main.Roster.OrderBy(x => x.GetHashCode() ^ st.Length).ToArray(); string[] four = st == "snowy_mountain" ? ["gog", "cal", "james", "foxy"] : st == "village_fete" ? ["luc", "glug", "mr_pog", "freddy"] : ["bonk", "arun", "ajay", "perfect_tom"];
            for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; s.On = s.Ready = true; s.Cpu = 7; s.Fighter = four[i]; }
            for (int i = 2; i < 4; i++) Game.Slots[i].On = false;
            Game.StartMatch(st); Check(Game.World.Stage == Game.Data.Stages[st], st + ": two fighters get the normal stage"); yield return 300; Shot($"stage_{st}_two"); yield return 4; for (int i = 2; i < 4; i++) Game.Slots[i].On = true;
            Game.StartMatch(st); Check(Game.World.Stage == Game.Data.Stages[st + "_big"], st + ": four fighters get the larger one"); yield return 260; Shot($"stage_{st}_1"); yield return 240; Shot($"stage_{st}_2"); yield return 300; Shot($"stage_{st}_3"); yield return 5;
        }
    }

    // ---------------------------------------------------------------- game night: players, a whole tournament from sign-up to trophy, rivalries

    IEnumerable<int> Write(string s)
    {
        foreach (char c in s) { var k = (Key)char.ToUpper(c); foreach (bool d in new[] { true, false }) { Feed(new InputEventKey { PhysicalKeycode = k, Keycode = k, Unicode = d ? c : 0, Pressed = d }); yield return 1; } }
        foreach (var x in Tap(Key.Enter)) yield return x;
    }

    IEnumerable<int> Presses(params Key[] keys) { foreach (var k in keys) foreach (var x in Tap(k)) yield return x; }

    /// From Champion Selection to the results, with one side falling off.
    IEnumerable<int> PlayOut(int loser)
    {
        foreach (var x in Presses(Key.G, Key.L)) yield return x;                  // join, or pick if already in
        if (Game.Slots.Take(2).Any(s => !s.Ready)) foreach (var x in Presses(Key.G, Key.L)) yield return x;
        if (Game.Slots.Take(2).Any(s => !s.Ready)) Check(false, "both people are ready");
        yield return 4; if (shotSelect) { Shot("night_4_select"); yield return 3; shotSelect = false; }
        foreach (var x in Presses(Key.Enter, Key.G, Key.L)) yield return x; for (int g = 0; g < 300 && Game.Mode != Mode.Fight; g++) yield return 1;
        if (Game.Mode != Mode.Fight) { Check(false, "the tournament match starts"); yield break; }
        for (int g = 0; g < 500 && Game.Match!.Phase == Phase.Countdown; g++) yield return 1;
        var f = Game.World.Fighters[loser]; f.Place(new(Game.World.Stage.BlastRight - 0.4f, 2), 1); f.Vel = new(30, 0);
        for (int g = 0; g < 700 && !AtResults(); g++) yield return 1;
        yield return 45; if (shotResult) { Shot("night_5_result"); yield return 3; shotResult = false; }
        foreach (var x in Tap(Key.G)) yield return x; yield return 3;
    }
    bool shotSelect = true, shotResult = true;

    IEnumerable<int> Night()
    {
        Game.Records = new(); Game.Cup = null; Game.Prefs.Lives = 1; foreach (var s in Game.Slots) { s.On = false; s.Device = -1; }
        // Two saved players, typed on the keyboard
        foreach (var x in Presses(Key.S, Key.S, Key.G)) yield return x; Check(Game.Screens.Page == Page.Players, "Players opens from the main menu");
        foreach (var x in Tap(Key.G)) yield return x; foreach (var x in Write("max")) yield return x;
        Check(Game.Screens.Page == Page.Player && Game.Records.Players.Count == 1 && Game.Records.Players[0].Name == "Max", "a typed name makes a player");
        foreach (var x in Presses(Key.S, Key.D, Key.S, Key.D)) yield return x; Check(Game.Records.Players[0].Colour == 1 && Game.Records.Players[0].Favourite == "arun", "colour and favourite change with left and right");
        yield return 3; Shot("night_1_player"); yield return 3; foreach (var x in Tap(Key.Escape)) yield return x; Check(Game.Screens.Page == Page.Players, "Esc goes back to the list");
        foreach (var x in Tap(Key.G)) yield return x; foreach (var x in Write("max")) yield return x; Check(Game.Screens.Page == Page.Name, "a name in use is refused"); yield return 2; Shot("night_2_name"); yield return 3;
        foreach (var x in Tap(Key.Escape)) yield return x; foreach (var x in Tap(Key.G)) yield return x; foreach (var x in Write("Sam")) yield return x; foreach (var x in Presses(Key.Escape, Key.Escape)) yield return x;
        Check(Game.Screens.Page == Page.Main && Game.Records.Players.Count == 2, "two players saved");
        // Sign up five names, one of them with a controller
        foreach (var x in Presses(Key.S, Key.G)) yield return x; Check(Game.Screens.Page == Page.Cup, "Tournament night opens");
        foreach (var n in new[] { "Max", "Sam", "Lou", "Kit" }) { foreach (var x in Tap(Key.G)) yield return x; foreach (var x in Write(n)) yield return x; Check(Game.Screens.Page == Page.Cup, n + " is in"); }
        Controls.Fake.Add(0); foreach (var x in TapPad(0, JoyButton.A)) yield return x; foreach (var b in new[] { JoyButton.A, JoyButton.DpadRight, JoyButton.A, JoyButton.A, JoyButton.Start }) foreach (var x in TapPad(0, b)) yield return x;
        yield return 3; Shot("night_3_signup"); yield return 3; for (int i = 0; i < 14 && Game.Screens.At != "Make the draw"; i++) foreach (var x in Tap(Key.W)) yield return x;
        foreach (var x in Tap(Key.G)) yield return x; Check(Game.Screens.Page == Page.Bracket && Game.Cup is { Seats.Count: 5 }, "the draw is made for five names: " + string.Join(", ", Game.Cup?.Seats.Select(s => s.Name) ?? []));
        if (Game.Cup == null) yield break;
        yield return 3; Shot("night_3_bracket"); yield return 3; int games = 0, turn = 0;
        while (Game.Cup.Champion < 0 && games++ < 12)
        {
            var b = Game.Cup.Next!; int before = b.WinsA + b.WinsB;
            if (Game.Screens.Page == Page.Bracket) foreach (var x in Tap(Key.G)) yield return x;
            Check(Game.Screens.Page == Page.Select && Game.Screens.InTournament, $"match {games}: {Game.Cup.NameOf(b.A)} against {Game.Cup.NameOf(b.B)}"); if (Game.Screens.Page != Page.Select) yield break;
            foreach (var x in PlayOut(turn++ % 3 == 1 ? 0 : 1)) yield return x;
            Check(b.WinsA + b.WinsB == before + 1, "the result goes into the bracket");
            if (games == 2) { yield return 5; Shot("night_6_bracket"); yield return 3; var copy = SafeFile.Load<Tournament>(Path.Combine(Game.SaveDir, "tournament.json"), out _); Check(copy.Left == Game.Cup.Left && copy.Bouts.Count(x => x.Done) == Game.Cup.Bouts.Count(x => x.Done), "the bracket on disk is up to date"); }
        }
        yield return 90; Check(Game.Screens.Page == Page.Trophy, $"the winner lifts the cup after {games} matches"); Shot("night_7_trophy"); yield return 5; foreach (var x in Tap(Key.G)) yield return x; Check(Game.Screens.Page == Page.Main, "and back to the main menu");
        int played = Game.Records.Players.Sum(p => p.People.Matches); Check(played > 0, $"saved players' matches were counted ({played})");
        // A rivalry, with one of them using their own keys
        var (max, sam) = (Game.Records.Players[0], Game.Records.Players[1]); int met = Game.Records.Between(max.Id, sam.Id).matches; max.Controls = Game.Keys.Shared(); max.Controls["keyboard1"]["jump"] = ["Q"]; max.Cups = 1;
        for (int i = met; i < 7; i++) foreach (var x in Quick(i % 3 == 0 ? 0 : 1)) yield return x;
        Check(Game.Records.Between(max.Id, sam.Id).matches == 7, "seven meetings between two players"); Pair(); Game.Intro = true; Game.StartMatch("village_fete"); yield return 60;
        Check(Game.Overlay.Rivals == (0, 1) && Game.Match!.Frame < 0, "old rivals get an introduction"); Shot("night_8_rivals"); Game.Intro = false; for (int g = 0; g < 500 && Game.Match!.Phase == Phase.Countdown; g++) yield return 1;
        Send(Key.F, true); yield return 8; Check(Game.World.Fighters[0].Grounded, "the shared jump key does nothing for somebody with their own"); Send(Key.F, false); Send(Key.Q, true); yield return 8; Check(!Game.World.Fighters[0].Grounded, "their own key jumps"); Send(Key.Q, false); yield return 3;
        Game.SaveRecords(); Game.ToMenu(); Game.Screens.Go(Page.Players); yield return 2; foreach (var x in Tap(Key.S)) yield return x; yield return 3; Shot("night_9_records"); yield return 3;
        // Bigger brackets, played by computer players
        foreach (var (n, two, name) in new[] { (16, true, "double16"), (16, false, "single16"), (6, true, "double6") })
        {
            Game.Cup = Tournament.Create(Enumerable.Range(1, n).Select(i => new Seat { Name = "CPU " + i, Cpu = 6 }), two, 1, 3, false, 5, new Random(4)); Game.Screens.Go(Page.Bracket); yield return 3; int half = Game.Cup.Left / 2;
            for (int g = 0; g < 40 && Game.Cup.Champion < 0; g++) { if (Game.Cup.Left == half) { yield return 3; Shot("bracket_" + name); yield return 3; } foreach (var x in Tap(Key.G)) yield return x; }
            Check(Game.Cup.Champion >= 0 && Game.Screens.Page == Page.Trophy, $"{name} runs to a champion"); yield return 30;
        }
        // Leave a half-finished one for the next start of the game
        Game.Cup = Tournament.Create(new[] { "Max", "Sam", "Lou", "Kit" }.Select(n => new Seat { Name = n, Profile = Game.Records.Named(n)?.Id }), false, 1, 3, false, 5, new Random(4)); Game.Cup.Report(Game.Cup.Next!, 0); Game.SaveCup(); Game.SaveSettings();
        File.WriteAllText(Path.Combine(OutDir, "expect.txt"), $"{Game.Records.Players[0].People.Matches} {Game.Records.Between(max.Id, sam.Id)} {Game.Cup.Left}");

        void Pair() { for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; s.On = s.Ready = i < 2; s.Cpu = 0; s.Device = i < 2 ? i : -1; s.Who = i == 0 ? max.Id : i == 1 ? sam.Id : null; s.Name = i == 0 ? max.Name : i == 1 ? sam.Name : ""; } Game.Slots[0].Fighter = "arun"; Game.Slots[1].Fighter = "mr_pog"; }
        IEnumerable<int> Quick(int loser)
        {
            Pair(); Game.StartMatch("village_fete"); Game.Match!.Frame = 175; yield return 8; var f = Game.World.Fighters[loser]; f.Place(new(Game.World.Stage.BlastRight - 0.4f, 2), 1); f.Vel = new(30, 0);
            for (int g = 0; g < 700 && !AtResults(); g++) yield return 1;
        }
    }

    /// The game has been closed and opened again since the part above.
    IEnumerable<int> Reopen()
    {
        string want = File.ReadAllText(Path.Combine(OutDir, "expect.txt")); var r = Game.Records; var (a, b) = (r.Named("Max"), r.Named("Sam"));
        Check(a != null && b != null && Game.Cup != null, "players and the tournament are still there after closing the game"); if (a == null || b == null || Game.Cup == null) yield break;
        string got = $"{a.People.Matches} {r.Between(a.Id, b.Id)} {Game.Cup.Left}"; Check(got == want, $"with the same numbers ({got})"); Check(a.Controls!["keyboard1"]["jump"][0] == "Q" && a.Cups >= 1, "their own controls and cups too");
        foreach (var x in Presses(Key.S, Key.G)) yield return x; yield return 3; Shot("reopen_cup"); yield return 3; foreach (var x in Tap(Key.G)) yield return x; Check(Game.Screens.Page == Page.Bracket, "Carry on opens the saved bracket"); yield return 3; Shot("reopen_bracket"); yield return 3;
    }

    // ---------------------------------------------------------------- training

    IEnumerable<int> Train()
    {
        Yard("perfect_tom", "luc", 0, 1.0f); yield return 20; Game.ShowBoxes = true;
        for (int i = 0; i < 3; i++) { Send(Key.G, true); yield return 3; Send(Key.G, false); yield return 6; }
        var c = Game.Practice.Combo; Check(c.Hits > 1, $"the counter shows {c.Hits} hits, {c.Damage:0.0}%, {(c.Escapable ? $"escapable by {c.Gap}" : "true combo")}"); Shot("training_combo"); yield return 60; Game.ShowBoxes = false;
        foreach (var x in Tap(Key.F10)) yield return x; int t = Game.World.Tick; yield return 10; Check(Game.World.Tick == t, "F10 stops time"); foreach (var x in Tap(Key.F12)) yield return x; Check(Game.World.Tick == t + 1, "F12 steps one frame");
        Controls.Fake.Add(0); foreach (var x in TapPad(0, JoyButton.RightStick)) yield return x; Check(Game.World.Tick == t + 2, "so does the right stick button"); foreach (var x in Tap(Key.F10)) yield return x;
        var old = Game.World; foreach (var x in TapPad(0, JoyButton.Back)) yield return x; Check(Game.World != old, "View resets");
        foreach (var x in Tap(Key.F1)) yield return x; Check(Game.Screens.Page == Page.Moves, "F1 opens the move list"); yield return 3; Shot("training_moves"); yield return 3; foreach (var x in Tap(Key.Escape)) yield return x; Check(Game.Screens.Page == Page.None, "Esc leaves the move list for training");
        foreach (var x in Tap(Key.F1)) yield return x; foreach (var x in TapPad(0, JoyButton.B)) yield return x; Check(Game.Screens.Page == Page.None, "so does B on a controller");
        foreach (var x in Tap(Key.Escape)) yield return x; Check(Game.Screens.Page == Page.Pause, "Esc opens the training menu"); yield return 3; Shot("training_menu"); yield return 3;
        foreach (var x in Presses(Key.S, Key.S, Key.S, Key.D, Key.D, Key.D)) yield return x; Check(Game.Practice.HoldDamage == 20, $"dummy damage sets from the menu ({Game.Practice.HoldDamage})");
        foreach (var x in Presses(Key.S, Key.D)) yield return x; Check(Game.SlowBy == 2, "so does slow motion"); foreach (var x in Presses(Key.A, Key.Escape)) yield return x;
        foreach (var mode in Enum.GetValues<DummyMode>()) { Yard("cal", "foxy", -1, 1.5f); Game.Practice.Mode = mode; var seen = new HashSet<State>(); for (int i = 0; i < 150; i++) { yield return 1; seen.Add(Game.World.Fighters[1].State); } Check(mode switch { DummyMode.Shield => seen.Contains(State.Shield), DummyMode.Attack => seen.Contains(State.Attack), DummyMode.Stand or DummyMode.Player2 or DummyMode.Return => true, _ => seen.Count > 1 }, $"dummy {mode}: {string.Join(", ", seen)}"); }
    }

    // ---------------------------------------------------------------- every item in use, and every hazard warning and crossing

    IEnumerable<int> Extras()
    {
        Game.Prefs.Items = Game.Prefs.Hazards = true;
        foreach (var st in Main.StageIds.Take(Main.Arenas))
        {
            for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; s.On = s.Ready = true; s.Cpu = 0; s.Device = -1; s.Fighter = Main.Roster[i * 3]; }
            Game.StartMatch(st); yield return 215;
            var w = Game.World; Check(w.Items && w.Hazards, st + ": items and hazards are on in the match");
            for (int i = 0; i < 4; i++) w.Fighters[i].Place(new(-5 + 3.2f * i, 0.01f), 1);
            if (st == "snowy_mountain")
            {
                int n = 0; foreach (var id in Game.Data.Items.Keys) w.AddItem(id, new(-6 + 2.8f * n++, 1.5f));
                yield return 40; Shot("extras_items_lying"); yield return 4;
                w.Drops.Clear(); n = 0; foreach (var id in new[] { "pudding", "bounce_pad", "banana", "balloon" }) { w.Take(w.Fighters[n], w.AddItem(id, w.Fighters[n].Pos)); n++; }
                yield return 20; Shot("extras_items_held"); yield return 4;
                foreach (var f in w.Fighters) if (f.Item != null) w.Use(f);
                yield return 14; Shot("extras_items_used_1"); yield return 50; Shot("extras_items_used_2"); yield return 4;
            }
            w.HazardWait = 1; yield return 60; Shot($"extras_{st}_warning"); yield return 4;
            int t = 0; while (!w.HazardOn && t++ < 200) yield return 1;
            Check(w.HazardOn, st + ": the hazard comes after its warning");
            t = 0; while (w.HazardOn && MathF.Abs(w.HazardPos.X) > 3 && t++ < 200) yield return 1;
            Shot($"extras_{st}_crossing"); yield return 200; Check(!w.HazardOn, st + ": and goes away");
        }
        for (int i = 0; i < 4; i++) { Game.Slots[i].Cpu = 9; }
        Game.StartMatch("village_fete"); int used = 0;
        for (int i = 0; i < 3600 && used == 0; i++) { used += Game.World.Events.Count(e => e.Type == Ev.Item && e.Text is "take" or "eat"); yield return 1; }
        Check(used > 0, $"computer players pick items up ({used})"); Shot("extras_cpu");
    }

    // ---------------------------------------------------------------- every sound and tune, saved so they can be measured without listening

    IEnumerable<int> Sound()
    {
        int t = 0; while (Game.Music.Made.Values.Any(m => !m.IsCompleted) && t++ < 3000) yield return 1;
        // Files in the music folder take over from the game's tunes, loop, and give way again when they are taken out
        var mu = Game.Music; if (Directory.Exists(mu.Folder)) Directory.Delete(mu.Folder, true); mu.Look(); mu.Open(false); Check(Directory.GetFiles(mu.Folder).Length == 1, "the music folder is made with a note in it");
        byte[] Beep(int hz) { var b = new MemoryStream(); var o = new BinaryWriter(b); int n = 22050; o.Write("RIFF"u8); o.Write(36 + n * 2); o.Write("WAVEfmt "u8); o.Write(16); o.Write((short)1); o.Write((short)1); o.Write(22050); o.Write(44100); o.Write((short)2); o.Write((short)16); o.Write("data"u8); o.Write(n * 2); for (int i = 0; i < n; i++) o.Write((short)(MathF.Sin(i * MathF.Tau * hz / 22050) * 6000)); return b.ToArray(); }
        File.WriteAllBytes(Path.Combine(mu.Folder, "Menu.wav"), Beep(330)); File.WriteAllBytes(Path.Combine(mu.Folder, "fight 1.wav"), Beep(440)); File.WriteAllBytes(Path.Combine(mu.Folder, "Fight 2.wav"), Beep(550)); File.WriteAllBytes(Path.Combine(mu.Folder, "holiday.wav"), Beep(550)); File.WriteAllBytes(Path.Combine(mu.Folder, "victory.mp3"), [1, 2, 3]);
        string mp3 = ProjectSettings.GlobalizePath("res://build/look/test.mp3"); if (File.Exists(mp3)) File.Copy(mp3, Path.Combine(mu.Folder, "Village Fete.mp3"));
        mu.Look(); for (int g = 0; g < 90 && mu.OwnFile == ""; g++) yield return 1; Check(mu.OwnFile.EndsWith("Menu.wav") && mu.OwnCount >= 3 && mu.Odd.Count == 2, $"menu music is ours: {mu.OwnFile}, {mu.OwnCount} used, not used: {string.Join(", ", mu.Odd)}"); yield return 150; Check(mu.Sounding, "it loops");
        for (int i = 0; i < 4; i++) { Game.Slots[i].On = i < 2; Game.Slots[i].Cpu = 0; Game.Slots[i].Device = -1; } Game.StartMatch("night_dockyard"); yield return 10; string first = mu.OwnFile; Check(first.Contains("ight "), $"the fight has ours: {Path.GetFileName(first)}");
        Game.Screens.Go(Page.Pause); yield return 10; Check(mu.OwnFile == "", "pause keeps the game's tune"); Game.Screens.Go(Page.None); yield return 10; Check(mu.OwnFile == first, "and the same fight music carries on after it");
        if (File.Exists(mp3)) { Game.StartMatch("village_fete"); yield return 10; Check(mu.OwnFile.EndsWith("Fete.mp3"), "a stage's own MP3 comes before the fight music"); yield return 100; Check(mu.Sounding, "an MP3 plays and loops"); }
        // A name can say where to go back to the start, and quiet and loud files come out alike
        Check(Music.LoopAt("menu (loop 2.33).mp3") == 153 && Music.LoopAt("Menu Theme loop 2m33.5.mp3") == 153.5 && Music.LoopAt("menu.mp3") == 0, "loop points are read from names");
        foreach (var f in Directory.GetFiles(mu.Folder, "Menu*")) File.Delete(f); var tone = Beep(330); var twice = tone.Concat(tone.Skip(44)).Concat(tone.Skip(44)).ToArray(); BitConverter.GetBytes(36 + twice.Length - 44).CopyTo(twice, 4); BitConverter.GetBytes(twice.Length - 44).CopyTo(twice, 40); File.WriteAllBytes(Path.Combine(mu.Folder, "Menu Theme (loop 0.01).wav"), twice);
        mu.Look(); Game.ToMenu(); for (int g = 0; g < 90 && !mu.OwnFile.Contains("loop"); g++) yield return 1; int turns = mu.Turns; yield return 200; Check(mu.OwnFile.Contains("loop") && mu.Turns - turns is 3 or 4 && mu.At < 1.2, $"goes back at its loop point: {mu.Turns - turns} times in 3.3 seconds"); Say($"a tone at strength 0.13 is played at {mu.LevelOf(mu.OwnFile):0.00}");
        // A real track with a loop point, if there is one to try
        if (ProjectSettings.GlobalizePath("res://build/look/menutheme.mp3") is var track && File.Exists(track))
        {
            foreach (var f in Directory.GetFiles(mu.Folder, "Menu*")) File.Delete(f); File.Copy(track, Path.Combine(mu.Folder, "menu (loop 2.33).mp3")); mu.Look(); for (int g = 0; g < 90 && !mu.OwnFile.EndsWith(".mp3"); g++) yield return 1;
            yield return 60; double before = mu.At; mu.Seek(151); turns = mu.Turns; yield return 180; Check(before > 0.5 && mu.Turns == turns + 1 && mu.At is > 0.5 and < 1.5, $"the real track goes back at 2:33 (now at {mu.At:0.00})"); Say($"and is played at {mu.LevelOf(mu.OwnFile):0.00} of its own strength");
        }
        Game.ToMenu(); Game.Screens.Go(Page.Options); yield return 5; Shot("own_music"); yield return 3; Directory.Delete(mu.Folder, true); mu.Look(); Game.Screens.Go(Page.Main); for (int g = 0; g < 90 && (mu.OwnFile != "" || mu.Playing != "menu"); g++) yield return 1; Check(mu.OwnFile == "" && mu.Playing == "menu", "taking the files away brings the game's tunes back");
        string dir = Path.Combine(OutDir, "sound"); Directory.CreateDirectory(dir);
        foreach (var (id, m) in Game.Music.Made) { Check(m.IsCompletedSuccessfully, $"tune {id} is made {m.Exception?.InnerException?.Message}"); if (m.IsCompletedSuccessfully) File.WriteAllBytes(Path.Combine(dir, $"tune_{id}.raw"), m.Result); }
        if (ProjectSettings.GlobalizePath("res://build/song/check.json") is var plain && File.Exists(plain)) File.WriteAllBytes(Path.Combine(dir, "tune_check.raw"), Music.Render(GameData.Read<Dictionary<string, SongDef>>(plain)["check"]));
        foreach (var (id, s) in Game.Sfx.Bank) File.WriteAllBytes(Path.Combine(dir, id.Replace('/', '-') + ".raw"), s.Data);
        Say($"{Game.Sfx.Bank.Count} sounds, {Game.Music.Made.Count} tunes ready after {t} frames");
    }

    // ---------------------------------------------------------------- speed: four computer players for twenty seconds

    /// The versus screen and the countdown, for two, three and four, then every fighter on the versus screen.
    IEnumerable<int> Intros()
    {
        string[] cast = ["cal", "ajay", "james", "zogggy"]; Game.Intro = true; Game.Prefs.Lives = 3;
        foreach (int n in new[] { 2, 3, 4 })
        {
            for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; s.On = s.Ready = i < n; s.Cpu = 3; s.Fighter = cast[i]; }
            var clock = System.Diagnostics.Stopwatch.StartNew(); Game.StartMatch(n == 3 ? "village_fete" : "night_dockyard"); Say($"{n}: the versus screen was up in {clock.ElapsedMilliseconds} ms"); long most = 0; int early = 0; while (Game.Loading) { early++; clock.Restart(); yield return 1; most = Math.Max(most, clock.ElapsedMilliseconds); } Say($"{n}: the match was made ready behind it in {most} ms"); Check(Game.Versus.Showing, $"{n}: the versus screen shows");
            var danced = new HashSet<int>(); int shown = 0; float far = 0;
            while (Game.Match!.Phase == Phase.Countdown)
            {
                int f = Game.Match.Frame; if (Game.Versus.Showing) shown++; for (int i = 0; i < n; i++) if (Game.Views[i].Emoting) { danced.Add(i); Check(f > 170 ? false : true, "nobody dances late"); }
                if (f is -192 or -186 or -100 or -26 || f > 0 && f % 20 == 10 || f == 179) Shot($"intro_{n}_{(f < 0 ? "a" : "b")}{Math.Abs(f):000}"); yield return 1;
            }
            Check(early + shown is > 165 and < 190, $"{n}: shown for {early + shown} steps"); Check(danced.Count == n, $"{n}: everyone danced"); Check(Enumerable.Range(0, n).All(i => !Game.Views[i].Emoting), "all in their stance for GO!");
            far = Game.Cam.Position.Z; foreach (int at in new[] { 3, 9, 12, 6, 6, 8 }) { yield return at; if (at == 3) { Check(MathF.Abs(Game.Cam.Position.Z - far) < 1.2f, $"{n}: the view is back by GO! {far:0.0} {Game.Cam.Position.Z:0.0}"); } Shot($"intro_{n}_go{Game.Match.Frame:00}"); } yield return 20; Check(!Game.Overlay.Big.Busy, "GO! is gone");
        }
        for (int k = 0; k < Main.Roster.Length; k += 4)
        {
            for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; s.On = s.Ready = true; s.Fighter = Main.Roster[k + i]; } Game.StartMatch("night_dockyard"); while (Game.Loading) yield return 1; yield return 50; Shot($"intro_all_{k / 4}"); yield return 2;
            for (int pair = 0; pair < 2; pair++) { for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; s.On = s.Ready = i < 2; s.Fighter = Main.Roster[k + (i + 2 * pair) % 4]; } Game.StartMatch("night_dockyard"); while (Game.Loading) yield return 1; yield return 50; Shot($"intro_pair_{k / 2 + pair}"); yield return 2; }
            Send(Key.Enter, true); yield return 2; Send(Key.Enter, false); yield return 16; Check(!Game.Versus.Showing, "a press goes straight on"); yield return 5;
        }
        Game.Intro = false; Game.ToMenu(); yield return 5;
    }

    /// The KO blast from every side, with four fighters, on each stage.
    /// Everybody's three-hit combo on a dummy: all three must connect, and no two fighters may strike the same pose. One row each.
    IEnumerable<int> Combos(string[] ids)
    {
        Game.PracticeStage = "village_fete"; var rows = new List<List<Image>>();
        foreach (var id in ids)
        {
            var row = new List<Image>(); rows.Add(row); Yard(id, id == "cal" ? "marcus" : "cal", 0, 1.05f, 0); Game.Practice.Mode = DummyMode.Stand; Game.Ui.Hide(); Game.Overlay.Hide(); Game.World.PlatformsOn = false; Game.CloseUp = (new(0.5f, 1.6f, 6.4f), new(0.5f, 1.3f, 0)); yield return 25;
            var f = Game.World.Fighters[0]; var t = Game.World.Fighters[1]; f.Place(new(0, 0), 1); t.Place(new(0.95f, 0), -1); yield return 6; float was = t.Damage; int landed = 0, done = 0; string last = ""; var links = new List<string>();
            for (int g = 0; g < 110; g++)
            {
                Send(Key.G, g % 6 < 3); yield return 1; if (t.Damage > was + 0.01f) { was = t.Damage; landed++; }
                if (f.State == State.Attack && f.Move is { } m && m.Id.StartsWith("jab"))
                {
                    if (m.Id != last) { last = m.Id; done = 0; if (links.Count < 3) links.Add(m.Id); else break; }
                    foreach (int at in new[] { m.Startup - 2, m.Startup + 1 }) if (f.MoveFrame >= at && done == (at < m.Startup ? 0 : 1) && row.Count < 6) { done++; RenderingServer.Singleton.Connect(RenderingServer.SignalName.FramePostDraw, Callable.From(() => { var im = GetViewport().GetTexture().GetImage(); int h = im.GetHeight(); var r = im.GetRegion(new((im.GetWidth() - h * 9 / 10) / 2, 0, h * 9 / 10, h)); r.Resize(324, 360); row.Add(r); }), (uint)ConnectFlags.OneShot); yield return 0; }
                }
                else if (links.Count >= 3) break;
            }
            Release(); yield return 3; Check(string.Join(" ", links) == "jab1 jab2 jab3" && landed >= 3, $"{id}: {string.Join(" ", links)}, {landed} landed for {was:0.0}%"); yield return 30;
        }
        const int Per = 7; for (int page = 0; page * Per < rows.Count; page++) { var sheet = Image.CreateEmpty(324 * 6, 360 * Per, false, rows[0][0].GetFormat()); for (int r = 0; r < Per && page * Per + r < rows.Count; r++) for (int c = 0; c < rows[page * Per + r].Count; c++) sheet.BlitRect(rows[page * Per + r][c], new(0, 0, 324, 360), new(c * 324, r * 360)); sheet.SavePng(Path.Combine(OutDir, $"combos_{page + 1}.png")); shots++; }
        Game.CloseUp = null; Game.PracticeStage = "practice_yard";
    }

    /// The flash where a hit lands: small for a jab, big for a smash, on the spot, and soon gone.
    IEnumerable<int> Hits()
    {
        Game.PracticeStage = "village_fete"; float before = 0;
        foreach (var (id, slot, gap) in new[] { ("perfect_tom", "jab1", 1.2f), ("cal", "tilt_side", 1.5f), ("luc", "smash_side", 1.9f), ("mr_pog", "air_forward", 1.3f) })
        {
            Yard(id, "ajay", 0, gap, 20); Game.Practice.Mode = DummyMode.Stand; Game.World.PlatformsOn = false; Game.CloseUp = (new(0.8f, 1.5f, 6.0f), new(0.8f, 1.25f, 0)); yield return 30; var f = Game.World.Fighters[0]; var t = Game.World.Fighters[1];
            f.Place(new(0, 0), 1); t.Place(new(gap, 0), -1); yield return 5; if (slot.StartsWith("air")) { f.Place(new(0, 0.7f), 1); f.Grounded = false; f.Set(State.Air); f.Vel = new(0, 3); }
            f.StartMove(f.Def.Moves[slot]); int g = 0; while (Game.Fx.Flashes == 0 && g++ < 90) yield return 1; Check(Game.Fx.Flashes > 0, $"{id} {slot}: a flash where it lands"); if (Game.Fx.Flashes == 0) continue;
            float off = MathF.Abs(Game.Fx.FlashAt.X - t.Pos.X); Check(off < 0.9f, $"{id} {slot}: it is on them, {off:0.00} away"); Say($"size {Game.Fx.FlashSize:0.00}"); if (slot == "jab1") before = Game.Fx.FlashSize; if (slot == "smash_side") Check(Game.Fx.FlashSize > before * 1.9f, "a smash flashes more than twice as big as a jab");
            foreach (int at in new[] { 2, 3, 5 }) { yield return at; Shot($"hits_{id}_{slot}_{at}"); } yield return 14; Check(Game.Fx.Flashes == 0, $"{id} {slot}: gone within {24 / 60f:0.0} s");
        }
        Game.CloseUp = null; Game.PracticeStage = "practice_yard";
    }

    IEnumerable<int> Blasts()
    {
        foreach (var stage in Main.StageIds.Take(Main.Arenas))
        {
            for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; s.On = s.Ready = true; s.Cpu = 1; s.Fighter = new[] { "cal", "ajay", "foxy", "alex" }[i]; }
            Game.Prefs.Lives = 5; Game.StartMatch(stage); while (Game.Match!.Phase == Phase.Countdown) yield return 1; yield return 60;
            int who = 0; var st = Game.World.Stage;
            foreach (var (side, x, y, vx, vy) in new[] { ("right", st.BlastRight - 0.5f, 3f, 40f, 0f), ("bottom", st.Left - 3, st.BlastBottom + 1, 0f, -40f), ("left", st.BlastLeft + 0.5f, 5f, -40f, 0f), ("top", 3f, st.BlastTop - 1.2f, 0f, 60f) })
            {
                var f = Game.World.Fighters[who++]; f.Place(new(x, y), 1); f.Grounded = false; f.Set(State.Hitstun); f.Hitstun = 90; f.Vel = new(vx, vy); f.Launch = new(vx, vy); int g = 0; while (Game.Fx.Blasting == 0 && g++ < 30) yield return 1;
                Check(Game.Fx.Blasting > 0, $"{stage}: a blast at the {side}"); foreach (int at in new[] { 3, 5, 8, 14, 15 }) { yield return at; if (Game.Fx.Blasting > 0) Shot($"blast_{stage}_{side}_{at:00}"); } Check(Game.Overlay.Reminding, "everyone's lives are shown");
                yield return 75; Check(Game.Fx.Blasting == 0 && !Game.Overlay.Reminding, $"{stage}: and it is over");
            }
        }
        // One on one, with few lives and with nine
        foreach (int lives in new[] { 3, 9 })
        {
            for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; s.On = s.Ready = i < 2; s.Cpu = 1; s.Fighter = i == 0 ? "cal" : "ajay"; }
            Game.Prefs.Lives = lives; Game.StartMatch("night_dockyard"); while (Game.Match!.Phase == Phase.Countdown) yield return 1; yield return 30; var st = Game.World.Stage;
            var f = Game.World.Fighters[1]; f.Place(new(st.Right + 2, st.BlastBottom + 1), 1); f.Grounded = false; f.Set(State.Hitstun); f.Vel = f.Launch = new(0, -40); int g = 0; while (Game.Fx.Blasting == 0 && g++ < 30) yield return 1;
            foreach (int at in new[] { 8, 12, 20, 40 }) { yield return at; Shot($"stocks_{lives}_{at:00}"); } yield return 60; Check(!Game.Overlay.Reminding, "the reminder goes away");
        }
    }

    /// The fighters' panels: all twenty, with few lives, many lives, high damage and one fighter out.
    IEnumerable<int> Panels()
    {
        int page = 0; var was = Game.Prefs.Lives;
        foreach (var four in Main.Roster.Chunk(4))
        {
            for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; s.On = s.Ready = true; s.Cpu = 1; s.Fighter = four[i]; }
            Game.Prefs.Lives = page == 1 ? 9 : page == 2 ? 5 : 3; Game.StartMatch("night_dockyard"); yield return 215;
            for (int i = 0; i < 4; i++) { var f = Game.World!.Fighters[i]; f.Damage = new[] { 46.1f, 8.4f, 127.9f, 203.5f }[i]; if (page != 1) f.Lives = Math.Max(1, f.Lives - i); }
            if (page == 3) { Game.World!.Fighters[2].Lives = 0; Game.World.Fighters[2].Set(State.Out); }
            yield return 2; Shot($"panels_{page++}"); yield return 3;
        }
        Check(Main.Roster.All(id => ResourceLoader.Exists($"res://icons/{id}.svg")), "every fighter has a small head"); Game.Prefs.Lives = was;
    }

    // Windows gives a window nobody can see a coarse timer, which makes evenly paced frames come in lumps of 15.6 ms. This asks for the exact one,
    // which a window on the screen always gets, so that a hidden test measures what a player would have.
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern nint GetCurrentProcess();
    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)] static extern bool SetProcessInformation(nint process, int kind, uint[] state, int size);

    IEnumerable<int> Speed()
    {
        if (!System.Environment.GetCommandLineArgs().Contains("--coarse-timer")) Say($"exact timer: {SetProcessInformation(GetCurrentProcess(), 4, [1, 4, 0], 12)}");
        Game.Prefs.Items = Game.Prefs.Hazards = true; if (Game.Prefs.SmoothMotion) Game.ToggleSmooth();      // a run that was cut short can leave it on
        for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; s.On = s.Ready = true; s.Cpu = 9; s.Fighter = Main.Roster[i * 3]; }
        foreach (var st in Main.StageIds.Take(Main.Arenas))
        {
            Game.StartMatch(st); yield return 200; frames.Clear(); yield return 600; Report(st + ", locked to 60", true);
            Game.ToggleSmooth(); yield return 20; frames.Clear(); yield return 240; Report(st + ", smooth motion", false); Game.ToggleSmooth(); yield return 5;
        }
        // The busiest moments: the versus screen, the countdown with GO!, and two blasts at once
        Game.Intro = true; Game.StartMatch("night_dockyard"); while (Game.Loading) yield return 1; yield return 8; frames.Clear(); while (Game.Versus.Showing) yield return 1; Report("the versus screen", true);
        frames.Clear(); while (Game.Match!.Phase == Phase.Countdown) yield return 1; yield return 70; Report("the countdown and GO!", true); Game.Intro = false; frames.Clear();
        for (int i = 0; i < 2; i++) { var f = Game.World.Fighters[i]; f.Place(new(Game.World.Stage.BlastRight - 0.4f, 2 + 2 * i), 1); f.Grounded = false; f.Set(State.Hitstun); f.Hitstun = 90; f.Vel = new(30, 0); } yield return 90; Report("two blasts at once", true);
    }

    /// Two threads read the corners of the same new mesh at once, as happens when a match starts while the fighters are still being made ready.
    IEnumerable<int> Race(bool safe)
    {
        for (int i = 0; i < 4000; i++)
        {
            var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, new SphereMesh { RadialSegments = 24, Rings = 12 }.GetMeshArrays()); int a = 0, b = 0; using var go = new System.Threading.Barrier(2);
            var t = new System.Threading.Thread(() => { go.SignalAndWait(); for (int k = 0; k < 3; k++) a = safe ? Rig.Corners(mesh).Length : mesh.GetFaces().Length; }); t.Start(); go.SignalAndWait(); for (int k = 0; k < 3; k++) b = safe ? Rig.Corners(mesh).Length : mesh.GetFaces().Length;
            while (t.IsAlive) { yield return 1; } if (a != b || a == 0) { Check(false, $"round {i}: {a} against {b} corners"); yield break; }
        }
        Check(true, "4000 rounds of two threads reading one mesh");
    }

    /// Where a stage's drawing time goes: each effect and each group of scenery switched off in turn.
    IEnumerable<int> Cost(string stage)
    {
        string[] who = ["perfect_tom", "luc", "cal", "arun"]; for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; s.On = s.Ready = true; s.Cpu = 0; s.Fighter = who[i]; }
        var clock = System.Diagnostics.Stopwatch.StartNew(); Game.StartMatch(stage); while (Game.Loading) yield return 1; Say($"{stage} loaded in {clock.ElapsedMilliseconds} ms: {StageView.Spent}"); yield return 260;
        var view = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(view, true); var at = Game.FindChildren("*", "", true, false).OfType<StageView>().First(); yield return 30;
        var air = at.FindChildren("*", "WorldEnvironment", true, false).Cast<WorldEnvironment>().First().Environment; double gpu = 0, cpu = 0, full = 0; long tri = 0, calls = 0;
        IEnumerable<int> Take() { yield return 12; gpu = cpu = 0; for (int i = 0; i < 24; i++) { yield return 1; gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(view) / 24; cpu += RenderingServer.ViewportGetMeasuredRenderTimeCpu(view) / 24; } tri = (long)Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame); calls = (long)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame); }
        foreach (var x in Take()) yield return x; full = gpu; long allTri = tri, allCalls = calls; Say($"everything: gpu {gpu:0.0} ms, cpu {cpu:0.0} ms, {tri / 1000} thousand triangles, {calls} draws, {GetViewport().GetVisibleRect().Size}");
        var suns = at.GetChildren().OfType<DirectionalLight3D>().ToArray();
        (string, Action<bool>)[] effects = [("ssil", b => air.SsilEnabled = b), ("ssao", b => air.SsaoEnabled = b), ("ssr", b => { if (stage == "night_dockyard") air.SsrEnabled = b; }), ("glow", b => air.GlowEnabled = b), ("shadow", b => suns[0].ShadowEnabled = b), ("lamps", b => { foreach (var l in at.FindChildren("*", "Light3D", true, false).OfType<OmniLight3D>()) l.Visible = b; }), ("anti-aliasing", b => GetViewport().Msaa3D = b ? was : Viewport.Msaa.Disabled)];
        was = GetViewport().Msaa3D; foreach (var (name, set) in effects) { set(false); foreach (var x in Take()) yield return x; Say($"without {name}: {full - gpu:0.0} ms saved"); set(true); }
        var groups = at.GetChildren().OfType<Node3D>().Where(n => n is not Light3D).ToList(); long Weight(Node n) => (n is MeshInstance3D { Mesh: { } m } ? Tri(m) : n is MultiMeshInstance3D { Multimesh: { } mm } ? Tri(mm.Mesh) * mm.InstanceCount : 0) + n.GetChildren().Sum(Weight);
        static long Tri(Mesh m) { long t = 0; for (int i = 0; i < m.GetSurfaceCount(); i++) { if (m is ArrayMesh a) t += a.SurfaceGetArrayIndexLen(i) / 3; } return t; }
        foreach (var (n, t) in groups.Select(g => (g, Weight(g))).OrderByDescending(g => g.Item2).Take(28)) { bool on = n.Visible; n.Visible = false; foreach (var x in Take()) yield return x; Say($"{n.GetType().Name} at {n.Position}, {t / 1000} thousand triangles, {n.GetChildCount()} children: {full - gpu:0.0} ms, {allCalls - calls} draws, {(allTri - tri) / 1000} thousand drawn"); n.Visible = on; }
        foreach (var f in Game.FindChildren("*", "", true, false).OfType<FighterView>()) { f.Visible = false; } foreach (var x in Take()) yield return x; Say($"all fighters: {full - gpu:0.0} ms, {allCalls - calls} draws, {(allTri - tri) / 1000} thousand drawn");
    }
    Viewport.Msaa was;

    /// The rebuilt look with four players, which must hold 60 like everything else.
    IEnumerable<int> Fps()
    {
        StageView.Studio = true; string[] who = ["perfect_tom", "luc", "cal", "arun"];
        for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; s.On = s.Ready = true; s.Cpu = 9; s.Fighter = who[i]; }
        foreach (string st in new[] { "village_fete", "night_dockyard" })
        {
            Game.StartMatch(st); yield return 200; frames.Clear(); yield return 600; Report($"rebuilt {st}, four players, locked to 60", true); Shot($"fps_{st}");
            Game.ToggleSmooth(); yield return 20; frames.Clear(); yield return 240; Report($"rebuilt {st}, smooth motion", false); Game.ToggleSmooth(); yield return 5;
        }
    }

    void Report(string what, bool must)
    {
        var f = frames.OrderBy(x => x).ToList(); if (f.Count == 0) return;
        string s = $"{what}: average {1000 / f.Average():0} FPS, slowest 1% of frames {f[(int)(f.Count * 0.99)]:0.0} ms, worst {f[^1]:0.0} ms, {f.Count(x => x > 25)} frames over 25 ms of {f.Count}";
        if (must) Check(1000 / f.Average() > 58.5, s); else Say(s);
    }
}
