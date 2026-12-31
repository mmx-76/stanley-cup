using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Drawn on top of the 3D view: damage numbers, lives, the clock, announcements and the hitbox debug view.
public sealed partial class Overlay : Control
{
    public Main Game = null!;
    public static readonly Font Bold = new SystemFont { FontNames = ["Segoe UI Black", "Arial Black", "Arial"], FontWeight = 900 };
    public static readonly Font Body = new SystemFont { FontNames = ["Segoe UI Semibold", "Segoe UI", "Arial"], FontWeight = 600 };
    public static readonly Color[] Palette = [new("ff5a4d"), new("4aa8ff"), new("4fd268"), new("ffc93b")];
    public static readonly string[] TeamNames = ["Red", "Blue", "Green", "Yellow"];
    public static readonly Color[] Side = [.. Palette];
    public static Color SideOf(Fighter f) => Side[f.Id];
    public int Clock;
    readonly float[] bump = new float[4];
    (string id, int skin)[] who = [];
    int bigTimer, bigLife = 1;
    string bigText = "", small = "";
    // Combo counter for training
    public int Combo, BestCombo; public float ComboDamage; int comboShow;

    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }

    public void NewFight((string, int)[] fighters) { who = fighters; bigTimer = 0; Array.Clear(bump); Combo = comboShow = BestCombo = 0; ComboDamage = 0; }

    void Say(string s, int frames, string under = "") { bigText = s; bigTimer = bigLife = frames; small = under; }

    public void Phase(Phase was, Match m)
    {
        if (m.Phase == Core.Phase.Countdown && m.Frame % 60 == 1) { Say($"{3 - m.Frame / 60}", 58); Game.Sfx.Play("ready", -4, 0); }
        if (was == Core.Phase.Countdown && m.Phase == Core.Phase.Fight) { Say("FIGHT!", 50); Game.Sfx.Play("back", -3, 0); }
        if (was != Core.Phase.Decider && m.Phase == Core.Phase.Decider) Say("DECIDER!", 110, "A tie at the top. One life each.");
        if (was != Core.Phase.Over && m.Phase == Core.Phase.Over) Say(m.Rules.Timed && m.TimeLeft <= 0 ? "TIME!" : "FINISHED!", 150);
        if (m.Phase == Core.Phase.Fight && m.TimeLeft is 600 or 1800 && m.TimeLeft > 0) Say(m.TimeLeft == 600 ? "10 seconds" : "30 seconds", 60);
    }

    public void Tick(World w)
    {
        for (int i = 0; i < 4; i++) bump[i] *= 0.82f;
        if (bigTimer > 0) bigTimer--;
        foreach (var e in w.Events)
        {
            if (e.Type == Ev.Hit) bump[e.Fighter] = 0.25f + e.Value * 0.035f;
            if (Game.Mode != Mode.Practice) continue;
            if (e.Type == Ev.Ko) Say(e.Fighter == 0 ? "OUT!" : $"KO at {e.Value:0}%", 70);
            if (e.Type == Ev.Hit && e.Fighter == 1 && e.Other == 0) { Combo++; ComboDamage += e.Value; BestCombo = Math.Max(BestCombo, Combo); comboShow = 90; }
        }
        if (Game.Mode == Mode.Practice)
        {
            var d = w.Fighters[1];
            if (d.State is not (State.Hitstun or State.Held or State.Stunned or State.Tripped or State.Released) && d.Hitstop == 0 && Combo > 0) { if (--comboShow <= 0) { Combo = 0; ComboDamage = 0; } else if (comboShow < 80) broken = true; }
            else if (broken) { Combo = 1; ComboDamage = w.Events.Where(e => e.Type == Ev.Hit && e.Fighter == 1).Sum(e => e.Value); broken = false; }
        }
    }
    bool broken;

    Vector2 P(System.Numerics.Vector2 v) => Game.Cam.UnprojectPosition(new(v.X, v.Y, 0));

    void Text(Font f, Vector2 at, string s, int size, Color c, HorizontalAlignment a = HorizontalAlignment.Left, float width = -1, int line = 8)
    {
        DrawStringOutline(f, at, s, a, width, size, line, new(0.08f, 0.05f, 0.1f, c.A));
        DrawString(f, at, s, a, width, size, c);
    }

    public override void _Draw()
    {
        var w = Game.World;
        if (w == null || Game.Mode == Mode.Menu || Game.Screens.HideHud) return;
        if (Game.ShowBoxes) DrawBoxes(w);
        var m = Game.Match;
        int n = w.Fighters.Count; float pw = 300, gap = n == 4 ? 34 : 70, x0 = (Size.X - n * pw - (n - 1) * gap) / 2;
        for (int i = 0; i < n; i++)
        {
            var f = w.Fighters[i]; bool gone = f.State == State.Out;
            float x = x0 + i * (pw + gap), y = Size.Y - 122;
            DrawStyleBox(Panel(gone ? new("6b6675") : Side[i]), new Rect2(x, y, pw, 100));
            if (i < who.Length && Game.Screens.Pics.Face(who[i].id, who[i].skin) is { } face) DrawTextureRect(face, new(x + 4, y - 26, 124, 124), false, gone ? new(0.4f, 0.4f, 0.45f, 0.7f) : Colors.White);
            float t = Math.Clamp(f.Damage / 150, 0, 1);
            var c = new Color(1, 1, 1).Lerp(new Color("ffd13b"), Math.Clamp(t * 2, 0, 1)).Lerp(new Color("e8241f"), Math.Clamp(t * 2 - 1, 0, 1));
            if (!gone)
            {
                int size = (int)(54 * (1 + bump[i])); string whole = $"{MathF.Floor(f.Damage + 0.001f):0}";
                Text(Bold, new(x + 128, y + 62), whole, size, c, HorizontalAlignment.Left, -1, 12);
                float ww = Bold.GetStringSize(whole, HorizontalAlignment.Left, -1, size).X;
                Text(Bold, new(x + 132 + ww, y + 62), $".{(int)(f.Damage * 10 + 0.01f) % 10}%", 24, c);
            }
            else Text(Bold, new(x + 128, y + 60), "OUT", 44, new("b9b3c4"), HorizontalAlignment.Left, -1, 10);
            string name = Game.Mode == Mode.Practice ? (i == 0 ? "You" : "Dummy") : Game.NameOf(Game.Playing[i], i);
            Text(Body, new(x + 128, y + 88), $"{name}  ·  {f.Def.Name}", 15, Colors.White, HorizontalAlignment.Left, pw - 134, 5);
            if (m != null && !m.Rules.Timed)
                for (int k = 0; k < Math.Max(0, f.Lives); k++) { var at = new Vector2(x + pw - 16 - k * 21, y + 18); DrawCircle(at, 9, new(0.08f, 0.05f, 0.1f)); DrawCircle(at, 6.5f, Side[i]); }
            else if (m != null) Text(Bold, new(x + pw - 100, y + 26), $"{m.Tallies[i].Kos} KO", 20, Colors.White, HorizontalAlignment.Right, 90, 6);
            if (Game.Mode == Mode.Fight && !gone) Tag(f, i);
        }
        if (m != null)
        {
            int sec = Math.Max(0, (m.TimeLeft + 59) / 60);
            if (m.Phase is Core.Phase.Countdown or Core.Phase.Fight) Text(Bold, new(0, 62), $"{sec / 60}:{sec % 60:00}", 46, sec <= 10 ? new("ff5a4d") : Colors.White, HorizontalAlignment.Center, Size.X, 12);
        }
        // Arrows for anyone outside the picture
        for (int i = 0; i < n; i++)
        {
            var f = w.Fighters[i];
            if (f.State is State.Dead or State.Out) continue;
            var p = P(f.Pos + new System.Numerics.Vector2(0, 1));
            var c = new Vector2(Math.Clamp(p.X, 56, Size.X - 56), Math.Clamp(p.Y, 56, Size.Y - 190));
            if (new Rect2(-20, -20, Size.X + 40, Size.Y + 40).HasPoint(p)) continue;
            var d = (p - c).Normalized(); var q = d.Orthogonal();
            DrawCircle(c, 40, new(0.08f, 0.05f, 0.1f)); DrawCircle(c, 36, Side[i]);
            if (Game.Screens.Pics.Face(who[i].id, who[i].skin) is { } face) DrawTextureRect(face, new(c - new Vector2(32, 32), new(64, 64)), false);
            DrawColoredPolygon([c + d * 58, c + d * 38 + q * 14, c + d * 38 - q * 14], Side[i]);
        }
        if (Combo > 1)
        {
            float pop = comboShow > 84 ? 1.2f : 1;
            Text(Bold, new(60, 300), $"{Combo} hits", (int)(52 * pop), new("ffd86b"), HorizontalAlignment.Left, -1, 14);
            Text(Body, new(62, 336), $"{ComboDamage:0.0}% damage", 24, Colors.White);
        }
        if (Game.Mode == Mode.Practice && BestCombo > 1) Text(Body, new(62, 366), $"Best this session: {BestCombo}", 18, new(1, 1, 1, 0.8f));
        if (bigTimer > 0)
        {
            float a = Math.Clamp(bigTimer / 12f, 0, 1), pop = 1 + MathF.Max(0, bigTimer - bigLife + 10) * 0.06f;
            Text(Bold, new(0, Size.Y * 0.38f), bigText, (int)(118 * pop), new(1, 0.93f, 0.4f, a), HorizontalAlignment.Center, Size.X, 28);
            if (small != "") Text(Body, new(0, Size.Y * 0.38f + 54), small, 30, new(1, 1, 1, a), HorizontalAlignment.Center, Size.X, 10);
        }
    }

    /// Who is who, above each head.
    void Tag(Fighter f, int i)
    {
        if (f.State is State.Dead || Game.Match!.Entrants.Length < 2) return;
        var p = P(f.Pos + new System.Numerics.Vector2(0, f.Def.Height + 0.55f)); var s = Game.Playing[i];
        string t = s.Cpu > 0 ? "CPU" : s.Name != "" ? s.Name : $"P{Array.IndexOf(Game.Slots, s) + 1}";
        Text(Bold, p - new Vector2(80, 6), t, 17, Side[i], HorizontalAlignment.Center, 160, 7);
        DrawColoredPolygon([p + new Vector2(-7, 0), p + new Vector2(7, 0), p + new Vector2(0, 9)], Side[i]);
    }

    static StyleBoxFlat Panel(Color c) => new() { BgColor = new(0.10f, 0.08f, 0.14f, 0.82f), BorderColor = c, BorderWidthLeft = 8, CornerRadiusTopLeft = 14, CornerRadiusBottomLeft = 14, CornerRadiusBottomRight = 14, CornerRadiusTopRight = 14 };

    void Shape(in Capsule c, Color col)
    {
        var a = P(c.A); var b = P(c.B);
        float r = a.DistanceTo(P(c.A + new System.Numerics.Vector2(c.R, 0)));
        var fill = col; fill.A = 0.35f;
        if (a.DistanceTo(b) > 1) { var n = (b - a).Normalized().Orthogonal() * r; DrawColoredPolygon([a + n, b + n, b - n, a - n], fill); DrawLine(a + n, b + n, col, 2, true); DrawLine(a - n, b - n, col, 2, true); }
        DrawCircle(a, r, fill); DrawCircle(b, r, fill);
        DrawArc(a, r, 0, MathF.Tau, 28, col, 2, true); DrawArc(b, r, 0, MathF.Tau, 28, col, 2, true);
    }

    void DrawBoxes(World w)
    {
        var s = w.Stage;
        DrawLine(P(new(s.Left, s.Top)), P(new(s.Right, s.Top)), new("30ff70"), 3);
        foreach (var pl in w.Platforms) if (w.Solid(pl)) DrawLine(P(new(pl.Left, pl.Y)), P(new(pl.Right, pl.Y)), new("30ff70"), 3);
        var tl = P(new(s.BlastLeft, s.BlastTop)); var br = P(new(s.BlastRight, s.BlastBottom));
        DrawRect(new Rect2(tl, br - tl), new("ff30d0"), false, 3);
        foreach (var f in w.Fighters)
        {
            if (f.State is State.Dead or State.Out) continue;
            Shape(f.Hurtbox(), f.Invincible > 0 ? new("40e0ff") : new("ffe640"));
            foreach (var (_, c) in f.ActiveHits()) Shape(c, new("ff2020"));
            var at = P(f.Pos + new System.Numerics.Vector2(0, 2.7f));
            string line = f.Move is { } m ? $"{m.Id}  frame {f.MoveFrame}/{m.Total}" : $"{f.State}  {f.Frame}";
            Text(Body, at - new Vector2(200, 0), line, 18, Colors.White, HorizontalAlignment.Center, 400, 6);
            if (f.Move is { } mv)
            {
                // Startup, active and recovery as one bar
                float ww = 180, x0 = at.X - ww / 2, u = ww / mv.Total;
                DrawRect(new(x0, at.Y + 6, mv.Startup * u, 9), new("4aa3ff")); DrawRect(new(x0 + mv.Startup * u, at.Y + 6, mv.Active * u, 9), new("ff3b30")); DrawRect(new(x0 + (mv.Startup + mv.Active) * u, at.Y + 6, mv.Recovery * u, 9), new("8b8b95"));
                DrawRect(new(x0 + f.MoveFrame * u - 2, at.Y + 2, 4, 17), Colors.White);
            }
            else if (f.State == State.Hitstun) Text(Body, at + new Vector2(-200, 22), $"hitstun {f.Hitstun}  launch {f.Launch.Length():0} m/s", 16, new("ffd0d0"), HorizontalAlignment.Center, 400, 6);
        }
        foreach (var e in w.Entities) Shape(Fighter.Shape(e.Def.Hit, e.Pos, e.Facing), e.Armed ? new("ff8020") : new("b0b0b0"));
    }
}
