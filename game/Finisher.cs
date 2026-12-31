using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// The moment a hit is sure to knock somebody out: the fight slows, the view closes in, and lightning strikes behind them.
/// Blue takes a life. Red ends the match.
public sealed partial class Finisher : Node3D
{
    const int Hold = 34, Fade = 14;          // frames held close, then frames for the lightning to die away
    static readonly int[] Strikes = [0, 6, 13];
    public static readonly Color Red = new("ff2a35"), Blue = new("2f8dff");

    /// Real frames since the hit, or -1 when nothing is happening.
    public int Age { get; private set; } = -1;
    public bool Duel { get; private set; }   // only two fighters left, so everything can stop for it
    public bool Last { get; private set; }
    public Vector3 At { get; private set; }
    public float Lean { get; private set; }
    public Color Colour => Last ? Red : Blue;
    public bool Holding => Duel && Age >= 0 && Age < Hold;
    /// The fight runs one frame in four while it is held.
    public bool Skip => Holding && Age % 4 != 0;
    /// One quick wash of colour over the picture. It never repeats, so it doesn't strobe.
    public float Wash => Age < 0 ? 0 : MathF.Max(0, 1 - Age / 9f) * (Duel ? 0.5f : 0.28f);

    readonly Random rng = new(7);
    readonly MeshInstance3D veil, glow, core;
    readonly StandardMaterial3D veilMat = Mats.Flat(new(0, 0, 0, 0.5f)), glowMat = Mats.Flat(new(1, 1, 1, 0.5f)), coreMat = Mats.Flat(new(1, 1, 1, 0.99f));
    Vector2 way;

    public Finisher()
    {
        glowMat.BlendMode = BaseMaterial3D.BlendModeEnum.Add; veilMat.DisableFog = glowMat.DisableFog = coreMat.DisableFog = true;
        veilMat.RenderPriority = -3; glowMat.RenderPriority = -2; coreMat.RenderPriority = -1;
        MeshInstance3D Part(Mesh? mesh, Material m, float z) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = new(0, 0, z), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 100 }; AddChild(n); return n; }
        veil = Part(new QuadMesh { Size = new(400, 240) }, veilMat, -1.5f); glow = Part(null, glowMat, -1.35f); core = Part(null, coreMat, -1.3f);
        Visible = false;
    }

    public void Stop() { Age = -1; Visible = false; }

    public void Start(World w, GameEvent e, Match? m)
    {
        var hurt = w.Fighters[e.Fighter]; var by = e.Other >= 0 && e.Other != e.Fighter ? w.Fighters[e.Other] : null;
        var left = w.Fighters.Where(f => f.State != State.Out).ToList();
        bool last = m != null && hurt.Lives == 1 && left.Where(f => f != hurt).Select(f => m.SameSide(f.Id, hurt.Id) ? -1 : m.Rules.Teams ? f.Team : f.Id).Distinct().Count() == 1 && left.All(f => f == hurt || !m.SameSide(f.Id, hurt.Id));
        Last = last || Last && Age >= 0; Duel = left.Count <= 2 || last; Age = 0;
        // Look between the two of them if they're close, or at whoever was hit by something thrown
        var p = e.Pos; if (by != null && System.Numerics.Vector2.Distance(by.Pos, hurt.Pos) < 4.5f) p = (p + by.Pos + new System.Numerics.Vector2(0, by.Def.Height / 2)) / 2;
        At = new(p.X, p.Y, 0); way = new(MathF.Cos(e.Value), MathF.Sin(e.Value)); Lean = way.X >= 0 ? -1 : 1;
        Position = new(e.Pos.X, e.Pos.Y, 0); Visible = true; Strike(); Paint();
    }

    /// One real frame.
    public void Tick()
    {
        if (Age < 0) return;
        Age++;
        if (Age >= (Duel ? Hold : Strikes[^1]) + Fade) { Stop(); return; }
        if (Array.IndexOf(Strikes, Age) >= 0) Strike();
        Paint();
    }

    void Paint()
    {
        float end = Duel ? Hold : Strikes[^1], fade = 1 - Math.Clamp((Age - end) / Fade, 0, 1), since = Age - Strikes.Last(s => s <= Age), hot = 0.45f + 0.55f * MathF.Exp(-since * 0.16f);
        veilMat.AlbedoColor = (Colour * 0.09f) with { A = MathF.Min(1, Age / 3f + 0.4f) * fade * (Duel ? 0.86f : 0.35f) };
        glowMat.AlbedoColor = Colour with { A = 0.75f * hot * fade }; coreMat.AlbedoColor = Colour.Lerp(Colors.White, 0.8f) with { A = hot * fade };
    }

    /// New bolts: one straight through the hit, along the way they are about to fly, and smaller ones forking off it.
    void Strike()
    {
        var wide = new SurfaceTool(); var thin = new SurfaceTool(); wide.Begin(Mesh.PrimitiveType.Triangles); thin.Begin(Mesh.PrimitiveType.Triangles);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        void Bolt(Vector2 a, Vector2 b, float size, int forks)
        {
            int n = Math.Max(4, (int)(a.DistanceTo(b) / 0.8f)); var d = (b - a) / n; var side = d.Normalized().Orthogonal(); var path = new Vector2[n + 1];
            for (int i = 0; i <= n; i++) path[i] = a + d * i + side * (i == 0 ? 0 : (i % 2 == 0 ? 1 : -1) * R(0.05f, 0.42f) * MathF.Min(1.6f, size * 9));
            Ribbon(wide, path, size * 3.4f); Ribbon(thin, path, size);
            for (int i = 0; i < forks; i++) { int at = rng.Next(1, n); float turn = R(0.35f, 0.9f) * (rng.Next(2) == 0 ? 1 : -1); Bolt(path[at], path[at] + d.Normalized().Rotated(turn) * R(1.6f, 4.2f), size * 0.45f, 0); }
        }
        // Each strike leans a little differently, so it crackles
        var along = way.Rotated(R(-0.16f, 0.16f)); Bolt(-along * 14, along * 17, 0.15f, 9);
        for (int i = 0; i < 3; i++) { var o = Vector2.FromAngle(R(0, MathF.Tau)); Bolt(o * 0.8f, o * R(4, 8), 0.07f, 2); }
        glow.Mesh = wide.Commit(); core.Mesh = thin.Commit();
    }

    /// A flat strip along a path, pointed at the far end.
    static void Ribbon(SurfaceTool st, Vector2[] path, float width)
    {
        Vector2 Edge(int i) { var d = path[Math.Min(i + 1, path.Length - 1)] - path[Math.Max(i - 1, 0)]; return d.Normalized().Orthogonal() * width / 2 * (1 - MathF.Pow(i / (float)(path.Length - 1), 3)); }
        for (int i = 0; i + 1 < path.Length; i++)
        {
            Vector2 a = path[i] + Edge(i), b = path[i] - Edge(i), c = path[i + 1] + Edge(i + 1), d = path[i + 1] - Edge(i + 1);
            foreach (var v in new[] { a, b, c, c, b, d }) st.AddVertex(new(v.X, v.Y, 0));
        }
    }
}
