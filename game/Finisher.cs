using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// The moment a hit is sure to knock somebody out: the fight slows, the view closes in, and lightning strikes behind them.
/// Blue takes a life. Red ends the match: everything goes dark and nearly stops, then they are blown away.
public sealed partial class Finisher : Node3D
{
    const int Hold = 34, Fade = 14;          // frames held close, then frames for the lightning to die away
    const int LongHold = 100, LateHold = 78, Away = 46, Trails = 84;     // the same for the hit that ends a match, then frames of them being blown away
    static readonly int[] Quick = [0, 6, 13], Long = [0, 7, 34, 68];
    int[] Strikes => Slow ? Long : Quick;
    public static readonly Color Red = new("ff2a35"), Blue = new("2f8dff");

    /// Real frames since the hit, or -1 when nothing is happening.
    public int Age { get; private set; } = -1;
    public bool Duel { get; private set; }   // only two fighters left, so everything can stop for it
    public bool Last { get; private set; }
    public Vector3 At { get; private set; }
    public float Lean { get; private set; }
    /// When the last one was shown, so the same flight doesn't get it twice.
    public bool Trailing(Fighter f) => Duel && Age >= 0 && hurt == f;      // it has its own contrails, so no smoke as well
    public int ShownAt { get; private set; } = -9999;
    public bool Shown(World w, Fighter f) => w == seen && hurt == f && (f.State == State.Hitstun || w.Tick - ShownAt < 90);
    World? seen; bool late;
    /// The long version: the last hit of a match, while the fight is held for it.
    public bool Slow => Last && Duel;
    /// Frames since they were let go and blown away, or -1.
    public int Blown => freed < 0 || Age < 0 ? -1 : Age - freed;
    /// How tall the view is while it is held: it keeps creeping closer to the end.
    public float Tall => !Slow ? 5.4f : MathF.Max(4.4f - 1.0f * Mathf.SmoothStep(0, 1, Age / (float)LongHold), room);
    /// 0 to 1: black bars above and below, and dark corners.
    public float Bars => !Slow || Age < 0 ? 0 : freed < 0 ? 1 - MathF.Pow(1 - MathF.Min(1, Age / 12f), 3) : MathF.Max(0, 1 - Blown / 16f);
    int freed, every; float room; Fighter? hurt; readonly List<Vector2> path = [];
    public Color Colour => Last ? Red : Blue;
    public bool Holding => Duel && Age >= 0 && freed < 0 && (Slow || Age < Hold);
    /// The fight runs one frame in four while it is held, and far slower for the last hit: what is left of the impact is stretched over the whole hold.
    public bool Skip => Holding && Age % (Slow ? every : 4) != 0;
    /// One quick wash of colour over the picture. It never repeats, so it doesn't strobe.
    public float Wash => Age < 0 ? 0 : MathF.Max(0, 1 - Age / 9f) * (Duel ? 0.5f : 0.28f) + (Blown >= 0 ? MathF.Max(0, 1 - Blown / 7f) * 0.4f : 0);

    readonly Random rng = new(7);
    readonly MeshInstance3D veil, glow, core, trail;
    readonly StandardMaterial3D veilMat = Mats.Flat(new(0, 0, 0, 0.5f)), glowMat = Mats.Flat(new(1, 1, 1, 0.5f)), coreMat = Mats.Flat(new(1, 1, 1, 0.99f));
    Vector2 way;

    public Finisher()
    {
        glowMat.BlendMode = BaseMaterial3D.BlendModeEnum.Add; veilMat.DisableFog = glowMat.DisableFog = coreMat.DisableFog = true;
        veilMat.RenderPriority = -3; glowMat.RenderPriority = -2; coreMat.RenderPriority = -1;
        MeshInstance3D Part(Mesh? mesh, Material m, float z) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = new(0, 0, z), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 100 }; AddChild(n); return n; }
        veil = Part(new QuadMesh { Size = new(400, 240) }, veilMat, -1.5f); glow = Part(null, glowMat, -1.35f); core = Part(null, coreMat, -1.3f); var threads = Mats.Flat(new(1, 1, 1, 0.99f)); threads.VertexColorUseAsAlbedo = true; threads.DisableFog = true; trail = Part(null, threads, 0);
        Visible = false;
    }

    public void Stop() { Age = -1; Visible = false; }

    /// Whether this fighter going out would end the match.
    public static bool Ends(World w, Match? m, Fighter hurt)
    {
        var left = w.Fighters.Where(f => f.State != State.Out).ToList();
        return m != null && hurt.Lives == 1 && left.Where(f => f != hurt).Select(f => m.SameSide(f.Id, hurt.Id) ? -1 : m.Rules.Teams ? f.Team : f.Id).Distinct().Count() == 1 && left.All(f => f == hurt || !m.SameSide(f.Id, hurt.Id));
    }

    public void Start(World w, GameEvent e, Match? m)
    {
        bool last = Ends(w, m, w.Fighters[e.Fighter]); if (e.Text == "late" && !last) return;
        hurt = w.Fighters[e.Fighter]; late = hurt.Hitstop == 0; if (last) { ShownAt = w.Tick; seen = w; } var by = e.Other >= 0 && e.Other != e.Fighter ? w.Fighters[e.Other] : null;
        var left = w.Fighters.Where(f => f.State != State.Out).ToList();
        Last = last || Last && Age >= 0; freed = -1; every = late ? LateHold / 2 : Math.Max(4, (LongHold - 4) / Math.Max(1, hurt.Hitstop)); path.Clear(); trail.Mesh = null; Duel = left.Count <= 2 || last; Age = 0;
        // Look between the two of them if they're close, or at whoever was hit by something thrown
        var p = e.Pos; if (by != null && System.Numerics.Vector2.Distance(by.Pos, hurt.Pos) < 4.5f) p = (p + by.Pos + new System.Numerics.Vector2(0, by.Def.Height / 2)) / 2;
        float low = hurt.Pos.Y, high = hurt.Pos.Y + hurt.Def.Height, spread = 0; if (by != null && System.Numerics.Vector2.Distance(by.Pos, hurt.Pos) < 4.5f) { low = MathF.Min(low, by.Pos.Y); high = MathF.Max(high, by.Pos.Y + by.Def.Height); spread = MathF.Abs(by.Pos.X - hurt.Pos.X); }
        room = MathF.Max((spread + 2.4f) * 9 / 16, (high - low + 0.7f) / 0.75f); if (last) p.Y = (low + high) / 2 + 0.1f;
        At = new(p.X, p.Y, 0); way = new(MathF.Cos(e.Value), MathF.Sin(e.Value)); Lean = way.X >= 0 ? -1 : 1;
        Position = new(e.Pos.X, e.Pos.Y, 0); Visible = true; Strike(); Paint();
    }

    /// One real frame.
    public void Tick()
    {
        if (Age < 0) return;
        Age++;
        if (Slow)
        {
            if (freed < 0 && (late ? Age > LateHold : hurt!.Hitstop == 0 || Age > LongHold + 40)) { freed = Age; glow.Mesh = core.Mesh = null; }
            if (freed >= 0) { if (Blown > Trails) { Stop(); return; } Gone(); Contrail(); return; }
            if (Array.IndexOf(Strikes, Age) >= 0) Strike();
            Paint(); return;
        }
        if (Duel && freed < 0 && Age >= Hold) freed = Age;
        if (freed >= 0) Contrail();
        if (Age >= (Duel ? Hold + Trails : Strikes[^1] + Fade)) { Stop(); return; }
        if (Array.IndexOf(Strikes, Age) >= 0) Strike();
        Paint();
    }

    /// They have been let go: rings burst out along the way they fly while the light comes back.
    void Gone()
    {
        float t = MathF.Min(1, Blown / (float)Away), ease = 1 - MathF.Pow(1 - t, 3), light = MathF.Pow(1 - t, 1.5f);
        veilMat.AlbedoColor = (Colour * 0.05f) with { A = 0.96f * (1 - Mathf.SmoothStep(0.12f, 0.75f, t)) }; glowMat.AlbedoColor = Colour with { A = 0.85f * light }; coreMat.AlbedoColor = Colour.Lerp(Colors.White, 0.85f) with { A = light };
        var wide = new SurfaceTool(); var thin = new SurfaceTool(); wide.Begin(Mesh.PrimitiveType.Triangles); thin.Begin(Mesh.PrimitiveType.Triangles); var side = way.Orthogonal();
        for (int k = 0; k < 3; k++)
        {
            // Seen half from the side, so a ring that is round in the world is a tall thin one here
            float r = (1.2f + 4.6f * ease) * (1 - 0.24f * k), w = 0.34f * (1 - t) * (1 - 0.2f * k); var mid = way * (0.4f + k * 2.1f * ease);
            for (int i = 0; i < 72; i++)
            {
                Vector2 P(int j, float o) { float a = j * MathF.Tau / 72; return mid + side * MathF.Cos(a) * (r + o) + way * MathF.Sin(a) * (r + o) * 0.30f; }
                foreach (var (st, h) in new[] { (wide, w), (thin, w * 0.28f) }) foreach (var v in new[] { P(i, h), P(i, -h), P(i + 1, h), P(i + 1, h), P(i, -h), P(i + 1, -h) }) st.AddVertex(new(v.X, v.Y, 0));
            }
        }
        glow.Mesh = wide.Commit(); core.Mesh = thin.Commit();
    }

    /// Thin threads of light and vapour that peel off them as they fly, twist round each other, spread and fade. Nothing thick, so you can still see who it is.
    void Contrail()
    {
        if (hurt!.State is not (State.Dead or State.Out) && hurt.Hitstop == 0) path.Add(new(hurt.Pos.X - Position.X, hurt.Pos.Y + hurt.Def.Height / 2 - Position.Y));
        int n = path.Count; if (n < 3) return;
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); int total = Age - freed; const int fine = 3; int m = (n - 1) * fine;
        Vector2 At(int i) { float f = i / (float)fine; int k = Math.Min((int)f, n - 2); f -= k; Vector2 a = path[Math.Max(k - 1, 0)], b = path[k], c = path[k + 1], d = path[Math.Min(k + 2, n - 1)]; return 0.5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f); }
        for (int s = 0; s < 6; s++)
        {
            bool vapour = s >= 4; float phase = s * 1.7f, reach = vapour ? 0.10f : 0.16f + 0.06f * (s % 3), life = vapour ? 62 : 40 - 4 * (s % 3); Vector2 pa = default, pb = default; Color was = default;
            for (int i = 0; i <= m; i++)
            {
                float age = MathF.Max(0, total - i / (float)fine), k = 1 - age / life; var dir = (At(Math.Min(i + 1, m)) - At(Math.Max(i - 1, 0))).Normalized(); var across = dir.Orthogonal();
                float swing = MathF.Sin(i * 0.33f + phase) * reach * (1 + age * 0.045f) + MathF.Sin(i * 0.41f + phase * 3) * 0.035f, born = Mathf.SmoothStep(0, 1, MathF.Min(1, i / 9f));
                float w = (vapour ? 0.10f + age * 0.007f : 0.045f) * born * MathF.Max(0, k) * MathF.Min(1, 0.25f + (m - i) / 8f); var mid = At(i) + across * swing + new Vector2(0, vapour ? age * 0.004f : 0);
                var c = vapour ? new Color(1, 1, 1, 0.30f * MathF.Max(0, k)) : Colors.White.Lerp(Colour.Lightened(0.15f), MathF.Min(1, age / 14f)) with { A = MathF.Pow(MathF.Max(0, k), 1.3f) * 0.95f };
                Vector2 a = mid + across * w, b = mid - across * w;
                if (i > 0 && (c.A > 0 || was.A > 0)) foreach (var (v, col) in new[] { (pa, was), (pb, was), (a, c), (a, c), (pb, was), (b, c) }) { st.SetColor(col); st.AddVertex(new(v.X, v.Y, vapour ? -0.2f : 0.1f * MathF.Cos(i * 0.33f + phase))); }
                pa = a; pb = b; was = c;
            }
        }
        trail.Mesh = st.Commit();
    }

    void Paint()
    {
        float end = Slow ? 9999 : Duel ? Hold : Strikes[^1], fade = 1 - Math.Clamp((Age - end) / Fade, 0, 1), since = Age - Strikes.Last(s => s <= Age), hot = 0.45f + 0.55f * MathF.Exp(-since * 0.16f);
        veilMat.AlbedoColor = (Colour * (Slow ? 0.05f : 0.09f)) with { A = MathF.Min(1, Age / 3f + 0.4f) * fade * (Slow ? 0.96f : Duel ? 0.86f : 0.35f) };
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
