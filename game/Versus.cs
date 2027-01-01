using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Before a match: everyone side by side in their own colour, for about three seconds. Anybody can press a button to go on.
public sealed partial class Versus : Control
{
    public Main Game = null!;
    /// Steps before the countdown: the screen, then the camera arriving at the first fighter.
    public const int Steps = 200, Lead = 20, Settled = 22; const int In = 15, Out = 13;
    sealed class Side { public Polygon2D Wall = null!; public Stand? Stand; public ShaderMaterial Mat = null!; }
    readonly Side[] sides = new Side[4]; Front front = null!; int n, age; float slant => n > 2 ? 30 : 46;
    sealed partial class Front : Control { public Action<Front> Paint = _ => { }; public override void _Draw() => Paint(this); }

    /// On the screen now.
    public bool Showing => Visible;
    int Left => Game.Loading ? Steps : Game.Match is { Phase: Phase.Countdown } m && m.Frame < -Lead ? -Lead - m.Frame : 0;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; var sh = GD.Load<Shader>("res://shaders/versus.gdshader");
        for (int i = 0; i < 4; i++) { var s = sides[i] = new Side { Mat = new() { Shader = sh } }; s.Wall = new Polygon2D { Material = s.Mat, Visible = false }; AddChild(s.Wall); }
        AddChild(front = new Front { Paint = Paint, MouseFilter = MouseFilterEnum.Ignore }); front.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); Visible = false;
    }

    Slot[] who = []; MatchRules rules = new();
    public void Begin(Slot[] players, MatchRules match)
    {
        End(); who = players; rules = match; n = who.Length; age = 0; Visible = true; int w = (int)(Size.X / n + 2 * slant) + 2, h = (int)Size.Y;
        for (int i = 0; i < n; i++)
        {
            var s = sides[i]; s.Wall.Visible = true; s.Mat.SetShaderParameter("colour", Overlay.Side[i]); s.Mat.SetShaderParameter("seed", i * 3.7f);
            var p = who[i]; s.Stand = new Stand(new(w, h)); AddChild(s.Stand); s.Stand.Put(Game, p.Fighter, Main.SkinOf(who, i)); s.Stand.Hero(Game, w / (float)h); s.Stand.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
        }
        Game.Sfx.Play("dazzle", -6, 0); Tick();
    }

    public void End() { foreach (var s in sides) { s.Wall.Visible = false; s.Stand?.QueueFree(); s.Stand = null; } Visible = false; }

    public void Tick()
    {
        if (!Visible) return;
        if (Left == 0 || !Game.Loading && Game.Mode != Mode.Fight) { End(); return; }
        if (age is 6 or 11) Game.Sfx.Play("slam", -7, 0);
        age++;
        for (int i = 0; i < n; i++) { var s = sides[i]; s.Stand!.Draw(1 / 60f); s.Wall.Polygon = Shape(i); s.Mat.SetShaderParameter("clock", age / 60f); }
        front.QueueRedraw();
    }

    /// One place on the screen: slanting sides, sliding in from above and below by turns.
    Vector2[] Shape(int i)
    {
        float w = Size.X / n, h = Size.Y, l = i * w, r = l + w, come = 1 - MathF.Pow(1 - Math.Clamp((age - i * 2) / (float)In, 0, 1), 3), go = Math.Clamp((Out - Left) / (float)Out, 0, 1), y = (i % 2 == 0 ? -1 : 1) * h * 1.05f * (1 - come + go * go);
        float a = i == 0 ? 0 : slant, b = i == n - 1 ? 0 : slant;
        return [new(l + a, y), new(r + b, y), new(r - b, y + h), new(l - a, y + h)];
    }

    static readonly Color Ink = new(0.05f, 0.04f, 0.08f);
    void Paint(Front c)
    {
        float h = Size.Y, w = Size.X / n, u = n switch { 2 => 1, 3 => 0.8f, _ => 0.66f };
        for (int i = 0; i < n; i++)
        {
            var q = Shape(i); float y = q[0].Y; var slot = who[i]; var col = Overlay.Side[i]; float left = i * w, near = 1 + 0.05f * MathF.Min(1, age / 170f);
            // The fighter, cut to the place they stand in and creeping closer
            var view = sides[i].Stand!; float vw = view.Size.X, vh = view.Size.Y, cx = left + w / 2; Vector2[] uv = [.. q.Select(p => new Vector2((p.X - cx) / vw / near + 0.5f, (p.Y - y - h * 0.45f) / vh / near + 0.45f))];
            c.DrawPolygon(q, new Color[] { Colors.White }, uv, view.GetTexture());
            // Dark at the foot, and the band with the name
            c.DrawPolygon([new(q[3].X + (q[0].X - q[3].X) * 0.35f, y + h * 0.65f), new(q[2].X + (q[1].X - q[2].X) * 0.35f, y + h * 0.65f), q[2], q[3]], [Ink with { A = 0 }, Ink with { A = 0 }, Ink with { A = 0.85f }, Ink with { A = 0.85f }]);
            float band = 150 * (n == 2 ? 1 : 0.84f); float X(float py, bool right) { float k = py / h; return right ? Mathf.Lerp(q[1].X, q[2].X, k) : Mathf.Lerp(q[0].X, q[3].X, k); }
            c.DrawColoredPolygon([q[0], q[1], new(X(band - 16, true), y + band - 16), new(X(band, false), y + band)], Ink with { A = 0.94f }); c.DrawColoredPolygon([new(X(band, false), y + band), new(X(band - 16, true), y + band - 16), new(X(band - 8, true), y + band - 8), new(X(band + 8, false), y + band + 8)], col);
            string tag = slot.Cpu > 0 ? "CPU" : $"P{Array.IndexOf(Game.Slots, slot) + 1}"; float edge = X(60, false) + 24; int ts = (int)(50 * u);
            Write(c, Overlay.Bold, new(edge, y + 58 * (n == 2 ? 1 : 0.9f)), tag, ts, col.Lightened(0.15f), 10); float taken = Overlay.Bold.GetStringSize(tag, HorizontalAlignment.Left, -1, ts).X;
            float room = X(60, true) - edge - taken - 50; Lettering.Name(c, slot.Fighter, Game.Data.Fighters[slot.Fighter].Name, new(edge + taken + 26, y + band * 0.68f), (int)(104 * (n == 2 ? 1 : 0.9f)), HorizontalAlignment.Center, room);
            // Who is playing, on a tab in their colour
            string name = Game.NameOf(slot, i); int fs = Lettering.Fit(Overlay.Body, name, (int)(36 * MathF.Max(u, 0.72f)), w * 0.5f); float tw = Overlay.Body.GetStringSize(name, HorizontalAlignment.Left, -1, fs).X + 62, ty = y + band + 8, tl = X(band + 30, false);
            c.DrawColoredPolygon([new(tl, ty), new(tl + tw + 16, ty - 2), new(tl + tw - 4, ty + 50), new(tl - 2, ty + 52)], col.Darkened(0.25f)); Write(c, Overlay.Body, new(tl + 24, ty + 37), name, fs, Colors.White, 6);
        }
        for (int i = 1; i < n; i++) { var a = Shape(i - 1); var b = Shape(i); foreach (var (q, s) in new[] { (a, 1), (b, 0) }) { var top = s == 1 ? q[1] : q[0]; var foot = s == 1 ? q[2] : q[3]; c.DrawLine(top, foot, Ink, 18, true); c.DrawLine(top, foot, Colors.White, 7, true); } }
        Foot(c);
    }

    /// The rules of this match, on a plate at the bottom, and old rivals' score in the middle.
    void Foot(Front c)
    {
        float come = 1 - MathF.Pow(1 - Math.Clamp((age - 14) / 10f, 0, 1), 3), go = Math.Clamp((Out - Left) / (float)Out, 0, 1), y = Size.Y - 92 + 130 * (1 - come + go), mid = Size.X / 2;
        string time = $"{rules.Minutes}:00", lives = rules.Timed ? "Most KOs wins" : rules.Lives == 1 ? "1 stock" : $"{rules.Lives} stocks"; float a = Overlay.Bold.GetStringSize(time, HorizontalAlignment.Left, -1, 46).X, b = Overlay.Bold.GetStringSize(lives, HorizontalAlignment.Left, -1, 46).X, all = 56 + a + 60 + b, x = mid - all / 2;
        c.DrawColoredPolygon([new(x - 44, y), new(x + all + 60, y), new(x + all + 40, y + 70), new(x - 64, y + 70)], Ink with { A = 0.94f }); c.DrawColoredPolygon([new(x - 64, y + 70), new(x + all + 40, y + 70), new(x + all + 38, y + 76), new(x - 66, y + 76)], new("ffd86b"));
        var o = new Vector2(x + 18, y + 37); c.DrawCircle(o, 19, new("ffe9a8")); c.DrawCircle(o, 14, Ink); c.DrawLine(o, o + new Vector2(0, -11), new("ffe9a8"), 4); c.DrawLine(o, o + new Vector2(8, 4), new("ffe9a8"), 4); c.DrawRect(new(o.X - 4, o.Y - 27, 8, 8), new("ffe9a8"));
        Write(c, Overlay.Bold, new(x + 54, y + 52), time, 46, new("ffe9a8"), 8); Write(c, Overlay.Bold, new(x + 56 + a + 60, y + 52), lives, 46, new("ffe9a8"), 8);
        if (Game.Overlay.Rivals is not { } rv || Game.Records.Find(who[rv.a].Who) is not { } pa || Game.Records.Find(who[rv.b].Who) is not { } pb) return;
        var (_, won, lost) = Game.Records.Between(pa.Id, pb.Id); float k = come * (1 - go), ry = Size.Y * 0.66f; string line = won == lost ? $"All square between {pa.Name} and {pb.Name}" : $"{pa.Name} {won} - {lost} {pb.Name}";
        float rw = MathF.Max(330, Overlay.Body.GetStringSize(line, HorizontalAlignment.Left, -1, 32).X) / 2 + 50; c.DrawColoredPolygon([new(mid - rw + 14, ry), new(mid + rw + 14, ry), new(mid + rw - 14, ry + 124), new(mid - rw - 14, ry + 124)], Ink with { A = 0.92f * k });
        Write(c, Overlay.Bold, new(mid - rw, ry + 62), "RIVALRY", 58, new Color("ffd86b") with { A = k }, 12, 2 * rw); Write(c, Overlay.Body, new(mid - rw, ry + 104), line, 32, new(1, 1, 1, k), 6, 2 * rw);
    }

    static void Write(CanvasItem c, Font f, Vector2 at, string s, int size, Color col, int line, float width = -1)
    { var a = width > 0 ? HorizontalAlignment.Center : HorizontalAlignment.Left; c.DrawStringOutline(f, at, s, a, width, size, line, Ink with { A = col.A }); c.DrawString(f, at, s, a, width, size, col); }
}
