using System.Text.Json;
using Godot;
using StanleyCup.Core;

namespace StanleyCup;

public sealed partial class Main : Node3D
{
    public World World = null!;
    public GameData Data = null!;
    public Controls Keys = null!;
    public Practice Practice = new();
    public Camera3D Cam = null!;
    public Sfx Sfx = null!;
    public FeelDef Feel = null!;
    public bool ShowBoxes, Paused, SmoothMotion;
    public int SlowBy = 1;
    public string DataDir = "", SaveDir = "";
    public event Action? FeelChanged;

    StageView stage = null!;
    Fx fx = null!;
    Ui ui = null!;
    Overlay overlay = null!;
    PoseBook poses = null!;
    readonly List<FighterView> views = [];
    readonly InputFrame[] inputs = new InputFrame[2];
    int slowCount;
    bool stepOnce;
    float shake, time;
    int koFrames;
    Vector3 koAt, camPos = new(0, 2.6f, 20), lastCam = new(0, 2.6f, 20);
    SelfTest? test;
    public (Vector3 from, Vector3 to)? CloseUp;   // used by the self-test for portraits

    sealed class Settings { public string Feel { get; set; } = "Balanced"; public bool SmoothMotion { get; set; } public float Volume { get; set; } = 0.8f; }

    public override void _Ready()
    {
        bool editor = OS.HasFeature("editor");
        string home = editor ? ProjectSettings.GlobalizePath("res://") : Path.GetDirectoryName(OS.GetExecutablePath())!;
        DataDir = Path.Combine(home, "data");
        SaveDir = Path.Combine(home, "saves");
        Engine.MaxFps = 60;
        Input.UseAccumulatedInput = false;

        Cam = new Camera3D { Fov = 36, Position = new(0, 2.6f, 20), Current = true }; AddChild(Cam);
        AddChild(Sfx = new Sfx());
        try
        {
            Data = GameData.Load(DataDir);
            Keys = new Controls(Path.Combine(DataDir, "controls.json"));
            poses = new PoseBook(Path.Combine(DataDir, "poses", "perfect_tom.json"));
        }
        catch (Exception e)
        {
            GD.PrintErr(e.Message);
            OS.Alert("A data file could not be read:\n\n" + e.Message, "Stanley Cup");
            GetTree().Quit(1); SetProcess(false); SetPhysicsProcess(false); return;
        }
        LoadSaved();
        var st = Data.Stages["practice_yard"];
        AddChild(stage = new StageView()); stage.Build(st);
        AddChild(fx = new Fx());
        var layer = new CanvasLayer(); AddChild(layer);
        layer.AddChild(overlay = new Overlay { Game = this });
        layer.AddChild(ui = new Ui { Game = this });
        overlay.Bold = ui.Bold; overlay.Body = ui.Body;
        NewWorld();

        var args = OS.GetCmdlineUserArgs();
        int t = Array.IndexOf(args, "--selftest");
        if (t >= 0) AddChild(test = new SelfTest { Game = this, UiPanel = ui, OutDir = t + 1 < args.Length ? args[t + 1] : SaveDir, Part = t + 2 < args.Length ? args[t + 2] : "all" });
    }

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
            if (File.Exists(SettingsPath))
            {
                var s = GameData.Read<Settings>(SettingsPath);
                Feel = (Data.Feels.Values.FirstOrDefault(f => f.Name == s.Feel) ?? Feel).Clone();
                SmoothMotion = s.SmoothMotion; Sfx.Volume = s.Volume;
            }
        }
        catch (Exception e) { GD.PrintErr("Saved settings ignored: " + e.Message); }
        ApplySmooth();
    }

    public void SaveSettings()
    {
        if (test != null) return;
        Directory.CreateDirectory(SaveDir);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(new Settings { Feel = Feel.Name, SmoothMotion = SmoothMotion, Volume = Sfx.Volume }, GameData.Json));
    }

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

    public void ToggleSmooth() { SmoothMotion = !SmoothMotion; ApplySmooth(); SaveSettings(); ui.Toast(SmoothMotion ? "Smooth motion on" : "Smooth motion off: locked to 60 FPS"); }
    void ApplySmooth() => Engine.MaxFps = SmoothMotion ? 0 : 60;

    // ---------------------------------------------------------------- the fight

    public void NewWorld()
    {
        bool plats = World?.PlatformsOn ?? false;
        var tom = Data.Fighters["perfect_tom"];
        World = new World(Data.Rules, Feel, Data.Stages["practice_yard"], tom, tom) { PlatformsOn = plats };
        foreach (var v in views) v.QueueFree();
        views.Clear(); fx.Clear();
        foreach (var f in World.Fighters) { var v = new FighterView(); AddChild(v); v.Setup(f, poses, f.Id == 1); views.Add(v); }
        if (Practice.HoldDamage is float d) World.Fighters[1].Damage = d;
        stage.ShowPlatforms(plats);
    }

    public void SetPlatforms(bool on)
    {
        World.PlatformsOn = on; stage.ShowPlatforms(on);
        if (!on) foreach (var f in World.Fighters) if (f.OnPlatform != null) f.Place(f.Pos + new System.Numerics.Vector2(0, 0.01f), f.Facing);
    }

    public void Reload()
    {
        try
        {
            var d = GameData.Load(DataDir); var k = new Controls(Path.Combine(DataDir, "controls.json")); var p = new PoseBook(Path.Combine(DataDir, "poses", "perfect_tom.json"));
            foreach (var (id, f) in Data.Feels) if (id.StartsWith("custom/")) d.Feels[id] = f;
            Data = d; Keys = k; poses = p;
            var same = Data.Feels.Values.FirstOrDefault(f => f.Name == Feel.Name); if (same != null) Feel = same.Clone();
            NewWorld(); FeelChanged?.Invoke(); ui.Toast("Data files reloaded");
        }
        catch (Exception e) { ui.Toast("Not reloaded. " + e.Message, 420); }
    }

    public override void _Input(InputEvent e)
    {
        if (e is not InputEventKey k || Keys == null) return;
        if (ui.Typing) { Keys.Clear(); return; }
        Keys.OnKey(k);
        if (!k.Pressed || k.Echo) return;
        switch (k.PhysicalKeycode != Key.None ? k.PhysicalKeycode : k.Keycode)
        {
            case Key.F1: ui.ToggleHelp(); break;
            case Key.F2: ui.TogglePanel(); break;
            case Key.F3: ShowBoxes = !ShowBoxes; break;
            case Key.F4: ui.ToggleKeyTester(); break;
            case Key.F5: NewWorld(); break;
            case Key.F6: Reload(); break;
            case Key.F7: Practice.Mode = (DummyMode)(((int)Practice.Mode + 1) % 3); ui.Refresh(); ui.Toast("Dummy: " + Ui.DummyName(Practice.Mode)); break;
            case Key.F8: ToggleSmooth(); ui.Refresh(); break;
            case Key.P: Paused = !Paused; break;
            case Key.N: if (Paused) stepOnce = true; break;
            case Key.F11: DisplayServer.WindowSetMode(DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen ? DisplayServer.WindowMode.Windowed : DisplayServer.WindowMode.Fullscreen); break;
            case Key.Escape: ui.Escape(); break;
        }
    }

    public override void _Notification(int what) { if (what == NotificationWMWindowFocusOut) Keys?.Clear(); }

    public override void _PhysicsProcess(double delta)
    {
        lastCam = camPos;
        bool run = !Paused || stepOnce;
        if (run && SlowBy > 1 && ++slowCount % SlowBy != 0 && !stepOnce) run = false;
        stepOnce = false;
        if (run && !ui.Blocking)
        {
            inputs[0] = Keys.Read(0);
            inputs[1] = Practice.Mode == DummyMode.Player2 ? Keys.Read(1) : Practice.Think(World, World.Fighters[1]);
            World.Step(inputs);
            Practice.AfterStep(World.Fighters[1]);
            foreach (var v in views) v.Tick(World.Events);
            fx.OnEvents(World); Sfx.OnEvents(World); overlay.Tick(World);
            foreach (var e in World.Events)
            {
                if (e.Type == Ev.Hit) shake = MathF.Max(shake, e.Value * 0.011f);
                if (e.Type == Ev.Ko) { shake = 0.85f; koFrames = 30; koAt = new(e.Pos.X, e.Pos.Y, 0); }
            }
            Keys.EndFrame();
        }
        else if (ui.Blocking) Keys.EndFrame();
        MoveCamera();
        ui.Tick();
        test?.Tick();
    }

    void MoveCamera()
    {
        var s = World.Stage;
        Vector2 lo = new(1e9f, 1e9f), hi = new(-1e9f, -1e9f);
        foreach (var f in World.Fighters)
        {
            if (f.State == State.Dead) continue;
            // Look slightly ahead of fast movement so launched fighters stay in view
            var ahead = f.Pos + (f.Vel + f.Launch) * 0.06f;
            float x = Math.Clamp(ahead.X, s.BlastLeft + 2.5f, s.BlastRight - 2.5f), y = Math.Clamp(ahead.Y + 1, s.BlastBottom + 3, s.BlastTop - 2);
            lo = new(MathF.Min(lo.X, x), MathF.Min(lo.Y, y)); hi = new(MathF.Max(hi.X, x), MathF.Max(hi.Y, y));
        }
        if (lo.X > hi.X) { lo = new(-3, 1); hi = new(3, 2); }
        var mid = (lo + hi) / 2; var size = hi - lo;
        float aspect = 16f / 9f;
        float height = MathF.Max((size.X + 7.5f) / aspect, size.Y + 5.2f);
        height = Math.Clamp(height, 7.4f, 24);
        float dist = height / (2 * MathF.Tan(Mathf.DegToRad(Cam.Fov / 2)));
        var want = new Vector3(mid.X * 0.9f, MathF.Max(mid.Y * 0.85f + 0.75f, -2.5f), dist);
        float speed = want.Z > camPos.Z ? 0.16f : 0.07f;
        if (koFrames > 0)
        {
            koFrames--;
            if (koFrames > 8) { want = new Vector3(Mathf.Lerp(want.X, koAt.X, 0.5f), Mathf.Lerp(want.Y, koAt.Y, 0.35f), want.Z * 0.72f); speed = 0.2f; }
        }
        camPos = camPos.Lerp(want, speed);
        shake *= 0.86f;
    }

    public override void _Process(double delta)
    {
        if (World == null || views.Count == 0) return;
        time += (float)delta;
        float k = SmoothMotion && !Paused && SlowBy == 1 ? (float)Engine.GetPhysicsInterpolationFraction() : 1;
        foreach (var v in views) v.Draw(k, time);
        fx.DrawEntities(World, k);
        var c = lastCam.Lerp(camPos, k);
        var jolt = shake > 0.01f ? new Vector3(MathF.Sin(time * 91) * shake, MathF.Cos(time * 113) * shake, 0) : default;
        Cam.Position = c + jolt + new Vector3(0, 0.5f, 0);
        Cam.LookAt(new Vector3(c.X, c.Y, 0) + jolt * 0.7f, Vector3.Up);
        if (CloseUp is var (from, to)) { Cam.Position = from; Cam.LookAt(to, Vector3.Up); }
        // Leave room for the feel panel, so it never covers the fight
        float room = ui.PanelOpen ? c.Z * MathF.Tan(Mathf.DegToRad(Cam.Fov / 2)) * 0.42f : 0;
        Cam.HOffset = Mathf.Lerp(Cam.HOffset, room, Math.Clamp((float)delta * 9, 0, 1));
        overlay.QueueRedraw();
    }
}
