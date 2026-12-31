using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Drawn on top of the 3D view: damage numbers, the KO banner and the hitbox debug view.
public sealed partial class Overlay : Control
{
    public Main Game = null!;
    public Font Bold = null!, Body = null!;
    public static readonly Color[] Side = [new("ff7a4d"), new("5db4ff")];
    readonly float[] bump = [0, 0];
    int koTimer;
    string koText = "";

    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }

    public void Tick(World w)
    {
        for (int i = 0; i < 2; i++) bump[i] *= 0.82f;
        if (koTimer > 0) koTimer--;
        foreach (var e in w.Events)
        {
            if (e.Type == Ev.Hit) bump[e.Fighter] = 0.25f + e.Value * 0.035f;
            if (e.Type == Ev.Ko) { koTimer = 70; koText = e.Fighter == 0 ? "OUT!" : $"KO at {e.Value:0}%"; }
        }
    }

    Vector2 P(System.Numerics.Vector2 v) => Game.Cam.UnprojectPosition(new(v.X, v.Y, 0));

    void Text(Font f, Vector2 at, string s, int size, Color c, HorizontalAlignment a = HorizontalAlignment.Left, float width = -1, int line = 8)
    {
        DrawStringOutline(f, at, s, a, width, size, line, new(0.08f, 0.05f, 0.1f, c.A));
        DrawString(f, at, s, a, width, size, c);
    }

    public override void _Draw()
    {
        var w = Game.World;
        if (Game.ShowBoxes) DrawBoxes(w);
        for (int i = 0; i < w.Fighters.Count; i++)
        {
            var f = w.Fighters[i];
            float x = Size.X / 2 + (i == 0 ? -330 : 50), y = Size.Y - 116;
            var box = new Rect2(x, y, 280, 92);
            DrawStyleBox(Panel(Side[i]), box);
            float t = Math.Clamp(f.Damage / 150, 0, 1);
            var c = new Color(1, 1, 1).Lerp(new Color("ffd13b"), Math.Clamp(t * 2, 0, 1)).Lerp(new Color("e8241f"), Math.Clamp(t * 2 - 1, 0, 1));
            int size = (int)(58 * (1 + bump[i]));
            Text(Bold, new(x + 20, y + 66), $"{f.Damage:0.0}%", size, c, HorizontalAlignment.Left, -1, 12);
            Text(Body, new(x + 20, y - 8), i == 0 ? "Perfect Tom (you)" : "Practice dummy", 20, Colors.White);
            Text(Body, new(x + 150, y - 8), $"KOs {f.Kos}", 20, Colors.White, HorizontalAlignment.Right, 116);
        }
        // Arrows for anyone outside the picture
        for (int i = 0; i < w.Fighters.Count; i++)
        {
            var f = w.Fighters[i];
            if (f.State == State.Dead) continue;
            var p = P(f.Pos + new System.Numerics.Vector2(0, 1));
            var c = new Vector2(Math.Clamp(p.X, 46, Size.X - 46), Math.Clamp(p.Y, 46, Size.Y - 170));
            if (new Rect2(-20, -20, Size.X + 40, Size.Y + 40).HasPoint(p)) continue;
            var d = (p - c).Normalized(); var n = d.Orthogonal();
            DrawCircle(c, 26, new(0.08f, 0.05f, 0.1f)); DrawCircle(c, 22, Side[i]);
            DrawColoredPolygon([c + d * 40, c + d * 24 + n * 13, c + d * 24 - n * 13], Side[i]);
        }
        if (koTimer > 0)
        {
            float a = Math.Clamp(koTimer / 15f, 0, 1), pop = 1 + MathF.Max(0, koTimer - 60) * 0.06f;
            Text(Bold, new(0, Size.Y * 0.36f), koText, (int)(104 * pop), new(1, 0.93f, 0.4f, a), HorizontalAlignment.Center, Size.X, 26);
        }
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
        var tl = P(new(s.BlastLeft, s.BlastTop)); var br = P(new(s.BlastRight, s.BlastBottom));
        DrawRect(new Rect2(tl, br - tl), new("ff30d0"), false, 3);
        foreach (var f in w.Fighters)
        {
            if (f.State == State.Dead) continue;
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
