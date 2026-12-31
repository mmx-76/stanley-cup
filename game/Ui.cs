using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// The feel panel, help screen and key tester. Mouse only, so it never steals a player's keys.
public sealed partial class Ui : Control
{
    public Main Game = null!;
    public readonly Font Bold = new SystemFont { FontNames = ["Segoe UI Black", "Arial Black", "Arial"], FontWeight = 900 };
    public readonly Font Body = new SystemFont { FontNames = ["Segoe UI Semibold", "Segoe UI", "Arial"], FontWeight = 600 };

    PanelContainer panel = null!, help = null!;
    KeyTester tester = null!;
    VBoxContainer presetBox = null!;
    LineEdit nameBox = null!;
    Label toast = null!, fps = null!, held = null!, feelName = null!, saveNote = null!;
    Button dummy = null!, smooth = null!, plats = null!, slow = null!, boxes = null!;
    CheckBox hold = null!; HSlider holdTo = null!;
    readonly List<(HSlider s, Label l, Func<float> get, string fmt)> sliders = [];
    int toastLeft;
    bool quiet;

    public bool PanelOpen => panel.Visible;
    public bool Typing => nameBox.HasFocus();
    public bool Blocking => help.Visible || tester.Visible;
    public static string DummyName(DummyMode m) => m switch { DummyMode.Stand => "stands still", DummyMode.Return => "comes back to the stage", _ => "Player 2 controls it" };

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        var theme = new Theme { DefaultFont = Body, DefaultFontSize = 18 };
        StyleBoxFlat Box(Color c, int pad = 8) => new() { BgColor = c, CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8, CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8, ContentMarginLeft = pad + 4, ContentMarginRight = pad + 4, ContentMarginTop = pad - 3, ContentMarginBottom = pad - 3 };
        theme.SetStylebox("normal", "Button", Box(new("3b3352"))); theme.SetStylebox("hover", "Button", Box(new("554a78"))); theme.SetStylebox("pressed", "Button", Box(new("e0602f")));
        theme.SetStylebox("panel", "PanelContainer", Box(new Color(0.10f, 0.08f, 0.14f, 0.93f), 16));
        Theme = theme;

        fps = Small(); fps.Position = new(18, 12); AddChild(fps);
        held = Small(); held.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft); held.Position = new(18, 38); held.Text = "F1 help   F2 feel panel   F3 hitboxes   F4 key tester   F5 reset"; AddChild(held);
        toast = Small(26); toast.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide); toast.OffsetTop = 84; toast.HorizontalAlignment = HorizontalAlignment.Center; toast.AutowrapMode = TextServer.AutowrapMode.WordSmart; AddChild(toast);

        BuildPanel(); BuildHelp();
        AddChild(tester = new KeyTester { Game = Game, Bold = Bold, Body = Body, Visible = false });
        Game.FeelChanged += Refresh;
        Refresh();
    }

    static Label Small(int size = 18)
    {
        var l = new Label { MouseFilter = MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size); l.AddThemeConstantOverride("outline_size", 7); l.AddThemeColorOverride("font_outline_color", new(0.08f, 0.05f, 0.1f));
        return l;
    }

    Button Btn(Container parent, string text, Action click, bool wide = true)
    {
        var b = new Button { Text = text, FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = wide ? SizeFlags.ExpandFill : SizeFlags.ShrinkBegin };
        b.Pressed += click; parent.AddChild(b); return b;
    }

    HSlider Slider(Container parent, string name, float min, float max, float step, Func<float> get, Action<float> set, string fmt)
    {
        var row = new HBoxContainer(); parent.AddChild(row);
        row.AddChild(new Label { Text = name, CustomMinimumSize = new(118, 0) });
        var s = new HSlider { MinValue = min, MaxValue = max, Step = step, FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, Scrollable = false };
        row.AddChild(s);
        var l = new Label { CustomMinimumSize = new(62, 0), HorizontalAlignment = HorizontalAlignment.Right }; row.AddChild(l);
        s.ValueChanged += v => { l.Text = ((float)v).ToString(fmt); if (!quiet) { set((float)v); FeelTitle(); } };
        sliders.Add((s, l, get, fmt));
        return s;
    }

    void Title(Container p, string t) { var l = new Label { Text = t }; l.AddThemeFontOverride("font", Bold); l.AddThemeFontSizeOverride("font_size", 22); l.AddThemeColorOverride("font_color", new("ffd86b")); p.AddChild(l); }

    void BuildPanel()
    {
        panel = new PanelContainer { CustomMinimumSize = new(420, 0) };
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight); panel.OffsetLeft = -438; panel.OffsetRight = -18; panel.OffsetTop = 18;
        AddChild(panel);
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 7); panel.AddChild(v);
        Title(v, "Feel");
        presetBox = new VBoxContainer(); v.AddChild(presetBox);
        feelName = new Label(); v.AddChild(feelName);
        Slider(v, "Gravity", 15, 80, 0.5f, () => Game.Feel.Gravity, x => Game.Feel.Gravity = x, "0.0");
        Slider(v, "Fall speed", 4, 22, 0.1f, () => Game.Feel.FallSpeed, x => Game.Feel.FallSpeed = x, "0.0");
        Slider(v, "Air control", 0.2f, 2.5f, 0.05f, () => Game.Feel.AirControl, x => Game.Feel.AirControl = x, "0.00");
        Slider(v, "Hitstun", 0.3f, 2, 0.05f, () => Game.Feel.Hitstun, x => Game.Feel.Hitstun = x, "0.00");
        Slider(v, "Knockback", 0.3f, 2, 0.05f, () => Game.Feel.Knockback, x => Game.Feel.Knockback = x, "0.00");
        var row = new HBoxContainer(); v.AddChild(row);
        nameBox = new LineEdit { PlaceholderText = "Name your preset", MaxLength = 24, SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.Click }; row.AddChild(nameBox);
        nameBox.TextSubmitted += _ => Save();
        Btn(row, "Save", Save, false);
        saveNote = new Label { Visible = false }; v.AddChild(saveNote);

        Title(v, "Practice");
        dummy = Btn(v, "", () => { Game.Practice.Mode = (DummyMode)(((int)Game.Practice.Mode + 1) % 3); Refresh(); });
        var r2 = new HBoxContainer(); v.AddChild(r2);
        hold = new CheckBox { Text = "Hold dummy at", FocusMode = FocusModeEnum.None }; r2.AddChild(hold);
        holdTo = new HSlider { MinValue = 0, MaxValue = 200, Step = 5, Value = 100, FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, Scrollable = false }; r2.AddChild(holdTo);
        var hl = new Label { Text = "100%", CustomMinimumSize = new(56, 0), HorizontalAlignment = HorizontalAlignment.Right }; r2.AddChild(hl);
        void SetHold() { hl.Text = $"{holdTo.Value:0}%"; Game.Practice.HoldDamage = hold.ButtonPressed ? (float)holdTo.Value : null; if (hold.ButtonPressed) Game.World.Fighters[1].Damage = (float)holdTo.Value; }
        hold.Toggled += _ => SetHold(); holdTo.ValueChanged += _ => SetHold();
        var r3 = new HBoxContainer(); v.AddChild(r3);
        plats = Btn(r3, "", () => { Game.SetPlatforms(!Game.World.PlatformsOn); Refresh(); });
        slow = Btn(r3, "", () => { Game.SlowBy = Game.SlowBy == 1 ? 2 : Game.SlowBy == 2 ? 4 : 1; Refresh(); });
        var r4 = new HBoxContainer(); v.AddChild(r4);
        boxes = Btn(r4, "", () => { Game.ShowBoxes = !Game.ShowBoxes; Refresh(); });
        smooth = Btn(r4, "", () => { Game.ToggleSmooth(); Refresh(); });
        var r5 = new HBoxContainer(); v.AddChild(r5);
        r5.AddChild(new Label { Text = "Volume", CustomMinimumSize = new(118, 0) });
        var vol = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.05, Value = Game.Sfx.Volume, FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, Scrollable = false }; r5.AddChild(vol);
        vol.ValueChanged += x => { Game.Sfx.Volume = (float)x; Game.SaveSettings(); };
    }

    void Save()
    {
        var err = Game.SaveCustom(nameBox.Text);
        nameBox.ReleaseFocus();
        if (err == null) { Toast($"Saved \"{nameBox.Text.Trim()}\""); nameBox.Text = ""; } else Toast(err);
    }

    void FeelTitle()
    {
        var f = Game.Feel;
        var b = Game.Data.Feels.Values.FirstOrDefault(x => x.Name == f.Name);
        bool changed = b != null && (b.Gravity != f.Gravity || b.FallSpeed != f.FallSpeed || b.AirControl != f.AirControl || b.Hitstun != f.Hitstun || b.Knockback != f.Knockback);
        feelName.Text = changed ? $"{f.Name}, changed (pick it again to undo)" : f.Name;
    }

    public void Refresh()
    {
        quiet = true;
        foreach (var c in presetBox.GetChildren()) { presetBox.RemoveChild(c); c.QueueFree(); }
        HBoxContainer? row = null; int i = 0;
        foreach (var (id, f) in Game.Data.Feels.OrderBy(x => x.Key.StartsWith("custom/") ? 9 : x.Key == "floaty" ? 0 : x.Key == "balanced" ? 1 : 2).ThenBy(x => x.Key))
        {
            if (i++ % 3 == 0) { row = new HBoxContainer(); presetBox.AddChild(row); }
            Btn(row!, f.Name, () => Game.PickFeel(id));
        }
        foreach (var (s, l, get, fmt) in sliders) { s.Value = get(); l.Text = get().ToString(fmt); }
        if (Game.World != null)
        {
            dummy.Text = "Dummy: " + DummyName(Game.Practice.Mode);
            plats.Text = Game.World.PlatformsOn ? "Platforms: on" : "Platforms: off";
        }
        else { dummy.Text = "Dummy: " + DummyName(Game.Practice.Mode); plats.Text = "Platforms: off"; }
        slow.Text = Game.SlowBy == 1 ? "Speed: normal" : $"Speed: 1/{Game.SlowBy}";
        boxes.Text = Game.ShowBoxes ? "Hitboxes: on" : "Hitboxes: off";
        smooth.Text = Game.SmoothMotion ? "Smooth: on" : "Smooth: off";
        FeelTitle();
        quiet = false;
    }

    void BuildHelp()
    {
        help = new PanelContainer { Visible = true };
        help.SetAnchorsAndOffsetsPreset(LayoutPreset.Center); help.GrowHorizontal = GrowDirection.Both; help.GrowVertical = GrowDirection.Both;
        AddChild(help);
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 10); help.AddChild(v);
        var t = new Label { Text = "STANLEY CUP", HorizontalAlignment = HorizontalAlignment.Center }; t.AddThemeFontOverride("font", Bold); t.AddThemeFontSizeOverride("font_size", 54); t.AddThemeColorOverride("font_color", new("ffd86b")); v.AddChild(t);
        v.AddChild(new Label { Text = "Milestone 1: movement and hits. Play as Perfect Tom against a practice dummy.", HorizontalAlignment = HorizontalAlignment.Center });
        var g = new GridContainer { Columns = 2 }; g.AddThemeConstantOverride("h_separation", 34); g.AddThemeConstantOverride("v_separation", 5); v.AddChild(g);
        void Row(string a, string b) { var l = new Label { Text = a }; l.AddThemeColorOverride("font_color", new("ffb27a")); g.AddChild(l); g.AddChild(new Label { Text = b }); }
        Row("A / D", "Run");
        Row("F", "Jump. Tap for a short hop, hold for a full one. Again in the air to double jump");
        Row("S in the air", "Fall fast");
        Row("G", "Jab. Keep tapping for the combo. While running: sliding tackle. In the air: aerials");
        Row("Tap a direction with G", "Smash attack. Keep G held to charge it");
        Row("Hold Shift + direction, G", "Gentler tilt attack. For up and down you can also just hold W or S first");
        Row("H", "Dazzle     Side + H: stag     Up + H: lasso recovery     Down + H: snare");
        Row("R just before landing", "Recover on your feet after a big launch. Shields, grabs and dodges arrive in M2");
        Row("F1  F2  F3  F4", "This help, feel panel, hitboxes, key tester");
        Row("F5  F6  F7  F8", "Reset, reload data files, change the dummy, smooth motion");
        Row("P, then N", "Pause, then step one frame at a time");
        Row("F11", "Full screen on or off");
        var r = new HBoxContainer(); v.AddChild(r);
        Btn(r, "Play", ToggleHelp); Btn(r, "Quit", () => GetTree().Quit());
    }

    public void ToggleHelp() { help.Visible = !help.Visible; tester.Visible = false; Game.Keys.Clear(); }
    public void TogglePanel() => panel.Visible = !panel.Visible;
    public void ToggleKeyTester() { tester.Visible = !tester.Visible; tester.Reset(); help.Visible = false; Game.Keys.Clear(); }
    public void Escape() { if (tester.Visible) tester.Visible = false; else ToggleHelp(); }
    public void Toast(string s, int frames = 130) { toast.Text = s; toastLeft = frames; }

    public void Tick()
    {
        if (toastLeft > 0 && --toastLeft == 0) toast.Text = "";
        fps.Text = $"{Engine.GetFramesPerSecond():0} FPS" + (Game.Paused ? "   PAUSED (N steps one frame)" : "") + (Game.SlowBy > 1 ? $"   1/{Game.SlowBy} speed" : "");
        if (tester.Visible) tester.QueueRedraw();
        string want = Game.ShowBoxes ? "Hitboxes: on" : "Hitboxes: off"; if (boxes.Text != want) boxes.Text = want;
    }
}

/// Shows which keys the keyboard really reports when both players press several at once.
public sealed partial class KeyTester : Control
{
    public Main Game = null!;
    public Font Bold = null!, Body = null!;
    int most;
    readonly bool[] done = new bool[Combos.Length];

    static readonly (string label, string[] p1, string[] p2)[] Combos =
    [
        ("Both running right and attacking", ["right", "attack"], ["right", "attack"]),
        ("Both running left and jumping", ["left", "jump"], ["left", "jump"]),
        ("Both smashing up", ["up", "attack"], ["up", "attack"]),
        ("Both moving, jumping and attacking", ["right", "jump", "attack"], ["left", "jump", "attack"]),
        ("Both using up special while moving", ["up", "right", "special"], ["up", "left", "special"]),
        ("One charging down, one shielding and moving", ["down", "attack"], ["right", "shield", "jump"]),
    ];

    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public void Reset() { most = 0; Array.Clear(done); }

    public override void _Draw()
    {
        DrawRect(new(Vector2.Zero, Size), new(0.08f, 0.06f, 0.12f, 0.95f));
        float cx = Size.X / 2;
        void T(string s, float x, float y, int size, Color c, Font? f = null, float w = -1, HorizontalAlignment a = HorizontalAlignment.Left) => DrawString(f ?? Body, new(x, y), s, a, w, size, c);
        T("Key tester", 0, 84, 48, new("ffd86b"), Bold, Size.X, HorizontalAlignment.Center);
        T("Hold each group below together with two people. A line turns green once every key in it registers at the same time.", 0, 122, 20, Colors.White, null, Size.X, HorizontalAlignment.Center);
        var keys = Game.Keys;
        most = Math.Max(most, keys.Held.Count);
        for (int p = 0; p < 2; p++)
        {
            float x0 = cx + (p == 0 ? -610 : 70);
            T(p == 0 ? "Player 1" : "Player 2", x0, 178, 26, Overlay.Side[p], Bold);
            var spots = new Dictionary<string, Vector2> { ["up"] = new(1, 0), ["left"] = new(0, 1), ["down"] = new(1, 1), ["right"] = new(2, 1), ["shield"] = new(4, 0), ["grab"] = new(5, 0), ["jump"] = new(3.6f, 1), ["attack"] = new(4.6f, 1), ["special"] = new(5.6f, 1), ["gentle"] = new(0, 2) };
            foreach (var (a, at) in spots)
            {
                var k = keys.Keys[p][a]; bool on = keys.Held.Contains(k);
                var r = new Rect2(x0 + at.X * 80, 196 + at.Y * 80, 74, 74);
                DrawStyleBox(new StyleBoxFlat { BgColor = on ? new Color("35c759") : new Color("3b3352"), CornerRadiusBottomLeft = 10, CornerRadiusBottomRight = 10, CornerRadiusTopLeft = 10, CornerRadiusTopRight = 10 }, r);
                string n = k switch { Key.Semicolon => ";", Key.Slash => "/", _ => k.ToString() };
                T(n, r.Position.X, r.Position.Y + 34, n.Length > 2 ? 18 : 26, Colors.White, Bold, 74, HorizontalAlignment.Center);
                T(a, r.Position.X, r.Position.Y + 60, 13, new(1, 1, 1, 0.75f), null, 74, HorizontalAlignment.Center);
            }
        }
        T($"Held now: {keys.Held.Count}     Most at once: {most}", 0, 484, 28, Colors.White, Bold, Size.X, HorizontalAlignment.Center);
        for (int i = 0; i < Combos.Length; i++)
        {
            var (label, a, b) = Combos[i];
            string N(int p, string s) { var k = keys.Keys[p][s]; return k switch { Key.Semicolon => ";", Key.Slash => "/", _ => k.ToString() }; }
            var need = a.Select(s => keys.Keys[0][s]).Concat(b.Select(s => keys.Keys[1][s])).ToList();
            int have = need.Count(keys.Held.Contains);
            if (have == need.Count) done[i] = true;
            float y = 536 + i * 42;
            var c = done[i] ? new Color("35c759") : Colors.White;
            T(done[i] ? "OK" : $"{have}/{need.Count}", cx - 600, y, 22, c, Bold);
            T(label, cx - 530, y, 22, c);
            T(string.Join(" + ", a.Select(s => N(0, s))) + "   with   " + string.Join(" + ", b.Select(s => N(1, s))), cx + 30, y, 22, c);
        }
        T("If a line never turns green, your keyboard drops that group. Note which one. F4 or Esc closes this.", 0, 812, 20, new(1, 1, 1, 0.8f), null, Size.X, HorizontalAlignment.Center);
    }
}
