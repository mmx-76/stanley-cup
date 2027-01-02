using Godot;
using StanleyCup.Core;
using static StanleyCup.Rig;

namespace StanleyCup;

/// The Snowy Mountain in the rebuilt look: the timber sun terrace of a mountain hut, as the last light leaves the peaks.
public sealed partial class StageView
{
    ShaderMaterial? snowFall, logs, boards, timber, stones, ice, crag;
    public static ShaderMaterial Snow(float size = 0.5f) => Real.Make("plaster", Colors.White, size, 0.5f, Hex("a9b6d4"), 0.30f, -0.05f, inPlace: true).With("spark", 0.30f);
    ShaderMaterial Drift => snowFall ??= Snow();
    ShaderMaterial Logs => logs ??= Real.Make("wood", Hex("76594a"), 0.9f, 0.9f, Hex("2b1e18"), 1.1f, byUv: true);
    ShaderMaterial Boards => boards ??= Real.Make("wood", Colors.White, 0.9f, 0.8f, Hex("2a1c14"), 1, inPlace: true, grime: 0.35f);
    ShaderMaterial Timber => timber ??= Real.Make("wood", Hex("6f5340"), 0.9f, 0.8f, Hex("2a1c14"), 1, grime: 0.35f);
    ShaderMaterial Stone => stones ??= Real.Make("concrete", Hex("85838c"), 0.9f, 1.1f, Hex("43444f"), 1.1f, grime: 0.4f);
    ShaderMaterial Ice => ice ??= Real.Make("concrete", Hex("bfe2f4"), 0.8f, 0.3f, Hex("6fa6cc"), 0.7f, 0.5f).With("glow", 0.10f).With("spark", 0.9f);
    ShaderMaterial Crag => crag ??= Real.Make("concrete", Colors.White, 0.45f, 1.4f, Hex("54586a"), 1.2f, inPlace: true, grime: 0.3f);

    void SnowNew(StageDef s)
    {
        SnowLight(); Done("light"); float w = s.Right - s.Left, cx = (s.Left + s.Right) / 2;
        SnowTerrace(s, w); Done("terrace"); SnowCrag(s, w, cx); Done("crag");
        int near = GetChildCount(); SnowHut(s); Done("hut"); foreach (var n in GetChildren().Skip(near)) NoShadow(n);
        int far = GetChildCount(); SnowPeaks(); Done("peaks"); SnowValley(); Done("valley"); SnowLift(s); Done("lift"); foreach (var n in GetChildren().Skip(far)) { NoShadow(n); if (n.Name != "cable") Behind(n); }
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new QuadMesh { Size = new(2, 2) }, InstanceCount = (int)(620 * wide) }; for (int i = 0; i < mm.InstanceCount; i++) mm.SetInstanceTransform(i, Put(new(R(0, 48 * wide), R(0, 24), i % 9 == 0 ? R(1.5f, 4) : R(-14, 1.5f)), 0, R(0.012f, 0.030f)));
        var fall = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/snowfall.gdshader") }; fall.SetShaderParameter("area", new Vector2(48 * wide, 24)); AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = fall, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(new(-60, -30, -30), new(120, 60, 60)) });
    }

    void SnowLight()
    {
        Light(new("1d2c62", "6873b4", "f7ab8c", "59618c", "ff8456", new(0.55f, 0.10f, -1), 0.44f, "ffb49a", "59619a", 0.46f), "ffd2b4", 1.35f, new(-34, -48, 0), "ff9a78", 1.7f, new(-14, 205, 0), "7d8fd6", 0.50f, 70, 420, 0.48f, 0.70f, 0.96f);
        air.TonemapMode = Godot.Environment.ToneMapper.Aces; air.TonemapWhite = 5.5f; air.AdjustmentContrast = 1.05f; air.AdjustmentSaturation = 1.10f;
        air.SsaoRadius = 0.8f; air.SsaoIntensity = 3.0f; air.SsaoPower = 1.6f; air.SsaoLightAffect = 0.15f; air.SsilEnabled = true; air.SsilIntensity = 0.8f; air.SsilRadius = 4; air.GlowHdrThreshold = 1.15f;
        AddChild(new DirectionalLight3D { RotationDegrees = new(58, 20, 0), LightColor = new("9fb0e0"), LightEnergy = 0.40f, LightSpecular = 0 });
        foreach (var l in GetChildren().OfType<DirectionalLight3D>()) l.LightCullMask = 0xFFFFD;
        AddChild(new DirectionalLight3D { RotationDegrees = new(-16, -66, 0), LightColor = new("ffa98a"), LightEnergy = 1.5f, LightSpecular = 0.1f, LightCullMask = 2 });
        studio = true; dimmed = this; RenderingServer.GlobalShaderParameterSet("painted_light", 0.66f);
    }

    /// Colours a surface by how flat it is: snow lies where it can, and the stone shows where it can't.
    static Func<float, float, Color> Lying(Func<float, float, Vector3> at, Func<Vector3, Color> stone, Func<Vector3, Color> snow, float from, float to, int seed)
    {
        const float e = 0.006f; return (u, v) => { var p = at(u, v); var n = (at(MathF.Min(1, u + e), v) - at(MathF.Max(0, u - e), v)).Cross(at(u, MathF.Min(1, v + e)) - at(u, MathF.Max(0, v - e))); float up = n.LengthSquared() > 1e-12f ? MathF.Abs(n.Normalized().Y) : 1; return stone(p).Lerp(snow(p), Mathf.SmoothStep(from, to, up + 0.22f * (Terrain.Layers(p.X * 0.9f + p.Y, p.Z * 0.9f + p.Y * 0.7f, seed, 3) - 0.45f))); };
    }

    // ---------------------------------------------------------------- the terrace

    /// Loose snow over boards. Where it is thin the boards come through; where people have been it is trodden and grey.
    void SnowOver(Node3D to, float x0, float x1, float z0, float z1, int nx, int nz, Func<float, float, float> cover, Func<float, float, float> bank, Func<float, float, float> trodden)
    {
        Real.Sheet(to, Drift, nx, nz, (u, v) => { float x = Mathf.Lerp(x0, x1, u), z = Mathf.Lerp(z0, z1, v), c = cover(x, z); return new(x, Mathf.Lerp(-0.055f, -0.001f - 0.010f * Terrain.Noise(x * 3, z * 3, 7), c) + bank(x, z) - 0.016f * trodden(x, z) * c, z); },
            (u, v) => { float x = Mathf.Lerp(x0, x1, u), z = Mathf.Lerp(z0, z1, v), c = cover(x, z); return Hex("8f99b4").Lerp(Hex("c9d2e6"), c).Lerp(Hex("dfe4f0"), 0.5f * Terrain.Noise(x * 0.6f, z * 0.8f, 5)).Lerp(Hex("8490b2"), 0.55f * trodden(x, z)); });
    }

    void SnowTerrace(StageDef s, float w)
    {
        const float back = -2.95f, front = 1.95f; float L = s.Left, W = s.Right; string[] tones = ["8c7460", "7d6857", "978069", "716053", "86705c", "7c6c60"];
        // Boards from back to front, in three lengths with the joints staggered
        var mesh = Shape(g => Real.Block(g, null!, Vector3.Zero, new(0.205f, 0.07f, 1.62f), 0.018f)); var laid = new List<(Transform3D, Color)>(); int n = (int)(w / 0.214f); float pitch = (w - 0.04f) / n;
        for (int i = 0; i < n; i++) for (int k = -1; k < 4; k++) { float z0 = back + k * 1.63f + (i % 3) * 0.54f, a = MathF.Max(z0, back), b = MathF.Min(z0 + 1.62f, front); if (b - a < 0.1f) continue; laid.Add((new(Basis.FromEuler(new(0, 0, R(-0.02f, 0.02f))) * Basis.FromScale(new(pitch / 0.214f, 1, (b - a) / 1.62f)), new(L + 0.02f + (i + 0.5f) * pitch, s.Top - 0.046f - R(0, 0.008f), (a + b) / 2)), Hex(tones[rng.Next(6)]).Darkened(0.06f + R(0, 0.20f)))); }
        Many(this, mesh, Boards, laid);
        float Cover(float x, float z) => Mathf.SmoothStep(0.40f, 0.53f, Terrain.Layers(x * 0.42f + 3, z * 0.75f + 8, 31, 4) + 0.32f * Mathf.SmoothStep(-1.0f, -2.5f, z) + 0.12f * Mathf.SmoothStep(1.2f, 1.8f, z));
        float Track(float x, float z) { float t = 0; foreach (float o in new[] { -0.07f, 0.07f }) { t = MathF.Max(t, 1 - MathF.Abs(z + 1.35f - 0.35f * MathF.Sin(x * 0.33f) - o) / 0.035f); t = MathF.Max(t, 1 - MathF.Abs(z - 0.25f - 0.16f * x + 0.02f * x * x - o) / 0.035f); } float step = MathF.Round(x / 0.36f), dx = x - step * 0.36f, dz = z - 0.95f - 0.25f * MathF.Sin(x * 0.7f) - (step % 2 == 0 ? 0.10f : -0.10f); return MathF.Max(t, MathF.Min(1, 1.6f - MathF.Sqrt(dx * dx / 0.0100f + dz * dz / 0.0028f))); }
        SnowOver(Group(this, 0, s.Top, 0), L + 0.02f, W - 0.02f, back, front - 0.02f, (int)(w * 20), 88, Cover, (x, z) => 0.42f * MathF.Pow(Mathf.SmoothStep(-2.0f, -3.1f, z), 1.5f) * (0.5f + Terrain.Noise(x * 0.8f, 1, 12)), (x, z) => MathF.Max(0, Track(x, z)));
        // A great log along the front, a second under it, and the ends of the joists between
        var h = new Heap(this); float X = L; while (X < W - 0.1f) { float len = MathF.Min(R(2.6f, 3.8f), W - X); if (W - X - len < 1) len = W - X; Rod(h.On(Logs), null!, new(X + 0.01f, s.Top - 0.20f, 1.90f), new(X + len - 0.01f, s.Top - 0.20f, 1.90f), 0.155f, 0.148f, 14); Rod(h.On(Logs), null!, new(X + 0.01f, s.Top - 0.66f, 1.74f), new(X + len - 0.01f, s.Top - 0.66f, 1.74f), 0.150f, 0.158f, 14); X += len; }
        int ends = (int)(w / 0.72f); for (int i = 0; i < ends; i++) { float x = L + (i + 0.5f) * w / ends; Rod(h.On(Logs), null!, new(x, s.Top - 0.43f, -2.7f), new(x, s.Top - 0.43f, 2.02f), 0.095f, 0.095f, 10); Real.Turned(h.On(Timber), null!, new(x, s.Top - 0.43f, 2.02f), (0.001f, 0.008f), (0.07f, 0.006f), (0.095f, 0)).RotationDegrees = new(90, 0, 0); }
        foreach (int k in Sides) foreach (float y in new[] { -0.20f, -0.66f }) Rod(h.On(Logs), null!, new((k < 0 ? L : W) - 0.14f * k, s.Top + y, -2.9f), new((k < 0 ? L : W) - 0.14f * k, s.Top + y, 2.08f), 0.15f, 0.15f, 12);
        // Struts down to the rock
        for (int i = 0; i < (int)(w / 2.6f); i++) { float x = L + 1.1f + i * (w - 2.2f) / ((int)(w / 2.6f) - 1); float into = x < 0 ? 0.55f : -0.55f; Rod(h.On(Logs), null!, new(x, s.Top - 0.72f, 1.62f), new(x + into, s.Top - 2.5f, 0.75f), 0.12f, 0.12f, 10); }
        h.Done(true);
        // Snow lying along the log in soft rolls, and icicles under it
        SnowRoll(this, L, W, s.Top - 0.20f, 1.90f, 0.155f, s.Top - 0.004f, 20);
        var ic = new Heap(this); for (int i = 0; i < (int)(w * 5.5f); i++) { float x = L + R(0.05f, w - 0.05f), t = MathF.Pow(Terrain.Noise(x * 1.1f, 4, 43), 1.5f), len = (0.07f + 0.50f * t) * R(0.4f, 1); Rod(ic.On(Ice), null!, new(x, s.Top - 0.32f, 1.93f + R(-0.03f, 0.05f)), new(x + R(-0.01f, 0.01f), s.Top - 0.33f - len, 1.94f), 0.012f + 0.030f * len, 0.001f, 6); } ic.Done(false);
    }

    /// Snow lying along a log: deep in places, thin in others, hanging over the front.
    void SnowRoll(Node3D to, float x0, float x1, float y, float z, float r, float cap, int seed)
    {
        float Deep(float x) => Mathf.SmoothStep(0.34f, 0.58f, Terrain.Layers(x * 0.8f + seed, 2, 41, 3)) * Mathf.SmoothStep(0, 0.10f, MathF.Min(x - x0, x1 - x) + 0.01f);
        Real.Sheet(to, Drift, (int)((x1 - x0) * 16), 10, (u, v) => { float x = Mathf.Lerp(x0, x1, u), t = Deep(x), a = Mathf.DegToRad(Mathf.Lerp(125, 62 - 72 * t, v)), q = r * (0.97f + 0.42f * t * MathF.Sin(MathF.PI * MathF.Min(1, 0.12f + v * 0.9f))); return new(x, y + MathF.Min(MathF.Sin(a) * q, cap - y), z + MathF.Cos(a) * q); }, (u, v) => Hex("bcc7e0").Lerp(Hex("dfe5f1"), Terrain.Noise(u * 60, v * 3, 42)));
    }

    /// The crag the terrace is built on. It runs down into the valley, with snow on every ledge.
    void SnowCrag(StageDef s, float w, float cx)
    {
        float top = s.Top - 0.72f; const float deep = 15;
        Vector3 At(float u, float v)
        {
            float a = u * MathF.Tau, ca = MathF.Cos(a), sa = MathF.Sin(a), bx = MathF.Sign(ca) * MathF.Pow(MathF.Abs(ca), 0.34f), bz = MathF.Sign(sa) * MathF.Pow(MathF.Abs(sa), 0.34f), y = MathF.Pow(v, 1.25f) * deep, along = bx * w / 2;
            float c = Terrain.Crests(along * 0.30f + 11, y * 0.22f + bz * 2, 61, 4), chip = Terrain.Layers(along * 1.3f + 5, y * 1.5f + bz * 4, 67, 3) - 0.45f, step = MathF.Abs(MathF.IEEERemainder(y * 0.55f + 1.3f * c, 1)), give = MathF.Min(1, y * 0.9f);
            float shrink = 1 - 0.40f * Mathf.SmoothStep(0, 5, y) + 0.22f * Mathf.SmoothStep(6, 15, y); return new(cx + along * shrink - bx * give * (c * 1.1f + step * 0.7f - chip * 0.5f), top - y - 0.25f * chip * give, -0.75f + bz * 2.3f * (1 - 0.30f * Mathf.SmoothStep(0, 4, y) + 0.5f * Mathf.SmoothStep(6, 15, y)) - bz * give * (c * 1.2f + step * 0.9f - chip * 0.5f));
        }
        Real.Sheet(this, Crag, 240, 64, At, Lying(At, p => Hex("7c7a88").Lerp(Hex("9a8f8c"), Terrain.Layers(p.X * 0.4f, p.Y * 0.8f, 71, 3)).Darkened(0.20f * Mathf.SmoothStep(-1, -9, p.Y)), _ => Hex("dbe3f2"), 0.42f, 0.66f, 73));
    }

    // ---------------------------------------------------------------- close behind

    float snowHalf; float Shelf(float x, float z) => -0.02f + 0.38f * (Terrain.Layers(x * 0.22f, z * 0.28f, 84, 3) - 0.3f) + 0.25f * Mathf.SmoothStep(-4, -7, z) - 6 * MathF.Pow(Mathf.SmoothStep(-10.5f, -16, z + 1.6f * Terrain.Noise(x * 0.35f, 2, 8)), 2) - 6 * Mathf.SmoothStep(snowHalf - 0.8f, snowHalf + 1.6f, MathF.Abs(x) + 0.9f * Terrain.Noise(z * 0.6f, 3, 12));

    void SnowHut(StageDef s)
    {
        float half = snowHalf = (s.Right - s.Left) / 2; var h = new Heap(this);
        Vector3 Ground(float u, float v) { float x = -half - 1.5f + u * (2 * half + 3), z = -15 + v * 12.1f, y = Shelf(x, z), under = Mathf.SmoothStep(-0.8f, -4.5f, y); return new(x * (1 - 0.45f * under), MathF.Max(y, -4), Mathf.Lerp(z, -5.5f, 0.7f * under)); }
        Real.Sheet(this, Drift, 150, 60, Ground, (u, v) => Hex("aab6d2").Lerp(Hex("d3dbea"), Terrain.Layers(u * 14 * wide, v * 8, 86, 3) * 1.3f));
        // The hut: logs on a stone foot, with a deep roof of snow and the lamps on inside
        float hx = -0.52f * half, hz = -8.4f, hy = Shelf(hx, hz) - 0.1f; const float HW = 5.4f, HD = 3.6f, HH = 2.35f, r = 0.145f; var at = new Vector3(hx, hy, hz); float front = HD / 2; var wood = h.On(Logs, at); var stone = h.On(Stone, at); var plank = h.On(Timber, at); var snow = h.On(Drift, at); var icy = h.On(Ice, at); var glow = Mats.Lamp("ffa548", 1.5f); var lit = h.On(glow, at);
        for (int y = 0; y < 2; y++) { float q = -HW / 2 - 0.1f; while (q < HW / 2) { float len = MathF.Min(R(0.4f, 0.8f), HW / 2 + 0.1f - q); Real.Block(stone, null!, new(q + len / 2, 0.17f + y * 0.33f, front + 0.03f + R(-0.03f, 0.03f)), new(len - 0.02f, 0.32f, 0.3f), 0.06f); q += len; } }
        float peak = HW / 2 * 0.72f; int rows = (int)((HH + peak) / (r * 1.86f));
        for (int i = 0; i < rows; i++)
        {
            float y = 0.68f + i * r * 1.86f, up = y - 0.68f - HH, hw = up < 0 ? HW / 2 + 0.22f : (HW / 2) * (1 - up / peak); if (hw < 0.3f) continue; void Log(float a, float b) { if (b - a > 0.15f) Rod(wood, null!, new(a, y, front), new(b, y, front), r, r, 12); }
            // Openings for two windows and the door
            var holes = new List<(float, float)>(); if (y is > 1.12f and < 2.32f) { holes.Add((-2.05f, -0.95f)); holes.Add((0.95f + 0.35f, 2.05f + 0.1f)); } if (y < 2.55f) holes.Add((-0.35f, 0.75f)); if (y is > 3.35f and < 4.05f) holes.Add((-0.40f, 0.40f)); float from = -hw; foreach (var (a, b) in holes.OrderBy(q => q.Item1)) { Log(from, a); from = b; } Log(from, hw);
            if (up < 0) { Rod(wood, null!, new(HW / 2, y + r * 0.93f, -front), new(HW / 2, y + r * 0.93f, front + 0.24f), r, r, 10); Rod(wood, null!, new(-HW / 2, y + r * 0.93f, -front), new(-HW / 2, y + r * 0.93f, front + 0.24f), r, r, 10); }
        }
        foreach (var (a, b, c, d) in new[] { (-2.05f, -0.95f, 1.12f, 2.36f), (1.30f, 2.15f, 1.12f, 2.36f), (-0.40f, 0.40f, 3.35f, 4.05f) })
        {
            float mx = (a + b) / 2, my = (c + d) / 2, ww = b - a, wh = d - c; Slab(lit, new(mx, my, front - 0.10f), new(ww, wh, 0.02f)); foreach (int k in Sides) { Real.Block(plank, null!, new(mx + k * (ww / 2), my, front + 0.06f), new(0.10f, wh + 0.14f, 0.16f), 0.02f); if (wh > 1) Real.Block(plank, null!, new(mx + k * (ww / 2 + 0.28f), my, front + 0.17f), new(0.40f, wh, 0.05f), 0.015f); }
            foreach (float q in new[] { c - 0.03f, d + 0.03f }) Real.Block(plank, null!, new(mx, q, front + 0.07f), new(ww + 0.14f, 0.10f, 0.18f), 0.02f); Slab(plank, new(mx, my, front - 0.04f), new(0.05f, wh, 0.04f)); Slab(plank, new(mx, my + 0.12f, front - 0.04f), new(ww, 0.05f, 0.04f)); Real.Block(snow, null!, new(mx, c + 0.05f, front + 0.13f), new(ww + 0.06f, 0.09f, 0.16f), 0.045f);
        }
        for (int i = 0; i < 5; i++) Real.Block(plank, null!, new(-0.25f + i * 0.225f, 1.55f, front - 0.02f), new(0.215f, 1.95f, 0.07f), 0.015f); Slab(lit, new(0.2f, 2.05f, front + 0.03f), new(0.34f, 0.34f, 0.02f)); foreach (float q in new[] { -0.38f, 0.78f }) Real.Block(plank, null!, new(q, 1.6f, front + 0.06f), new(0.12f, 2.1f, 0.18f), 0.02f);
        float pitch = Mathf.RadToDeg(MathF.Atan(0.72f)), side = MathF.Sqrt(HW * HW / 4 + peak * peak) + 0.75f; foreach (int k in Sides)
        {
            // Each half of the roof: boards, then snow with a soft uneven edge, then icicles along the eave
            var dir = new Vector3(k * MathF.Cos(Mathf.DegToRad(pitch)), -MathF.Sin(Mathf.DegToRad(pitch)), 0); var nor = new Vector3(k * MathF.Sin(Mathf.DegToRad(pitch)), MathF.Cos(Mathf.DegToRad(pitch)), 0); var ridge = new Vector3(0, 0.68f + HH + peak + 0.12f, 0);
            Real.Block(plank, null!, ridge + dir * (side / 2) + nor * 0.06f, new(side, 0.10f, HD + 1.3f), 0.02f, new(0, 0, -pitch * k)); Real.Block(plank, null!, ridge + dir * (side / 2) + nor * 0.02f + new Vector3(0, 0, HD / 2 + 0.66f), new(side, 0.24f, 0.06f), 0.02f, new(0, 0, -pitch * k));
            Real.Sheet(snow, null!, 40, 26, (u, v) => { float d = (k > 0 ? u : 1 - u) * (side + 0.05f), z = -HD / 2 - 0.7f + v * (HD + 1.45f), e = MathF.Min(1, MathF.Min(MathF.Min(side + 0.05f - d, HD + 1.45f - v * (HD + 1.45f)) / 0.16f, 1)), thick = 0.10f + 0.34f * MathF.Sqrt(MathF.Max(0, 1 - (1 - e) * (1 - e))) * (0.75f + 0.5f * Terrain.Noise(d * 0.9f + k * 5, z * 0.9f, 91)); return ridge + dir * d + nor * thick + new Vector3(0, 0, z); }, (u, v) => Hex("c6d0e6").Lerp(Hex("e6eaf4"), Terrain.Noise(u * 5, v * 5, 92)));
            for (int i = 0; i < 16; i++) { float d = R(0.3f, side), len = R(0.10f, 0.42f); var p = ridge + dir * d - nor * 0.08f + new Vector3(0, 0, HD / 2 + 0.67f); Rod(icy, null!, p, p - new Vector3(0, len, 0), 0.022f, 0.001f, 6); }
        }
        var chim = h.On(Stone, at + new Vector3(1.45f, 0, -0.5f)); for (int i = 0; i < 9; i++) Real.Block(chim, null!, new(R(-0.02f, 0.02f), 3.6f + i * 0.25f, 0), new(0.72f + R(-0.04f, 0.04f), 0.24f, 0.72f), 0.05f); Real.Block(h.On(Drift, at + new Vector3(1.45f, 0, -0.5f)), null!, new(0, 5.86f, 0), new(0.86f, 0.20f, 0.86f), 0.09f);
        for (int i = 0; i < 10; i++) { var b = Fx.Billow(this); float ph = i / 10f, seed = i * 0.618f % 1; b.SetInstanceShaderParameter(Fx.Tint, new Color(0.80f, 0.72f, 0.80f, 0.42f)); moving.Add((_, t) => { float u = (t * 0.07f + ph) % 1; b.Position = at + new Vector3(1.45f + u * 3.2f + 0.3f * MathF.Sin(u * 7 + seed * 6), 6.2f + u * 5.5f, -0.5f); b.Scale = Vector3.One * (0.28f + 1.3f * u); b.SetInstanceShaderParameter(Fx.Stage, new Vector4(0.25f + 0.75f * u, seed, 0, 0)); }); }
        // Firewood under the window, skis against the wall, a sledge, a lantern by the door
        for (int y = 0; y < 4; y++) for (int i = 0; i < 9 - y; i++) { var p = at + new Vector3(-2.35f + y * 0.09f + i * 0.185f, 0.05f + y * 0.16f, front + 0.55f); Rod(h.On(Logs), null!, p, p + new Vector3(0, 0, 0.5f), 0.09f, 0.09f, 8); Real.Turned(h.On(Timber, p + new Vector3(0, 0, 0.5f)), null!, Vector3.Zero, (0.001f, 0.006f), (0.088f, 0)).RotationDegrees = new(90, 0, 0); } Real.Block(h.On(Drift, at), null!, new(-1.65f, 0.78f, front + 0.80f), new(1.3f, 0.15f, 0.55f), 0.07f);
        string[] paint = ["b8352c", "2f6f9c", "d9a63a", "3f8a62"]; for (int i = 0; i < 6; i++) { var m = Real.Make("waxed", Hex(paint[i / 2 % 4]), 1, 0.1f, null, 0.3f, 0.35f); float x = 2.55f + i / 2 * 0.42f + i % 2 * 0.13f; var g = Group(this, at.X + x, at.Y + 0.05f, at.Z + front + 0.75f); g.RotationDegrees = new(-13, 0, R(-3, 3)); Real.Sheet(g, m, 2, 14, (u, v) => new((u - 0.5f) * 0.11f * (v > 0.9f ? 1 - (v - 0.9f) * 8 : 1), v * 1.85f, 0.10f * MathF.Pow(MathF.Max(0, v - 0.82f) * 5, 2))); }
        Lamp(at + new Vector3(0.2f, 2.4f, front + 1.5f), "ff9e4a", 1.1f, 6); foreach (float q in new[] { -1.5f, 1.7f }) Lamp(at + new Vector3(q, 1.7f, front + 1.1f), "ffa552", 0.5f, 4); Ball(this, Mats.Lamp("ffd08a", 4), at.X + 0.95f, at.Y + 2.5f, at.Z + front + 0.32f, 0.07f, 0.10f, 0.07f);
        // Rocks, firs and a signpost on the other side
        foreach (var (fx, z, size, k) in new[] { (0.66f, -9.0f, 1.9f, 1), (0.36f, -9.6f, 0.9f, 2), (0.93f, -7.2f, 0.8f, 3), (-0.97f, -6.8f, 0.7f, 4) })
        {
            Vector3 Rock(float u, float v) { float a = -u * MathF.Tau, b = v * MathF.PI * 0.5f, q = 1 - 0.30f * Terrain.Crests(MathF.Cos(a) * 1.6f + k * 5, MathF.Sin(a) * 1.6f + v * 1.5f, 95, 4); return new(fx * half + MathF.Cos(a) * MathF.Cos(b) * size * 1.25f * q, Shelf(fx * half, z) - 0.25f + MathF.Sin(b) * size * q * 1.15f, z + MathF.Sin(a) * MathF.Cos(b) * size * q); } Real.Sheet(this, Crag, 60, 20, Rock, Lying(Rock, p => Hex("77788a").Darkened(0.2f * Q(p.X * 3, p.Y * 3)), _ => Hex("dbe3f2"), 0.50f, 0.68f, k));
        }
        foreach (var (fx, z, size, k) in new[] { (0.56f, -7.3f, 1.25f, 1), (0.80f, -8.6f, 1.75f, 2), (0.97f, -9.6f, 1.45f, 3), (0.28f, -10.3f, 0.95f, 4), (-0.06f, -11.2f, 1.25f, 5), (-0.93f, -9.8f, 1.6f, 6), (-0.13f, -10.0f, 0.75f, 7), (0.86f, -5.6f, 0.55f, 8) }) { var t = new MeshInstance3D { Mesh = NearFir(k % 3), MaterialOverride = Needles, Transform = Put(new(fx * half, Shelf(fx * half, z) - 0.05f, z), k * 1.3f, size) }; AddChild(t); }
        float px = 0.42f * half, pz = -5.2f, py = Shelf(px, pz); Rod(h.On(Logs), null!, new(px, py - 0.1f, pz), new(px + 0.04f, py + 2.1f, pz), 0.07f, 0.06f, 9); foreach (var (y, k, c) in new[] { (1.85f, 1, "2c5f94"), (1.53f, -1, "9c2f34"), (1.21f, 1, "2f2f36") }) { var g = Group(this, px, py + y, pz + 0.09f); g.RotationDegrees = new(0, -12 * k, 3 * k); Real.Sheet(g, Real.Make("wood", Hex(c), 1.2f, 0.5f, null, 0.8f), 6, 2, (u, v) => { float q = k > 0 ? u : 1 - u; return new((-0.25f + 1.25f * q) * k * 0.72f, (0.5f - v) * 0.25f * (q > 0.84f ? MathF.Max(0.02f, (1 - q) * 6) : 1), 0); }); Real.Block(h.On(Drift, new(px + 0.24f * k, py + y + 0.145f, pz + 0.08f)), null!, Vector3.Zero, new(0.66f, 0.06f, 0.09f), 0.03f); }
        // A rail along the edge, with small lamps strung between its posts
        var last = Vector3.Zero; int posts = (int)(half * 2 / 2.4f); for (int i = 0; i <= posts; i++) { float x = Mathf.Lerp(-half + 0.3f, half - 0.3f, i / (float)posts), z = -4.0f, y = Shelf(x, z); Rod(h.On(Logs), null!, new(x, y - 0.2f, z), new(x + R(-0.03f, 0.03f), y + 0.95f, z), 0.065f, 0.055f, 8); Real.Block(h.On(Drift), null!, new(x, y + 0.99f, z), new(0.17f, 0.11f, 0.17f), 0.05f); var tip = new Vector3(x, y + 0.9f, z); if (i > 0) { foreach (float o in new[] { -0.12f, -0.50f }) Rod(h.On(Logs), null!, last + new Vector3(0, o, 0.03f), tip + new Vector3(0, o + R(-0.04f, 0.04f), 0.03f), 0.042f, 0.038f, 7); for (int k = 1; k < 6; k++) { float q = k / 6f; var b = Ball(this, Mats.Lamp(k % 2 == 0 ? "ffcf80" : "ffb25c", 3.2f), 0, 0, 0, 0.034f, 0.042f, 0.034f); b.Position = last.Lerp(tip, q) + new Vector3(0, 0.02f - 0.9f * q * (1 - q) * 0.9f, 0.08f); } } last = tip; }
        h.Done(false);
    }

    ShaderMaterial? needles; ShaderMaterial Needles => needles ??= Real.Make("plaster", Colors.White, 2.2f, 1.6f, Hex("5a6470"), 1.0f, thin: true, through: 0.1f);
    static readonly Dictionary<int, Mesh> firs = [];
    /// A spruce: tiers of drooping branches, each with its own load of snow.
    static Mesh NearFir(int kind)
    {
        if (firs.TryGetValue(kind, out var have)) return have; var q = new Random(kind * 17 + 3); float F(float a, float b) => a + (b - a) * (float)q.NextDouble();
        return firs[kind] = Shape(root =>
        {
            var g = Group(root); Rod(g, null!, Vector3.Zero, new(0, 3.1f, 0), 0.10f, 0.02f, 7); const int tiers = 13;
            for (int k = 0; k < tiers; k++)
            {
                float t = k / (float)(tiers - 1), y = 0.42f + 2.75f * t, reach = 1.05f * MathF.Pow(1 - t, 0.85f) + 0.10f; int n = 11 - (int)(5 * t); float turn = F(0, 6);
                for (int i = 0; i < n; i++)
                {
                    float a = turn + i * MathF.Tau / n + F(-0.15f, 0.15f), len = reach * F(0.8f, 1.15f), wd = len * 0.46f + 0.05f, droop = F(0.28f, 0.45f), load = F(-0.35f, 0.30f); var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var x = new Vector3(-d.Z, 0, d.X);
                    Real.Sheet(g, null!, 4, 5, (u, v) => { float s = (u - 0.5f) * 2, edge = v is > 0.1f and < 0.95f && MathF.Abs(s) > 0.9f ? 0.72f + 0.45f * ((int)MathF.Round(v * 5) % 2) : 1; return d * (len * v) + x * (s * wd * edge * MathF.Sin(MathF.PI * MathF.Min(0.93f, 0.16f + 0.74f * v))) + Vector3.Up * (y + 0.05f - droop * len * MathF.Pow(v, 1.4f) + 0.05f * v * v - 0.10f * len * s * s); },
                        (u, v) => Hex("1f3a38").Lerp(Hex("345a4c"), v).Lerp(Hex("dbe3f0"), Mathf.Clamp(load + 1.0f * v - 0.85f * MathF.Abs(u - 0.5f) - 0.1f, 0, 0.92f)));
                }
            }
            return Merged(g, null!);
        });
    }

    // ---------------------------------------------------------------- far away

    /// Two ranges. The sun has gone from the valley and only the tops still have it.
    void SnowPeaks()
    {
        foreach (var (z0, z1, low, tall, scale, seed, lineLow, lineHigh, nx, nz) in new[] { (-250f, -125f, -30f, 112f, 0.0118f, 31, 6f, 34f, 360, 120), (-124f, -76f, -24f, 40f, 0.024f, 17, 4f, 20f, 300, 64) })
        {
            Vector3 At(float u, float v)
            {
                float x = (u - 0.5f) * 460, z = Mathf.Lerp(z0, z1, v), hump = MathF.Max(0, MathF.Sin(MathF.PI * MathF.Min(1, v * 0.97f + 0.03f))), mass = 0.50f + 0.85f * Terrain.Noise(x * 0.0125f + seed * 3, 1, seed), ridge = Terrain.Crests(x * scale + seed, z * scale * 1.1f, seed, 7); return new(x, low + tall * MathF.Pow(hump, 0.85f) * (0.16f + 1.12f * ridge) * mass, z);
            }
            float Sun(Vector3 p) => Mathf.SmoothStep(lineLow, lineHigh, p.Y + 9 * (Terrain.Noise(p.X * 0.03f, p.Z * 0.03f, 5) - 0.5f)); Real.Sheet(this, Real.Make("concrete", Colors.White, 0.06f, 1.3f, Hex("606a90"), 0.8f, inPlace: true), nx, nz, At, Lying(At, p => Hex("4c5578").Lerp(Hex("7d5f70"), Sun(p)), p => Hex("8492c4").Lerp(Hex("ffe6d8"), Sun(p)), 0.22f, 0.40f, seed), shadow: false);
        }
    }

    static float Slope(float x, float z) => -15 + 7 * Terrain.Layers(x * 0.045f, z * 0.05f, 44, 4) + MathF.Max(0, -z - 34) * 0.30f;
    static float Piste(float z) => 21 + 9 * MathF.Sin(z * 0.085f) + 0.20f * (z + 60);

    void SnowValley()
    {
        Real.Sheet(this, Drift, 170, 70, (u, v) => { float x = -130 + u * 260, z = -96 + v * 84; return new(x, Slope(x, z), z); }, (u, v) => { float x = -130 + u * 260, z = -96 + v * 84; return Hex("7f8dba").Lerp(Hex("a9b6da"), Terrain.Layers(x * 0.08f, z * 0.1f, 46, 3) * 1.2f).Lerp(Hex("c9d2ec"), 0.7f * Mathf.SmoothStep(5, 2, MathF.Abs(x - Piste(z)))); }, shadow: false);
        // The forest thins out towards the piste and the village
        var fir = Shape(root => { var g = Group(root); for (int k = 0; k < 6; k++) { float r = 1.0f - k * 0.155f, y = 0.4f + k * 0.47f; Real.Sheet(g, null!, 14, 2, (u, v) => { float a = -u * MathF.Tau, q = (1 - v) * r * (1 + 0.16f * ((int)MathF.Round(u * 14) % 2)); return new(MathF.Cos(a) * q, y + v * 0.95f - 0.16f * (1 - v) * ((int)MathF.Round(u * 14) % 2), MathF.Sin(a) * q); }, (_, v) => v < 0.3f ? Hex("263f42") : Hex("7f93a8")); } return Merged(g, null!); });
        var all = new List<(Transform3D, Color)>(); var q = new Random(5); while (all.Count < 760) { float z = -24 - 66 * MathF.Pow((float)q.NextDouble(), 0.8f), x = (float)(q.NextDouble() - 0.5) * (120 - z * 1.3f); if (MathF.Abs(x - Piste(z)) < 5.5f || Terrain.Layers(x * 0.05f, z * 0.06f, 48, 3) < 0.40f || Homes.Any(c => MathF.Abs(x - c.x) < 5 && z > c.z - 3 && z < c.z + 9)) continue; float k = 1.3f + 1.5f * (float)q.NextDouble(); all.Add((new(new Basis(Vector3.Up, (float)q.NextDouble() * 6) * Basis.FromScale(new(k, k * (1 + 0.35f * (float)q.NextDouble()), k)), new(x, Slope(x, z) - 0.3f, z)), Colors.White.Darkened(0.30f * (float)q.NextDouble()))); }
        Many(this, fir, Real.Make("plaster", Colors.White, 0.7f, 1.2f, Hex("6a7488"), 1, inPlace: true), all);
        // The village
        var h = new Heap(this); var wall = Real.Make("plaster", Hex("b7a698"), 0.3f, 0.5f, Hex("6f6470"), 0.8f); var lit = Mats.Lamp("ffb25a", 2.6f); int no = 0;
        foreach (var (x, z, k, turn) in Homes)
        {
            var at = new Vector3(x, Slope(x, z) - 0.4f, z); Node3D On(Material m) { var g = h.On(m, at, turn); g.Scale = Vector3.One * k; return g; } var b = On(Timber); Slab(On(wall), new(0, 0.9f, 0), new(5, 2.0f, 4.4f)); Slab(b, new(0, 2.7f, 0), new(5.1f, 1.7f, 4.5f)); Real.Sheet(b, null!, 2, 1, (u, v) => new((u - 0.5f) * 5.1f * (1 - v), 3.5f + 1.65f * v, 2.26f)); Slab(b, new(0, 2.05f, 2.6f), new(5.0f, 0.10f, 0.8f)); Slab(b, new(0, 2.55f, 2.95f), new(5.0f, 0.10f, 0.06f)); for (int i = 0; i < 11; i++) Slab(b, new(-2.4f + i * 0.48f, 2.3f, 2.95f), new(0.10f, 0.5f, 0.04f));
            foreach (int s in Sides) { Slab(On(Drift), new(1.62f * s, 4.50f, 0.2f), new(3.9f, 0.42f, 6.0f), new(0, 0, -33 * s)); Slab(b, new(1.62f * s, 4.25f, 0.2f), new(3.9f, 0.12f, 6.1f), new(0, 0, -33 * s)); } Slab(On(wall), new(1.3f, 5.0f, -0.8f), new(0.6f, 1.8f, 0.6f)); Slab(On(Drift), new(1.3f, 5.95f, -0.8f), new(0.75f, 0.2f, 0.75f));
            var g2 = On(lit); for (int i = 0; i < 3; i++) { if ((no + i) % 5 != 0) Slab(g2, new(-1.6f + i * 1.6f, 1.0f, 2.22f), new(0.75f, 0.85f, 0.04f)); if ((no * 2 + i) % 4 != 0) Slab(g2, new(-1.6f + i * 1.6f, 2.85f, 2.28f), new(0.65f, 0.8f, 0.04f)); } if (no % 2 == 0) Slab(g2, new(0, 4.1f, 2.28f), new(0.6f, 0.5f, 0.04f)); no++;
        }
        h.Done(false);
        // People skiing down the piste by torchlight
        for (int i = 0; i < 30; i++) { var b = Ball(this, Mats.Lamp("ff9a3c", 5), 0, 0, 0, 0.16f, 0.20f, 0.16f); float ph = i / 30f * 0.72f; moving.Add((_, t) => { float u = (t * 0.011f + ph) % 1, z = -90 + 58 * u, x = Piste(z) + 1.9f * MathF.Sin(z * 0.75f); b.Position = new(x, Slope(x, z) + 0.95f, z); b.Visible = u is > 0.02f and < 0.98f; }); }
    }
    static readonly (float x, float z, float k, float turn)[] Homes = [(-30, -48, 1.0f, 14), (-20, -56, 1.15f, 6), (-39, -58, 1.1f, 20), (-9, -50, 0.95f, -4), (-27, -66, 1.1f, 10), (2, -60, 1.1f, -8), (-50, -50, 1.0f, 26), (38, -54, 1.05f, -18), (48, -62, 1.1f, -22), (-12, -68, 1.1f, 2), (56, -50, 0.95f, -26)];

    /// The line the chairs hang from, and a second lift that climbs the far side.
    void SnowLift(StageDef s)
    {
        float far = MathF.Max(24, s.BlastRight + 3), cable = s.Platforms.Where(p => p.Model == "chair").Select(p => p.Y + 4.05f).DefaultIfEmpty(9.05f).First(); var line = Group(this); line.Name = "cable"; var steel = Real.Make("steel", Hex("565f70"), 0.8f, 0.5f, Hex("20242e"), 1, 0.1f, 0.5f);
        float rise = s.Platforms.Where(p => p.Model == "chair").Select(p => p.SwingY / p.SwingX).FirstOrDefault(); Rod(line, steel, new(-far * 1.3f, cable - far * 1.3f * rise, -0.6f), new(far * 1.3f, cable + far * 1.3f * rise, -0.6f), 0.028f);
        foreach (float x in new[] { -far, far }) { float y = cable + x * rise; Real.Turned(line, steel, new(x, y - 22, -1.5f), (0.55f, 0), (0.30f, 22.3f)); Real.Block(line, steel, new(x, y + 0.45f, -1.1f), new(0.5f, 0.35f, 2.2f), 0.06f); for (int i = -2; i <= 2; i++) Real.Turned(line, steel, new(x + i * 0.34f, y + 0.14f, -0.66f), (0.05f, 0), (0.16f, 0.02f), (0.16f, 0.10f), (0.05f, 0.12f)).RotationDegrees = new(90, 0, 0); }
        Vector3 Top(int i) { float z = -40 - i * 11, x = 8 + i * 5.5f; return new(x, Slope(x, z) + 8.5f, z); } var h = new Heap(this); for (int i = 0; i < 6; i++) { var p = Top(i); Rod(h.On(steel), null!, p - new Vector3(0, 9.5f, 0), p, 0.28f, 0.18f, 8); Slab(h.On(steel), p, new(2.6f, 0.25f, 0.3f)); if (i == 0) continue; foreach (int k in Sides) Rod(h.On(steel), null!, Top(i - 1) + new Vector3(1.2f * k, 0.1f, 0), p + new Vector3(1.2f * k, 0.1f, 0), 0.05f, 0.05f, 5); } h.Done(false);
        var seat = Shape(g0 => { var g = Group(g0); Rod(g, null!, new(0, 0, 0), new(0, -1.5f, 0), 0.05f, 0.05f, 5); Slab(g, new(0, -2.3f, 0), new(1.3f, 0.12f, 0.6f)); Slab(g, new(0, -1.9f, -0.3f), new(1.3f, 0.7f, 0.08f)); foreach (int k in Sides) Rod(g, null!, new(0, -1.4f, 0), new(0.6f * k, -2.3f, 0), 0.04f, 0.04f, 5); return Merged(g, null!); });
        for (int i = 0; i < 14; i++) { int k = i % 2 == 0 ? 1 : -1; var c = new MeshInstance3D { Mesh = seat, MaterialOverride = steel }; AddChild(c); float ph = i / 14f; moving.Add((_, t) => { float u = (t * 0.016f + ph) % 1; if (k < 0) u = 1 - u; float q = u * 5; int a = Math.Min(4, (int)q); c.Position = Top(a).Lerp(Top(a + 1), q - a) + new Vector3(1.2f * k, 0.1f, 0); }); }
    }

    // ---------------------------------------------------------------- what people stand on

    /// A lookout of logs and boards on tall legs at the back.
    void SnowDeck(Node3D n, float w, float tall, int index)
    {
        const float D = 1.8f; var h = new Heap(n); string[] tones = ["8c7460", "7d6857", "978069", "716053"]; int k = (int)(w / 0.21f); var mesh = Shape(g => Real.Block(g, null!, Vector3.Zero, new(0.2f, 0.07f, D), 0.018f)); var laid = new List<(Transform3D, Color)>(); for (int i = 0; i < k; i++) laid.Add((new(Basis.FromScale(new(w / k / 0.208f, 1, R(0.97f, 1.01f))), new(-w / 2 + (i + 0.5f) * w / k, -0.046f - R(0, 0.006f), 0)), Hex(tones[rng.Next(4)]).Darkened(R(0.05f, 0.22f)))); Many(n, mesh, Boards, laid, true);
        float Cover(float x, float z) => Mathf.SmoothStep(0.36f, 0.50f, Terrain.Layers(x * 0.7f + 3 + index * 9, z * 0.9f + 8, 37, 3) + 0.15f * Mathf.SmoothStep(0, -0.8f, z)); SnowOver(n, -w / 2 + 0.01f, w / 2 - 0.01f, -D / 2, D / 2, (int)(w * 18), 26, Cover, (x, z) => 0.10f * Mathf.SmoothStep(-0.55f, -0.9f, z), (_, _) => 0);
        foreach (float z in new[] { 0.82f, -0.70f }) Rod(h.On(Logs), null!, new(-w / 2 - 0.10f, -0.20f, z), new(w / 2 + 0.10f, -0.20f, z), 0.115f, 0.11f, 12); foreach (int s in Sides) { float x = (w / 2 - 0.35f) * s; Rod(h.On(Logs), null!, new(x, -0.38f, -0.95f), new(x, -0.38f, 0.98f), 0.095f, 0.095f, 10); Rod(h.On(Logs), null!, new(x, -tall - 0.1f, -0.74f), new(x, -0.2f, -0.72f), 0.12f, 0.105f, 11); Rod(h.On(Logs), null!, new(x, -1.15f, -0.68f), new(x, -0.45f, 0.45f), 0.07f, 0.07f, 9); Rod(h.On(Logs), null!, new(x - 0.02f * s, -0.95f, -0.66f), new(x - 0.75f * s, -0.28f, -0.66f), 0.065f, 0.065f, 9); Real.Turned(h.On(Timber), null!, new((w / 2 + 0.10f) * s, -0.2f, 0.82f), (0.001f, 0.006f), (0.11f, 0)).RotationDegrees = new(0, 0, -90 * s); }
        Rod(h.On(Logs), null!, new(-w / 2 + 0.35f, -tall * 0.72f, -0.70f), new(w / 2 - 0.35f, -tall * 0.72f, -0.70f), 0.075f, 0.07f, 9);
        for (int i = 0; i < (int)(w * 7); i++) { float x = R(-w / 2, w / 2), len = (0.06f + 0.34f * MathF.Pow(Terrain.Noise(x * 1.7f + index * 7, 4, 47), 1.4f)) * R(0.5f, 1); Rod(h.On(Ice), null!, new(x, -0.28f, 0.84f), new(x, -0.29f - len, 0.84f), 0.012f + 0.03f * len, 0.001f, 6); } SnowRoll(n, -w / 2 - 0.08f, w / 2 + 0.08f, -0.15f, 0.84f, 0.115f, -0.002f, 50 + index * 11); h.Done(true);
    }

    /// One chair of the lift: slats on a bent steel frame, with its bar up.
    void SnowChair(Node3D n, float w)
    {
        var h = new Heap(n); var steel = Real.Make("steel", Hex("4a5364"), 0.9f, 0.5f, Hex("1c2029"), 1, 0.1f, 0.6f); var red = Real.Make("waxed", Hex("b8342a"), 0.9f, 0.4f, Hex("4e130f"), 0.9f, 0.1f, grime: 0.35f); for (int i = 0; i < 6; i++) Real.Block(h.On(red), null!, new(0, -0.045f, -0.52f + i * 0.205f), new(w, 0.085f, 0.185f), 0.03f); for (int i = 0; i < 4; i++) Real.Block(h.On(red), null!, new(0, 0.30f + i * 0.17f, -0.72f - 0.03f * i), new(w - 0.1f, 0.145f, 0.06f), 0.025f); Real.Block(h.On(Drift), null!, new(0, 0.915f, -0.82f), new(w - 0.14f, 0.10f, 0.16f), 0.045f);
        foreach (int s in Sides) { float x = (w / 2 - 0.10f) * s; Vector3[] bend = [new(x, -0.14f, 0.52f), new(x, -0.14f, -0.60f), new(x, 0.05f, -0.76f), new(x, 1.35f, -0.86f), new(x * 0.72f, 1.95f, -0.72f), new(x * 0.12f, 2.28f, -0.62f), new(0, 2.5f, -0.6f)]; for (int i = 1; i < bend.Length; i++) Rod(h.On(steel), null!, bend[i - 1], bend[i], 0.048f, 0.048f, 10); Rod(h.On(steel), null!, new(x, 0.95f, -0.84f), new(x, 1.45f, -0.25f), 0.032f, 0.032f, 8); } Rod(h.On(steel), null!, new(-w / 2 + 0.1f, 1.45f, -0.25f), new(w / 2 - 0.1f, 1.45f, -0.25f), 0.034f, 0.034f, 8);
        Rod(h.On(steel), null!, new(0, 2.4f, -0.6f), new(0, 4.0f, -0.6f), 0.055f, 0.05f, 10); Real.Block(h.On(steel), null!, new(0, 4.02f, -0.6f), new(0.46f, 0.20f, 0.20f), 0.05f); foreach (int s in Sides) Real.Turned(h.On(steel), null!, new(0.15f * s, 4.12f, -0.66f), (0.001f, 0), (0.11f, 0), (0.11f, 0.12f), (0.001f, 0.12f)).RotationDegrees = new(90, 0, 0); h.Done(true);
    }
}
