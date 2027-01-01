using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Drawn on top of the 3D view: damage numbers, lives, the clock, announcements and the hitbox debug view.
public sealed partial class Overlay : Control
{
    public Main Game = null!;
    public static readonly Font Bold = Lettering.Display, Body = Lettering.Text;
    public static readonly Color[] Palette = [new("ff5a4d"), new("4aa8ff"), new("4fd268"), new("ffc93b")];
    /// The colours a saved player can choose.
    public static readonly Color[] Colours = [.. Palette, new("b06cf0"), new("ff8f2e"), new("ff7ac0"), new("35cfc0"), new("a8e04a"), new("c08a5a"), new("f2f2f2"), new("6a78ff")];
    public const int IntroFrames = 200;
    public (int a, int b)? Rivals;
    public static readonly string[] TeamNames = ["Red", "Blue", "Green", "Yellow"];
    public static readonly Color[] Side = [.. Palette];
    public static Color SideOf(Fighter f) => Side[f.Id];
    public int Clock;
    readonly float[] bump = new float[4];
    (string id, int skin)[] who = [];
    int bigTimer, bigLife = 1;
    string bigText = "", small = "";

    public Pops Pops = null!;
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }

    public void NewFight((string, int)[] fighters) { who = fighters; bigTimer = 0; (Pops ??= new(Game.DataDir)).Clear(); Array.Clear(bump); }

    /// The bar over a fighter holding a timed charge: it fills through the colours, and stays a moment after letting go.
    void Bar(Fighter f)
    {
        if (f.Zone is not { } z || f.Move!.Charge is not { } c || f.ChargeFrames == 0 || !f.Charging && f.MoveFrame > f.Move.Startup + 14) return;
        var at = P(f.Pos + new System.Numerics.Vector2(0, f.Def.Height + 0.55f)); const float w = 168, h = 22; var r = new Rect2(at.X - w / 2, at.Y - h - 26, w, h);
        DrawRect(r.Grow(5), Colors.White); DrawRect(r.Grow(2.5f), new(0.08f, 0.05f, 0.1f)); float from = 0;
        foreach (var q in c.Zones)
        {
            float a = from / c.MaxFrames, b = MathF.Min(1, q.Until / (float)c.MaxFrames), full = Math.Clamp(f.ChargeFrames / (float)c.MaxFrames, a, b); var col = new Color(q.Colour);
            DrawRect(new(r.Position.X + a * w, r.Position.Y, (b - a) * w, h), col.Lerp(new Color("4a4454"), 0.62f)); DrawRect(new(r.Position.X + a * w, r.Position.Y, (full - a) * w, h), q == c.Zones[0] ? col.Lightened(0.08f) : col); from = q.Until;
        }
        float x = r.Position.X + w * f.ChargeFrames / c.MaxFrames; DrawRect(new(x - 2.5f, r.Position.Y - 6, 5, h + 12), Colors.White);
        if (z.Best || !f.Charging) Text(Bold, new(r.Position.X - 60, r.Position.Y - 12), z.Best && f.Charging ? "NOW!" : z.Name + (z.Best ? "!" : ""), 24, z == c.Zones[0] ? Colors.White : new(z.Colour), HorizontalAlignment.Center, w + 120, 8);
    }

    string told = ""; int toldLeft;
    /// A quiet line above the fighters' panels.
    public void Tell(string s) { told = s; toldLeft = 170; }

    void Say(string s, int frames, string under = "") { bigText = s; bigTimer = bigLife = frames; small = under; }

    public void Phase(Phase was, Match m)
    {
        if (m.Phase == Core.Phase.Countdown && m.Frame % 60 == 1) { Say($"{3 - m.Frame / 60}", 58); Game.Sfx.Play("count", -4, 0); }
        if (was == Core.Phase.Countdown && m.Phase == Core.Phase.Fight) { Say("FIGHT!", 50); Game.Sfx.Play("go", -3, 0); }
        if (was != Core.Phase.Decider && m.Phase == Core.Phase.Decider) Say("DECIDER!", 110, "A tie at the top. One life each.");
        if (was != Core.Phase.Over && m.Phase == Core.Phase.Over) Say(m.Rules.Timed && m.TimeLeft <= 0 ? "TIME!" : "FINISHED!", 150);
        if (was != Core.Phase.Over && m.Phase == Core.Phase.Over) Game.Sfx.Play("cheer", -2, 0);
        if (m.Phase == Core.Phase.Fight && m.TimeLeft is 600 or 1800 && m.TimeLeft > 0) Say(m.TimeLeft == 600 ? "10 seconds" : "30 seconds", 60);
    }

    public void Tick(World w)
    {
        for (int i = 0; i < 4; i++) bump[i] *= 0.82f;
        if (bigTimer > 0) bigTimer--;
        if (toldLeft > 0) toldLeft--;
        Pops?.Tick(w);
        foreach (var e in w.Events)
        {
            if (e.Type == Ev.Hit) bump[e.Fighter] = 0.25f + e.Value * 0.035f;
            if (Game.Mode != Mode.Practice) continue;
            if (e.Type == Ev.Ko) Say(e.Fighter == 0 ? "OUT!" : $"KO at {e.Value:0}%", 70);
        }
    }


    static readonly Dictionary<string, Texture2D> heads = [];
    /// The small drawn head that stands for a life (art/icons.py).
    static Texture2D Head(string id) => heads.TryGetValue(id, out var t) ? t : heads[id] = GD.Load<Texture2D>($"res://icons/{id}.svg");

    Vector2 P(System.Numerics.Vector2 v) => Game.Cam.UnprojectPosition(new(v.X, v.Y, 0));

    void Text(Font f, Vector2 at, string s, int size, Color c, HorizontalAlignment a = HorizontalAlignment.Left, float width = -1, int line = 8)
    {
        DrawStringOutline(f, at, s, a, width, size, line, new(0.08f, 0.05f, 0.1f, c.A));
        DrawString(f, at, s, a, width, size, c);
    }

    /// The colour of a damage number: white, through yellow, to red at 150%.
    public static Color Heat(float damage) { float t = Math.Clamp(damage / 150, 0, 1); return new Color(1, 1, 1).Lerp(new Color("ffd13b"), Math.Clamp(t * 2, 0, 1)).Lerp(new Color("e8241f"), Math.Clamp(t * 2 - 1, 0, 1)); }

    public override void _Draw()
    {
        var w = Game.World;
        if (w == null || Game.Mode == Mode.Menu || Game.Screens.HideHud) return;
        if (Game.Finisher.Wash > 0) DrawRect(new(Vector2.Zero, Size), Game.Finisher.Colour.Lightened(0.35f) with { A = Game.Finisher.Wash });
        if (Game.Prefs.HitFlash && !Game.ShowBoxes) DrawFlashes(w);
        if (Game.ShowBoxes) DrawBoxes(w);
        bool alone = Game.Finisher.Bars > 0.4f;      // nothing but the two of them on the last hit
        if (!alone || Game.Finisher.Age < 16) Pops?.Draw(this, P, Size);
        var m = Game.Match;
        int n = w.Fighters.Count; float pw = 300, gap = n == 4 ? 34 : 70, x0 = (Size.X - n * pw - (n - 1) * gap) / 2;
        for (int i = alone ? n : 0; i < n; i++)
        {
            var f = w.Fighters[i]; bool gone = f.State == State.Out;
            float x = x0 + i * (pw + gap), y = Size.Y - 138; string id = i < who.Length ? who[i].id : "";
            // The portrait, standing out of a leaning shape in the player's colour
            var col = gone ? new("6b6675") : Side[i]; var mid = new Vector2(x + 62, y + 62); Vector2[] shape = [mid + new Vector2(-6, -60), mid + new Vector2(61, -7), mid + new Vector2(8, 60), mid + new Vector2(-59, 9)];
            Color ink = new(0.08f, 0.05f, 0.1f); DrawColoredPolygon([.. shape.Select(p => mid + (p - mid) * 1.10f)], ink); DrawPolygon(shape, [col.Lightened(0.12f), col, col.Darkened(0.42f), col.Darkened(0.12f)]);
            // The bar with the names, tucked behind the portrait's shape
            Vector2[] bar = [new(x + 110, y + 70), new(x + pw, y + 70), new(x + pw - 9, y + 98), new(x + 88, y + 98)]; DrawColoredPolygon(bar, new(0.07f, 0.05f, 0.1f, 0.86f)); DrawColoredPolygon([new(x + 88, y + 98), new(x + pw - 9, y + 98), new(x + pw - 10, y + 101), new(x + 86, y + 101)], col);
            if (i < who.Length && Game.Screens.Pics.Face(who[i].id, who[i].skin) is { } face)
            {
                // Free at the top, cut along the shape's two lower edges
                bool shown = id is "bonk" or "glug" or "mr_pog" or "gog" or "james" or "zogggy"; float big = shown ? 140 : 176; var corner = new Vector2(mid.X - big / 2, mid.Y - big * (shown ? 0.60f : 0.50f)); float l = shape[3].X, r = shape[1].X;
                Vector2[] cut = [new(l, corner.Y), new(r, corner.Y), shape[1], shape[2], shape[3]]; var tint = gone ? new(0.4f, 0.4f, 0.45f, 0.7f) : Colors.White;
                Vector2[] uv = [.. cut.Select(p => (p - corner) / big)]; DrawPolygon(cut, new Color[] { tint }, uv, face);
            }
            var c = Heat(f.Damage);
            if (!gone)
            {
                int size = (int)(62 * (1 + bump[i])); string whole = $"{MathF.Floor(f.Damage + 0.001f):0}";
                float ww = Bold.GetStringSize(whole, HorizontalAlignment.Left, -1, size).X, at = x + 250 - ww;
                Text(Bold, new(at, y + 62), whole, size, c, HorizontalAlignment.Left, -1, 14);
                Text(Bold, new(x + 253, y + 62), $".{(int)(f.Damage * 10 + 0.01f) % 10}%", 24, c);
            }
            else Text(Bold, new(x + 144, y + 60), "OUT", 46, new("b9b3c4"), HorizontalAlignment.Left, -1, 10);
            string name = Game.Mode == Mode.Practice ? (i == 0 ? "You" : Game.Lesson != null ? "" : "Dummy") : Game.NameOf(Game.Playing[i], i);
            Text(Body, new(x + 122, y + 90), name, Lettering.Fit(Body, name, 17, 72), Colors.White, HorizontalAlignment.Left, -1, 5); Lettering.Name(this, id, f.Def.Name, new(x + 198, y + 91), 20, HorizontalAlignment.Right, pw - 212);
            // One small head for every life left
            if (m != null && !m.Rules.Timed)
            {
                int lives = Math.Max(0, f.Lives); float step = lives > 1 ? MathF.Min(36, (pw - 130) / (lives - 1)) : 0;
                for (int k = lives - 1; k >= 0; k--) if (id != "") DrawTextureRect(Head(id), new(x + 92 + k * step, y + 101, 36, 36), false);
            }
            else if (m != null) Text(Bold, new(x + 100, y + 126), $"{m.Tallies[i].Kos} KO", 22, Colors.White, HorizontalAlignment.Left, -1, 7);
            if (Game.Mode == Mode.Fight && !gone) Tag(f, i);
            Bar(f);
            if (f.Item != null && !gone) Text(Bold, new(x, y - 34), $"{f.Item.Def.Name}: grab to {(f.Item.Def.Speed > 0 ? "throw" : f.Item.Def.Rise > 0 ? "let go" : "put down")}", 16, new("ffe08a"), HorizontalAlignment.Right, pw, 6);
        }
        if (m != null)
        {
            int sec = Math.Max(0, (m.TimeLeft + 59) / 60);
            if (m.Phase is Core.Phase.Countdown or Core.Phase.Fight && m.Frame >= 0) Text(Bold, new(0, 62), $"{sec / 60}:{sec % 60:00}", 46, sec <= 10 ? new("ff5a4d") : Colors.White, HorizontalAlignment.Center, Size.X, 12);
        }
        if (toldLeft > 0) Text(Bold, new(0, Size.Y - 200), told, 26, new Color(1, 0.94f, 0.7f, MathF.Min(1, toldLeft / 20f)), HorizontalAlignment.Center, Size.X, 9);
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
        if (w.Hazards && w.HazardWarning > 0 && w.HazardWarning % 30 < 20)
            Text(Bold, new(0, 112), w.Stage.Hazard!.Kind switch { "avalanche" => "AVALANCHE!", "cheese" => "RUNAWAY CHEESE!", _ => "MIND THE HOOK!" }, 34, new("ffb52e"), HorizontalAlignment.Center, Size.X, 10);
        if (w.Hazards && w.HazardWarning > 0)
        {
            // A lamp on the side it's coming from
            bool lit = w.HazardWarning % 24 < 12; var at = new Vector2(w.HazardDir > 0 ? 64 : Size.X - 64, Size.Y * 0.45f); int d = w.HazardDir;
            if (lit) DrawCircle(at, 46, new(1, 0.3f, 0.15f, 0.35f));
            DrawCircle(at, 32, new(0.08f, 0.05f, 0.1f)); DrawCircle(at, 27, lit ? new("ff5a2a") : new("6b2a22"));
            DrawColoredPolygon([at + new Vector2(16 * d, 0), at + new Vector2(-9 * d, 14), at + new Vector2(-9 * d, -14)], Colors.White);
        }
        if (Game.Lesson is { } lesson && Game.Screens.Page == Page.None) DrawLesson(lesson, w.Fighters[0], w.Fighters[1]);
        if (Game.Mode == Mode.Practice && Game.Lesson == null && Game.Practice.Combo is var cb)
        {
            if (cb.Showing)
            {
                Text(Bold, new(60, 300), $"{cb.Hits} hits", 52, new("ffd86b"), HorizontalAlignment.Left, -1, 14);
                Text(Body, new(62, 336), $"{cb.Damage:0.0}% damage", 24, Colors.White);
                Text(Bold, new(62, 368), cb.Escapable ? $"Escapable: {cb.Gap} {(cb.Gap == 1 ? "frame" : "frames")} to get out" : "True combo: no way out", 21, cb.Escapable ? new("ffb08a") : new("8fe8a0"));
            }
            if (cb.Best > 1) Text(Body, new(62, 400), $"Longest true combo: {cb.Best}", 18, new(1, 1, 1, 0.8f));
        }
        if (Rivals is { } rv && m is { Phase: Core.Phase.Countdown, Frame: < 0 } && Game.Mode == Mode.Fight) DrawRivals(m, rv.a, rv.b);
        if (bigTimer > 0 && !alone)
        {
            float a = Math.Clamp(bigTimer / 12f, 0, 1), pop = 1 + MathF.Max(0, bigTimer - bigLife + 10) * 0.06f;
            Text(Bold, new(0, Size.Y * 0.38f), bigText, (int)(118 * pop), new(1, 0.93f, 0.4f, a), HorizontalAlignment.Center, Size.X, 28);
            if (small != "") Text(Body, new(0, Size.Y * 0.38f + 54), small, 30, new(1, 1, 1, a), HorizontalAlignment.Center, Size.X, 10);
        }
        // The last hit of a match: dark corners, and black bars that cover the numbers so there is nothing to look at but the two of them
        if (Game.Finisher.Bars is > 0 and var bars)
        {
            float h = Size.Y * 0.125f * bars; Color black = new(0, 0, 0, 0.94f * bars), none = new(0, 0, 0, 0); float sx = Size.X * 0.22f, sy = Size.Y * 0.40f;
            DrawPolygon([new(0, 0), new(sx, 0), new(sx, Size.Y), new(0, Size.Y)], [black, none, none, black]); DrawPolygon([new(Size.X, 0), new(Size.X - sx, 0), new(Size.X - sx, Size.Y), new(Size.X, Size.Y)], [black, none, none, black]);
            DrawPolygon([new(0, Size.Y), new(Size.X, Size.Y), new(Size.X, Size.Y - sy), new(0, Size.Y - sy)], [black, black, none, none]);
            DrawRect(new(0, 0, Size.X, h), Colors.Black); DrawRect(new(0, Size.Y - h, Size.X, h), Colors.Black);
        }
    }

    Vector2 cardAt; Lesson? cardFor;

    /// The tutorial's prompt: a small card that stays beside the fighter, on the side away from the bot.
    void DrawLesson(Lesson l, Fighter f, Fighter bot)
    {
        var s = l.Now; bool good = l.Praise > 0; int dev = Math.Max(0, Game.Slots[0].Device); bool pad = dev >= 2;
        var keys = s.Keys.ToList(); if (pad && keys.Remove("gentle")) keys.RemoveAt(0);      // a controller has no gentle key: the stick does it
        string note = good ? l.Finale ? "Off it goes!" : "Nice!" : l.Instead != "" ? $"That was {l.Instead}. Try again" : s.Note;
        float Wide(string k) => k is "+" or ">" ? 30 : k is "forward" or "back" or "up" or "down" ? 50 : MathF.Max(50, Bold.GetStringSize(Game.Keys.Cap(dev, k), HorizontalAlignment.Left, -1, 22).X + 26);
        float row = keys.Sum(Wide), w = MathF.Max(MathF.Max(row, 190), MathF.Max(Bold.GetStringSize(s.Title, HorizontalAlignment.Left, -1, 26).X, Body.GetStringSize(note, HorizontalAlignment.Left, -1, 18).X)) + 36, h = keys.Count > 0 ? 150 : 98;
        var body = P(f.Pos + new System.Numerics.Vector2(0, f.Def.Height * 0.75f)); float side = bot.Pos.X >= f.Pos.X ? -1 : 1, away = 92 + w / 2;
        if (body.X + side * away - w / 2 < 16 || body.X + side * away + w / 2 > Size.X - 16) side = -side;
        var want = new Vector2(Math.Clamp(body.X + side * away, w / 2 + 16, Size.X - w / 2 - 16), Math.Clamp(body.Y - 30, h / 2 + 60, Size.Y - 200 - h / 2));
        cardAt = cardFor == l ? cardAt.Lerp(want, 0.14f) : want; cardFor = l;
        var r = new Rect2(cardAt - new Vector2(w, h) / 2, new(w, h)); var box = Panel(good ? new("37d64a") : new("ffd86b")); DrawStyleBox(box, r);
        Text(Body, r.Position + new Vector2(0, 24), l.Finale ? "Last one" : $"{l.At + 1} of {l.Steps.Count}", 15, new(1, 1, 1, 0.75f), HorizontalAlignment.Center, w, 4);
        Text(Bold, r.Position + new Vector2(0, 54), s.Title, 26, good ? new("8ff09a") : new("ffd86b"), HorizontalAlignment.Center, w, 7);
        float x = r.GetCenter().X - row / 2, y = r.Position.Y + 68;
        foreach (string k in keys)
        {
            float kw = Wide(k); var c = new Rect2(x + 3, y, kw - 6, 42); x += kw;
            if (k == "+") { Text(Bold, c.Position + new Vector2(0, 30), "+", 24, Colors.White, HorizontalAlignment.Center, c.Size.X, 5); continue; }
            if (k == ">") { var m = c.GetCenter(); DrawColoredPolygon([m + new Vector2(-6, -8), m + new Vector2(8, 0), m + new Vector2(-6, 8)], Colors.White); continue; }
            int d = k switch { "forward" => f.Facing > 0 ? 0 : 2, "back" => f.Facing > 0 ? 2 : 0, "up" => 1, "down" => 3, _ => -1 };
            string cap = d < 0 ? Game.Keys.Cap(dev, k) : pad ? "" : Game.Keys.Cap(dev, d switch { 0 => "right", 1 => "up", 2 => "left", _ => "down" });
            bool arrow = d >= 0 && (pad || cap is "Left" or "Right" or "Up" or "Down");
            if (pad && d >= 0) { DrawCircle(c.GetCenter(), 21, Colors.White); DrawCircle(c.GetCenter(), 18, new("3b3352")); }
            else { DrawRect(c, Colors.White); DrawRect(c.Grow(-3), new("3b3352")); }
            if (arrow) { float a = d * -MathF.PI / 2; var m = c.GetCenter(); DrawColoredPolygon([m + new Vector2(12, 0).Rotated(a), m + new Vector2(-8, 10).Rotated(a), m + new Vector2(-8, -10).Rotated(a)], new("ffd86b")); }
            else Text(Bold, c.Position + new Vector2(0, 29), cap, 22, Colors.White, HorizontalAlignment.Center, c.Size.X, 5);
        }
        if (pad && s.Id == "tilt_side" && !good && l.Instead == "") note = "Push the stick gently";
        Text(Body, new(r.Position.X, r.End.Y - 16), note, 18, good ? new("8ff09a") : l.Instead != "" ? new("ffb08a") : Colors.White, HorizontalAlignment.Center, w, 5);
    }

    /// Two halves slam together, with the score so far.
    void DrawRivals(Match m, int a, int b)
    {
        float t = m.Frame + IntroFrames, come = 1 - MathF.Pow(1 - Math.Clamp(t / 16, 0, 1), 3), go = Math.Clamp((t - IntroFrames + 16) / 16, 0, 1); float w = Size.X, h = Size.Y, u = h / 900;
        var pa = Game.Records.Find(Game.Playing[a].Who); var pb = Game.Records.Find(Game.Playing[b].Who); if (pa == null || pb == null) return;
        var (_, x, y) = Game.Records.Between(pa.Id, pb.Id);
        foreach (int s in new[] { -1, 1 })
        {
            float off = s * w * 0.75f * (1 - come + go * go); int i = s < 0 ? a : b; var p = s < 0 ? pa : pb;
            Vector2[] q = s < 0 ? [new(off, h * 0.18f), new(off + w * 0.56f, h * 0.18f), new(off + w * 0.44f, h * 0.78f), new(off, h * 0.78f)] : [new(off + w * 0.565f, h * 0.18f), new(off + w, h * 0.18f), new(off + w, h * 0.78f), new(off + w * 0.445f, h * 0.78f)];
            DrawColoredPolygon(q, Side[i].Darkened(0.42f)); DrawPolyline([.. q, q[0]], Colors.White, 6 * u, true);
            float cx = off + w * (s < 0 ? 0.22f : 0.78f);
            if (Game.Screens.Pics.Face(who[i].id, who[i].skin) is { } face) DrawTextureRect(face, new(cx - 175 * u, h * 0.2f, 350 * u, 350 * u), false);
            Text(Bold, new(cx - 300 * u, h * 0.66f), p.Name, (int)(62 * u), Colors.White, HorizontalAlignment.Center, 600 * u, 16); Lettering.Name(this, who[i].id, Game.World.Fighters[i].Def.Name, new(cx - 300 * u, h * 0.735f), (int)(44 * u), HorizontalAlignment.Center, 600 * u);
        }
        if (t < 16 || go > 0) return;
        float pop = 1 + MathF.Max(0, 26 - t) * 0.06f; Text(Bold, new(0, h * 0.13f), "RIVALRY", (int)(92 * u * pop), new("ffd86b"), HorizontalAlignment.Center, w, 26);
        Text(Bold, new(0, h * 0.52f), $"{x} - {y}", (int)(104 * u * pop), Colors.White, HorizontalAlignment.Center, w, 28);
        Text(Body, new(0, h * 0.86f), x == y ? "All square. Somebody has to go ahead." : $"{(x > y ? pa : pb).Name} is ahead. Can {(x > y ? pb : pa).Name} catch up?", (int)(30 * u), Colors.White, HorizontalAlignment.Center, w, 10);
    }

    /// Who is who, above each head.
    void Tag(Fighter f, int i)
    {
        if (f.State is State.Dead || Game.Match!.Entrants.Length < 2) return;
        var p = P(f.Pos + new System.Numerics.Vector2(0, f.Def.Height + (f.Item != null ? 1.05f : 0.55f))); var s = Game.Playing[i];
        string t = s.Cpu > 0 ? "CPU" : s.Name != "" ? s.Name : $"P{Array.IndexOf(Game.Slots, s) + 1}";
        Text(Bold, p - new Vector2(80, 6), t, 17, Side[i], HorizontalAlignment.Center, 160, 7);
        DrawColoredPolygon([p + new Vector2(-7, 0), p + new Vector2(7, 0), p + new Vector2(0, 9)], Side[i]);
    }

    static StyleBoxFlat Panel(Color c) => new() { BgColor = new(0.10f, 0.08f, 0.14f, 0.82f), BorderColor = c, BorderWidthLeft = 8, CornerRadiusTopLeft = 14, CornerRadiusBottomLeft = 14, CornerRadiusBottomRight = 14, CornerRadiusTopRight = 14 };

    static bool Light(string id) => id.StartsWith("jab") || id.StartsWith("tilt_") || id.StartsWith("air_") || id is "dash_attack" or "ledge_attack" or "getup_attack";

    /// Lights up exactly where a light attack hits: bright on the frame each hit starts, then fading while it lasts. A move that hits three times flashes three times.
    void DrawFlashes(World w)
    {
        foreach (var f in w.Fighters)
        {
            if (f.State != State.Attack || f.Move is not { } m || !Light(m.Id) || FighterView.HasStrikes(f.Def.Name)) continue;
            int t = f.MoveFrame - m.Startup - 1; const int after = 4;
            foreach (var h in m.Hits)
            {
                if (h.Effect is "wind" or "grab" || t < h.From || t > h.To + after) continue;
                float a = t > h.To ? 0.22f * (1 - (t - h.To) / (after + 1f)) : MathF.Max(0.26f, 0.85f - (t - h.From) * 0.12f);
                Glow(Fighter.Shape(h, f.Pos, f.Facing), a);
            }
        }
    }

    void Glow(in Capsule c, float a)
    {
        Vector2 p = P(c.A), q = P(c.B); float r = (P(c.A + new System.Numerics.Vector2(c.R, 0)) - p).Length(), ang = p.DistanceTo(q) < 0.5f ? 0 : (q - p).Angle(); const int N = 14; var ring = new Vector2[N * 2 + 2];
        for (int i = 0; i <= N; i++) { float u = MathF.PI * i / N; ring[i] = q + Vector2.FromAngle(ang - MathF.PI / 2 + u) * r; ring[N + 1 + i] = p + Vector2.FromAngle(ang + MathF.PI / 2 + u) * r; }
        DrawColoredPolygon(ring, new(1, 1, 1, a * 0.62f)); DrawPolyline([.. ring, ring[0]], new(1, 1, 1, MathF.Min(1, a * 1.25f)), 3.5f, true);
    }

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
