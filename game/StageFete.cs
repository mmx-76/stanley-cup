using Godot;
using StanleyCup.Core;
using static StanleyCup.Rig;

namespace StanleyCup;

/// The French village fête at sunset: real cloth, stone, tiles and leaves, lit by a low sun and strings of bulbs.
public sealed partial class StageView
{
    static readonly Vector3 V0 = Vector3.Zero;
    static Color Hex(string c) => new(c);
    float Q(float x, float y) => Terrain.Noise(x, y, 77);

    ShaderMaterial? linen, oldWood, darkWood, iron, brass, glassGreen, china;
    ShaderMaterial Linen => linen ??= Real.Make("cotton", Hex("f3ebdc"), 2.2f, 0.5f, Hex("a99b88"), 0.8f, byUv: true, thin: true, through: 0.25f, grime: 0.12f);
    ShaderMaterial OldWood => oldWood ??= Real.Make("wood", Hex("9a7048"), 0.9f, 0.8f, Hex("3a2415"), 1.1f, grime: 0.25f);
    ShaderMaterial DarkWood => darkWood ??= Real.Make("wood", Hex("5e3d25"), 1.1f, 0.8f, Hex("1f120a"), 1.0f, 0.12f);
    ShaderMaterial Iron => iron ??= Real.Make("rust", Hex("2e3036"), 1.4f, 0.4f, Hex("3c2015"), 1, 0.05f, 0.7f);
    ShaderMaterial Brass => brass ??= Real.Make("steel", Hex("d9a850"), 2, 0.2f, Hex("5e4018"), 0.7f, 0.05f, 0.95f);
    ShaderMaterial Bottle => glassGreen ??= Real.Make("steel", Hex("1d3a20"), 1, 0.02f, Hex("0c1a0e"), 0.3f, 0.25f);
    ShaderMaterial China => china ??= Real.Make("skin", Hex("f4f1ea"), 1, 0.02f, Hex("cfcabd"), 0.2f, 0.45f);

    void FeteLight()
    {
        Light(new("2a3f78", "7d7fae", "ffb673", "6f6254", "ff7a2c", new(-0.50f, 0.075f, -1), 0.42f, "ffc58c", "5f5478", 0.50f), "ffd3a6", 1.55f, new(-33, -52, 0), "ff9148", 2.2f, new(-12, 150, 0), "7f8ccf", 0.46f, 46, 240, 0.55f, 0.75f, 0.98f);
        air.TonemapMode = Godot.Environment.ToneMapper.Aces; air.TonemapWhite = 5.5f; air.AdjustmentContrast = 1.02f; air.AdjustmentSaturation = 1.06f;
        air.SsaoRadius = 0.8f; air.SsaoIntensity = 3.2f; air.SsaoPower = 1.6f; air.SsaoLightAffect = 0.15f; air.SsilEnabled = true; air.SsilIntensity = 0.9f; air.SsilRadius = 4; air.GlowHdrThreshold = 1.1f;
        var suns = GetChildren().OfType<DirectionalLight3D>().ToArray(); suns[0].LightCullMask = 0xFFFFD; suns[1].LightCullMask = 0xFFFFD;
        AddChild(new DirectionalLight3D { RotationDegrees = new(-20, -62, 0), LightColor = new("ffb482"), LightEnergy = 1.55f, LightSpecular = 0.2f, LightCullMask = 2 });
        studio = true; dimmed = this; RenderingServer.GlobalShaderParameterSet("painted_light", 0.66f);
    }
    bool studio; static StageView? dimmed;
    /// The menus and the other stages light the older models as before.
    public override void _ExitTree() { if (dimmed != this) return; dimmed = null; RenderingServer.GlobalShaderParameterSet("painted_light", 1f); }

    // ---------------------------------------------------------------- the green

    static ArrayMesh? blade;
    /// Thin curved blades that catch the light from behind.
    void FineGrass(int count, Func<Random, (Vector3 at, float tall)> where, Color low, Color high, int seed)
    {
        if (blade == null)
        {
            var p = new List<Vector3>(); var c = new List<Color>(); var x = new List<int>(); for (int i = 0; i < 4; i++) { float t = i / 4f, wd = 0.011f * (1 - t * 0.65f); foreach (int k in new[] { -1, 1 }) { p.Add(new(wd * k, t, 0.38f * t * t)); c.Add((Colors.White * (0.35f + 0.65f * t)) with { A = 1 }); } } p.Add(new(0, 1, 0.38f)); c.Add(Colors.White);
            for (int i = 0; i < 3; i++) x.AddRange([i * 2, i * 2 + 2, i * 2 + 1, i * 2 + 1, i * 2 + 2, i * 2 + 3]); x.AddRange([6, 8, 7]); var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = p.ToArray(); a[(int)Mesh.ArrayType.Normal] = p.Select(_ => new Vector3(0, 0.8f, 0.6f)).ToArray(); a[(int)Mesh.ArrayType.Color] = c.ToArray(); a[(int)Mesh.ArrayType.Index] = x.ToArray(); blade = new ArrayMesh(); blade.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
        }
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = blade, InstanceCount = count }; var r = new Random(seed);
        for (int i = 0; i < count; i++) { var (at, tall) = where(r); mm.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, (float)r.NextDouble() * 6.28f) * new Basis(Vector3.Right, (float)r.NextDouble() * 0.5f) * Basis.FromScale(new(1, tall, tall)), at)); mm.SetInstanceColor(i, low.Lerp(high, (float)r.NextDouble()).Lerp(Hex("c4a860"), r.NextDouble() < 0.12 ? 0.6f : 0).SrgbToLinear()); }
        AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = Real.Make("hair", Colors.White, 2, 0, Hex("999999"), 0.3f, thin: true, through: 0.55f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    // ---------------------------------------------------------------- bunting and bulbs

    void FeteStrings()
    {
        string[] flags = ["b23a30", "efe3cc", "2f568f", "d6a02c", "3f8250"]; float span = 11.2f * wide; var wire = Real.Make("hair", Hex("2a2622"), 3, 0.2f); var pole = OldWood;
        var cloths = flags.Select(c => Real.Make("cotton", Hex(c), 2.5f, 0.6f, null, 0.9f, byUv: true, thin: true, through: 0.55f, grime: 0.2f)).ToArray(); var hem = Real.Make("cotton", Hex("e9ddc4"), 3, 0.5f, thin: true, byUv: true);
        foreach (var (z, y0, sag, n) in new[] { (-2.6f, 6.9f, 1.1f, (int)(42 * wide)), (-3.8f, 8.5f, 1.5f, (int)(42 * wide)) })
        {
            float yy = y0 + (wide > 1.2f ? 1.3f : 0); Vector3 On(float t) => new(-span + 2 * span * t, yy - sag * MathF.Abs(MathF.Sin(t * MathF.PI * 3)), z); Sculptor.Pipe(this, wire, [.. Enumerable.Range(0, 61).Select(i => On(i / 60f))], _ => 0.014f, rings: 120);
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n; var at = On(t); var f = Group(this, at.X, at.Y, at.Z); float ph = i * 0.7f, tall = 0.42f + 0.04f * (i % 3);
                Real.Sheet(f, cloths[i % 5], 6, 7, (u, v) => new((u - 0.5f) * 0.36f * (1 - v * 0.98f), -v * tall, 0.045f * MathF.Sin(u * 5 + v * 3 + ph) * v)); Real.Sheet(f, hem, 4, 1, (u, v) => new((u - 0.5f) * 0.38f, 0.015f - v * 0.05f, 0.008f)); moving.Add((_, tt) => f.RotationDegrees = new(MathF.Sin(tt * 1.7f + ph) * 13 + 4, MathF.Sin(tt * 0.9f + ph) * 6, 0));
            }
            for (int i = 0; i < n / 2; i++) { var at = On((i * 2 + 1f) / n); Real.Turned(this, Iron, at + new Vector3(0, -0.10f, 0.05f), (0.001f, 0.10f), (0.03f, 0.10f), (0.035f, 0.0f), (0.028f, -0.02f)); NoShadow(Ball(this, Mats.Lamp(i % 3 == 0 ? "ffb050" : "ffc878", 5.5f), at.X, at.Y - 0.18f, at.Z + 0.05f, 0.055f, 0.075f, 0.055f)); }
            foreach (int k in new[] { -1, 1 }) { Real.Turned(this, pole, new(span * k, -4.5f, z), (0.13f, 0), (0.12f, yy), (0.10f, yy + 5), (0.16f, yy + 5.02f), (0.12f, yy + 5.2f), (0.01f, yy + 5.3f)); }
        }
        foreach (float x in new[] { -0.75f, -0.25f, 0.25f, 0.75f }) Lamp(new(x * span, 4.8f, 0.4f), "ffae58", 3.2f, 8);
    }

    // ---------------------------------------------------------------- the village

    void FeteChurch(ShaderMaterial stone, ShaderMaterial trim)
    {
        var c = Group(this, 13, -5, -52); var slate = Real.Make("tiles", Hex("59667c"), 0.36f, 1, Hex("1c222e"), 1.1f, 0.12f, byUv: true); var hollow = Mats.Flat(Hex("120e10")); const float W = 4.4f, top = 18;
        Real.Block(c, stone, new(0, top / 2, 0), new(W, top, W), 0.08f); Real.Block(c, stone, new(-7.4f, 3.6f, -1), new(11, 7.2f, 7), 0.1f);
        foreach (int k in new[] { -1, 1 }) Real.Sheet(c, slate, 20, 8, (u, v) => new(-13.2f + u * 11.4f, 7.0f + (1 - v) * 4.2f - 0.12f * MathF.Sin(u * 3.14f), -1 + k * (0.02f + v * 4.0f)));
        foreach (float y in new[] { 0.5f, 6.4f, 11.6f, 17.9f }) Real.Block(c, trim, new(0, y, 0), new(W + 0.45f, 0.36f, W + 0.45f), 0.08f);
        foreach (int kx in new[] { -1, 1 }) { for (int j = 0; j < 24; j++) Real.Block(c, trim, new(kx * (W / 2 - (j % 2 == 0 ? 0.24f : 0.15f)), 0.9f + j * 0.72f, W / 2), new(j % 2 == 0 ? 0.62f : 0.42f, 0.66f, 0.16f), 0.05f); for (int j = 0; j < 3; j++) Real.Block(c, stone, new(kx * (W / 2 + 0.35f - j * 0.08f), 2.2f + j * 3, W / 2 - 0.4f), new(0.9f - j * 0.2f, 4.4f - j, 1.0f - j * 0.2f), 0.08f); }
        void Arch(float x, float y, float w, float h, Material fill, float z) { Box(c, fill, x, y, z, w, h, 0.03f); Ball(c, fill, x, y + h / 2, z, w / 2, w / 2, 0.015f); for (int q = 0; q < 9; q++) { float a = MathF.PI * q / 8; Real.Block(c, trim, new(x + MathF.Cos(a) * (w / 2 + 0.12f), y + h / 2 + MathF.Sin(a) * (w / 2 + 0.12f), z), new(0.26f, 0.24f, 0.22f), 0.04f, new(0, 0, Mathf.RadToDeg(a))); } foreach (int q in new[] { -1, 1 }) for (int e = 0; e * 0.4f < h; e++) Real.Block(c, trim, new(x + q * (w / 2 + 0.12f), y - h / 2 + 0.2f + e * 0.4f, z), new(0.28f, 0.37f, 0.22f), 0.04f); }
        foreach (int k in new[] { -1, 1 }) { Arch(0.85f * k, 14.6f, 0.9f, 2.6f, hollow, W / 2 + 0.03f); for (int q = 0; q < 7; q++) Box(c, DarkWood, 0.85f * k, 13.5f + q * 0.38f, W / 2 + 0.06f, 0.86f, 0.05f, 0.22f, 30); }
        Arch(0, 2.4f, 1.6f, 3.4f, DarkWood, W / 2 + 0.03f); for (int i = 0; i < 4; i++) Arch(-11.4f + i * 2.6f, 3.6f, 0.8f, 2.6f, i == 1 ? Mats.Lamp("ffac50", 1.8f) : Real.Make("steel", Hex("3c4a5e"), 0.5f, 0, null, 0.5f), 2.53f);
        // The clock
        var face = Group(c, 0, 9.0f, W / 2 + 0.06f); Real.Turned(face, trim, V0, (0.02f, 0), (1.34f, 0), (1.40f, 0.10f), (1.22f, 0.14f), (1.2f, 0.06f)).RotationDegrees = new(90, 0, 0); var dial = Real.Turned(face, Mats.Lamp("ffe9c0", 1.25f), new(0, 0, 0.07f), (1.2f, 0), (0.01f, 0.01f)); dial.RotationDegrees = new(90, 0, 0); NoShadow(dial);
        for (int i = 0; i < 12; i++) { float a = i * MathF.PI / 6; Box(face, Iron, MathF.Sin(a) * 1.0f, MathF.Cos(a) * 1.0f, 0.1f, i % 3 == 0 ? 0.09f : 0.05f, 0.24f, 0.02f, 0, 0, -Mathf.RadToDeg(a)); } Box(face, Iron, 0.18f, 0.24f, 0.12f, 0.09f, 0.72f, 0.02f, 0, 0, -37); Box(face, Iron, -0.12f, -0.4f, 0.13f, 0.07f, 1.0f, 0.02f, 0, 0, -16.5f); Ball(face, Brass, 0, 0, 0.13f, 0.09f, 0.09f, 0.04f);
        // An eight-sided slate spire, flared at the eaves
        for (int k = 0; k < 8; k++) { float a0 = (k - 0.5f) * MathF.PI / 4, a1 = a0 + MathF.PI / 4; Real.Sheet(c, slate, 4, 14, (u, v) => { float r = v > 0.86f ? 2.35f + (v - 0.86f) * 6.5f : 2.35f * v / 0.86f + 0.03f; var a = new Vector3(MathF.Sin(a0), 0, MathF.Cos(a0)); var b = new Vector3(MathF.Sin(a1), 0, MathF.Cos(a1)); return a.Lerp(b, u) * r + new Vector3(0, 18.0f + (1 - v) * 8.6f, 0); }); }
        Tube(c, Iron, 0, 27.3f, 0, 0.05f, 1.6f); Ball(c, Brass, 0, 26.7f, 0, 0.17f, 0.17f, 0.17f); Box(c, Brass, 0.2f, 27.9f, 0, 0.8f, 0.28f, 0.04f); Box(c, Brass, -0.35f, 28.1f, 0, 0.25f, 0.5f, 0.04f);
    }

    /// A tree with a real trunk, branches and hundreds of leaves gathered in clumps.
    void LeafTree(float x, float y, float z, float size, string leaf, int seed, int count)
    {
        var t = Group(this, x, y, z); var bark = Real.Make("bark", Hex("8a7258"), 0.55f, 1, Hex("2c2018"), 1); var rr = new Random(seed); float N() => (float)rr.NextDouble(); var c = Hex(leaf);
        var clumps = Enumerable.Range(0, 8).Select(i => { float a = i * 2.4f + seed, q = i == 0 ? 0 : 0.85f + 0.25f * N(); return (at: new Vector3(MathF.Cos(a) * q * size, size * (2.3f + 0.75f * N() + (i == 0 ? 0.6f : 0)), MathF.Sin(a) * q * 0.75f * size), r: size * (0.62f + 0.22f * N())); }).ToArray();
        Sculptor.Pipe(t, bark, [new(0, -0.3f, 0), new(0.05f * size, size * 0.8f, 0), new(-0.04f * size, size * 1.9f, 0)], u => size * (0.17f - 0.07f * u + 0.08f * MathF.Exp(-u * 12)), rings: 10); if (count > 600) foreach (var (at, _) in clumps) Sculptor.Pipe(t, bark, [new(0, size * 1.3f, 0), at * 0.45f + new Vector3(0, size * 0.75f, 0), at], u => size * 0.06f * (1 - 0.75f * u), rings: 8);
        // A dark heart inside each clump, so the sky doesn't show through everywhere
        var heart = Real.Make("bark", c.Darkened(0.62f), 0.8f / size, 0.6f); foreach (var (at, r) in clumps) Terrain.Lump(t, heart, at, Vector3.One * r * 0.80f, seed, 0.6f);
        Real.Leaves(t, count, q => { var (at, r) = clumps[q.Next(clumps.Length)]; var d = new Vector3((float)q.NextDouble() - 0.5f, (float)q.NextDouble() - 0.42f, (float)q.NextDouble() - 0.35f).Normalized(); float up = d.Y * 0.5f + 0.5f; return (at + d * r * (0.78f + 0.34f * (float)q.NextDouble()), d, size * (count > 600 ? 0.24f : 0.42f), c.Darkened(0.42f * (1 - up)).Lerp(Hex("d8b050"), 0.28f * up * (float)q.NextDouble())); }, seed, 0.5f, count > 600);
    }

    // ---------------------------------------------------------------- stalls, tables and the tea tent

    static ShaderMaterial Fabric(string c) => Real.Make("canvas", Hex(c), 0.9f, 0.7f, Hex(c).Darkened(0.55f), 0.9f, byUv: true, thin: true, through: 0.45f, grime: 0.22f);
    /// Striped canvas in one piece: the colour comes from the stripes.
    static ShaderMaterial Striped => Real.Make("canvas", Colors.White, 0.9f, 0.7f, Hex("6a6260"), 0.9f, byUv: true, thin: true, through: 0.12f, grime: 0.35f);
    static Func<float, float, Color> Stripes(string a, string b, int n) => (u, _) => Hex((int)MathF.Min(n - 1, u * n) % 2 == 0 ? a : b);

    void FeteTable(Node3D n, float w, int index)
    {
        // A trestle table under a checked cloth that hangs in folds
        string check = index == 0 ? "3f6da6" : "a33a42"; var cloth = Real.Make("cotton", Hex("c9bb9f"), 2.2f, 0.6f, Hex("7d6e58"), 0.9f, byUv: true, thin: true, through: 0.18f, grime: 0.25f).Check(check, 7.5f, 0.85f); const float D = 1.9f;
        Real.Block(n, OldWood, new(0, -0.07f, 0), new(w - 0.06f, 0.11f, D - 0.06f), 0.03f);
        Real.Sheet(n, cloth, (int)(w * 14), 12, (u, v) => new((u - 0.5f) * w, 0.004f, (v - 0.5f) * D));
        float Hang(float a) => 0.40f + 0.10f * Q(a * 0.9f, index) + 0.035f * MathF.Sin(a * 4.4f);
        foreach (int k in new[] { -1, 1 }) Real.Sheet(n, cloth, (int)(w * 26), 10, (u, v) => { float x = (u - 0.5f) * w, f = v * v * 0.085f * MathF.Sin(x * 9 + 1.2f * MathF.Sin(x * 2.3f)) + 0.05f * v; return new(x, 0.004f - 0.03f * MathF.Min(1, v * 6) * (1 - v) - v * Hang(x), k * (D / 2 + 0.015f * MathF.Min(1, v * 5) + f)); });
        foreach (int k in new[] { -1, 1 }) Real.Sheet(n, cloth, 40, 10, (u, v) => { float z = (u - 0.5f) * D, f = v * v * 0.075f * MathF.Sin(z * 10 + k) + 0.05f * v; return new(k * (w / 2 + 0.015f * MathF.Min(1, v * 5) + f), 0.004f - v * Hang(z + 9 * k), z); });
        foreach (int s in new[] { -1, 1 })
        {
            float x = (w / 2 - 0.45f) * s; foreach (int k in new[] { -1, 1 }) Real.Block(n, OldWood, new(x, -1.0f, 0.36f * k), new(0.12f, 1.95f, 0.13f), 0.025f, new(-15 * k, 0, 0)); Real.Block(n, OldWood, new(x, -1.25f, 0), new(0.09f, 0.11f, 0.95f), 0.02f); Real.Block(n, OldWood, new(x, -0.18f, 0), new(0.14f, 0.12f, 1.5f), 0.02f);
        }
        Real.Block(n, OldWood, new(0, -1.25f, 0), new(w - 0.8f, 0.10f, 0.08f), 0.02f);
        // Benches underneath, a lantern at each end and a basket of fruit
        foreach (float z in new[] { 0.62f, -0.72f }) { var bench = Group(n, 0, -1.9f, z); Real.Block(bench, null!, new(0, 0.44f, 0), new(w - 1.3f, 0.055f, 0.26f), 0.015f); foreach (int k in Sides) { Real.Block(bench, null!, new((w / 2 - 0.95f) * k, 0.21f, 0), new(0.05f, 0.42f, 0.22f), 0.012f); } Real.Block(bench, null!, new(0, 0.24f, 0), new(w - 1.9f, 0.05f, 0.03f), 0.01f); Merged(bench, OldWood); }
        foreach (int k in Sides) { var at = new Vector3((w / 2 - 0.20f) * k, 0.01f, -0.70f); var cage = Group(n, at.X, at.Y, at.Z); Real.Turned(cage, null!, V0, (0.085f, 0), (0.085f, 0.025f), (0.05f, 0.035f)); Real.Turned(cage, null!, new(0, 0.21f, 0), (0.085f, 0), (0.05f, 0.05f), (0.02f, 0.09f), (0.001f, 0.09f)); for (int i = 0; i < 6; i++) { float a = i * MathF.Tau / 6; Rod(cage, null!, new(MathF.Cos(a) * 0.072f, 0.02f, MathF.Sin(a) * 0.072f), new(MathF.Cos(a) * 0.072f, 0.215f, MathF.Sin(a) * 0.072f), 0.005f, n: 4); } Merged(cage, Iron); NoShadow(Ball(n, Mats.Lamp("ffb04e", 3.2f), at.X, 0.10f, at.Z, 0.022f, 0.05f, 0.022f)); }
        var weave = Real.Make("canvas", Hex("a47a44"), 6, 1.2f, Hex("3f2812"), 1.3f); float bx = (index == 0 ? 1 : -1) * 1.30f * MathF.Min(1, w / 2.9f); if (w > 2.9f) Real.Turned(n, weave, new(bx - 0.18f * MathF.Sign(bx), 0.01f, -0.45f), (0.001f, 0.01f), (0.10f, 0), (0.15f, 0.09f), (0.16f, 0.10f), (0.13f, 0.08f));
        // Tea things along the back edge, out of the way of anybody's feet
        const float z0 = -0.66f; float side = index == 0 ? 1 : -1; float X(float v) => v * side;
        Real.Turned(n, China, new(X(-0.75f), 0.01f, z0), (0.10f, 0), (0.05f, 0.02f), (0.03f, 0.08f), (0.04f, 0.13f), (0.23f, 0.15f), (0.25f, 0.18f), (0.02f, 0.165f)); var sponge = Real.Make("soil", Hex(index == 0 ? "d9a35c" : "6a3a24"), 2.5f, 0.8f); var icing = Real.Make("plaster", Hex(index == 0 ? "f7ecdc" : "e9a8b4"), 1, 0.5f, null, 0.4f, 0.2f);
        Real.Turned(n, sponge, new(X(-0.75f), 0.17f, z0), (0.19f, 0), (0.195f, 0.07f), (0.185f, 0.085f), (0.195f, 0.10f), (0.19f, 0.17f)); Real.Turned(n, icing, new(X(-0.75f), 0.17f, z0), (0.20f, 0.13f), (0.205f, 0.17f), (0.18f, 0.20f), (0.01f, 0.205f)); for (int i = 0; i < 7; i++) { float a = i * MathF.Tau / 7; Ball(n, Real.Make("skin", Hex("b01f2c"), 2, 0.2f, null, 0.6f, 0.25f), X(-0.75f) + 0.14f * MathF.Cos(a), 0.395f, z0 + 0.14f * MathF.Sin(a), 0.028f, 0.03f, 0.028f); }
        Real.Turned(n, Bottle, new(X(0.35f), 0.01f, z0), (0.07f, 0), (0.075f, 0.02f), (0.075f, 0.24f), (0.06f, 0.29f), (0.028f, 0.35f), (0.027f, 0.44f), (0.033f, 0.445f), (0.033f, 0.46f), (0.01f, 0.46f)); Real.Turned(n, Linen, new(X(0.35f), 0.01f, z0), (0.0765f, 0.08f), (0.0765f, 0.20f));
        foreach (float gx in new[] { 0.58f, 0.10f }) { Real.Turned(n, Real.Make("steel", Hex("dfe6ea"), 1, 0, Hex("9aa6ae"), 0.3f, 0.3f), new(X(gx), 0.01f, z0 + 0.06f), (0.055f, 0), (0.008f, 0.01f), (0.008f, 0.10f), (0.045f, 0.13f), (0.052f, 0.18f), (0.042f, 0.23f)); Real.Turned(n, Real.Make("steel", Hex("5a0f1c"), 1, 0, null, 0.3f, 0.25f), new(X(gx), 0.01f, z0 + 0.06f), (0.01f, 0.115f), (0.043f, 0.13f), (0.048f, 0.165f), (0.01f, 0.166f)); }
        var crust = Real.Make("bark", Hex("d79a4e"), 1.6f, 0.6f, Hex("7a4418"), 0.8f); for (int i = 0; i < 3; i++) { var b = Sculptor.Pipe(n, crust, [new(X(0.95f) - 0.32f, 0.06f + (i == 2 ? 0.08f : 0), z0 - 0.06f + i % 2 * 0.12f), new(X(0.95f), 0.065f + (i == 2 ? 0.08f : 0), z0 - 0.03f + i % 2 * 0.12f), new(X(0.95f) + 0.32f, 0.06f + (i == 2 ? 0.08f : 0), z0 - 0.05f + i % 2 * 0.12f)], t => 0.055f * Sculptor.Ends(t, 0.2f, 0.2f)); }
        Real.Turned(n, China, new(X(-0.25f), 0.01f, z0), (0.13f, 0.012f), (0.12f, 0), (0.05f, 0.004f)); Real.Turned(n, China, new(X(-0.25f), 0.015f, z0), (0.035f, 0), (0.06f, 0.05f), (0.065f, 0.09f), (0.055f, 0.088f));
    }

    void FeteTent(Node3D n, float w)
    {
        // A striped tea tent, tied open, with a lamplit bar inside
        const int stripes = 12; string red = "7e2622", cream = "b9a888"; var tent = Striped; float half = w / 2;
        Real.Sheet(n, tent, 96, 14, (u, v) => new((u - 0.5f) * (w + 0.1f), -0.006f - 0.018f * MathF.Pow(MathF.Sin(u * MathF.PI * 6), 2) * MathF.Sin(v * MathF.PI), (v - 0.5f) * 2.25f), Stripes(cream, red, stripes));
        foreach (int k in new[] { -1, 1 }) Real.Sheet(n, tent, 192, 8, (u, v) => { float sc = MathF.Abs(MathF.Sin(u * MathF.PI * stripes)); return new((u - 0.5f) * (w + 0.1f), -0.006f - v * (0.20f + 0.15f * MathF.Pow(sc, 0.6f)), k * (1.125f + 0.03f * v + 0.02f * v * MathF.Sin(u * 90))); }, Stripes(cream, red, stripes));
        var braid = Real.Make("twill", Hex("d9ae4c"), 5, 0.6f, null, 0.8f, 0.1f); foreach (int k in new[] { -1, 1 }) Sculptor.Pipe(n, braid, [new(-half - 0.05f, -0.015f, 1.14f * k), new(0, -0.015f, 1.14f * k), new(half + 0.05f, -0.015f, 1.14f * k)], _ => 0.022f);
        for (int i = 0; i < stripes; i++) { float x = -half + (i + 0.5f) * w / stripes; Ball(n, braid, x, -0.40f, 1.16f, 0.028f, 0.05f, 0.028f); }
        // Back and curtains
        Real.Sheet(n, tent, 150, 10, (u, v) => { float x = (u - 0.5f) * (w - 0.5f); return new(x, -0.05f - v * 2.8f, -1.42f + 0.07f * MathF.Sin(x * 13 + MathF.Sin(x * 3)) * (0.4f + 0.6f * v)); }, (u, v) => Hex((int)MathF.Min(stripes - 1, u * stripes) % 2 == 0 ? cream : red).Darkened(0.42f));
        foreach (int k in new[] { -1, 1 }) Real.Sheet(n, tent, 60, 26, (u, v) => { float tie = MathF.Exp(-MathF.Pow((v - 0.56f) / 0.17f, 2)), spread = Mathf.Lerp(1.18f, 0.30f, tie) * (v > 0.56f ? Mathf.Lerp(1, 0.72f, (v - 0.56f) / 0.44f) : 1), x = half - 0.28f - (1 - u) * spread; return new(k * x, -0.05f - v * 2.82f, -0.95f + 0.09f * MathF.Sin(u * 24) * (1 - 0.5f * tie)); }, (u, _) => Hex((int)(u * 4) % 2 == 0 ? red : cream));
        foreach (int k in new[] { -1, 1 }) Real.Turned(n, braid, new(k * (half - 0.43f), -1.66f, -0.95f), (0.17f, 0), (0.18f, 0.04f), (0.17f, 0.08f));
        foreach (int k in new[] { -1, 1 }) { Real.Turned(n, OldWood, new(k * (half - 0.15f), -2.86f, -0.86f), (0.085f, 0), (0.085f, 0.3f), (0.06f, 0.36f), (0.055f, 2.5f), (0.08f, 2.55f), (0.055f, 2.62f), (0.055f, 2.85f)); }
        // The bar: a counter, barrels, bottles and a lamp
        Real.Block(n, DarkWood, new(0, -1.95f, -1.28f), new(2.5f, 0.09f, 0.34f), 0.02f); Real.Block(n, DarkWood, new(0, -2.42f, -1.24f), new(2.4f, 0.9f, 0.10f), 0.02f); for (int i = 0; i < 5; i++) Real.Block(n, DarkWood, new(-0.96f + i * 0.48f, -2.42f, -1.18f), new(0.36f, 0.66f, 0.04f), 0.015f);
        for (int i = 0; i < 6; i++) Real.Turned(n, i % 3 == 1 ? Real.Make("steel", Hex("7a2a1a"), 1, 0, null, 0.3f, 0.25f) : Bottle, new(-0.95f + i * 0.21f, -1.905f, -1.3f), (0.05f, 0), (0.053f, 0.17f), (0.02f, 0.25f), (0.02f, 0.33f), (0.005f, 0.33f));
        var keg = Group(n, 0.75f, -1.66f, -1.24f); Real.Turned(keg, OldWood, V0, (0.01f, -0.24f), (0.17f, -0.24f), (0.225f, -0.08f), (0.23f, 0), (0.225f, 0.08f), (0.17f, 0.24f), (0.01f, 0.24f)).RotationDegrees = new(90, 0, 0); foreach (float q in new[] { -0.15f, 0.15f }) Real.Turned(keg, Iron, V0, (0.212f, q - 0.02f), (0.214f, q + 0.02f)).RotationDegrees = new(90, 0, 0); Ball(keg, OldWood, 0, 0, 0.222f, 0.18f, 0.18f, 0.018f); Tube(keg, Brass, 0, -0.08f, 0.28f, 0.02f, 0.12f);
        foreach (float y in new[] { -1.28f, -0.92f }) Real.Block(n, DarkWood, new(-0.35f, y, -1.30f), new(1.9f, 0.035f, 0.17f), 0.008f); string[] wares = ["31502f", "7a2a1a", "a8742c", "24402c", "5a2030"]; var glassy = wares.Select(c => Real.Make("steel", Hex(c), 1, 0, null, 0.3f, 0.3f)).ToArray(); var racks = wares.Select(_ => Group(n)).ToArray();
        for (int j = 0; j < 2; j++) for (int i = 0; i < 15; i++) { float tall = 0.75f + 0.1f * ((i * 7 + j) % 4); Real.Turned(racks[(i * 3 + j) % 5], null!, new(-1.22f + i * 0.125f, -1.26f + j * 0.36f, -1.30f), (0.036f, 0), (0.038f, 0.15f * tall), (0.014f, 0.22f * tall), (0.014f, 0.28f * tall), (0.001f, 0.285f * tall)); } for (int i = 0; i < 5; i++) Merged(racks[i], glassy[i]);
        var meat = Real.Make("bark", Hex("7d3a28"), 2, 0.6f, Hex("3a140c"), 0.9f); for (int i = 0; i < 5; i++) { float x = 0.62f + i * 0.16f; Rod(n, Iron, new(x, -0.05f, -1.1f), new(x, -0.50f, -1.1f), 0.004f, n: 4); Real.Turned(n, meat, new(x, -0.50f, -1.1f), (0.008f, 0), (0.025f, -0.03f), (0.055f - 0.014f * (i % 2), -0.14f), (0.045f - 0.010f * (i % 2), -0.27f - 0.05f * (i % 3)), (0.001f, -0.31f - 0.05f * (i % 3))); }
        var beads = new List<(Transform3D, Color)>(); for (int i = 0; i <= (int)(w / 0.2f); i++) beads.Add((Put(new(-half + i * w / (int)(w / 0.2f), -0.045f, 1.17f)), Colors.White)); Many(n, Shape(g => Real.Turned(g, null!, V0, (0.001f, 0.022f), (0.020f, 0), (0.001f, -0.026f))), Mats.Lamp("ffc070", 3), beads);
        var lamp = Group(n, -0.1f, -0.62f, -1.0f); Tube(lamp, Iron, 0, 0.28f, 0, 0.008f, 0.5f); Real.Turned(lamp, Iron, V0, (0.12f, 0.02f), (0.03f, 0.10f)); NoShadow(Ball(lamp, Mats.Lamp("ffb860", 3), 0, -0.05f, 0, 0.06f, 0.08f, 0.06f)); var glow = new OmniLight3D { LightColor = Hex("ffa04a"), LightEnergy = 0.9f, OmniRange = 2.6f, OmniAttenuation = 1.2f, Position = new(0, -0.15f, 0.25f) }; lamp.AddChild(glow); lamps.Add(glow); moving.Add((_, t) => lamp.RotationDegrees = new(0, 0, 3 * MathF.Sin(t * 1.3f)));
    }

    /// A woven basket to stand on, under a balloon that hangs well back so that nobody hides behind it.
    void FeteBalloon(Node3D n, float w)
    {
        var weave = Real.Make("canvas", Hex("9a7040"), 5, 1.3f, Hex("38220e"), 1.3f); var hide = Real.Make("leather", Hex("5e3c22"), 2, 0.6f); const float D = 1.6f, H = 0.72f; var g = Group(n);
        // Canes go over and under the uprights
        foreach (int k in Sides) { Real.Sheet(g, null!, (int)(w * 40), 14, (u, v) => { float x = (u - 0.5f) * (w - 0.1f) * (1 - 0.10f * v); return new(x, -0.05f - v * H, k * (D / 2 - 0.08f * v + 0.016f * MathF.Sin(x * 26 + (int)(v * 14) % 2 * MathF.PI))); }); Real.Sheet(g, null!, 60, 14, (u, v) => { float z = (u - 0.5f) * (D - 0.1f) * (1 - 0.10f * v); return new(k * (w / 2 - 0.02f - 0.05f * (w - 0.1f) * v + 0.016f * MathF.Sin(z * 26 + (int)(v * 14) % 2 * MathF.PI)), -0.05f - v * H, z); }); } Merged(g, weave);
        Real.Block(n, OldWood, new(0, -0.05f, 0), new(w - 0.08f, 0.07f, D - 0.06f), 0.02f); Real.Block(n, weave, new(0, -0.05f - H, 0), new(w * 0.90f, 0.06f, D * 0.90f), 0.02f); foreach (int k in Sides) { Real.Block(n, hide, new(0, -0.035f, k * (D / 2 - 0.01f)), new(w, 0.09f, 0.09f), 0.04f); Real.Block(n, hide, new(k * (w / 2 - 0.045f), -0.035f, 0), new(0.09f, 0.09f, D), 0.04f); }
        var bags = Real.Make("canvas", Hex("a08c64"), 3, 0.9f, Hex("4a3e28"), 1); for (int i = 0; i < 6; i++) { float x = -w / 2 + 0.35f + i * (w - 0.7f) / 5; Real.Turned(n, bags, new(x, -0.26f, D / 2 + 0.06f), (0.02f, 0.06f), (0.035f, 0), (0.085f, -0.09f), (0.09f, -0.24f), (0.001f, -0.29f)); Rod(n, hide, new(x, 0, D / 2 + 0.03f), new(x, -0.22f, D / 2 + 0.06f), 0.008f, n: 4); }
        // The envelope in sixteen gores, each swelling between its seams
        var silk = Real.Make("cotton", Colors.White, 0.8f, 0.5f, Hex("7a6a5a"), 0.8f, byUv: true, thin: true, through: 0.30f, grime: 0.25f); Vector3 mid = new(0, 6.3f, -4.6f); const float R1 = 2.7f;
        Vector3 Skin(float u, float v) { float a = -u * MathF.Tau, t = 1 - v, r = R1 * MathF.Pow(MathF.Sin(MathF.PI * MathF.Min(1, 0.10f + 0.90f * MathF.Pow(t, 0.80f))), 0.72f) * (1 + 0.035f * MathF.Abs(MathF.Sin(u * MathF.PI * 16))); return mid + new Vector3(MathF.Cos(a) * r, -3.1f + 6.0f * t, MathF.Sin(a) * r); }
        Real.Sheet(n, silk, 160, 36, Skin, (u, v) => { int gore = (int)(u * 16) % 2; return v is > 0.44f and < 0.56f ? Hex("b98a2c") : Hex(gore == 0 ? "9c3029" : "cfbf9c"); }, false); var lines = Group(n); for (int i = 0; i < 16; i++) { var a = Skin((i + 0.02f) / 16f, 1); float q = i * MathF.Tau / 16; Rod(lines, null!, a, new(MathF.Cos(-q) * (w / 2 - 0.1f), -0.02f, -0.45f + MathF.Min(0, MathF.Sin(-q)) * 0.3f), 0.008f, n: 3); } foreach (int k in Sides) Rod(lines, null!, new((w / 2 - 0.1f) * k, -0.2f, -0.6f), new((w / 2 + 0.9f) * k, -7.0f, -2.2f), 0.014f, n: 4); Merged(lines, hide);
    }
}
