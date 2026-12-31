using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// The end of a fight: the winner dancing on a silver drum under the lights, and everybody else crying on wooden crates behind, each under a small rain cloud.
public sealed partial class FinishShow : SubViewport
{
    sealed class Actor
    {
        public Rig R = null!; public PoseBook Book = null!; public Dance Dance = null!; public Pose Cur = null!; public string Fighter = ""; public int Id;
        public float High, Yaw, Seed; public Vector3 At; public bool Won;
        public readonly List<MeshInstance3D> Eyes = []; public CpuParticles3D[] Tears = []; public Node3D? Cloud; public MeshInstance3D? Puddle;
    }
    struct Paper { public Vector3 P, V, Axis; public float Turn, Spin; public Color C; }
    struct Spark { public Vector3 P, V; public float Age, Life; public Color C; }

    const float Drum = 0.78f, Crate = 0.42f, Back = -2.7f;
    readonly Main game; readonly Match match; readonly List<Actor> cast = []; readonly Camera3D cam = new() { Current = true, Fov = 30 };
    readonly Random rng = new(7); readonly ShaderMaterial wall; readonly Color dark, light; readonly bool full;
    readonly Paper[] papers = new Paper[340]; readonly MultiMesh paperMesh; readonly Spark[] sparks = new Spark[420]; readonly MultiMesh sparkMesh; int nextSpark; float nextBurst = 0.2f;
    readonly List<(MeshInstance3D n, float turn, float speed)> beams = [];
    float time; int shot = -1; public int Cut;       // frames since the picture last changed place
    public float Time => time;

    float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    IEnumerable<Actor> Winners => cast.Where(a => a.Won); IEnumerable<Actor> Losers => cast.Where(a => !a.Won);

    public FinishShow(Main g, Match m, Vector2I size)
    {
        game = g; match = m; Size = size; OwnWorld3D = true; Msaa3D = Msaa.Msaa4X; RenderTargetUpdateMode = UpdateMode.Always; full = g.Prefs.FullLighting;
        int first = Array.FindIndex(m.Tallies, t => t.Place == 1); string star = m.Entrants[first].Fighter; bool teams = m.Rules.Teams;
        dark = teams ? Overlay.Side[first].Darkened(0.72f) : Lettering.Back(star).Darkened(0.55f); light = teams ? Overlay.Side[first] : Lettering.Back(star).Lerp(Lettering.Fill(star), 0.35f);

        AddChild(cam);
        cam.Environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = dark, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("aebfe6"), AmbientLightEnergy = 0.42f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic, TonemapWhite = 3, GlowEnabled = full, GlowIntensity = 0.6f, GlowBloom = 0.02f, GlowHdrThreshold = 1.0f, SsaoEnabled = full, SsaoRadius = 0.8f, SsaoIntensity = 1.8f, SsrEnabled = full, SsrMaxSteps = 48,
        };
        AddChild(new DirectionalLight3D { RotationDegrees = new(-40, 32, 0), LightEnergy = 1.35f, LightColor = new("fff0d8"), ShadowEnabled = true, DirectionalShadowMaxDistance = 24, ShadowBlur = 1.4f });
        AddChild(new DirectionalLight3D { RotationDegrees = new(-22, 158, 0), LightEnergy = 1.5f, LightColor = light.Lightened(0.35f), LightSpecular = 0.12f }); AddChild(new DirectionalLight3D { RotationDegrees = new(-16, -150, 0), LightEnergy = 0.8f, LightColor = new("9ecbff"), LightSpecular = 0.08f });

        wall = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/finish.gdshader") }; wall.SetShaderParameter("dark", dark); wall.SetShaderParameter("light", light);
        AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new(64, 32) }, MaterialOverride = wall, Position = new(0, 5, -11), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(64, 40) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = dark.Darkened(0.35f), Roughness = 0.16f, Metallic = 0.35f, MetallicSpecular = 0.7f } });
        for (int i = 0; i < 6; i++) { float x = (i - 2.5f) * 2.9f; var pivot = new Node3D { Position = new(x, 9.5f, -5.5f) }; AddChild(pivot); var b = Mats.Beam(pivot, (i % 2 == 0 ? light.Lightened(0.5f) : Colors.White).ToHtml(false), 0.20f, new(0, 0, 0), new(0, -12, 0), 3.4f, 0.10f); beams.Add((b, i * 1.7f, 0.5f + 0.1f * i)); }

        // The winners' drum, wide enough for a team
        int wins = m.Tallies.Count(t => t.Place == 1), lose = m.Entrants.Length - wins; float half = 1.15f + (wins - 1) * 0.85f;
        var silver = Mats.Styled(Style.Enamel, new("cdd6e2"), 0, null, 0, 1, 1); var gold = Mats.Styled(Style.Enamel, new("d99a1e"), 0, null, 0, 1, 1); var stand = new Node3D { Scale = new(half / 1.15f, 1, 1) }; AddChild(stand);
        Lathe(stand, silver, (0, 1.42f), (0.05f, 1.46f), (0.14f, 1.44f), (0.18f, 1.30f), (0.24f, 1.22f), (0.60f, 1.16f), (0.66f, 1.20f)); Lathe(stand, gold, (0.655f, 1.20f), (0.67f, 1.27f), (0.72f, 1.29f), (0.765f, 1.26f), (Drum, 1.20f), (Drum, 0.0f));
        for (int i = 0; i < 16; i++) { float a = i * MathF.Tau / 16; Mats.Ball(stand, gold, new(MathF.Cos(a) * 1.185f, 0.42f, MathF.Sin(a) * 1.185f), new(0.05f, 0.05f, 0.05f)); }

        float[] spots = lose switch { 1 => [2.0f], 2 => [-2.2f, 2.1f], _ => [-2.3f, 2.0f, 3.8f] }; int w = 0, l = 0;
        for (int i = 0; i < m.Entrants.Length; i++)
        {
            string id = m.Entrants[i].Fighter; bool won = m.Tallies[i].Place == 1;
            var a = new Actor { Fighter = id, Id = i, Won = won, Book = g.Book(id), Dance = g.Dance(id), R = Models.Build(id, Main.SkinOf(g.Playing, i)), High = g.Data.Fighters[id].Height, Seed = i * 1.7f }; cast.Add(a);
            if (won) { a.At = new((w++ - (wins - 1) / 2f) * 1.7f, Drum, 0); a.Yaw = -90; } else { float x = spots[l++]; x += MathF.Sign(x) * (wins - 1) * 0.8f; a.At = new(x, Crate, Back); a.Yaw = -90 - MathF.Sign(x) * 12; }
            AddChild(a.R.Turn); a.R.Turn.Scale = Vector3.One * a.R.Size; a.Cur = a.Book[won ? "win" : "cry"]; a.R.Show(a.Cur, true);
            a.Eyes.AddRange(a.R.Eyes.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>());
            if (!won) Sorrow(a);
        }

        var both = new StandardMaterial3D { VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled, Roughness = 0.5f };
        paperMesh = Many(papers.Length, new QuadMesh { Size = new(0.12f, 0.075f) }, both); sparkMesh = Many(sparks.Length, new SphereMesh { Radius = 1, Height = 2, RadialSegments = 8, Rings = 4 }, new StandardMaterial3D { VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BlendMode = BaseMaterial3D.BlendModeEnum.Add, Transparency = BaseMaterial3D.TransparencyEnum.Alpha });
        Color[] mix = [Lettering.Fill(star), light, Colors.White, new("ffc93b"), Overlay.Side[first]];
        for (int i = 0; i < papers.Length; i++)
        {
            // Two cannons at the start; whatever lands comes down again from above
            int s = i % 2 * 2 - 1; bool shotUp = i < 220;
            papers[i] = new Paper { P = shotUp ? new(4.6f * s, 0.2f, R(-1.5f, 0.5f)) : new(R(-6, 6), R(5, 11), R(-4, 2)), V = shotUp ? new(-s * R(1.5f, 7), R(6, 13), R(-2, 2)) : new(0, -1, 0), Axis = new Vector3(R(-1, 1), R(-1, 1), R(-1, 1)).Normalized(), Spin = R(-9, 9), C = mix[i % mix.Length] };
        }

    }

    MultiMesh Many(int n, Mesh mesh, Material mat)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = n };
        AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(new(-30, -5, -30), new(60, 40, 60)) }); return mm;
    }

    static void Lathe(Node3D on, Material m, params (float y, float r)[] line)
    {
        for (int i = 0; i + 1 < line.Length; i++) { var (a, b) = (line[i], line[i + 1]); Tailor.Surface(on, m, (k, v) => { float r = Mathf.Lerp(a.r, b.r, v); return new(MathF.Cos(k) * r, Mathf.Lerp(a.y, b.y, v), MathF.Sin(k) * r); }, 0, 1, round: 72, rows: 2); }
    }

    void Sorrow(Actor a)
    {
        var plank = Mats.Make(new("a5743f"), 0.012f); var frame = Mats.Make(new("7c5229"), 0.012f); var box = new Node3D { Position = new(a.At.X, 0, a.At.Z), RotationDegrees = new(0, a.Seed * 9 - 10, 0) }; AddChild(box);
        for (int i = 0; i < 3; i++) foreach (int s in new[] { -1, 1 }) { Mats.Box(box, plank, new(0, 0.07f + i * 0.13f, 0.62f * s), new(1.5f, 0.115f, 0.05f)); Mats.Box(box, plank, new(0.74f * s, 0.07f + i * 0.13f, 0), new(0.05f, 0.115f, 1.2f)); }
        for (int i = 0; i < 6; i++) Mats.Box(box, plank, new(-0.64f + i * 0.256f, Crate - 0.025f, 0), new(0.235f, 0.05f, 1.3f)); foreach (int s in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Mats.Box(box, frame, new(0.72f * s, 0.20f, 0.63f * k), new(0.11f, 0.40f, 0.09f));

        var water = new StandardMaterial3D { AlbedoColor = new("6cc4ff"), Roughness = 0.08f, MetallicSpecular = 0.8f, EmissionEnabled = true, Emission = new("2f7fd0"), EmissionEnergyMultiplier = 0.35f };
        a.Tears = [.. new[] { -1, 1 }.Select(s => new CpuParticles3D { Mesh = new SphereMesh { Radius = 0.021f, Height = 0.062f, RadialSegments = 10, Rings = 6, Material = water }, Amount = 44, Lifetime = 0.7f, LocalCoords = false, Direction = new(1.0f * s, 0.75f, 0.5f), Spread = 7, InitialVelocityMin = 1.8f, InitialVelocityMax = 2.5f, Gravity = new(0, -9.5f, 0), ScaleAmountMin = 0.6f, ScaleAmountMax = 1.2f })];
        foreach (var t in a.Tears) AddChild(t);
        a.Puddle = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 1, BottomRadius = 1, Height = 0.012f, RadialSegments = 48 }, MaterialOverride = water, Position = a.At + new Vector3(0, 0.006f, 0.1f), Scale = new(0.05f, 1, 0.05f) }; AddChild(a.Puddle);

        a.Cloud = new Node3D(); AddChild(a.Cloud); var grey = Mats.Make(new("6d7690"), 0.014f, null, 0, 0.03f, 0.1f);
        Sculptor.Blob(a.Cloud, grey, 0.16f, 0.035f, Clay.Egg(0, 0, 0, 0.42f, 0.19f, 0.28f), Clay.Egg(-0.36f, -0.03f, 0.03f, 0.27f, 0.15f, 0.22f), Clay.Egg(0.38f, -0.04f, -0.02f, 0.28f, 0.15f, 0.22f), Clay.Egg(-0.13f, 0.15f, 0, 0.24f, 0.19f, 0.22f), Clay.Egg(0.17f, 0.12f, 0.02f, 0.21f, 0.16f, 0.2f));
        a.Cloud.AddChild(new CpuParticles3D { Mesh = new CapsuleMesh { Radius = 0.008f, Height = 0.13f, RadialSegments = 6, Rings = 2, Material = water }, Amount = 34, Lifetime = 0.42f, EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new(0.46f, 0.02f, 0.2f), Direction = new(0, -1, 0), Spread = 0, InitialVelocityMin = 3, InitialVelocityMax = 3.4f, Gravity = new(0, -6, 0), Position = new(0, -0.14f, 0) });
    }

    public void Step(float dt)
    {
        time += dt; Cut++; wall.SetShaderParameter("clock", time);
        foreach (var (n, turn, speed) in beams) n.GetParent<Node3D>().RotationDegrees = new(0, 0, 24 * MathF.Sin(time * speed + turn));
        foreach (var a in cast) Act(a, dt);
        for (int i = 0; i < papers.Length; i++)
        {
            ref var p = ref papers[i]; p.V = new(p.V.X * (1 - 1.5f * dt) + MathF.Sin(time * 2 + i) * 0.9f * dt, MathF.Max(p.V.Y - 9 * dt, p.V.Y > 0 ? -99 : -1.1f - i % 5 * 0.12f), p.V.Z * (1 - 1.5f * dt)); p.P += p.V * dt; p.Turn += p.Spin * dt;
            if (p.P.Y < 0.02f) { if (i % 3 == 0) { p.P.Y = 0.02f; p.V = default; p.Spin = 0; } else { p.P = new(R(-6, 6), R(6, 9), R(-4.5f, 1.5f)); p.V = new(0, -1, 0); } }
            paperMesh.SetInstanceTransform(i, new(new Basis(p.Axis, p.Turn), p.P)); paperMesh.SetInstanceColor(i, p.C);
        }
        if ((nextBurst -= dt) <= 0) Burst();
        for (int i = 0; i < sparks.Length; i++)
        {
            ref var s = ref sparks[i]; if (s.Age >= s.Life) { sparkMesh.SetInstanceTransform(i, new(Basis.Identity.Scaled(Vector3.One * 0.0001f), default)); continue; }
            s.Age += dt; s.V = s.V * (1 - 1.7f * dt) + new Vector3(0, -2.2f * dt, 0); s.P += s.V * dt; float k = 1 - s.Age / s.Life, v = s.V.Length(); var y = v > 0.01f ? s.V / v : Vector3.Up; var x = y.Cross(Vector3.Back); x = x.LengthSquared() > 0.001f ? x.Normalized() : Vector3.Right;
            sparkMesh.SetInstanceTransform(i, new(new Basis(x * 0.032f * k, y * (0.04f + v * 0.045f), x.Cross(y) * 0.032f * k), s.P)); sparkMesh.SetInstanceColor(i, (s.C * (0.4f + k * 1.6f)) with { A = 1 });
        }
        Film();
    }

    void Burst()
    {
        nextBurst = time < 1 ? 0.22f : R(0.5f, 1.1f); var at = new Vector3(R(-6.5f, 6.5f), R(3.6f, 6.6f), R(-9, -6)); Color c = rng.Next(3) switch { 0 => light.Lightened(0.3f), 1 => new("ffd86b"), _ => Lettering.Fill(cast.First(a => a.Won).Fighter) }; float fast = R(4, 7);
        for (int i = 0; i < 60; i++) { var d = new Vector3(R(-1, 1), R(-1, 1), R(-1, 1)).Normalized(); sparks[nextSpark = (nextSpark + 1) % sparks.Length] = new Spark { P = at, V = d * fast * R(0.75f, 1), Life = R(0.7f, 1.3f), C = i % 5 == 0 ? Colors.White : c }; }
        if (time > 0.5f) game.Sfx.Play("spark", -16);
    }

    void Act(Actor a, float dt)
    {
        var r = a.R; Pose p; float turn = a.Yaw;
        if (a.Won) { p = a.Dance.At(time); a.Cur = time > 0.3f ? p : Pose.Lerp(a.Cur, p, 0.3f); turn += a.Cur.Spin; }
        else
        {
            // Fists in the eyes, then head back for a good howl
            float t = (time * 0.42f + a.Seed) % 1; bool howl = t > 0.55f; p = a.Book[howl ? "wail" : "cry"].Copy(); float sob = MathF.Sin(time * (howl ? 27 : 15) + a.Seed);
            p.A[8].X += (howl ? 1.6f : 4) * sob; p.A[9].X += (howl ? 2 : -3) * sob; if (!howl) { p.A[1].X += 7 * MathF.Sin(time * 11); p.A[3].X -= 7 * MathF.Sin(time * 11); } a.Cur = Pose.Lerp(a.Cur, p, 0.14f);
        }
        r.Show(a.Cur, true); r.Climb(a.Won); r.Turn.RotationDegrees = new(0, turn, 0); r.Tip(a.Cur.Flip, a.High / 2 / r.Size); r.Turn.Position = a.At;
        foreach (var x in r.Extras) x(new(time, dt, default, true, false, false, "", State.Idle));
        if (a.Won) return;
        // The tears start at the outside of each eye
        var spots = a.Eyes.Select(e => e.GlobalTransform * e.GetAabb().GetCenter()).ToList(); if (spots.Count == 0 || !a.R.Turn.IsInsideTree()) spots = [r.Head.GlobalPosition + new Vector3(-0.12f, 0.2f, 0.15f), r.Head.GlobalPosition + new Vector3(0.12f, 0.2f, 0.15f)];
        a.Tears[0].Position = spots.MinBy(s => s.X) + new Vector3(-0.03f, 0, 0.08f); a.Tears[1].Position = spots.MaxBy(s => s.X) + new Vector3(0.03f, 0, 0.08f);
        a.Cloud!.Position = a.At + new Vector3(0.06f * MathF.Sin(time * 1.3f + a.Seed), a.High + 0.42f + 0.05f * MathF.Sin(time * 2.1f + a.Seed), 0); float wet = 0.72f * (1 - MathF.Exp(-time * 0.35f)); a.Puddle!.Scale = new(wet, 1, wet * 0.8f);
    }

    // ---------------------------------------------------------------- the camera

    static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    void Film()
    {
        var won = Winners.ToList(); var sad = Losers.ToList(); var star = won[0]; float t = time; int now; Vector3 from, to; float side = 0;
        // Close on the winner, then quickly back until the whole dance shows above the name; back and up to show everybody; along the losers; then round and round
        const float A = 6.0f, B = 2.4f, C = 2.4f, D = 10; float round = A + B + C + D; t %= round; bool wide = won.Count > 1;
        if (t < A)
        {
            now = 0; float k = Ease(t / A), back = Ease((t - 0.7f) / 0.8f), a = Mathf.DegToRad(Mathf.Lerp(-26, 22, k)), high = MathF.Max(1.5f, star.High), dist = Mathf.Lerp(1.9f, 3.15f, back) * high * (wide ? 1.25f : 1); var target = new Vector3(wide ? Mathf.Lerp(won[0].At.X, won[^1].At.X, k) : 0, Drum + high * Mathf.Lerp(0.70f, 0.31f, back), 0);
            to = target; from = target + new Vector3(MathF.Sin(a) * dist, 0.22f + 0.4f * back, MathF.Cos(a) * dist); side = 0.14f;
        }
        else if (t < A + B)
        {
            now = 1; float k = Ease((t - A) / B); from = new Vector3(-3.4f, 0.5f, 6.0f).Lerp(new(2.4f, 3.2f, 8.2f), k); to = new Vector3(0, 1.75f, 0).Lerp(new(0.2f, 1.95f, -1.0f), k); side = 0.10f;
        }
        else if (t < A + B + C && sad.Count > 0)
        {
            now = 2; float q = (t - A - B) / C * sad.Count; int i = Math.Min(sad.Count - 1, (int)q); float k = q - i; now += i; var s = sad[i]; float o = MathF.Sign(s.At.X);
            to = s.At + new Vector3(0, s.High * 0.62f, 0); from = to + new Vector3(o * Mathf.Lerp(1.5f, 0.6f, k), 0.35f, 3.7f); side = 0.1f;
        }
        else
        {
            now = 9; float k = t - A - B - (sad.Count > 0 ? C : 0), a = 0.42f * MathF.Sin(k * 0.5f - 0.5f), dist = 8.6f + (wide ? 1 : 0); to = new(0, 1.45f, -0.6f);     // room above the losers for the replay
            from = to + new Vector3(MathF.Sin(a) * dist, 0.5f + 0.4f * MathF.Sin(k * 0.4f), MathF.Cos(a) * dist); side = 0.12f;
        }
        if (now != shot) { shot = now; Cut = 0; if (now is >= 2 and < 9) game.Sfx.Play("sob", -9, 0.12f); }
        cam.Position = from; if (cam.IsInsideTree()) cam.LookAt(to, Vector3.Up); else cam.LookAtFromPosition(from, to, Vector3.Up);
        cam.HOffset = side * (from - to).Length(); cam.VOffset = 0.02f;
    }
}
