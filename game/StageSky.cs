using Godot;
using StanleyCup.Core;
using static StanleyCup.Rig;

namespace StanleyCup;

/// Sky Ruins: the last terrace of an old sun temple, floating high over the sea. Everything here is our own design.
public sealed partial class StageView
{
    static readonly string[] Chalky = ["b9a88a", "a5967c", "c4b595", "9a8c76", "b09c7c", "ab9f8b"];
    ShaderMaterial? gilt, temple, skyRock, nearRock, aqua, rose;
    ShaderMaterial Gilt => gilt ??= Real.Make("steel", Hex("b98a3c"), 1.6f, 0.5f, Hex("4e3a1c"), 1, 0.02f, 0.85f, inPlace: false, grime: 0.35f);
    ShaderMaterial Temple => temple ??= Real.Make("concrete", Hex("c4b596"), 0.7f, 1.1f, Hex("6a5d46"), 1.1f, grime: 0.42f);
    ShaderMaterial SkyRock => skyRock ??= Real.Make("rock", Colors.White, 0.35f, 1.3f, Hex("4a443c"), 1.1f, grime: 0.3f);
    /// The rock under what people stand on: always in shade, so it gets some light of its own.
    ShaderMaterial NearRock => nearRock ??= Real.Make("rock", Hex("ffffff"), 0.35f, 1.1f, Hex("8a7c6c"), 0.8f, thin: true, grime: 0.2f).With("glow", 0.17f);
    ShaderMaterial Aqua => aqua ??= Gem("58c4c0", "0e5568"); ShaderMaterial Rose => rose ??= Gem("e08a7a", "7a2c4e");
    static ShaderMaterial Gem(string c, string deep) => Real.Make("rock", Hex(c), 0.5f, 0.25f, Hex(deep), 1.5f, 0.55f, 0.1f).With("glow", 0.16f).With("rim", 0.9f).With("spark", 0.9f);

    void SkyRuins(StageDef s)
    {
        SkyLight(); Done("light"); float w = s.Right - s.Left, cx = (s.Left + s.Right) / 2;
        SkyFloor(s, w); Done("floor"); SkyUnder(s, w, cx); Done("island");
        int near = GetChildCount(); SkyTemple(s); Done("temple"); foreach (var n in GetChildren().Skip(near)) NoShadow(n);
        int far = GetChildCount(); SkySea(); Done("sea"); SkyIsles(); Done("isles"); foreach (var n in GetChildren().Skip(far)) { NoShadow(n); Behind(n); }
        // Petals on the wind
        var petal = Real.Make("cotton", Colors.White, 2, 0.1f, null, 0.3f, thin: true, through: 0.5f); var one = Shape(g => Real.Sheet(g, null!, 3, 3, (u, v) => new((u - 0.5f) * 0.055f * MathF.Sin(MathF.PI * (0.15f + 0.8f * v)), 0.02f * MathF.Sin(u * 3.1f), (v - 0.5f) * 0.075f), (_, v) => Hex("e9a9b4").Lerp(Hex("f3dfe2"), v)));
        for (int i = 0; i < 34; i++) { var f = new MeshInstance3D { Mesh = one, MaterialOverride = petal, Scale = Vector3.One * R(0.7f, 1.3f) }; AddChild(f); NoShadow(f); float x0 = R(0, 34), y0 = R(-2, 9), z0 = R(-5, 1.8f), v = R(0.5f, 1.1f), ph = R(0, 6); moving.Add((_, t) => { f.Position = new((x0 + t * v) % 34 * wide - 17 * wide, y0 + 0.6f * MathF.Sin(t * 0.7f + ph), z0); f.RotationDegrees = new(t * 70 + ph * 50, t * 40, ph * 60); }); }
    }

    void SkyLight()
    {
        Light(new("1f5fb4", "5ba4e0", "bfe0ee", "8fb9cc", "fff0cc", new(-0.62f, 0.55f, -1), 0.30f, "ffffff", "a9c8e2", 0.36f), "ffeccb", 1.75f, new(-44, -46, 0), "a8dcff", 1.5f, new(-18, 150, 0), "93aace", 0.55f, 70, 520, 0.50f, 0.45f, 0.92f);
        air.TonemapMode = Godot.Environment.ToneMapper.Aces; air.TonemapWhite = 6; air.AdjustmentContrast = 1.06f; air.AdjustmentSaturation = 1.16f;
        air.SsaoRadius = 0.8f; air.SsaoIntensity = 3.0f; air.SsaoPower = 1.6f; air.SsaoLightAffect = 0.15f; air.SsilEnabled = true; air.SsilIntensity = 0.8f; air.SsilRadius = 4; air.GlowHdrThreshold = 1.3f;
        var suns = GetChildren().OfType<DirectionalLight3D>().ToArray(); foreach (var l in suns) l.LightCullMask = 0xFFFFD;
        AddChild(new DirectionalLight3D { RotationDegrees = new(-38, -52, 0), LightColor = new("fff0d8"), LightEnergy = 1.5f, LightSpecular = 0.2f, LightCullMask = 2 });
        AddChild(new DirectionalLight3D { RotationDegrees = new(62, 24, 0), LightColor = new("bcd8e6"), LightEnergy = 0.62f, LightSpecular = 0, LightCullMask = 0xFFFFD });
        studio = true; dimmed = this; RenderingServer.GlobalShaderParameterSet("painted_light", 0.72f);
    }

    // ---------------------------------------------------------------- the terrace

    /// Worn slabs laid in rings round a mosaic of the sun, with gilded bands between them.
    void SkyFloor(StageDef s, float w)
    {
        const float back = -2.95f, front = 1.46f, mid = -0.75f; float right = s.Right - 0.06f; float cx = (s.Left + s.Right) / 2;
        var bed = Real.Make("soil", Hex("6f624c"), 0.8f, 0.8f, Hex("3a3022"), 1, inPlace: true); Real.Sheet(this, bed, (int)(w * 2), 8, (u, v) => new(s.Left + 0.03f + u * (w - 0.06f), s.Top - 0.045f, back + v * (front - back + 0.2f)), shadow: false);
        bool In(float x, float z) => z > back + 0.02f && z < front && MathF.Abs(x - cx) < right - cx;
        // Small square tiles: a sun with twelve rays, alternately long and short
        var tile = Cobble(0.082f, 0.082f, 0.018f); var tiles = new List<(Transform3D, Color)>();
        for (float x = -2.15f; x < 2.15f; x += 0.088f) for (float z = -2.15f; z < 2.2f; z += 0.088f)
        {
            float r = MathF.Sqrt(x * x + z * z), a = MathF.Atan2(z, x); if (r > 2.10f || !In(cx + x, mid + z)) continue; if (rng.NextDouble() < 0.035f + 0.10f * Mathf.SmoothStep(0.55f, 0.75f, Q(x * 1.3f + 4, z * 1.3f))) continue;
            float q = MathF.Abs(MathF.IEEERemainder(a * 12 / MathF.Tau, 1)) * 2; bool tall = (int)MathF.Round(a * 12 / MathF.Tau) % 2 == 0; float ray = (tall ? 1.72f : 1.28f) - 0.62f; bool lit = r < 0.50f || r > 0.60f && r < 0.60f + ray * (1 - q);
            string c = r < 0.50f ? "d3a23c" : lit ? tall ? "b4552f" : "cf9440" : r > 1.96f ? "3a5c6c" : "4e8a8c"; tiles.Add((new(Basis.FromEuler(new(R(-0.04f, 0.04f), R(-0.07f, 0.07f), R(-0.04f, 0.04f))), new(cx + x, s.Top - 0.004f - R(0, 0.006f), mid + z)), Hex(c).Darkened(0.16f + R(0, 0.20f))));
        }
        Many(this, tile, Real.Make("concrete", Colors.White, 1.8f, 0.4f, Hex("6a6258"), 0.7f, 0.18f, inPlace: true, grime: 0.25f), tiles);
        // Slabs in rings. Each is cut from one shape and turned to face the middle
        var mesh = new Mesh[3]; var laid = new List<(Transform3D, Color)>[3]; for (int i = 0; i < 3; i++) { float len = 0.52f + 0.17f * i; mesh[i] = Shape(g => Real.Sheet(g, null!, 12, 10, (u, v) => { float x = MathF.Sin(MathF.PI / 2 * MathF.Sin(MathF.PI / 2 * (u * 2 - 1))), z = MathF.Sin(MathF.PI / 2 * MathF.Sin(MathF.PI / 2 * (v * 2 - 1))), e = MathF.Max(MathF.Abs(x) - 1 + 0.06f / len, 0) * len / 0.06f, f = MathF.Max(MathF.Abs(z) - 0.87f, 0) / 0.13f, r = MathF.Min(1, MathF.Sqrt(e * e + f * f)); return new(x * len / 2, -0.045f * r * r, z * 0.238f); })); laid[i] = []; }
        var bands = new List<float>(); float ring = 2.30f; int row = 0;
        while (ring < w / 2 + 1)
        {
            if (row % 5 == 0) { bands.Add(ring); ring += 0.16f; } float r0 = ring + 0.24f, a = R(0, 0.3f);
            while (a < MathF.Tau)
            {
                int k = rng.Next(3); float len = 0.52f + 0.17f * k, step = len / r0, at = a + step / 2; a += step + 0.014f / r0; float x = cx + MathF.Cos(at) * r0, z = mid + MathF.Sin(at) * r0; if (!In(x, z + 0.0f) || MathF.Abs(x - cx) > right - cx - 0.12f) continue;
                float moss = Mathf.SmoothStep(0.52f, 0.72f, Terrain.Layers(x * 0.5f + 7, z * 0.8f, 91, 3) + 0.12f * Mathf.SmoothStep(-1.6f, -2.8f, z));
                laid[k].Add((new(Basis.FromEuler(new(R(-0.014f, 0.014f), -at + MathF.PI / 2, R(-0.014f, 0.014f))), new(x, s.Top - 0.006f - R(0, 0.012f), z)), Hex(Chalky[rng.Next(6)]).Darkened(0.14f + R(0, 0.15f)).Lerp(Hex("5f6a3a"), 0.34f * moss)));
            }
            ring += 0.485f; row++;
        }
        var slab = Real.Make("concrete", Colors.White, 1.1f, 0.8f, Hex("5d5342"), 1, 0.0f, inPlace: true, grime: 0.32f).With("spark", 0.10f); for (int i = 0; i < 3; i++) Many(this, mesh[i], slab, laid[i]);
        foreach (float b in bands) { int n = (int)(b * 40); var g = Group(this); for (int i = 0; i < n; i++) { float a0 = i * MathF.Tau / n, x = cx + MathF.Cos(a0) * (b + 0.07f), z = mid + MathF.Sin(a0) * (b + 0.07f); if (!In(x, z) || Q(x * 0.8f, z + b * 3) > 0.74f) continue; float a1 = a0 + MathF.Tau / n; Real.Sheet(g, null!, 1, 2, (u, v) => { float q = a0 + (a1 - a0) * u, r = b + 0.13f - 0.12f * v; return new(cx + MathF.Cos(q) * r, s.Top - 0.008f + 0.010f * MathF.Sin(v * 3.14f), mid + MathF.Sin(q) * r); }, shadow: false); } if (g.GetChildCount() > 0) NoShadow(Merged(g, Real.Make("steel", Hex("d9a640"), 1.2f, 0.4f, Hex("7a5a26"), 0.8f, 0.1f, 0.35f, inPlace: true))); }
        // The front edge, chipped here and there, and grass in the joints
        float X = s.Left - 0.02f; var h = new Heap(this); while (X < s.Right - 0.1f) { float len = MathF.Min(R(0.8f, 1.5f), s.Right + 0.02f - X); if (s.Right - X - len < 0.45f) len = s.Right + 0.02f - X; Real.Block(h.On(Temple), null!, new(X + len / 2, s.Top - 0.125f - R(0, 0.005f), 1.78f), new(len - 0.014f, 0.24f, 0.64f), 0.05f, new(0, R(-0.4f, 0.4f), 0)); Real.Block(h.On(Gilt), null!, new(X + len / 2, s.Top - 0.31f, 2.02f), new(len - 0.02f, 0.07f, 0.10f), 0.02f); X += len; } h.Done(true);
        float Moss(float x, float z) => Mathf.SmoothStep(0.50f, 0.70f, Terrain.Layers(x * 0.5f + 7, z * 0.8f, 91, 3) + 0.14f * Mathf.SmoothStep(-1.4f, -2.8f, z));
        void Blades(float per, float z0, float z1, float low, float tall, int seed) => FineGrass((int)(w * per), q => { float x = s.Left + 0.08f + (float)q.NextDouble() * (w - 0.16f), z = z0 + (z1 - z0) * (float)q.NextDouble(); return (new(x, s.Top - 0.03f, z), (low + tall * (float)q.NextDouble()) * Mathf.Clamp(Moss(x, z) * 1.5f - 0.15f, 0.02f, 1.2f)); }, Hex("3f6a26"), Hex("92ab4c"), seed);
        Blades(200, -2.95f, -2.2f, 0.10f, 0.24f, 6); Blades(110, -2.2f, 1.4f, 0.02f, 0.05f, 7);
    }

    /// Two courses of carved blocks, then the torn rock the temple was lifted up with, roots, and crystals growing under it.
    void SkyUnder(StageDef s, float w, float cx)
    {
        var h = new Heap(this); for (int c = 0; c < 3; c++) { float X = s.Left + 0.04f - R(0, 0.4f), y = s.Top - 0.52f - c * 0.36f; while (X < s.Right) { float len = R(0.55f, 1.15f), a = MathF.Max(X, s.Left + 0.04f), b = MathF.Min(X + len, s.Right - 0.04f); X += len; if (b - a < 0.12f || c == 2 && rng.NextDouble() < 0.35) continue; Real.Block(h.On(Temple), null!, new((a + b) / 2, y, -0.55f + R(-0.03f, 0.02f)), new(b - a - 0.02f, 0.345f, 4.66f), 0.045f); } }
        h.Done(true); float top = s.Top - 0.75f, deep = 6.5f * MathF.Min(1.25f, wide);
        // A rounded box at the top, narrowing in crags to a few points
        Real.Sheet(this, NearRock, 200, 34, (u, v) =>
        {
            float a = u * MathF.Tau, ca = MathF.Cos(a), sa = MathF.Sin(a), bx = MathF.Sign(ca) * MathF.Pow(MathF.Abs(ca), 0.30f), bz = MathF.Sign(sa) * MathF.Pow(MathF.Abs(sa), 0.30f), along = bx * w / 2; float crag = Terrain.Crests(along * 0.35f + 40, v * 2.2f + bz * 3, 23, 4), chip = Terrain.Layers(along * 1.6f + 9, v * 7 + bz * 5, 29, 3) - 0.45f;
            float shrink = 1 - 0.92f * MathF.Pow(v, 1.7f), ledge = 0.5f * MathF.Abs(MathF.IEEERemainder(v * 7 + 1.6f * crag + along * 0.13f, 1)) * 2, give = MathF.Min(1, v * 7) * (1 - 0.6f * v * v), hang = (0.35f + 0.95f * Terrain.Crests(along * 0.16f + 21, 3, 31, 3) + 0.25f) * (1 - 0.35f * bx * bx);
            return new(cx + along * shrink - bx * give * (crag * 1.5f + ledge * 0.5f - chip * 0.6f), top - deep * hang * v - 0.3f * chip * give, -0.6f + bz * 2.25f * (1 - 0.85f * MathF.Pow(v, 1.5f)) - bz * give * (crag * 1.7f + ledge * 0.7f - chip * 0.7f));
        }, (u, v) => Hex("b7a488").Lerp(Hex("8d7f70"), v).Darkened(0.42f * Terrain.Crests((MathF.Cos(u * MathF.Tau) * w / 2) * 0.35f + 40, v * 2.2f + 3, 23, 4) + 0.12f * Q(u * 90, v * 9)));
        var gems = new Heap(this); for (int i = 0; i < 9; i++) { float x = cx + (i - 4) * w / 11 + R(-0.4f, 0.4f), y = top - R(1.2f, 2.6f); Cluster(gems, i % 3 == 1 ? Rose : Aqua, new(x, y, 1.15f + R(-0.3f, 0.2f)), R(0.45f, 0.85f), 7, true, i); } gems.Done(false);
        var root = Real.Make("bark", Hex("7a6248"), 1.5f, 0.8f); for (int i = 0; i < 14; i++) { float x = s.Left + 0.6f + R(0, w - 1.2f), l = R(0.6f, 1.9f), b = R(-0.3f, 0.3f); Sculptor.Pipe(this, root, [new(x, top + 0.05f, 1.72f), new(x + b, top - l * 0.4f, 1.86f), new(x + b * 0.3f, top - l * 0.75f, 1.80f), new(x + b * 1.5f, top - l, 1.84f)], t => 0.035f * (1 - t) + 0.004f); }
        var ivy = new List<Vector3>(); for (int i = 0; i < 9 * wide; i++) { float x = s.Left + 0.5f + R(0, w - 1), l = R(0.5f, 1.6f); for (float y = 0; y < l; y += 0.045f) ivy.Add(new(x + 0.12f * MathF.Sin(y * 4 + i) + R(-0.13f, 0.13f) * (1 - 0.5f * y / l), s.Top - 0.06f - y, 2.13f + R(-0.03f, 0.05f))); }
        int at = 0; Real.Leaves(this, ivy.Count, q => (ivy[at++], new(0, 0.3f, 1), 0.08f + 0.06f * (float)q.NextDouble(), Hex(q.Next(3) switch { 0 => "4f7a34", 1 => "6b923c", _ => "3d6630" })), 15, 0.4f);
    }

    /// Crystals growing out of one spot: six-sided, each with a slanted point.
    void Cluster(Heap h, Material m, Vector3 at, float size, int count, bool down, int seed)
    {
        var r = new Random(seed * 77 + 5); float F(float a, float b) => a + (b - a) * (float)r.NextDouble();
        for (int i = 0; i < count; i++)
        {
            float tall = size * (i == 0 ? 2.1f : F(0.7f, 1.6f)), wd = tall * F(0.13f, 0.19f), lean = i == 0 ? F(-12, 12) : (down ? F(8, 28) : F(18, 52)), turn = i * 360f / MathF.Max(1, count - 1) + F(-20, 20); var g = h.On(m, at + new Vector3(F(-0.2f, 0.2f), 0, F(-0.15f, 0.15f)) * size); g.Basis = Basis.FromEuler(new(0, Mathf.DegToRad(turn), 0)) * Basis.FromEuler(new(0, 0, Mathf.DegToRad(down ? 180 - lean : lean))); float cut = F(0.05f, 0.25f);
            for (int k = 0; k < 6; k++)
            {
                // Every face is its own flat piece, so the edges stay sharp
                float a0 = k * MathF.Tau / 6, a1 = a0 + MathF.Tau / 6; Vector3 P(float a, float y, float rr) => new(MathF.Cos(a) * rr, y, MathF.Sin(a) * rr); float S(float a) => tall * (0.74f + 0.10f * MathF.Cos(a + seed)); var shade = (seed + k + i) % 3 == 0 ? Colors.White : new Color(0.72f, 0.78f, 0.86f); if (k % 2 == 0) shade = shade.Darkened(0.12f);
                Real.Sheet(g, null!, 1, 1, (u, v) => { float a = Mathf.Lerp(a1, a0, u); return P(a, v * S(a), wd * (0.75f + 0.25f * v)); }, (_, v) => shade.Darkened(0.35f * (1 - v))); var tip = new Vector3(wd * cut * 2, tall, 0); Real.Sheet(g, null!, 1, 1, (u, v) => { float a = Mathf.Lerp(a1, a0, u); return P(a, S(a), wd).Lerp(tip, v * 0.98f); }, (_, _) => shade.Lightened(0.15f));
            }
        }
    }

    // ---------------------------------------------------------------- the temple

    /// A fluted column. Broken ones end in a ragged slope.
    void Column(Heap h, Vector3 at, float r, float tall, bool broken, int seed)
    {
        var st = h.On(Temple, at); Real.Block(st, null!, new(0, 0.14f, 0), new(r * 3.0f, 0.28f, r * 3.0f), 0.05f); Real.Turned(st, null!, new(0, 0.28f, 0), (r * 1.38f, 0), (r * 1.42f, 0.09f), (r * 1.30f, 0.18f), (r * 1.12f, 0.24f), (r * 1.18f, 0.32f), (r, 0.38f));
        float Top(float a) => tall * (broken ? 0.90f + 0.10f * MathF.Cos(a + seed) + 0.05f * Terrain.Noise(a * 2.1f + seed, 1, 5) : 1);
        Real.Sheet(st, null!, 96, 22, (u, v) => { float a = -u * MathF.Tau, y = 0.6f + v * (Top(a) - 0.6f), joint = MathF.Abs(MathF.IEEERemainder(y, 1.15f)) < 0.03f ? 0.03f : 0, rr = r * (1 - 0.12f * y / 8) * (1 - 0.055f * MathF.Pow(MathF.Abs(MathF.Sin(a * 8)), 0.6f)) - joint - 0.07f * MathF.Max(0, Terrain.Noise(a * 1.4f + seed, y * 0.7f, 9) - 0.66f) * 3; return new(MathF.Cos(a) * rr, y, MathF.Sin(a) * rr); });
        Real.Sheet(st, null!, 24, 3, (u, v) => { float a = -u * MathF.Tau, rr = r * 0.9f * (1 - v); return new(MathF.Cos(a) * rr, Top(a) - 0.05f * MathF.Sin(v * 3) + 0.07f * Terrain.Noise(a * 3 + v * 4, seed, 6) * (1 - v) * v * 4, MathF.Sin(a) * rr); });
        if (broken) return; Real.Turned(h.On(Gilt, at), null!, new(0, tall - 0.02f, 0), (r * 0.95f, 0), (r * 1.06f, 0.04f), (r * 1.06f, 0.10f), (r * 0.95f, 0.14f)); Real.Turned(st, null!, new(0, tall + 0.12f, 0), (r * 0.95f, 0), (r * 1.15f, 0.16f), (r * 1.45f, 0.32f)); Real.Block(st, null!, new(0, tall + 0.53f, 0), new(r * 3.1f, 0.20f, r * 3.1f), 0.04f);
    }

    void SkyTemple(StageDef s)
    {
        float L = s.Left, W = s.Right, half = (W - L) / 2; var h = new Heap(this);
        // The garden behind the terrace: earth and grass that fall away at the back
        float High(float x, float z) => -0.10f + 0.35f * (Terrain.Layers(x * 0.25f, z * 0.3f, 44, 3) - 0.4f) - 5 * MathF.Pow(Mathf.SmoothStep(-9.5f, -14, z + 1.5f * Terrain.Noise(x * 0.4f, 2, 8)), 2) - 5 * Mathf.SmoothStep(half - 0.6f, half + 1.4f, MathF.Abs(x) + 0.9f * Terrain.Noise(z * 0.6f, 3, 12));
        Real.Sheet(this, Real.Make("turf", Colors.White, 0.7f, 0.9f, Hex("4a5426"), 1, inPlace: true), 110, 44, (u, v) => { float x = -half - 1.5f + u * (2 * half + 3), z = -14 + v * 11.1f, y = High(x, z), under = Mathf.SmoothStep(-0.8f, -4.5f, y); return new(x * (1 - 0.45f * under), MathF.Max(y, -3.2f), Mathf.Lerp(z, -5.5f, 0.75f * under)); }, (u, v) => Hex("7c9440").Lerp(Hex("a89468"), Mathf.SmoothStep(0.45f, 0.65f, Terrain.Layers(u * 9 * wide, v * 5, 46, 3))), shadow: false);
        FineGrass((int)(2600 * wide), q => { float x = -half + (float)q.NextDouble() * 2 * half, z = -3.1f - 6 * (float)q.NextDouble(); return (new(x, High(x, z) - 0.02f, z), 0.10f + 0.24f * (float)q.NextDouble()); }, Hex("3f6a26"), Hex("9cb450"), 16);
        // The great sun ring, broken on one side, standing behind the middle
        const float RR = 3.5f; var c0 = new Vector3(0, 2.75f, -8.6f); const float gapA = 0.35f, gapB = 1.25f;
        for (int i = 0; i < 42; i++)
        {
            float a = (i + 0.5f) * MathF.Tau / 42; if (a > gapA && a < gapB) continue; float off = a is > 0.1f and < 1.5f ? R(0.02f, 0.14f) : 0; var at = c0 + new Vector3(MathF.Cos(a) * (RR + off), MathF.Sin(a) * (RR + off), 0);
            var g = h.On(Temple, at); g.RotationDegrees = new(0, 0, Mathf.RadToDeg(a)); Real.Block(g, null!, Vector3.Zero, new(0.95f, RR * MathF.Tau / 42 - 0.02f, 0.9f), 0.06f); var q = h.On(Gilt, at); q.RotationDegrees = g.RotationDegrees; Real.Block(q, null!, new(-0.26f, 0, 0.45f), new(0.10f, RR * MathF.Tau / 42 - 0.03f, 0.06f), 0.02f); Real.Block(q, null!, new(0.28f, 0, 0.45f), new(0.06f, RR * MathF.Tau / 42 - 0.03f, 0.05f), 0.02f); if (i % 3 == 0) Real.Turned(h.On(i % 2 == 0 ? Aqua : Rose, at + new Vector3(MathF.Cos(a), MathF.Sin(a), 0) * 0.01f), null!, new(0, 0, 0.42f), (0.001f, 0.12f), (0.10f, 0.05f), (0.12f, 0)).RotationDegrees = new(90, 0, 0);
        }
        // Three stones of it still hang where they broke off
        foreach (var (a, off, turn) in new[] { (0.52f, 0.5f, 18f), (0.80f, 0.95f, -22f), (1.08f, 0.55f, 12f) }) { var g = Group(this, c0.X + MathF.Cos(a) * (RR + off), c0.Y + MathF.Sin(a) * (RR + off), c0.Z); Real.Block(g, Temple, Vector3.Zero, new(0.9f, 0.50f, 0.85f), 0.08f); Real.Block(g, Gilt, new(-0.25f, 0, 0.43f), new(0.10f, 0.48f, 0.06f), 0.02f); float ph = a * 9; var home = g.Position; float deg = Mathf.RadToDeg(a) + turn; moving.Add((_, t) => { g.Position = home + new Vector3(0, 0.12f * MathF.Sin(t * 0.6f + ph), 0); g.RotationDegrees = new(4 * MathF.Sin(t * 0.3f + ph), 0, deg + 3 * MathF.Sin(t * 0.4f + ph)); }); }
        foreach (float y in new[] { -0.05f, 0.25f }) Real.Block(h.On(Temple), null!, new(0, y, -8.6f), new(6.4f - y * 5, 0.32f, 2.6f - y * 2), 0.06f);
        // Columns on both sides, whole and broken, with a length of beam still up on the left
        float[] px = [-0.93f, -0.70f, -0.49f, 0.50f, 0.72f, 0.94f]; float[] tall = [6.2f, 6.2f, 3.1f, 4.3f, 2.2f, 5.4f]; for (int i = 0; i < 6; i++) { float x = px[i] * half, z = -7.0f - 0.5f * (i % 2); if (i < 2) z = -7.2f; Column(h, new(x, High(x, z) - 0.05f, z), 0.42f, tall[i], i is not (0 or 1), i * 5 + 2); }
        { float x0 = px[0] * half - 0.9f, x1 = px[1] * half + 1.3f, y = High(px[0] * half, -7.2f) + 6.95f; for (int i = 0; i < 4; i++) { float a = Mathf.Lerp(x0, x1, i / 4f), b = Mathf.Lerp(x0, x1, (i + 1) / 4f); Real.Block(h.On(Temple), null!, new((a + b) / 2, y + 0.22f, -7.2f), new(b - a - 0.02f, 0.62f, 1.15f), 0.06f, new(0, 0, i == 3 ? -3 : 0)); Real.Block(h.On(Gilt), null!, new((a + b) / 2, y + 0.30f, -6.62f), new(b - a - 0.05f, 0.12f, 0.05f), 0.02f); if (i < 3) Real.Block(h.On(Temple), null!, new((a + b) / 2, y + 0.64f, -7.2f), new(b - a - 0.02f, 0.22f, 1.5f), 0.05f); } }
        // Fallen drums and rubble
        foreach (var (fx, z, turn) in new[] { (-0.30f, -5.3f, 24f), (0.33f, -5.6f, -38f), (0.84f, -5.2f, 70f) }) { float x = fx * half; var g = h.On(Temple, new(x, High(x, z) + 0.36f, z), turn); Real.Sheet(g, null!, 64, 3, (u, v) => { float a = u * MathF.Tau, r = 0.40f * (1 - 0.06f * MathF.Pow(MathF.Abs(MathF.Sin(a * 8)), 0.6f)); return new((v - 0.5f) * 1.3f, MathF.Cos(a) * r, MathF.Sin(a) * r); }); foreach (int k in Sides) Real.Sheet(g, null!, 24, 2, (u, v) => { float a = u * MathF.Tau * k, r = 0.40f * v; return new(0.65f * k, MathF.Cos(a) * r, MathF.Sin(a) * r); }); }
        var stones = new List<(Transform3D, Color)>(); for (int i = 0; i < (int)(150 * wide); i++) { float x = R(-half, half), z = -3.3f - 5.4f * R(0, 1), q = MathF.Pow(R(0, 1), 3); stones.Add((new(Basis.FromEuler(new(R(0, 6), R(0, 6), R(0, 6))) * Basis.FromScale(new Vector3(R(0.7f, 1.3f), R(0.5f, 1), R(0.7f, 1.2f)) * (0.10f + 0.42f * q)), new(x, High(x, z) + 0.03f + 0.08f * q, z)), Hex(Chalky[rng.Next(6)]).Darkened(R(0.05f, 0.25f)))); }
        Many(this, Shape(g => Real.Block(g, null!, Vector3.Zero, Vector3.One, 0.16f)), Real.Make("concrete", Colors.White, 0.8f, 1, Hex("62563f"), 1), stones);
        // Crystals have grown through the ruin
        int n0 = 0; foreach (var (fx, z, size, pink) in new[] { (-0.42f, -5.0f, 0.55f, false), (-0.58f, -6.0f, 1.25f, false), (0.62f, -5.9f, 1.55f, false), (0.44f, -4.9f, 0.60f, true), (0.80f, -6.6f, 0.9f, true), (-0.84f, -5.2f, 0.60f, true), (0.20f, -6.6f, 0.45f, false), (-0.20f, -6.9f, 0.55f, true) }) { float x = fx * half; Cluster(h, pink ? Rose : Aqua, new(x, High(x, z) - 0.12f, z), size, 9, false, n0++); }
        h.Done(false);
        // Wild flowers and creepers
        string[] petals = ["e8d6e6", "d98a9c", "f0d070", "b9a4dc"]; Real.Leaves(this, (int)(700 * wide), q => { float x = -half + (float)q.NextDouble() * 2 * half, z = -3.1f - 4.8f * (float)q.NextDouble(); return (new(x, High(x, z) + 0.12f + 0.12f * (float)q.NextDouble(), z), new(0, 1, 0.6f), 0.055f + 0.04f * (float)q.NextDouble(), Hex(petals[(int)(Terrain.Noise(x * 0.8f, z * 0.8f, 5) * 3.99f)])); }, 17, 0.5f, false);
        foreach (int i in new[] { 0, 2, 3, 5 }) { float x = px[i] * half, z = i < 2 ? -7.2f : -7.0f - 0.5f * (i % 2), up = tall[i] * 0.85f, foot = High(x, z); Real.Leaves(this, 420, q => { float y = MathF.Pow((float)q.NextDouble(), 1.4f) * up, a = 1.2f + 0.9f * MathF.Sin(y * 1.3f + i) + 0.9f * ((float)q.NextDouble() - 0.5f) * (1.3f - y / up); var o = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); return (new Vector3(x, foot + 0.3f + y, z) + o * 0.47f, o + Vector3.Up * 0.3f, 0.11f + 0.07f * (float)q.NextDouble(), Hex(q.Next(3) switch { 0 => "4f7a34", 1 => "6b923c", _ => "3d6630" })); }, 20 + i, 0.4f, false); }
        // Torn banners with a cup on them
        foreach (var (x, y, z, wd, ht, c, ph) in new[] { (px[1] * half - 1.15f, 6.75f, -6.5f, 1.25f, 3.9f, "9c2f34", 0f), (px[5] * half - 0.2f, 5.0f, -6.6f, 1.15f, 3.1f, "2f5f86", 2f) })
        {
            var cloth = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/banner.gdshader") }; cloth.SetShaderParameter("colour", Hex(c)); cloth.SetShaderParameter("phase", ph); Rod(this, Gilt, new(x - wd / 2 - 0.15f, y + 0.03f, z), new(x + wd / 2 + 0.15f, y + 0.03f, z), 0.04f);
            AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(wd, ht), SubdivideWidth = 10, SubdivideDepth = 30, Orientation = PlaneMesh.OrientationEnum.Z }, Position = new(x, y - ht / 2, z), MaterialOverride = cloth, ExtraCullMargin = 2 });
        }
    }

    // ---------------------------------------------------------------- far below and far away

    void SkySea()
    {
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(1600, 900) }, Position = new(0, -46, -430), MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/skysea.gdshader") } });
        // Headlands and hills, each ridge paler than the one before
        var green = Real.Make("turf", Colors.White, 0.05f, 0.9f, Hex("5a6a48"), 0.8f, inPlace: true); foreach (var (z0, deep, tall, seed, c, cliff) in new[] { (-330f, 90f, 34f, 3, "8fa98c", "b5ab98"), (-210f, 60f, 26f, 8, "7f9a62", "a8987c") })
            Real.Sheet(this, green, 150, 26, (u, v) => { float x = (u - 0.5f) * 560, z = z0 + v * deep, open = Mathf.SmoothStep(0.34f, 0.52f, Terrain.Layers(x * 0.008f + seed, seed, seed, 3)), edge = Mathf.SmoothStep(1, 0.72f, v + 0.14f * Terrain.Noise(x * 0.05f, seed, 4)); return new(x, -50 + open * edge * (16 + tall * Terrain.Layers(x * 0.02f, z * 0.02f, seed + 1, 4)), z); }, (u, v) => Hex(c).Lerp(Hex(cliff), Mathf.SmoothStep(0.70f, 0.84f, v)).Lerp(Hex("dfe6dc"), 0.15f * Q(u * 60, v * 9)), shadow: false);
        var h = new Heap(this); var pale = Real.Make("plaster", Hex("cfc6b4"), 0.1f, 0.5f, Hex("8d8676"), 0.9f); var slate = Real.Make("tiles", Hex("6d7f94"), 0.2f, 0.7f, Hex("3c4754"), 1); foreach (var (x, y, z, k) in new[] { (-62f, -32f, -158f, 1.0f), (78f, -31f, -160f, 1.25f) }) { Real.Sheet(this, SkyRock, 40, 10, (u, v) => { float a = -u * MathF.Tau, r = (1 - v) * 20 * k + 15 * k * (0.8f + 0.4f * Terrain.Noise(MathF.Cos(a) * 2 + x, MathF.Sin(a) * 2, 6)); return new(x + MathF.Cos(a) * r * 1.3f, y - 16 + v * 16, z + MathF.Sin(a) * r * 0.7f); }, (_, v) => Hex("93866f").Lerp(Hex("8aa05c"), v)); Real.Sheet(this, green, 30, 4, (u, v) => { float a = u * MathF.Tau, r = v * 15 * k * (0.8f + 0.4f * Terrain.Noise(MathF.Cos(a) * 2 + x, MathF.Sin(a) * 2, 6)); return new(x + MathF.Cos(a) * r * 1.3f, y + 1.5f * (1 - v), z + MathF.Sin(a) * r * 0.7f); }, (_, _) => Hex("89a258"), shadow: false); Keep(h, pale, slate, new(x, y, z), k * 1.25f, (int)x); } h.Done(false);
    }

    /// A small ruined stronghold, seen from a long way off.
    static void Keep(Heap h, Material pale, Material slate, Vector3 at, float k, int seed)
    {
        var r = new Random(seed * 13 + 99); var g = h.On(pale, at); var roof = h.On(slate, at); g.Scale = roof.Scale = Vector3.One * k; Slab(g, new(0, 2.0f, 0), new(11, 4, 5)); for (int i = 0; i < 12; i++) Slab(g, new(-5.3f + i * 0.96f, 4.3f, 2.3f), new(0.5f, 0.7f, 0.4f));
        foreach (var (x, z, tall, rad, top) in new[] { (-5.5f, 2.4f, 7.5f, 1.15f, true), (5.5f, 2.4f, 6.2f, 1.15f, false), (-2.2f, -0.6f, 10.5f, 1.35f, true), (2.0f, -1.2f, 13.5f, 1.05f, true), (4.0f, 0, 8.5f, 0.8f, true) })
        {
            float high = tall * (0.9f + 0.2f * (float)r.NextDouble()); Real.Turned(g, null!, new(x, 0, z), (rad * 1.1f, 0), (rad, high * 0.8f), (rad * 1.25f, high * 0.86f), (rad * 1.25f, high), (rad * 0.9f, high)); if (top) Real.Turned(roof, null!, new(x, high - 0.05f, z), (rad * 1.35f, 0), (rad * 0.7f, rad * 1.6f), (0.02f, rad * 3.4f)); else for (int i = 0; i < 7; i++) Slab(g, new(x + MathF.Cos(i * 0.9f) * rad * 1.1f, high + 0.25f, z + MathF.Sin(i * 0.9f) * rad * 1.1f), new(0.45f, 0.6f, 0.45f));
        }
    }

    /// Islands hanging in the sky, each with something old on top. They drift, slowly enough that nobody has to look.
    void SkyIsles()
    {
        var turf = Real.Make("turf", Colors.White, 0.25f, 0.9f, Hex("52602c"), 1); var pale = Real.Make("plaster", Hex("d4cab6"), 0.1f, 0.5f, Hex("8d8676"), 0.9f); var slate = Real.Make("tiles", Hex("7488a0"), 0.2f, 0.7f, Hex("3c4754"), 1); var fall = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fall.gdshader") }; int no = 0;
        foreach (var (x, y, z, size, castle) in new[] { (-37f, 12f, -98f, 10f, 2), (40f, 14f, -118f, 12f, 1), (9f, 25f, -185f, 12f, 2), (-96f, 24f, -210f, 13f, 0), (88f, 2f, -190f, 9f, 0) })
        {
            var isle = Group(this, x, y, z); int seed = 11 + 7 * no; float Rim(float a) => size * (0.78f + 0.40f * Terrain.Noise(MathF.Cos(a) * 1.7f + 5, MathF.Sin(a) * 1.7f + 5, seed));
            Real.Sheet(isle, SkyRock, 90, 22, (u, v) => { float a = -u * MathF.Tau, q = 1 - v, ca = MathF.Cos(a), sa = MathF.Sin(a), crag = Terrain.Crests(ca * 2 + 9, sa * 2 + v * 2.4f, seed + 1, 4), r = Rim(a) * (MathF.Pow(1 - q, 0.55f) * (1 - 0.62f * crag * MathF.Min(1, q * 5)) * (1 + 0.10f * MathF.Sin(q * 26 + 3 * crag))); return new(ca * r, -size * 1.05f * MathF.Pow(q, 1.1f) * (0.55f + 0.9f * crag) , sa * r * 0.75f); }, (_, v) => Hex("7d7166").Lerp(Hex("b09c80"), v));
            Real.Sheet(isle, turf, 60, 8, (u, v) => { float a = u * MathF.Tau, r = Rim(a) * v * 1.01f; return new(MathF.Cos(a) * r, size * 0.10f * (1 - v * v) * (0.6f + Terrain.Noise(MathF.Cos(a) * r * 0.3f, MathF.Sin(a) * r * 0.3f, seed)), MathF.Sin(a) * r * 0.75f); }, (u, v) => Hex("8aa548").Lerp(Hex("a89a70"), 0.5f * Terrain.Noise(u * 20, v * 6, 3)));
            var h = new Heap(isle); if (castle > 0) Keep(h, pale, slate, new(0, size * 0.05f, 0), size * 0.085f, seed); else for (int i = 0; i < 5; i++) Real.Turned(h.On(pale, new((i - 2) * size * 0.24f, size * 0.05f, 0)), null!, Vector3.Zero, (0.45f, 0), (0.40f, 2.2f + i * 7 % 4)); Cluster(h, Aqua, new(size * 0.15f, -size * 0.55f, size * 0.35f), size * 0.13f, 6, true, seed); h.Done(false);
            for (int i = 0; i < 9; i++) { float a = i * 0.7f + no, r = Rim(a) * 0.72f; var b = Ball(isle, turf, MathF.Cos(a) * r, size * 0.10f, MathF.Sin(a) * r * 0.75f, size * 0.07f, size * 0.085f, size * 0.07f); }
            if (castle == 2) isle.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(size * 0.16f, size * 2.6f), Orientation = PlaneMesh.OrientationEnum.Z }, Position = new(-size * 0.42f, -size * 1.28f, size * 0.60f), MaterialOverride = fall });
            float ph = no * 1.7f, far = 2.5f + no % 3; var home = isle.Position; moving.Add((_, t) => isle.Position = home + new Vector3(far * MathF.Sin(t * 0.045f + ph), 0.9f * MathF.Sin(t * 0.11f + ph), 0)); no++;
        }
        // Two flocks of birds
        var wing = Shape(g => Real.Sheet(g, null!, 4, 1, (u, v) => { float q = MathF.Abs(u - 0.5f) * 2; return new((u - 0.5f) * 1.5f, 0.28f * MathF.Sin(q * 2.2f), (v - 0.5f) * 0.34f * (1 - 0.75f * q)); })); var dark = Real.Make("skin", Hex("55606e"), 1, 0, null, 0.2f, thin: true);
        for (int f = 0; f < 2; f++) for (int i = 0; i < 7; i++) { var b = new MeshInstance3D { Mesh = wing, MaterialOverride = dark, Scale = Vector3.One * (f == 0 ? 0.9f : 1.2f) }; AddChild(b); int row = (i + 1) / 2 * (i % 2 == 0 ? 1 : -1); float x0 = f * 75 - MathF.Abs(row) * 1.8f, y0 = 15 + f * 8 + row * 0.5f, z0 = -62 - f * 30 - row * 1.7f, v = f == 0 ? 2.3f : -1.9f, ph = i * 0.9f; moving.Add((_, t) => { b.Position = new((x0 + t * v + 1000) % 150 - 75, y0 + MathF.Sin(t * 0.3f + f) * 1.5f, z0); b.Scale = new Vector3(1, 1 + 1.6f * MathF.Sin(t * 7 + ph), 1) * (f == 0 ? 0.9f : 1.2f); }); }
    }

    /// What people stand on between the ruins: a slab of the temple floor, held up by the crystals under it.
    void SkySlab(Node3D n, float w, int index)
    {
        var h = new Heap(n); const float D = 1.7f; int k = (int)MathF.Round(w / 0.62f); for (int i = 0; i < k; i++) foreach (int r in Sides) Real.Block(h.On(Temple), null!, new(-w / 2 + (i + 0.5f) * w / k, -0.075f - R(0, 0.005f), r * D / 4), new(w / k - 0.014f, 0.15f, D / 2 - 0.014f), 0.035f);
        Real.Block(h.On(Gilt), null!, new(0, -0.19f, 0), new(w - 0.03f, 0.09f, D - 0.03f), 0.02f); for (int i = 0; i < k * 2; i++) Real.Block(h.On(Gilt), null!, new(-w / 2 + (i + 0.5f) * w / k / 2, -0.19f, D / 2), new(0.10f, 0.10f, 0.05f), 0.02f, new(0, 0, 45)); Real.Block(h.On(Temple), null!, new(0, -0.33f, 0), new(w - 0.35f, 0.20f, D - 0.3f), 0.05f);
        for (int i = 0; i < (w > 3 ? 4 : 2); i++) Cluster(h, index % 2 == 0 ? Aqua : Rose, new((i + 0.5f) / (w > 3 ? 4 : 2) * (w - 0.9f) - (w - 0.9f) / 2, -0.34f, 0), 0.34f, 6, true, i + index * 5); h.Done(true);
        Real.Sheet(n, NearRock, 60, 10, (u, v) => { float a = -u * MathF.Tau, q = 1 - v, ca = MathF.Cos(a), sa = MathF.Sin(a), crag = Terrain.Crests(ca * 1.6f + index * 3, sa * 1.6f + q * 2, 51, 3), r = MathF.Pow(v, 0.55f) * (1 - 0.52f * crag * MathF.Min(1, q * 4)) * (1 + 0.09f * MathF.Sin(q * 19 + crag * 5)); return new(ca * r * (w / 2 - 0.28f), -0.42f - 0.95f * q * (0.72f + 0.45f * crag * v), sa * r * (D / 2 - 0.15f)); }, (u, v) => Hex("6e6257").Lerp(Hex("b8a588"), v).Darkened(0.25f * Q(u * 30, v * 8)));
    }

    /// The hazard: a drum off one of the great columns, rolling the length of the terrace.
    public static void RollingDrum(Node3D to, float r)
    {
        var g = Group(to); g.Name = "wheel"; const float half = 1.25f; var stone = Real.Make("concrete", Hex("c4b596"), 0.7f, 1.1f, Hex("6a5d46"), 1.1f, grime: 0.42f);
        Real.Sheet(g, stone, 96, 6, (u, v) => { float a = -u * MathF.Tau, q = r * (1 - 0.07f * MathF.Pow(MathF.Abs(MathF.Sin(a * 8)), 0.6f)) - 0.05f * MathF.Pow(MathF.Abs(v * 2 - 1), 8); return new(MathF.Cos(a) * q, MathF.Sin(a) * q, half - v * half * 2); });
        foreach (int k in Sides) { Real.Sheet(g, stone, 40, 3, (u, v) => { float a = u * MathF.Tau * k, q = (r - 0.05f) * v; return new(MathF.Cos(a) * q, MathF.Sin(a) * q, half * k); }); var ring = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = r * 0.52f, OuterRadius = r * 0.62f }, MaterialOverride = Real.Make("steel", Hex("b98a3c"), 1.6f, 0.5f, Hex("4e3a1c"), 1, 0.02f, 0.85f), Position = new(0, 0, half * k), RotationDegrees = new(90, 0, 0) }; g.AddChild(ring); }
    }
}
