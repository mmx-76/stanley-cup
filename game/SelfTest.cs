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

    static void Send(Key k, bool down) => Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = down });
    static void Pad(int d, JoyButton b, bool down) => Input.ParseInputEvent(new InputEventJoypadButton { Device = d, ButtonIndex = b, Pressed = down });
    static void Stick(int d, float x, float y) { Input.ParseInputEvent(new InputEventJoypadMotion { Device = d, Axis = JoyAxis.LeftX, AxisValue = x }); Input.ParseInputEvent(new InputEventJoypadMotion { Device = d, Axis = JoyAxis.LeftY, AxisValue = -y }); }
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
        var part = Part switch { "menus" => Menus(), "keys" => KeyRun(), "speed" => Speed(), "stages" => Stages(), _ when Part.StartsWith("poses") => Poses(int.Parse(Part[5..])), _ => Menus().Concat(KeyRun()) };
        foreach (var x in part) yield return x;
        yield return 10;
        Finish();
        yield return 1000;
    }

    // ---------------------------------------------------------------- a whole match, menu to results, with two keyboards and two controllers

    IEnumerable<int> Menus()
    {
        Shot("menu_1_main"); yield return 20;
        Controls.Fake.Add(0); Controls.Fake.Add(1);
        Check(Game.Screens.Page == Page.Main, "the game opens on the main menu");
        foreach (var x in Tap(Key.G)) yield return x;
        Check(Game.Screens.Page == Page.Select && Game.Slots[0].On && Game.Slots[0].Device == 0, "attack on Fight opens Champion Selection with that keyboard as player 1");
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
        Check(Game.Screens.Page == Page.Stage, "Start goes to the stage choice"); yield return 40; Shot("menu_4_stage"); yield return 5;
        foreach (var x in Tap(Key.D)) yield return x;
        foreach (var x in Tap(Key.G)) yield return x;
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
        Check(Game.Screens.Page == Page.None, "plugging it back in and pressing Start carries on"); yield return 5;
        // Finish the match by dropping three players off the side
        for (int life = 0; life < 3; life++)
        {
            for (int i = 1; i < 4; i++) if (Game.World.Fighters[i].State != State.Out) { var f = Game.World.Fighters[i]; f.Place(new(17.6f, 2), 1); f.Vel = new(30, 0); }
            for (int g = 0; g < 400 && (Game.World.Fighters.Skip(1).Any(f => f.State is State.Dead or State.Respawn) || g < 20); g++) yield return 1;
        }
        for (int g = 0; g < 700 && Game.Screens.Page != Page.Results; g++) { if (g == 40) Shot("match_6_finished"); yield return 1; }
        Check(Game.Screens.Page == Page.Results && Game.Match!.Tallies[0].Place == 1, "the last player standing wins and the results appear"); yield return 60; Shot("results"); yield return 5;
        foreach (var x in Tap(Key.G)) yield return x;
        Check(Game.Screens.Page == Page.Select, "the results lead back to Champion Selection"); yield return 5;
        foreach (var x in Tap(Key.Escape)) yield return x;
        Check(Game.Screens.Page == Page.Main, "Esc goes back to the main menu");
        // One person against a computer player, on their own
        foreach (var s in Game.Slots) { s.On = s.Ready = false; s.Cpu = 0; s.Device = -1; }
        foreach (var k in new[] { Key.G, Key.G, Key.G, Key.D, Key.G }) foreach (var x in Tap(k)) yield return x;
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

    IEnumerable<int> Poses(int group)
    {
        foreach (var id in Main.Roster.Skip(group * 3).Take(3))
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

    IEnumerable<int> Stages()
    {
        foreach (var st in Main.StageIds.Take(3))
        {
            var pick = Main.Roster.OrderBy(x => x.GetHashCode() ^ st.Length).ToArray(); string[] four = st == "snowy_mountain" ? ["gog", "cal", "james", "foxy"] : st == "village_fete" ? ["luc", "glug", "mr_pog", "freddy"] : ["gantry", "arun", "kettle", "perfect_tom"];
            for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; s.On = s.Ready = true; s.Cpu = 7; s.Fighter = four[i]; }
            Game.StartMatch(st); yield return 260; Shot($"stage_{st}_1"); yield return 240; Shot($"stage_{st}_2"); yield return 300; Shot($"stage_{st}_3"); yield return 5;
        }
    }

    // ---------------------------------------------------------------- speed: four computer players for twenty seconds

    IEnumerable<int> Speed()
    {
        for (int i = 0; i < 4; i++) { var s = Game.Slots[i]; s.On = s.Ready = true; s.Cpu = 9; s.Fighter = Main.Roster[i * 3]; }
        foreach (var st in Main.StageIds.Take(3))
        {
            Game.StartMatch(st); yield return 200; frames.Clear(); yield return 600; Report(st + ", locked to 60", true);
            Game.ToggleSmooth(); yield return 20; frames.Clear(); yield return 240; Report(st + ", smooth motion", false); Game.ToggleSmooth(); yield return 5;
        }
    }

    void Report(string what, bool must)
    {
        var f = frames.OrderBy(x => x).ToList(); if (f.Count == 0) return;
        string s = $"{what}: average {1000 / f.Average():0} FPS, slowest 1% of frames {f[(int)(f.Count * 0.99)]:0.0} ms, worst {f[^1]:0.0} ms, {f.Count(x => x > 25)} frames over 25 ms of {f.Count}";
        if (must) Check(1000 / f.Average() > 58.5, s); else Say(s);
    }
}
