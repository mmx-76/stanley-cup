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

    void FeteNew(StageDef s)
    {
        FeteLight();
        float w = s.Right - s.Left, cx = (s.Left + s.Right) / 2;
        FeteGreen(s, w, cx); FeteStrings(); FeteVillage(); FeteStalls(s);
        // Low sun slanting through dust
        for (int i = 0; i < 5; i++) Mats.Beam(this, "ffa650", 0.075f, new(-34 + i * 6, 22, -7 - i * 2), new(6 + i * 7, -8, -7 - i * 2), 7, 0.5f);
        for (int i = 0; i < 70; i++) { var f = Ball(this, Mats.Lamp("ffd890", 1.7f), R(-14, 14) * wide, R(-1, 8), R(-6, 2.5f), 0.013f, 0.013f, 0.013f); NoShadow(f); float ph = R(0, 6), v = R(0.1f, 0.35f); var home = f.Position; moving.Add((_, t) => f.Position = home + new Vector3(MathF.Sin(t * v + ph) * 1.4f, MathF.Sin(t * v * 1.7f + ph) * 0.8f, 0)); }
    }

    void FeteLight()
    {
        Light(new("2a3f78", "7d7fae", "ffb673", "6f6254", "ff7a2c", new(-0.50f, 0.075f, -1), 0.42f, "ffc58c", "5f5478", 0.50f), "ffcf9c", 1.55f, new(-33, -52, 0), "ff7f32", 2.9f, new(-12, 150, 0), "7f8ccf", 0.46f, 46, 240, 0.55f, 0.75f, 0.98f);
        air.TonemapMode = Godot.Environment.ToneMapper.Aces; air.TonemapWhite = 5.5f; air.AdjustmentContrast = 1.02f; air.AdjustmentSaturation = 1.06f;
        air.SsaoRadius = 0.8f; air.SsaoIntensity = 3.2f; air.SsaoPower = 1.6f; air.SsaoLightAffect = 0.15f; air.SsilEnabled = true; air.SsilIntensity = 0.9f; air.SsilRadius = 4; air.GlowHdrThreshold = 1.1f;
        studio = true; dimmed = this; RenderingServer.GlobalShaderParameterSet("painted_light", 0.66f);
    }
    bool studio; static StageView? dimmed;
    /// The menus and the other stages light the older models as before.
    public override void _ExitTree() { if (dimmed != this) return; dimmed = null; RenderingServer.GlobalShaderParameterSet("painted_light", 1f); }

    // ---------------------------------------------------------------- the green

    void FeteGreen(StageDef s, float w, float cx)
    {
        Color g0 = Hex("2c5218"), g1 = Hex("7a9c38");
        var body = Terrain.Cliff(this, s.Left, s.Right, s.Top - 0.05f, s.Top - s.Bottom + 1.6f, -3.0f, 2.05f, 0.34f, 3, (x, down, t) =>
        {
            float ragged = 0.34f + 0.42f * Terrain.Noise(x * 1.9f, 3, 4); if (down < ragged) return Hex("5d4a34").Lerp(g0, 0.35f);
            return Hex("8a6a4c").Lerp(Hex("b09a80"), Mathf.SmoothStep(0.8f, 2.6f, down)).Darkened(0.35f * t);
        }, 0.7f);
        body.MaterialOverride = Real.Make("rock", Colors.White, 0.34f, 1.1f, Hex("4a3c30"), 1.0f, inPlace: true, thin: true);
        // Roots and buried stones in the bank
        for (int i = 0; i < (int)(w * 0.9f); i++) Terrain.Lump(this, Real.Make("stone", Hex(i % 2 == 0 ? "6f6a62" : "5e564c"), 0.8f, 0.8f, null, 0.9f), new(s.Left + 1.4f + R(0, w - 2.8f), s.Top - R(0.5f, 1.0f), 1.50f), new(R(0.12f, 0.34f), R(0.1f, 0.2f), 0.2f), i, 0.4f);
        var root = Real.Make("bark", Hex("7a5b40"), 1.6f, 0.9f);
        for (int i = 0; i < (int)(w * 1.1f); i++) { float x = s.Left + 0.6f + R(0, w - 1.2f), l = R(0.5f, 1.2f), b = R(-0.4f, 0.4f); Sculptor.Pipe(this, root, [new(x, s.Top - 0.22f, 1.90f), new(x + b * 0.4f, s.Top - 0.3f - l * 0.4f, 2.02f), new(x + b, s.Top - 0.3f - l, 1.78f)], t => 0.035f * (1 - t * 0.8f), rings: 9); }
        // Trodden turf, dipping and rising a little without ever standing above the fighting line
        var turf = Real.Make("turf", Colors.White, 0.55f, 0.9f, Hex("1c2a0c"), 1.0f, inPlace: true, grime: 0.18f);
        Real.Sheet(this, turf, (int)(w * 5), 26, (u, v) => { float x = s.Left + u * w, z = -2.95f + v * 4.95f, edge = MathF.Min(1, MathF.Min(MathF.Min(u, 1 - u) * w / 0.25f, (1 - v) * 4.95f / 0.22f)); return new(x, s.Top - 0.012f - 0.05f * Terrain.Layers(x * 0.9f, z * 0.9f, 5, 3) - 0.13f * (1 - edge) * (1 - edge), z); },
            (u, v) => { float x = s.Left + u * w, z = -2.95f + v * 4.95f, worn = Mathf.SmoothStep(0.48f, 0.72f, Terrain.Layers(x * 0.45f + 3, z * 0.7f, 21, 4) + 0.10f * (1 - MathF.Abs(z))); return Hex("5f8c2e").Lerp(Hex("8c9a42"), Terrain.Noise(x * 0.8f, z * 1.1f, 9)).Lerp(Hex("8f7a48"), worn * 0.6f); });
        // Flat stepping stones, sunk in
        for (int i = 0; i < (int)(w * 0.8f); i++) Real.Block(this, Real.Make("concrete", Hex(i % 3 == 0 ? "8b8272" : "787064"), 0.7f, 0.7f, null, 0.9f, inPlace: true), new(s.Left + 0.9f + i * (w - 1.8f) / ((int)(w * 0.8f) - 1), s.Top - 0.075f, 0.2f + 0.55f * MathF.Sin(i * 2.1f)), new(R(0.55f, 0.85f), 0.12f, R(0.4f, 0.6f)), 0.05f, new(0, R(-25, 25), 0));
        void Blades(float per, float z0, float z1, float y, float low, float tall, int seed, Color a, Color b) => FineGrass((int)(w * per), q => { float x = s.Left + 0.05f + (float)q.NextDouble() * (w - 0.1f), z = z0 + (z1 - z0) * (float)q.NextDouble(), clump = Terrain.Layers(x * 1.7f, z * 2.3f, seed + 3, 3); return (new(x, y, z), (low + tall * (float)q.NextDouble()) * Mathf.Clamp(clump * 2.4f - 0.3f, 0.15f, 1.35f)); }, a, b, seed);
        Blades(620, -2.95f, -1.55f, s.Top - 0.04f, 0.16f, 0.34f, 6, g0, g1); Blades(520, -1.55f, 1.55f, s.Top - 0.03f, 0.03f, 0.085f, 7, Hex("3f6a1e"), Hex("8fae42")); Blades(360, 1.5f, 2.02f, s.Top - 0.07f, 0.07f, 0.17f, 5, g0, g1);
        // Daisies, poppies and buttercups at the back, fallen leaves on the grass
        string[] petals = ["f6f1e4", "d9402c", "f2c23a", "a883c9"];
        Real.Leaves(this, (int)(w * 26), q => { float x = s.Left + 0.2f + (float)q.NextDouble() * (w - 0.4f), z = -2.85f + 0.9f * (float)q.NextDouble(); int k = (int)(Terrain.Noise(x * 0.9f, z, 3) * 3.99f); return (new(x, s.Top + 0.12f + 0.24f * (float)q.NextDouble(), z), new(0, 0.8f, 1), 0.07f + 0.04f * (float)q.NextDouble(), Hex(petals[k])); }, 11, shadow: false);
        Real.Leaves(this, (int)(w * 7), q => (new(s.Left + 0.3f + (float)q.NextDouble() * (w - 0.6f), s.Top + 0.015f, -1.8f + 3.4f * (float)q.NextDouble()), Vector3.Up * 3, 0.06f + 0.05f * (float)q.NextDouble(), Hex(q.Next(3) switch { 0 => "a5662a", 1 => "c08a34", _ => "7c4a24" })), 12, 0.2f, false);
    }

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
        foreach (var (z, y0, sag, n) in new[] { (-2.6f, 6.9f, 1.1f, (int)(30 * wide)), (-3.8f, 8.5f, 1.5f, (int)(30 * wide)) })
        {
            float yy = y0 + (wide > 1.2f ? 1.3f : 0); Vector3 On(float t) => new(-span + 2 * span * t, yy - sag * MathF.Abs(MathF.Sin(t * MathF.PI * 3)), z); Sculptor.Pipe(this, wire, [.. Enumerable.Range(0, 61).Select(i => On(i / 60f))], _ => 0.014f, rings: 120);
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n; var at = On(t); var f = Group(this, at.X, at.Y, at.Z); float ph = i * 0.7f, tall = 0.52f + 0.05f * (i % 3);
                Real.Sheet(f, cloths[i % 5], 6, 7, (u, v) => new((u - 0.5f) * 0.46f * (1 - v * 0.98f), -v * tall, 0.045f * MathF.Sin(u * 5 + v * 3 + ph) * v)); Real.Sheet(f, hem, 4, 1, (u, v) => new((u - 0.5f) * 0.48f, 0.015f - v * 0.05f, 0.008f)); moving.Add((_, tt) => f.RotationDegrees = new(MathF.Sin(tt * 1.7f + ph) * 13 + 4, MathF.Sin(tt * 0.9f + ph) * 6, 0));
            }
            for (int i = 0; i < n / 2; i++) { var at = On((i * 2 + 1f) / n); Real.Turned(this, Iron, at + new Vector3(0, -0.10f, 0.05f), (0.001f, 0.10f), (0.03f, 0.10f), (0.035f, 0.0f), (0.028f, -0.02f)); NoShadow(Ball(this, Mats.Lamp(i % 3 == 0 ? "ffb050" : "ffc878", 5.5f), at.X, at.Y - 0.18f, at.Z + 0.05f, 0.055f, 0.075f, 0.055f)); }
            foreach (int k in new[] { -1, 1 }) { Real.Turned(this, pole, new(span * k, -4.5f, z), (0.13f, 0), (0.12f, yy), (0.10f, yy + 5), (0.16f, yy + 5.02f), (0.12f, yy + 5.2f), (0.01f, yy + 5.3f)); }
        }
        foreach (float x in new[] { -0.75f, -0.25f, 0.25f, 0.75f }) Lamp(new(x * span, 4.8f, 0.4f), "ffae58", 3.2f, 8);
    }

    // ---------------------------------------------------------------- the village

    void FeteVillage()
    {
        // Fields and lanes
        Terrain.Land(this, -150, 150, -190, -14, 150, 80, (x, z) => -10.5f + 9 * (Terrain.Layers(x * 0.022f + 9, z * 0.03f + 9, 52, 4) - 0.45f) * (0.35f + (-z) / 70f) - 0.0006f * MathF.Max(0, -z - 90) * MathF.Max(0, -z - 90), (x, z, h, n) =>
        {
            float field = Terrain.Noise(MathF.Floor(x / 17 + 0.4f * MathF.Sin(z * 0.05f)) * 3.7f, MathF.Floor(z / 14) * 5.1f, 57); return Hex("6b7c38").Lerp(Hex("b39a58"), Mathf.SmoothStep(0.3f, 0.7f, field)).Lerp(Hex("49602c"), 0.35f * Terrain.Noise(x * 0.3f, z * 0.3f, 58));
        }).MaterialOverride = Real.Make("turf", Colors.White, 0.12f, 0.8f, Hex("3a4420"), 0.9f, inPlace: true);
        string[] walls = ["d8c09a", "e6d6b8", "c9ab84", "d9b492", "cfc0a4"], roofs = ["9a5238", "84442e", "ab6442"], shutters = ["4a6f8f", "55775e", "8b5a62", "7a6a4e"];
        var glass = Real.Make("steel", Hex("4a5a66"), 0.6f, 0.05f, Hex("1c242c"), 0.6f, 0.18f, 0.3f); var lit = Mats.Lamp("ffb04a", 2.6f); var stone = Real.Make("stone", Hex("c4b294"), 0.30f, 1.0f, Hex("5e5240"), 1, inPlace: true); var trim = Real.Make("concrete", Hex("d8c8a8"), 0.5f, 0.5f, null, 0.7f, inPlace: true); var frame = Real.Make("wood", Hex("e8e0cc"), 0.8f, 0.4f, Hex("8c8470"), 0.7f, inPlace: true);
        var coats = walls.Select(c => Real.Make("plaster", Hex(c), 0.16f, 0.9f, Hex(c).Darkened(0.55f), 1.0f, inPlace: true, grime: 0.35f)).ToArray(); var tops = roofs.Select(c => Real.Make("tiles", Hex(c), 0.34f, 1.0f, Hex("3a1c12"), 1.1f, byUv: true)).ToArray(); var louvre = shutters.Select(c => Real.Make("wood", Hex(c), 1.2f, 0.7f, null, 0.9f, inPlace: true)).ToArray();
        for (int i = 0; i < 15; i++)
        {
            float x = -56 + i * 8, hh = 7 + i * 5 % 4, z = -32 - i % 2 * 3; var hs = Group(this, x, -9.6f, z); var wall = i % 4 == 1 ? stone : coats[i % 5]; const float W = 6.6f, D = 5;
            Real.Block(hs, wall, new(0, hh / 2, 0), new(W, hh, D), 0.06f); Real.Block(hs, stone, new(0, 0.5f, 0.05f), new(W + 0.12f, 1, D + 0.1f), 0.08f);
            // Gables, and a roof that has sagged with age
            foreach (int k in new[] { -1, 1 }) Real.Sheet(hs, wall, 2, 2, (u, v) => new((W / 2 - 0.02f) * k, hh + v * 1.75f, (u - 0.5f) * D * (1 - v))); float sag = 0.10f + 0.10f * (i % 3);
            foreach (int k in new[] { -1, 1 }) Real.Sheet(hs, tops[i % 3], 16, 8, (u, v) => { float px = (u - 0.5f) * (W + 0.9f), rise = 1 - v; return new(px, hh - 0.28f + rise * 2.18f - sag * MathF.Sin(MathF.PI * u) * rise - 0.05f * Terrain.Noise(px * 1.3f + i, v * 3, 8), k * (0.02f + v * 3.05f)); });
            for (int j = 0; j < 12; j++) { float u = (j + 0.5f) / 12; Real.Turned(hs, tops[i % 3], new((u - 0.5f) * (W + 0.9f), hh + 1.93f - sag * MathF.Sin(MathF.PI * u), 0), (0.15f, -0.32f), (0.17f, 0.32f)).RotationDegrees = new(0, 0, 90); }
            Real.Block(hs, trim, new(0, hh - 0.2f, D / 2 + 0.10f), new(W + 0.2f, 0.2f, 0.25f), 0.05f); Tube(hs, Iron, 0, hh - 0.36f, D / 2 + 0.55f, 0.07f, W + 0.9f, 0, 0, 90); Tube(hs, Iron, W / 2 - 0.1f, hh / 2 - 0.2f, D / 2 + 0.12f, 0.05f, hh - 0.4f);
            // Corner stones
            foreach (int k in new[] { -1, 1 }) for (int j = 0; j * 0.62f < hh - 0.8f; j++) Real.Block(hs, trim, new(k * (W / 2 - (j % 2 == 0 ? 0.20f : 0.13f)), 0.7f + j * 0.62f, D / 2 - 0.02f), new(j % 2 == 0 ? 0.5f : 0.34f, 0.56f, 0.18f), 0.05f);
            float cxh = 2.1f - i % 2 * 4.2f; Real.Block(hs, Real.Make("stone", Hex("a8745a"), 0.55f, 1, null, 1, inPlace: true), new(cxh, hh + 2.1f, -0.5f), new(0.85f, 2.4f, 0.8f), 0.05f); Real.Block(hs, trim, new(cxh, hh + 3.3f, -0.5f), new(1.05f, 0.16f, 1), 0.04f); foreach (float q in new[] { -0.2f, 0.2f }) Real.Turned(hs, tops[0], new(cxh + q, hh + 3.36f, -0.5f), (0.15f, 0), (0.11f, 0.45f), (0.14f, 0.5f), (0.02f, 0.5f));
            float fz = D / 2; int floors = hh > 8.5f ? 3 : 2;
            for (int k = -1; k <= 1; k++) for (int j = 0; j < floors; j++)
            {
                float wx = k * 2, wy = hh - 1.7f - j * 2.4f; if (j == floors - 1 && k == (i % 3) - 1)
                {
                    // The front door, with a step and a lamp
                    Real.Block(hs, trim, new(wx, wy - 0.35f, fz + 0.02f), new(1.35f, 2.5f, 0.16f), 0.05f); Real.Block(hs, louvre[i % 4], new(wx, wy - 0.42f, fz + 0.10f), new(1.0f, 2.2f, 0.10f), 0.03f); for (int q = 0; q < 2; q++) Real.Block(hs, louvre[i % 4], new(wx, wy - 0.9f + q * 0.95f, fz + 0.16f), new(0.7f, 0.7f, 0.05f), 0.02f); Ball(hs, Brass, wx + 0.36f, wy - 0.5f, fz + 0.2f, 0.05f, 0.05f, 0.05f); Real.Block(hs, trim, new(wx, wy - 1.65f, fz + 0.35f), new(1.6f, 0.2f, 0.7f), 0.05f); NoShadow(Ball(hs, Mats.Lamp("ffb860", 4), wx, wy + 1.15f, fz + 0.3f, 0.12f, 0.16f, 0.12f)); continue;
                }
                bool on = (i * 7 + k * 3 + j * 5 + 9) % 4 == 0; Real.Block(hs, trim, new(wx, wy, fz - 0.02f), new(1.12f, 1.56f, 0.14f), 0.04f); Box(hs, on ? lit : glass, wx, wy, fz + 0.055f, 0.82f, 1.26f, 0.02f);
                foreach (float q in new[] { -0.39f, 0, 0.39f }) Box(hs, frame, wx + q, wy, fz + 0.08f, 0.055f, 1.28f, 0.05f); foreach (float q in new[] { -0.62f, -0.2f, 0.22f, 0.62f }) Box(hs, frame, wx, wy + q, fz + 0.08f, 0.82f, 0.045f, 0.045f);
                Real.Block(hs, trim, new(wx, wy - 0.76f, fz + 0.14f), new(1.25f, 0.12f, 0.32f), 0.03f);
                foreach (int q in new[] { -1, 1 }) { var sh = Group(hs, wx + 0.50f * q, wy, fz + 0.07f); sh.RotationDegrees = new(0, -q * (8 + (i * 13 + k * 7 + j * 11) % 26), 0); Box(sh, louvre[i % 4], 0.24f * q, 0, 0, 0.46f, 1.34f, 0.04f); for (int e = 0; e < 9; e++) Box(sh, louvre[i % 4], 0.24f * q, -0.56f + e * 0.14f, 0.03f, 0.36f, 0.075f, 0.03f, 28); }
                if ((i + k + j) % 3 == 0)
                {
                    Real.Block(hs, DarkWood, new(wx, wy - 0.60f, fz + 0.28f), new(1.1f, 0.22f, 0.24f), 0.03f); int sd = i * 9 + k * 3 + j; string bloom = (sd % 3) switch { 0 => "d63a46", 1 => "e887a8", _ => "f0ece0" };
                    Real.Leaves(hs, 90, q => (new(wx - 0.52f + (float)q.NextDouble() * 1.04f, wy - 0.62f + (float)q.NextDouble() * 0.36f, fz + 0.28f + (float)q.NextDouble() * 0.18f), new(0, 0.5f, 1), 0.13f, q.Next(5) < 2 ? Hex(bloom) : Hex("4f7030")), sd + 40, shadow: false);
                }
            }
            // Ivy up some of the walls
            if (i % 5 == 2) Real.Leaves(hs, 1300, q => { float t = (float)q.NextDouble(), a = (float)q.NextDouble(); return (new(-W / 2 + a * a * 2.6f * (1.15f - t), 0.4f + t * (hh - 0.8f), fz + 0.06f + 0.10f * (float)q.NextDouble()), new(0, 0.3f, 1), 0.24f, Hex("3f5c26").Lerp(Hex("8a8a38"), (float)q.NextDouble())); }, i + 60, 0.3f, false);
        }
        FeteChurch(stone, trim);
        for (int i = 0; i < 11; i++) LeafTree(-46 + i * 9.4f, -9.6f, -25 - i % 2 * 2, 1.9f + 0.25f * (i % 3), i % 3 == 0 ? "a08a34" : i % 3 == 1 ? "5f7a30" : "75802f", i * 3 + 1, 1500);
        for (int i = 0; i < 22; i++) LeafTree(-90 + i * 8.6f, -9, -58 - i * 7 % 26, 2.8f, i % 4 == 0 ? "8c7c38" : "4f6a30", i, 420);
        // A low wall and hedge between the green and the houses
        for (int i = 0; i < 9; i++) { Real.Block(this, stone, new(-44 + i * 11, -8.1f, -20.5f), new(10.6f, 2.4f, 0.7f), 0.12f); Real.Block(this, trim, new(-44 + i * 11, -6.82f, -20.5f), new(10.9f, 0.22f, 0.95f), 0.06f); }
        foreach (float lx in new[] { -23.5f, -8.5f, 9.5f, 24.5f })
        {
            // Street lamps
            var l = Group(this, lx, -9.4f, -18.5f); Real.Turned(l, Iron, V0, (0.28f, 0), (0.26f, 0.5f), (0.12f, 0.7f), (0.09f, 5.2f), (0.15f, 5.3f), (0.08f, 5.5f)); foreach (int q in new[] { 0, 1 }) Box(l, Iron, 0, 6.35f - q * 0.8f, 0, 0.55f - q * 0.18f, 0.06f, 0.55f - q * 0.18f); Real.Turned(l, Iron, new(0, 6.38f, 0), (0.40f, 0), (0.08f, 0.32f), (0.02f, 0.5f)); NoShadow(Real.Turned(l, Mats.Lamp("ffbc68", 4.5f), new(0, 5.58f, 0), (0.17f, 0), (0.25f, 0.76f))); Lamp(new(lx, -3.6f, -17.5f), "ffa84a", 6, 11);
        }
    }

    void FeteChurch(ShaderMaterial stone, ShaderMaterial trim)
    {
        var c = Group(this, 13, -12, -46); var slate = Real.Make("tiles", Hex("59667c"), 0.36f, 1, Hex("1c222e"), 1.1f, 0.12f, byUv: true); var hollow = Mats.Flat(Hex("120e10")); const float W = 4.4f, top = 18;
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

    void FeteStalls(StageDef s)
    {
        foreach (int k in new[] { -1, 1 })
        {
            var st = Group(this, (s.Right + 7.2f) * k, -3.2f, -12); string col = k > 0 ? "3f7d4c" : "31588f"; Real.Block(st, OldWood, new(0, 0.62f, 0), new(4.8f, 0.10f, 1.8f), 0.03f); Real.Block(st, OldWood, new(0, 0, 0.80f), new(4.6f, 1.2f, 0.10f), 0.03f); foreach (int q in new[] { -1, 1 }) Real.Block(st, OldWood, new(2.25f * q, 0, 0), new(0.1f, 1.3f, 1.6f), 0.03f);
            Real.Sheet(st, Striped, 72, 12, (u, v) => { float x = (u - 0.5f) * 5.2f, sc = 0.10f * MathF.Abs(MathF.Sin(u * MathF.PI * 12)); return v < 0.8f ? new(x, 3.55f - v / 0.8f * 0.95f - 0.10f * MathF.Sin(v / 0.8f * MathF.PI) - 0.03f * MathF.Cos(u * MathF.Tau * 12), -0.9f + v / 0.8f * 2.6f) : new(x, 2.60f - (v - 0.8f) / 0.2f * (0.24f + sc), 1.72f + 0.02f * MathF.Sin(u * 60)); }, Stripes("efe6d2", col, 12));
            foreach (int q in new[] { -1, 1 }) { Real.Turned(st, OldWood, new(2.35f * q, -0.6f, 1.5f), (0.065f, 0), (0.06f, 3.3f)); Real.Turned(st, OldWood, new(2.35f * q, -0.6f, -0.8f), (0.065f, 0), (0.06f, 4.15f)); }
            // Crates of fruit
            string[] fruit = ["b92f24", "d98324", "86a03a", "e0b13a", "7c2f4a"]; for (int c = 0; c < 4; c++)
            {
                float cx = -1.75f + c * 1.17f; foreach (int e in new[] { -1, 1 }) { Real.Block(st, OldWood, new(cx, 0.80f, 0.15f + 0.46f * e), new(1.0f, 0.24f, 0.05f), 0.015f); Real.Block(st, OldWood, new(cx + 0.5f * e, 0.80f, 0.15f), new(0.05f, 0.24f, 0.95f), 0.015f); }
                var peel = Real.Make("skin", Hex(fruit[(c + (k > 0 ? 0 : 2)) % 5]), 2, 0.25f, null, 0.8f, 0.22f); for (int i = 0; i < 20; i++) { float r = 0.125f + 0.02f * (i % 3); Ball(st, peel, cx - 0.36f + i % 4 * 0.24f + R(-0.03f, 0.03f), 0.86f + 0.03f * (i % 5) + (i > 14 ? 0.12f : 0), -0.2f + i / 4 * 0.19f, r, r * 0.92f, r, 0, i * 40); }
            }
            Real.Turned(st, Iron, new(0, 2.3f, 0.5f), (0.02f, 0.5f), (0.02f, 0.2f), (0.26f, 0.02f), (0.27f, 0)); NoShadow(Ball(st, Mats.Lamp("ffbc68", 6), 0, 2.26f, 0.5f, 0.10f, 0.12f, 0.10f)); Lamp(new((s.Right + 7.2f) * k, -1.2f, -10.8f), "ffa850", 6, 7); for (int i = 0; i < 4; i++) Real.Block(st, OldWood, new(-1.8f + i * 1.2f, -3.6f, 0), new(0.22f, 6, 0.22f), 0.03f);
        }
    }

    void FeteTable(Node3D n, float w, int index)
    {
        // A trestle table under a checked cloth that hangs in folds
        string check = index == 0 ? "3f6da6" : "b34450"; var cloth = Real.Make("cotton", Hex("f4ecdd"), 2.2f, 0.5f, Hex("b3a591"), 0.8f, byUv: true, thin: true, through: 0.25f, grime: 0.10f).Check(check, 5.5f, 0.75f); const float D = 1.9f;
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
        var lamp = Group(n, -0.1f, -0.62f, -1.0f); Tube(lamp, Iron, 0, 0.28f, 0, 0.008f, 0.5f); Real.Turned(lamp, Iron, V0, (0.12f, 0.02f), (0.03f, 0.10f)); NoShadow(Ball(lamp, Mats.Lamp("ffb860", 3), 0, -0.05f, 0, 0.06f, 0.08f, 0.06f)); var glow = new OmniLight3D { LightColor = Hex("ffa04a"), LightEnergy = 0.9f, OmniRange = 2.6f, OmniAttenuation = 1.2f, Position = new(0, -0.15f, 0.25f) }; lamp.AddChild(glow); lamps.Add(glow); moving.Add((_, t) => lamp.RotationDegrees = new(0, 0, 3 * MathF.Sin(t * 1.3f)));
    }
}
