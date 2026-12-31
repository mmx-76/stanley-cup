using System.Text.Json;
using Godot;
using StanleyCup.Core;

namespace StanleyCup;

public enum Nav { Left, Right, Up, Down, Ok, Back, Level, Team, Remove, Start }

/// Something pressed in a menu, and which device pressed it.
public readonly record struct NavEvent(int Device, Nav Kind);

/// Reads both keyboard layouts and up to four controllers. A tap shorter than one frame still counts.
/// Devices: 0 and 1 are the two halves of the keyboard, 2 to 5 are controllers.
public sealed class Controls
{
    public const int Devices = 6;
    public static readonly string[] Actions = ["left", "right", "up", "down", "jump", "attack", "special", "shield", "grab", "gentle"];
    public static readonly string[] PadActions = ["jump", "attack", "special", "shield", "grab"];
    static readonly string[] Sections = ["keyboard1", "keyboard2", "controller"];

    sealed class Pad
    {
        public readonly HashSet<JoyButton> Held = [], Tapped = [];
        public readonly float[] Axis = new float[12];
        public bool TapL, TapR;
        public Vector2 LastNav;
        public int Repeat;
        // For noticing a wireless controller that has gone silent
        public int Quiet, Longest, Pushed; public bool Frozen; public readonly Queue<int> Usual = [];
    }

    /// Bindings by section, then action. Keyboard entries are key names, controller entries are button names.
    public Dictionary<string, Dictionary<string, List<string>>> Map = [];
    /// While a saved player's controls are being changed, theirs. Otherwise the shared ones are.
    public Dictionary<string, Dictionary<string, List<string>>>? Own;
    public Action? OwnSaved;
    Dictionary<string, Dictionary<string, List<string>>> Edit => Own ?? Map;
    public Dictionary<string, Dictionary<string, List<string>>> Shared() => Copy(Map);

    /// Names turned into keys and buttons.
    sealed class Layout
    {
        public readonly Dictionary<string, Key>[] Keys = [[], []];
        public readonly Dictionary<string, List<JoyButton>> Buttons = [];
        public readonly Dictionary<string, (bool l, bool r)> Triggers = [];
    }
    Layout shared = new();
    readonly Layout?[] own = new Layout?[Devices];

    /// Gives the person on a device their own controls, or null for the shared ones. False if they can't be read.
    public bool SetOwn(int device, Dictionary<string, Dictionary<string, List<string>>>? map)
    {
        if (device is < 0 or >= Devices) return true;
        own[device] = null; if (map == null) return true;
        try { own[device] = Build(map); return true; } catch (Exception e) when (e is KeyNotFoundException or InvalidDataException or ArgumentOutOfRangeException) { return false; }
    }

    Dictionary<string, Key> KeysOf(int device) => (own[device] ?? shared).Keys[device];
    /// Two people on one keyboard can't use the same key.
    public bool KeysClash => KeysOf(0).Values.Intersect(KeysOf(1).Values).Any();
    readonly Dictionary<string, Dictionary<string, List<string>>> defaults;
    public Dictionary<string, Key>[] Keys => shared.Keys;
    readonly HashSet<Key> held = [], tapped = [];
    readonly Pad[] pads = [new(), new(), new(), new()];
    readonly List<NavEvent> nav = [];
    readonly string savePath;
    public IReadOnlyCollection<Key> Held => held;

    public Controls(string path, string saved)
    {
        savePath = saved;
        defaults = ReadMap(path);
        Map = Copy(defaults);
        if (File.Exists(saved))
            try { var m = ReadMap(saved); foreach (var (s, a) in m) foreach (var (k, v) in a) if (Map.TryGetValue(s, out var t) && t.ContainsKey(k)) t[k] = v; Apply(); }
            catch (Exception e) { GD.PrintErr("Saved controls ignored: " + e.Message); Map = Copy(defaults); }
        Apply();
    }

    static Dictionary<string, Dictionary<string, List<string>>> ReadMap(string path) => GameData.Read<Dictionary<string, Dictionary<string, List<string>>>>(path);
    static Dictionary<string, Dictionary<string, List<string>>> Copy(Dictionary<string, Dictionary<string, List<string>>> m) => m.ToDictionary(s => s.Key, s => s.Value.ToDictionary(a => a.Key, a => a.Value.ToList()));

    /// Turns the names into keys and buttons. Throws if one is not known.
    public void Apply() => shared = Build(Map);

    static Layout Build(Dictionary<string, Dictionary<string, List<string>>> map)
    {
        var o = new Layout();
        for (int p = 0; p < 2; p++)
            foreach (var a in Actions)
            {
                string name = map[Sections[p]][a][0];
                if (!Enum.TryParse<Key>(name, true, out var k) || k == Key.None) throw new InvalidDataException($"controls: unknown key '{name}'");
                o.Keys[p][a] = k;
            }
        foreach (var a in PadActions)
        {
            var list = new List<JoyButton>(); bool l = false, r = false;
            foreach (var name in map["controller"][a])
                if (name == "LeftTrigger") l = true;
                else if (name == "RightTrigger") r = true;
                else if (Enum.TryParse<JoyButton>(name, true, out var b)) list.Add(b);
                else throw new InvalidDataException($"controls: unknown button '{name}'");
            o.Buttons[a] = list; o.Triggers[a] = (l, r);
        }
        return o;
    }

    /// Gives an action a new key or button. Whatever used it before swaps to the old one.
    public void Bind(int section, string action, string name)
    {
        var map = Edit[Sections[section]];
        var old = map[action].ToList();
        if (section < 2)
            for (int s = 0; s < 2; s++)
                foreach (var a in Actions) if (Edit[Sections[s]][a][0].Equals(name, StringComparison.OrdinalIgnoreCase)) Edit[Sections[s]][a] = old.ToList();
        if (section == 2)
            foreach (var a in PadActions)
            {
                if (a == action || !map[a].Contains(name)) continue;
                map[a].Remove(name);
                if (map[a].Count == 0) map[a] = old.ToList();
            }
        map[action] = [name];
        Apply(); Save();
    }

    public void ResetSection(int section) { Edit[Sections[section]] = Copy(defaults)[Sections[section]]; Apply(); Save(); }

    void Save()
    {
        if (Own != null) { OwnSaved?.Invoke(); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
        File.WriteAllText(savePath, JsonSerializer.Serialize(Map, GameData.Json));
    }

    public string Show(int section, string action) => string.Join(" / ", Edit[Sections[section]][action].Select(Nice));
    /// The first key or button for an action on somebody's own controls.
    public string Cap(int device, string action)
    {
        var o = own[device] ?? shared;
        if (device < 2) return Nice(o.Keys[device][action].ToString());
        if (o.Buttons.TryGetValue(action, out var b) && b.Count > 0) return Nice(b[0].ToString());
        return o.Triggers.TryGetValue(action, out var t) ? t.l ? "LT" : "RT" : "";
    }
    public static string Nice(string n) => n switch { "Semicolon" => ";", "Slash" => "/", "Comma" => ",", "Period" => ".", "Apostrophe" => "'", "LeftTrigger" => "LT", "RightTrigger" => "RT", "LeftShoulder" => "LB", "RightShoulder" => "RB", _ => n };
    public static string DeviceName(int d) => d switch { 0 => "Keyboard left", 1 => "Keyboard right", _ => $"Controller {d - 1}" };
    public static bool Connected(int d) => d < 2 || Input.GetConnectedJoypads().Contains(d - 2) || Fake.Contains(d - 2);
    /// Controllers the self-test pretends are plugged in.
    public static readonly HashSet<int> Fake = [];

    // ---------------------------------------------------------------- events

    readonly int[] sideRun = new int[2]; int sideQuiet;
    /// Presses in a row on one side of the keyboard with none on the other. A pause of three seconds starts the count again.
    public int SideRun(int side) => sideRun[side];
    public void ForgetSides() => sideRun[0] = sideRun[1] = 0;

    void CountSide(Key k)
    {
        bool a = KeysOf(0).ContainsValue(k), b = KeysOf(1).ContainsValue(k); if (a == b) return;
        if (sideQuiet > 180) ForgetSides(); sideQuiet = 0;
        sideRun[a ? 0 : 1]++; sideRun[a ? 1 : 0] = 0;
    }

    public void OnKey(InputEventKey e)
    {
        var k = e.PhysicalKeycode != Key.None ? e.PhysicalKeycode : e.Keycode;
        if (e.Pressed && !e.Echo) CountSide(k);
        if (!e.Echo) { if (e.Pressed) { held.Add(k); tapped.Add(k); } else held.Remove(k); }
        if (!e.Pressed) return;
        for (int p = 0; p < 2; p++)
        {
            Nav? n = k == Keys[p]["left"] ? Nav.Left : k == Keys[p]["right"] ? Nav.Right : k == Keys[p]["up"] ? Nav.Up : k == Keys[p]["down"] ? Nav.Down : null;
            if (n == null && !e.Echo) n = k == Keys[p]["attack"] ? Nav.Ok : k == Keys[p]["special"] ? Nav.Back : k == Keys[p]["jump"] ? Nav.Level : k == Keys[p]["grab"] ? Nav.Team : k == Keys[p]["shield"] ? Nav.Remove : null;
            if (n is { } v) nav.Add(new(p, v));
        }
        // The arrow keys always work in menus, whatever they are bound to
        if (k is Key.Left or Key.Right or Key.Up or Key.Down && !Keys[0].ContainsValue(k) && !Keys[1].ContainsValue(k)) nav.Add(new(0, k == Key.Left ? Nav.Left : k == Key.Right ? Nav.Right : k == Key.Up ? Nav.Up : Nav.Down));
        if (e.Echo) return;
        if (k is Key.Enter or Key.KpEnter or Key.Space) nav.Add(new(-1, Nav.Start));
        if (k == Key.Escape) nav.Add(new(-1, Nav.Back));
    }

    public void OnPad(InputEvent e)
    {
        int d = e.Device; if (d < 0 || d > 3) return;
        var p = pads[d]; Heard(d, p);
        if (e is InputEventJoypadButton b)
        {
            if (b.Pressed) { p.Held.Add(b.ButtonIndex); p.Tapped.Add(b.ButtonIndex); } else p.Held.Remove(b.ButtonIndex);
            if (!b.Pressed) return;
            Nav? n = b.ButtonIndex switch
            {
                JoyButton.A => Nav.Ok, JoyButton.B => Nav.Back, JoyButton.X => Nav.Level, JoyButton.Y => Nav.Team, JoyButton.LeftShoulder or JoyButton.RightShoulder => Nav.Remove, JoyButton.Start => Nav.Start,
                JoyButton.DpadLeft => Nav.Left, JoyButton.DpadRight => Nav.Right, JoyButton.DpadUp => Nav.Up, JoyButton.DpadDown => Nav.Down, _ => null,
            };
            if (n is { } v) nav.Add(new(d + 2, v));
        }
        else if (e is InputEventJoypadMotion m && (int)m.Axis is >= 0 and < 12)
        {
            float was = p.Axis[(int)m.Axis]; p.Axis[(int)m.Axis] = m.AxisValue;
            if (m.Axis == JoyAxis.TriggerLeft && was < 0.35f && m.AxisValue >= 0.35f) p.TapL = true;
            if (m.Axis == JoyAxis.TriggerRight && was < 0.35f && m.AxisValue >= 0.35f) p.TapR = true;
        }
    }

    static void LetGo(Pad p) { p.Held.Clear(); p.Tapped.Clear(); p.TapL = p.TapR = false; Array.Clear(p.Axis); }
    public void Unplugged(int joy) { if (joy is < 0 or > 3) return; var p = pads[joy]; LetGo(p); p.Frozen = false; p.Quiet = p.Longest = p.Pushed = 0; p.Usual.Clear(); }

    // A wireless controller that drops out goes on "holding" its last input until Windows notices, which can take seconds. A stick in somebody's hand is never perfectly still,
    // so silence in the middle of a push means the link is gone. How still is normal differs between controllers, so each one's own habits are learnt first.
    const int Windows = 5, Window = 60, AtLeast = 12, Times = 6;
    /// A controller fell silent while pushed (true), or answered again (false).
    public Action<int, bool>? Silent;
    /// Take what is really held from the engine too, in case a release was missed. Off in self-tests, where somebody else may be using the PC.
    public bool Sync = true;
    /// How many frames of silence give this controller away, or 0 while it is still being learnt.
    public int SilentAfter(int joy) => pads[joy].Usual.Count < Windows ? 0 : Math.Max(AtLeast, Times * pads[joy].Usual.Max());
    static bool IsPushed(Pad p) => new Vector2(p.Axis[0], p.Axis[1]).Length() > 0.5f;

    void Heard(int d, Pad p)
    {
        p.Quiet = 0; if (!p.Frozen) return;
        p.Frozen = false; if (Sync) for (int a = 0; a < 6; a++) p.Axis[a] = Input.GetJoyAxis(d, (JoyAxis)a);
        Silent?.Invoke(d, false);
    }

    /// Once every frame.
    public void Watch()
    {
        for (int d = 0; d < 4; d++)
        {
            var p = pads[d]; p.Quiet++; if (p.Frozen) continue;
            if (Sync)
            {
                p.Held.RemoveWhere(b => !Input.IsJoyButtonPressed(d, b)); for (int a = 0; a < 6; a++) p.Axis[a] = Input.GetJoyAxis(d, (JoyAxis)a);
            }
            if (!IsPushed(p)) continue;
            int limit = SilentAfter(d);
            if (limit > 0 && p.Quiet > limit) { LetGo(p); p.Frozen = true; p.Longest = p.Pushed = 0; Silent?.Invoke(d, true); continue; }
            p.Longest = Math.Max(p.Longest, p.Quiet);
            if (++p.Pushed >= Window) { p.Usual.Enqueue(p.Longest); if (p.Usual.Count > Windows) p.Usual.Dequeue(); p.Longest = p.Pushed = 0; }
        }
    }
    public void Clear() { held.Clear(); tapped.Clear(); nav.Clear(); for (int i = 0; i < 4; i++) { pads[i].Held.Clear(); pads[i].Tapped.Clear(); } }
    public bool Down(Key k) => held.Contains(k) || tapped.Contains(k);

    /// Menu presses since the last call. Holding a stick repeats.
    public List<NavEvent> TakeNav()
    {
        for (int i = 0; i < 4; i++)
        {
            var p = pads[i];
            var s = new Vector2(p.Axis[0], -p.Axis[1]);
            var dir = s.Length() < 0.55f ? Vector2.Zero : MathF.Abs(s.X) > MathF.Abs(s.Y) ? new(MathF.Sign(s.X), 0) : new(0, MathF.Sign(s.Y));
            if (dir != p.LastNav) { p.LastNav = dir; p.Repeat = 0; }
            if (dir == Vector2.Zero) continue;
            if (p.Repeat == 0 || p.Repeat > 20 && p.Repeat % 6 == 0) nav.Add(new(i + 2, dir.X > 0 ? Nav.Right : dir.X < 0 ? Nav.Left : dir.Y > 0 ? Nav.Up : Nav.Down));
            p.Repeat++;
        }
        var list = nav.ToList(); nav.Clear();
        return list;
    }

    // ---------------------------------------------------------------- fighting

    /// Whose right stick does tilts instead of smashes, by device.
    public readonly bool[] StickTilts = new bool[Devices];

    /// The direction pad does emotes in a fight instead of moving.
    public bool PadEmotes = true;
    static readonly Key[][] EmoteKeys = [[Key.Key1, Key.Key2, Key.Key3, Key.Key4], [Key.Key7, Key.Key8, Key.Key9, Key.Key0]];
    static readonly JoyButton[] EmotePads = [JoyButton.DpadUp, JoyButton.DpadLeft, JoyButton.DpadRight, JoyButton.DpadDown];
    /// Which of the four emotes was just asked for, or -1. A key that somebody has bound to a move is left to the move.
    public int Emote(int device)
    {
        if (device < 0) return -1;
        if (device >= 2) return PadEmotes ? Array.FindIndex(EmotePads, b => pads[device - 2].Tapped.Contains(b)) : -1;
        return Array.FindIndex(EmoteKeys[device], k => tapped.Contains(k) && !KeysOf(0).ContainsValue(k) && !KeysOf(1).ContainsValue(k));
    }

    public InputFrame Read(int device)
    {
        if (device < 0) return default;
        if (device >= 2) return ReadPad(pads[device - 2], own[device] ?? shared, StickTilts[device], !PadEmotes);
        var mine = KeysOf(device); bool K(string a) => Down(mine[a]);
        float size = K("gentle") ? 0.5f : 1;
        return new InputFrame
        {
            X = ((K("right") ? 1 : 0) - (K("left") ? 1 : 0)) * size,
            Y = ((K("up") ? 1 : 0) - (K("down") ? 1 : 0)) * size,
            Jump = K("jump"), Attack = K("attack"), Special = K("special"), Shield = K("shield"), Grab = K("grab"),
        };
    }

    static InputFrame ReadPad(Pad p, Layout o, bool tilts, bool dpad)
    {
        bool B(string a)
        {
            foreach (var b in o.Buttons[a]) if (p.Held.Contains(b) || p.Tapped.Contains(b)) return true;
            var (l, r) = o.Triggers[a];
            return l && (p.Axis[(int)JoyAxis.TriggerLeft] > 0.35f || p.TapL) || r && (p.Axis[(int)JoyAxis.TriggerRight] > 0.35f || p.TapR);
        }
        bool H(JoyButton b) => p.Held.Contains(b) || p.Tapped.Contains(b);
        // A round dead zone, then stretched so a full push reaches 1 in every direction
        var s = new Vector2(p.Axis[0], -p.Axis[1]); float len = s.Length();
        s = len < 0.22f ? Vector2.Zero : s / len * Math.Clamp((len - 0.22f) / 0.66f, 0, 1) * 1.05f;
        if (MathF.Abs(s.X) > 0.92f) s.X = MathF.Sign(s.X); if (MathF.Abs(s.Y) > 0.92f) s.Y = MathF.Sign(s.Y);
        if (dpad) { if (H(JoyButton.DpadLeft)) s.X = -1; if (H(JoyButton.DpadRight)) s.X = 1; if (H(JoyButton.DpadUp)) s.Y = 1; if (H(JoyButton.DpadDown)) s.Y = -1; }
        var i = new InputFrame { X = Math.Clamp(s.X, -1, 1), Y = Math.Clamp(s.Y, -1, 1), Jump = B("jump"), Attack = B("attack"), Special = B("special"), Shield = B("shield"), Grab = B("grab") };
        var c = new Vector2(p.Axis[2], -p.Axis[3]);
        if (c.Length() > 0.6f)
        {
            i.Attack = true; i.Flick = !tilts; i.Tilt = tilts; float push = tilts ? 0.7f : 1;
            if (MathF.Abs(c.X) > MathF.Abs(c.Y)) { i.X = MathF.Sign(c.X) * push; i.Y = 0; } else { i.Y = MathF.Sign(c.Y) * push; i.X = 0; }
        }
        return i;
    }

    public void EndFrame() { sideQuiet++; tapped.Clear(); foreach (var p in pads) { p.Tapped.Clear(); p.TapL = p.TapR = false; } }
}
