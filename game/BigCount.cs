using Godot;

namespace StanleyCup;

/// 3, 2, 1, GO! Letters with fire inside them, lightning to both sides of GO!, and then GO! blows apart.
public sealed partial class BigCount : Control
{
    const int Stay = 27, Burst = 32;      // steps GO! stays whole, then steps of it flying apart
    sealed partial class Layer : Control { public Action<Layer> Paint = _ => { }; public override void _Draw() => Paint(this); }
    Layer back = null!, fire = null!; ColorRect burst = null!; ShaderMaterial flames = null!, boom = null!; string word = ""; int age, warm = 4; readonly Random rng = new(5);
    readonly List<(Vector2[] line, float wide)> bolts = [];
    /// Something is on the screen.
    public bool Busy => word != "";
    public bool Exploding => word == "GO!" && age >= Stay;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore;
        flames = new() { Shader = GD.Load<Shader>("res://shaders/firetext.gdshader") }; boom = new() { Shader = GD.Load<Shader>("res://shaders/goburst.gdshader") };
        AddChild(back = new Layer { Paint = Back }); AddChild(fire = new Layer { Paint = Fire, Material = flames }); AddChild(burst = new ColorRect { Material = boom });
        foreach (var c in new Control[] { back, fire, burst }) { c.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); c.MouseFilter = MouseFilterEnum.Ignore; }
    }

    public void Show(string s) { word = s; age = 0; Redraw(); }
    public void Clear() { word = ""; Redraw(); }

    public void Tick()
    {
        if (warm > 0 && --warm == 0) Redraw();      // everything is drawn once, unseen, so the first 3 doesn't stutter
        if (word == "") return;
        age++; if (word == "GO!" ? age >= Stay + Burst : age >= 56) word = ""; Redraw();
    }

    void Redraw() { burst.Visible = Exploding || warm > 0; boom.SetShaderParameter("age", warm > 0 ? 1f : (age - Stay) / (float)Burst); flames.SetShaderParameter("clock", age / 60f + (word == "" ? 0 : word[0] % 5 * 2.3f)); if (word == "GO!" && age % 3 == 0) Strike(); back.QueueRedraw(); fire.QueueRedraw(); }

    bool Go => word == "GO!"; int Large => Go ? 380 : 360;
    Vector2 Middle => new(Size.X / 2, Size.Y * (Go ? 0.265f : 0.200f));
    /// How big it is now: it slams in from large, and the numbers shrink away at the end.
    float Scaled => warm > 0 ? 1 : MathF.Max(0.01f, (1 + 1.3f * MathF.Pow(1 - MathF.Min(1, age / 7f), 2)) * (Go ? 1 + 0.10f * MathF.Max(0, age - Stay + 5) / 5f : 1 + 0.03f * MathF.Sin(MathF.Min(1, age / 12f) * MathF.PI) - MathF.Max(0, age - 47) / 9f));
    float Seen => warm > 0 ? 0.004f : MathF.Min(1, (age + 1) / 4f);
    Transform2D Lean(float k) => new(new(k, 0), new(-0.20f * k, k), Middle);
    /// Where the writing starts, so that it is in the middle.
    (Vector2 at, float wide, float tall) Place(string s) { var f = Overlay.Bold; float w = f.GetStringSize(s, HorizontalAlignment.Left, -1, Large).X, tall = Large * 0.72f; return (new(-w / 2, tall / 2), w, tall); }
    string Now => warm > 0 ? "GO!321" : word;

    void Back(Layer c)
    {
        string s = Now; if (s == "" || Exploding) return; var (at, _, _) = Place(s); var f = Overlay.Bold; float a = Seen; var l = HorizontalAlignment.Left;
        if (Go) Lightning(c, a);
        c.DrawSetTransformMatrix(Lean(Scaled));
        if (Go) { c.DrawStringOutline(f, at + new Vector2(10, 12), s, l, -1, Large, 74, new(0.05f, 0.02f, 0, 0.5f * a)); c.DrawStringOutline(f, at, s, l, -1, Large, 66, new(0.20f, 0.10f, 0.02f, a)); c.DrawStringOutline(f, at, s, l, -1, Large, 18, new(1, 1, 1, a)); }
        else { c.DrawStringOutline(f, at + new Vector2(8, 10), s, l, -1, Large, 74, new(0, 0, 0, 0.4f * a)); c.DrawStringOutline(f, at, s, l, -1, Large, 66, new(1, 1, 1, a)); c.DrawStringOutline(f, at, s, l, -1, Large, 46, new(0.06f, 0.04f, 0.06f, a)); c.DrawStringOutline(f, at, s, l, -1, Large, 14, new(1, 0.90f, 0.25f, a)); }
    }

    void Fire(Layer c)
    {
        string s = Now; if (s == "" || Exploding) return; var (at, wide, tall) = Place(s); var t = Lean(Scaled); c.DrawSetTransformMatrix(t); c.DrawString(Overlay.Bold, at, s, HorizontalAlignment.Left, -1, Large, new(1, 1, 1, Seen));
        flames.SetShaderParameter("box", new Vector4(Middle.X - wide / 2 * Scaled, Middle.Y - tall / 2 * Scaled, wide * Scaled, tall * Scaled)); flames.SetShaderParameter("pale", Go ? 0f : 0.9f);
    }

    /// New bolts: one great one to each side of the screen with branches, and a few loose ones near the letters.
    void Strike()
    {
        bolts.Clear(); var m = Middle; float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); float half = Place("GO!").wide / 2;
        Vector2[] Jag(Vector2 a, Vector2 b, int n, float off) { var p = new Vector2[n + 1]; var side = (b - a).Orthogonal().Normalized(); for (int i = 0; i <= n; i++) p[i] = a.Lerp(b, i / (float)n) + side * (i == 0 || i == n ? 0 : R(-off, off)); return p; }
        foreach (int s in new[] { -1, 1 })
        {
            var main = Jag(m + new Vector2(s * (half - 60), R(-60, 90)), new(s < 0 ? -60 : Size.X + 60, m.Y + R(-160, 200)), 8, 88); bolts.Add((main, 46));
            for (int i = 0; i < 3; i++) { var from = main[rng.Next(2, 7)]; bolts.Add((Jag(from, from + new Vector2(s * R(60, 260), R(-260, 300)), 4, 42), 26)); }
            var loose = m + new Vector2(s * R(half * 0.5f, half + 120), R(0, 1) < 0.5f ? R(-330, -230) : R(230, 330)); bolts.Add((Jag(loose, loose + new Vector2(R(-120, 120), R(80, 150)), 3, 34), 24));
        }
    }

    void Lightning(Layer c, float a)
    {
        foreach (var (grow, col) in new[] { (74f, new Color(0.02f, 0.12f, 0.62f, 0.20f)), (44f, new Color(0.05f, 0.25f, 0.95f, 0.34f)), (16f, new Color(0.25f, 0.55f, 1f, 0.9f)), (0f, new Color(0.93f, 0.98f, 1f, 1f)) })
            foreach (var (p, wide) in bolts)
            {
                int n = p.Length - 1; float W(int i) => (grow + wide * (i == n ? 0.05f : (i % 2 == 0 ? 1f : 0.45f) * (1 - 0.55f * i / n))) / 2;
                for (int i = 0; i < n; i++) { var d = (p[i + 1] - p[i]).Normalized().Orthogonal(); Vector2[] q = [p[i] + d * W(i), p[i + 1] + d * W(i + 1), p[i + 1] - d * W(i + 1), p[i] - d * W(i)]; c.DrawPolygon(q, new Color[] { col with { A = col.A * a } }); if (i > 0) c.DrawCircle(p[i], W(i), col with { A = col.A * a }); }
            }
    }
}
