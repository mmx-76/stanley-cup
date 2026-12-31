using System.Text;
using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Runs the real game with simulated key presses, saves screenshots and writes a report.
/// Start with: StanleyCup.exe -- --selftest <folder>
public sealed partial class SelfTest : Node
{
    public Main Game = null!;
    public Ui UiPanel = null!;
    public string OutDir = "", Part = "all";   // Part: moves, rest or speed
    bool Do(string p) => Part == "all" || Part == p;
    readonly StringBuilder log = new();
    IEnumerator<int>? script;
    int wait, fails, shots;
    readonly List<double> frames = [];
    ulong lastUsec;

    void Say(string s) { log.AppendLine(s); GD.Print(s); }
    void Check(bool ok, string s) { if (!ok) fails++; Say((ok ? "ok    " : "FAIL  ") + s); }

    static void Send(Key k, bool down) => Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = down });
    static readonly Key[] All = [Key.A, Key.D, Key.W, Key.S, Key.F, Key.G, Key.H, Key.R, Key.Shift, Key.Left, Key.Right, Key.Up, Key.Down, Key.K, Key.L, Key.Semicolon];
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
        if (script.MoveNext()) { wait = script.Current - 1; return; }
    }

    void Shot(string name)
    {
        shots++;
        string path = Path.Combine(OutDir, name + ".png");
        // Wait for this frame to be drawn before copying it
        RenderingServer.Singleton.Connect(RenderingServer.SignalName.FramePostDraw, Callable.From(() => GetViewport().GetTexture().GetImage().SavePng(path)), (uint)ConnectFlags.OneShot);
    }

    void Set(float a, float b, float dmg = 0)
    {
        Release(); Game.Keys.Clear(); Game.Practice.HoldDamage = null; Game.NewWorld();
        Game.World.Fighters[0].Place(new(a, 0), 1); Game.World.Fighters[1].Place(new(b, 0), -1); Game.World.Fighters[1].Damage = dmg;
    }

    IEnumerable<int> Run()
    {
        Directory.CreateDirectory(OutDir);
        var me = Game.World.Fighters[0];
        yield return 30;
        if (Do("moves")) { Shot("01_help"); yield return 5; }
        UiPanel.ToggleHelp();
        if (Do("moves")) {
        Set(-3, 3); yield return 90;
        Shot("02_idle_panel"); yield return 5;

        // Key press to change on screen, through the real input path
        foreach (var (name, key) in new[] { ("run", Key.D), ("jump", Key.F), ("jab", Key.G), ("special", Key.H) })
        {
            Set(-3, 3); yield return 30;
            me = Game.World.Fighters[0]; var s0 = me.State; Send(key, true); int n = 0;
            while (n < 12) { yield return 1; n++; if (name == "jump" ? !me.Grounded : me.State != s0) break; }
            Send(key, false);
            Check(n <= 3, $"{name}: responds on fight frame {n} after the key press (limit 3)");
        }
        // A tap that is pressed and released inside one frame
        Set(-3, 3); yield return 20; Send(Key.G, true); Send(Key.G, false); yield return 2;
        Check(Game.World.Fighters[0].Move?.Id == "jab1", "a tap shorter than one frame still jabs");
        yield return 30;

        UiPanel.TogglePanel();
        var moves = new (string id, Key[] keys, bool air, float gap, int extra)[]
        {
            ("jab1", [Key.G], false, 1.1f, 0), ("smash_side", [Key.D, Key.G], false, 1.5f, 0), ("smash_up", [Key.W, Key.G], false, 0.6f, 0), ("smash_down", [Key.S, Key.G], false, 1.2f, 0),
            ("tilt_side", [Key.Shift, Key.D, Key.G], false, 1.5f, 0), ("tilt_up", [Key.Shift, Key.W, Key.G], false, 0.7f, 0), ("tilt_down", [Key.Shift, Key.S, Key.G], false, 1.2f, 0),
            ("air_neutral", [Key.G], true, 0.8f, 0), ("air_forward", [Key.D, Key.G], true, 1.1f, 0), ("air_back", [Key.A, Key.G], true, 1.2f, 0), ("air_up", [Key.W, Key.G], true, 0.8f, 0), ("air_down", [Key.S, Key.G], true, 0.3f, 4),
            ("special_neutral", [Key.H], false, 1.4f, 0), ("special_side", [Key.D, Key.H], false, 3f, 12), ("special_up", [Key.W, Key.H], false, 5f, 3), ("special_down", [Key.S, Key.H], false, 3f, 12),
        };
        foreach (var (id, keys, air, gap, extra) in moves)
        {
            Set(-1, -1 + gap, 30); if (air) { Game.World.Fighters[1].Place(new(5, 0), -1); }
            yield return 45;
            me = Game.World.Fighters[0];
            if (air) { Send(Key.F, true); yield return 16; }
            foreach (var k in keys) Send(k, true);
            yield return 2; Release();
            var m = Game.Data.Fighters["perfect_tom"].Moves[id];
            string got = me.Move?.Id ?? "none";
            Check(got == id, $"keys for {id} gave {got}");
            if (got != id) continue;
            if (id is "smash_side") { Shot("move_smash_side_windup"); }
            for (int g = 0; g < 60 && me.Move != null && me.MoveFrame < m.Startup + 2 + extra; g++) yield return 1;
            Shot("move_" + id); yield return 40;
        }

        } else UiPanel.TogglePanel();
        if (Do("rest")) {
        // Running and the sliding tackle
        Set(-6, 1.5f, 40); yield return 20; Send(Key.D, true); yield return 22; Shot("run"); yield return 2; Send(Key.G, true); yield return 13; Shot("move_dash_attack"); yield return 40; Release();
        // Full charge at 105% from centre must KO
        Set(-1.2f, 0, 105); yield return 40; int kos = Game.World.Fighters[0].Kos;
        Send(Key.D, true); Send(Key.G, true); yield return 60; Shot("charge");
        for (int g = 0; g < 60 && Game.World.Fighters[1].Hitstop == 0; g++) yield return 1;
        yield return 4; Shot("charge_hit"); yield return 22; Shot("launch");
        for (int g = 0; g < 90 && Game.World.Fighters[0].Kos == kos; g++) yield return 1;
        Check(Game.World.Fighters[0].Kos == kos + 1, "full charge from centre KOs the dummy at 105%");
        yield return 5; Shot("ko"); yield return 160; Release();
        Check(Game.World.Fighters[1].Damage == 0, "dummy comes back at 0%"); 
        // Lasso back from off stage
        Set(-3, 3); yield return 10; me = Game.World.Fighters[0]; me.Place(new(-11.2f, -2.4f), 1); me.JumpsLeft = 0;
        Send(Key.W, true); Send(Key.H, true); yield return 12; Shot("lasso_ledge"); Release(); yield return 90;
        Check(me.Grounded && me.Pos.Y >= 0, "lasso brings Tom back to the stage");
        Set(0, 5); yield return 20; Game.CloseUp = (new(1.6f, 1.6f, 4.2f), new(0.1f, 1.15f, 0)); yield return 3; Shot("portrait"); yield return 3; Game.CloseUp = null;
        // Stun, trip and lying poses
        Set(-1, 0.4f); yield return 20; Send(Key.H, true); yield return 2; Release(); yield return 26; Shot("stunned"); yield return 60;
        Set(-1, 3); yield return 5; Game.World.SpawnEntity(Game.World.Fighters[0], Game.Data.Fighters["perfect_tom"].Projectiles["snare"]); yield return 30;
        if (Game.World.Entities.Count > 0) Game.World.Fighters[1].Place(new(Game.World.Entities[0].Pos.X, 0), -1);
        yield return 16; Shot("tripped"); Check(Game.World.Fighters[1].State == State.Tripped, "snare trips the dummy"); yield return 40;

        // Panels and debug view
        Set(-1.2f, 0.2f, 40); Game.ShowBoxes = true; yield return 40; Send(Key.Shift, true); Send(Key.D, true); Send(Key.G, true); yield return 13; Shot("debug_view"); Release(); yield return 30; Game.ShowBoxes = false;
        UiPanel.TogglePanel(); UiPanel.ToggleKeyTester(); Send(Key.D, true); Send(Key.G, true); Send(Key.Right, true); Send(Key.L, true); yield return 4; Shot("key_tester"); yield return 3; Release(); UiPanel.ToggleKeyTester();
        foreach (var id in new[] { "floaty", "fast", "balanced" }) { Game.PickFeel(id); Check(Game.World.Feel.Gravity == Game.Data.Feels[id].Gravity, id + " preset applies to the fight at once"); yield return 2; }
        Game.SetPlatforms(true); Game.Practice.Mode = DummyMode.Return; UiPanel.Refresh(); yield return 20; Shot("platforms"); yield return 5; Game.SetPlatforms(false);

        }
        if (Do("speed")) {
        // Speed: ten busy seconds at the 60 FPS lock, then uncapped
        Set(-1, 1, 0); yield return 60; frames.Clear();
        var keysToMash = new[] { Key.A, Key.D, Key.F, Key.G, Key.H, Key.W, Key.S }; var rng = new Random(4);
        for (int i = 0; i < 600; i++) { if (i % 5 == 0) Send(keysToMash[rng.Next(7)], rng.Next(2) == 0); yield return 1; }
        Release(); Report("locked to 60");
        bool was = Game.SmoothMotion; if (!was) Game.ToggleSmooth(); yield return 30; frames.Clear();
        for (int i = 0; i < 300; i++) { if (i % 5 == 0) Send(keysToMash[rng.Next(7)], rng.Next(2) == 0); yield return 1; }
        Release(); Report("smooth motion");
        if (!was) Game.ToggleSmooth();
        }
        Say($"{shots} screenshots, {fails} failures"); File.WriteAllText(Path.Combine(OutDir, $"report_{Part}.txt"), log.ToString());
        yield return 10;
        GetTree().Quit(fails == 0 ? 0 : 1);
        yield return 1000;
    }

    void Report(string what)
    {
        var f = frames.OrderBy(x => x).ToList(); if (f.Count == 0) return;
        double avg = f.Average();
        Say($"{what}: average {1000 / avg:0} FPS, slowest 1% of frames {f[(int)(f.Count * 0.99)]:0.0} ms, worst {f[^1]:0.0} ms, {f.Count(x => x > 25)} frames over 25 ms of {f.Count}");
    }
}
