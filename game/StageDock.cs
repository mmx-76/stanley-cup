using Godot;
using StanleyCup.Core;
using static StanleyCup.Rig;

namespace StanleyCup;

/// The night dockyard: wet concrete, rusting steel and sodium lamps against a cold sky.
public sealed partial class StageView
{
    static readonly string[] DockPaint = ["8c3524", "1f5a60", "a87a22", "2b3f6e", "4c5f38", "9a948a", "a0531f"];
    ShaderMaterial Painted(string c, bool still = true) => Real.Make("rust", Hex(c), 0.45f, 0.55f, Hex("3a1c10"), 1.05f, 0.10f, 0.25f, inPlace: still, grime: 0.45f);

    void DockNew(StageDef s)
    {
        DockLight(); float w = s.Right - s.Left, cx = (s.Left + s.Right) / 2;
        DockPier(s, w, cx); int near = GetChildCount(); DockQuay(); DockCranes(); DockShip(); foreach (var n in GetChildren().Skip(near)) NoShadow(n);      // too far off for anybody to see what they shade
        DockFloodlights(s);
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(420, 220) }, Position = new(0, -8.2f, -80), MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water.gdshader") }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // Mist lying on the water, and fine drops drifting through the light
        var mist = Mats.Flat(new(0.40f, 0.56f, 0.70f, 0.045f)); for (int i = 0; i < 14; i++) { var b = Ball(this, mist, R(-55, 55), -7.4f, R(-27, -8), R(10, 20), R(0.8f, 2.0f), 3); NoShadow(b); float ph = R(0, 6); var home = b.Position; moving.Add((_, t) => b.Position = home + new Vector3(MathF.Sin(t * 0.09f + ph) * 7, 0, 0)); }
        for (int i = 0; i < 60; i++) { var f = Ball(this, Mats.Lamp("ffe2b0", 1.1f), R(-14, 14) * wide, R(-1, 9), R(-6, 1.5f), 0.010f, 0.010f, 0.010f); NoShadow(f); float ph = R(0, 9), v = R(0.25f, 0.5f), x0 = f.Position.X, z0 = f.Position.Z; moving.Add((_, t) => f.Position = new(x0 + MathF.Sin(t * 0.4f + ph) * 0.8f, 9 - (t * v + ph) % 10, z0)); }
    }

    void DockLight()
    {
        Light(new("03060d", "0a1a2b", "1f4650", "04080f", "3a6f7c", new(-0.30f, 0.27f, -1), 0.16f, "355a66", "070d16", 0.55f, 0.55f), "ffd9a2", 1.45f, new(-46, -34, 0), "58b4ff", 2.3f, new(-16, 154, 0), "5f8fae", 0.36f, 30, 170, 0.75f, 0.8f, 1.0f);
        air.TonemapMode = Godot.Environment.ToneMapper.Aces; air.TonemapWhite = 5.5f; air.AdjustmentContrast = 1.03f; air.AdjustmentSaturation = 1.05f;
        air.SsaoRadius = 0.8f; air.SsaoIntensity = 3.0f; air.SsaoPower = 1.6f; air.SsaoLightAffect = 0.15f; air.SsilEnabled = true; air.SsilIntensity = 0.9f; air.SsilRadius = 4; air.GlowHdrThreshold = 1.1f;
        GetChildren().OfType<DirectionalLight3D>().Last().LightSpecular = 0.04f; studio = true; dimmed = this; RenderingServer.GlobalShaderParameterSet("painted_light", 0.66f);
    }

    // ---------------------------------------------------------------- steelwork

    static void Rod(Node3D to, Material m, Vector3 a, Vector3 b, float r, float r2 = -1, int n = 8)
    {
        var d = (b - a).Normalized(); var x = d.Cross(MathF.Abs(d.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized(); var y = d.Cross(x); if (r2 < 0) r2 = r;
        Real.Sheet(to, m, n, 1, (u, v) => a.Lerp(b, v) + (x * MathF.Cos(u * MathF.Tau) + y * MathF.Sin(u * MathF.Tau)) * Mathf.Lerp(r, r2, v));
    }

    /// Turns everything in a group into one mesh, so that a crane costs the graphics card no more than a box.
    static MeshInstance3D Merged(Node3D group, Material m)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        void Take(Node3D n, Transform3D at) { foreach (var c in n.GetChildren().OfType<Node3D>().ToArray()) { var here = at * c.Transform; if (c is MeshInstance3D { Mesh: ArrayMesh mesh }) st.AppendFrom(mesh, 0, here); Take(c, here); n.RemoveChild(c); c.QueueFree(); } }
        Take(group, Transform3D.Identity); var one = new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = m }; group.AddChild(one); return one;
    }

    static readonly Dictionary<(float, float, float), Mesh> boxes = [];
    /// A shipping container with pressed steel walls, corner castings, doors at one end and forklift slots.
    static MeshInstance3D SteelBox(Node3D to, Material m, Vector3 at, float w, float h, float d)
    {
        if (!boxes.TryGetValue((w, h, d), out var mesh))
        {
            var g = new Node3D(); float rail = MathF.Min(0.13f, h * 0.10f); int ribs = (int)MathF.Round(w / 0.27f), across = (int)MathF.Round(d / 0.27f);
            float Press(float t, int n) { float q = MathF.Abs(t * n % 1 - 0.5f) * 2; return 0.055f * Mathf.SmoothStep(0.30f, 0.62f, q); }
            var dark = new Color(0.72f, 0.72f, 0.74f);
            Real.Sheet(g, null!, ribs * 6, 1, (u, v) => new((u - 0.5f) * (w - 0.16f), (0.5f - v) * (h - 0.1f), d / 2 - 0.075f + Press(u, ribs)), (u, v) => Press(u, ribs) > 0.03f ? Colors.White : dark);
            Real.Sheet(g, null!, across * 6, 1, (u, v) => new(-w / 2 + 0.075f - Press(u, across), (0.5f - v) * (h - 0.1f), (u - 0.5f) * (d - 0.16f)), (u, v) => Press(u, across) > 0.03f ? Colors.White : dark);
            Real.Sheet(g, null!, ribs * 4, 1, (u, v) => new((u - 0.5f) * (w - 0.1f), h / 2 - 0.035f + 0.35f * Press(u, ribs), (v - 0.5f) * (d - 0.1f)));
            Real.Block(g, null!, new(0, -h / 2 + 0.06f, 0), new(w - 0.1f, 0.08f, d - 0.1f), 0.01f);
            foreach (int a in Sides) { foreach (int b in Sides) { Real.Block(g, null!, new((w / 2 - 0.06f) * a, 0, (d / 2 - 0.06f) * b), new(0.12f, h, 0.12f), 0.02f); foreach (int c in Sides) Real.Block(g, null!, new((w / 2 - 0.08f) * a, (h / 2 - 0.07f) * c, (d / 2 - 0.08f) * b), new(0.19f, 0.15f, 0.19f), 0.025f); }
                foreach (int c in Sides) { Real.Block(g, null!, new(0, (h / 2 - rail / 2) * c, (d / 2 - 0.05f) * a), new(w, rail, 0.10f), 0.02f); Real.Block(g, null!, new((w / 2 - 0.05f) * a, (h / 2 - rail / 2) * c, 0), new(0.10f, rail, d), 0.02f); } }
            // Doors, with their locking bars
            foreach (int b in Sides) { Real.Block(g, null!, new(w / 2 - 0.07f, 0, d / 4 * b), new(0.07f, h - 0.2f, d / 2 - 0.015f), 0.015f); foreach (float q in new[] { 0.13f, 0.34f }) { Rod(g, null!, new(w / 2 - 0.01f, -h / 2 + 0.06f, d * q * b), new(w / 2 - 0.01f, h / 2 - 0.06f, d * q * b), 0.022f); Real.Block(g, null!, new(w / 2, -h * 0.10f, d * (q - 0.05f) * b), new(0.03f, 0.04f, 0.26f), 0.01f); } }
            Merged(g, null!); mesh = boxes[(w, h, d)] = ((MeshInstance3D)g.GetChild(g.GetChildCount() - 1)).Mesh; g.Free();
        }
        var o = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = at }; to.AddChild(o); return o;
    }
    static readonly int[] Sides = [-1, 1];
    static string Far(string c) { var q = Hex(c); float g = q.Luminance; return q.Lerp(new Color(g, g, g), 0.45f).Lerp(Hex("1c3a44"), 0.42f).Darkened(0.12f).ToHtml(false); }

    void Stencil(Node3D to, string text, Vector3 at, float tall, string c = "d9d2c0", float strength = 0.7f) => to.AddChild(new Label3D { Text = text, Position = at, FontSize = 96, PixelSize = tall / 96, Modulate = Hex(c) with { A = strength }, OutlineSize = 0, Shaded = true, AlphaCut = Label3D.AlphaCutMode.Disabled });

    /// The containers people fight on, hanging in chains from a spreader.
    void DockContainer(Node3D n, float w, int index)
    {
        var b = Group(n, 0, 0, -0.85f); const float h = 0.86f, d = 1.62f; SteelBox(b, Painted(DockPaint[index == 0 ? 6 : index], false), new(0, -h / 2, 0), w, h, d);
        Stencil(b, new[] { "NORTH QUAY", "HARBOUR LINE", "STANLEY CUP" }[index % 3], new(0.1f, -h / 2 + 0.05f, d / 2 + 0.012f), 0.26f); Stencil(b, $"SCU {4107 + index * 733} {index + 2}", new(w / 2 - 0.52f, -0.20f, d / 2 + 0.012f), 0.075f);
        // A worn yellow edge shows where the top is
        Real.Block(b, Painted("e0a81c", false), new(0, -0.022f, d / 2 + 0.005f), new(w, 0.055f, 0.03f), 0.01f); var chain = Iron; var links4 = Group(b, 0, 0, 0); float top = 1.62f;
        foreach (int s in Sides) foreach (int z in Sides) { var from = new Vector3((w / 2 - 0.09f) * s, 0.02f, (d / 2 - 0.09f) * z); var to = new Vector3(0.18f * s, top, 0.10f * z); int links = 17; for (int i = 0; i < links; i++) { var a = from.Lerp(to, i / (float)links); var c = from.Lerp(to, (i + 1.25f) / links); var side = i % 2 == 0 ? new Vector3(0, 0, 0.028f) : new Vector3(0.022f, 0.016f * s, 0); Rod(links4, chain, a + side, c + side, 0.011f, n: 5); Rod(links4, chain, a - side, c - side, 0.011f, n: 5); } }
        Merged(links4, chain);
        var gear = Group(b, 0, top, 0); Real.Block(gear, Painted("e0a81c", false), new(0, 0.10f, 0), new(0.62f, 0.20f, 0.34f), 0.04f); foreach (int s in Sides) Real.Turned(gear, Iron, new(0.13f * s, 0.34f, 0.09f), (0.001f, -0.03f), (0.13f, -0.03f), (0.11f, 0), (0.13f, 0.03f), (0.001f, 0.03f)).RotationDegrees = new(90, 0, 0); Real.Block(gear, Painted("e0a81c", false), new(0, 0.36f, 0), new(0.42f, 0.34f, 0.12f), 0.05f);
        foreach (int s in Sides) Rod(gear, Iron, new(0.10f * s, 0.45f, 0), new(0.10f * s, 16, 0), 0.018f);
    }

    /// The hook that swings through: forged steel under a yellow block, as big as the space it hits.
    public static void CraneHook(Node3D to)
    {
        var steel = Real.Make("steel", Hex("8c949c"), 0.9f, 0.4f, Hex("2a2420"), 1, 0.05f, 0.7f); var yellow = Real.Make("rust", Hex("e0a81c"), 0.8f, 0.55f, Hex("3a1c10"), 1.05f, 0.10f, 0.25f); var dark = Real.Make("rust", Hex("2e3036"), 1.4f, 0.4f, Hex("3c2015"), 1, 0.05f, 0.7f);
        Sculptor.Pipe(to, steel, [new(0, 0.62f, 0), new(0, 0.36f, 0), .. Enumerable.Range(0, 12).Select(i => { float a = Mathf.DegToRad(75 - i * 23f); return new Vector3(MathF.Cos(a) * 0.46f, -0.18f + MathF.Sin(a) * 0.46f, 0); })], t => t < 0.12f ? 0.11f : 0.17f * (1 - 0.70f * MathF.Pow(t, 3)), rings: 60);
        Rod(to, dark, new(-0.36f, 0.02f, 0), new(0.06f, 0.36f, 0), 0.03f);      // the safety latch
        Real.Block(to, yellow, new(0, 0.92f, 0), new(0.62f, 0.62f, 0.30f), 0.08f); foreach (int z in Sides) Real.Turned(to, dark, new(0, 0.98f, 0.17f * z), (0.001f, -0.03f), (0.22f, -0.03f), (0.24f, 0), (0.22f, 0.03f), (0.001f, 0.03f)).RotationDegrees = new(90, 0, 0); foreach (int k in Sides) for (int i = 0; i < 2; i++) Real.Block(to, dark, new(0.17f * k + 0.05f * k, 0.70f + i * 0.46f, 0.152f), new(0.13f, 0.07f, 0.01f), 0.003f, new(0, 0, 45));
        foreach (int k in Sides) Rod(to, dark, new(0.20f * k, 1.15f, 0), new(0.14f * k, World.HookRope + 1, 0), 0.028f);
    }

    // ---------------------------------------------------------------- the pier

    void DockPier(StageDef s, float w, float cx)
    {
        float Slab(float x) => MathF.Abs(((x - s.Left) / 2.6f) % 1 - 0.5f) * 2;      // 1 at a joint between two slabs
        var wet = Real.Make("concrete", Colors.White, 0.42f, 0.8f, Hex("20262b"), 1.0f, 0.04f, inPlace: true, grime: 0.35f);
        Real.Sheet(this, wet, (int)(w * 9), 30, (u, v) => { float x = s.Left + u * w, z = -2.9f + v * 4.9f; return new(x, s.Top - 0.010f - 0.030f * Mathf.SmoothStep(0.975f, 1, Slab(x)) - 0.020f * Terrain.Layers(x * 0.7f, z * 0.8f, 31, 3), z); },
            (u, v) => { float x = s.Left + u * w, z = -2.9f + v * 4.9f, stain = Terrain.Layers(x * 0.5f, z * 0.9f, 33, 4); return Hex("8d9294").Lerp(Hex("5b6569"), Mathf.SmoothStep(0.4f, 0.7f, stain)).Lerp(Hex("39352f"), 0.55f * Mathf.SmoothStep(0.62f, 0.75f, Terrain.Layers(x * 1.1f + 9, z * 1.3f, 35, 4))).Darkened(0.55f * Mathf.SmoothStep(0.95f, 1, Slab(x))); });
        // Puddles that hold the lamps
        var pool = Real.Make("skin", Hex("0c1c26"), 0.3f, 0.015f, Hex("081018"), 0.1f, 0.42f, 0.35f, inPlace: true);
        for (int i = 0; i < (int)(w * 0.5f); i++) { float x = s.Left + 1.2f + (i + R(0.1f, 0.8f)) * (w - 2.6f) / (int)(w * 0.5f), z = R(-2.0f, 1.3f), rx = R(0.35f, 0.95f), rz = R(0.14f, 0.32f); int q = i; Real.Sheet(this, pool, 30, 2, (u, v) => { float a = u * MathF.Tau, r = v * (0.75f + 0.5f * Terrain.Noise(MathF.Cos(a) * 1.4f + q * 3, MathF.Sin(a) * 1.4f, 37)); return new(x + MathF.Cos(a) * rx * r, s.Top + 0.001f, z + MathF.Sin(a) * rz * r); }, shadow: false); }
        // Crane rails sunk in the deck, and the steel edge with its worn warning paint
        foreach (float z in new[] { -2.25f, -1.55f }) foreach (int k in Sides) Real.Block(this, Iron, new(cx, s.Top - 0.02f, z + 0.045f * k), new(w - 0.1f, 0.05f, 0.05f), 0.01f);
        int bars = (int)(w * 1.6f); var yellow = Painted("d99e18"); var black = Painted("1d2024"); for (int i = 0; i < bars; i++) { float x0 = s.Left + i * w / bars, x1 = x0 + w / bars; Real.Sheet(this, i % 2 == 0 ? yellow : black, 2, 1, (u, v) => new(Mathf.Clamp(Mathf.Lerp(x0, x1, u) + (0.5f - v) * 0.22f, s.Left, s.Right), s.Top - 0.012f - v * 0.27f, 2.075f)); }
        Real.Block(this, Painted("4a4f55"), new(cx, s.Top - 0.16f, 1.98f), new(w, 0.30f, 0.17f), 0.02f); Real.Block(this, Painted("4a4f55"), new(cx, s.Top - 0.31f, 2.02f), new(w + 0.05f, 0.06f, 0.24f), 0.015f); foreach (int k in Sides) Real.Block(this, Painted("4a4f55"), new(k < 0 ? s.Left + 0.05f : s.Right - 0.05f, s.Top - 0.17f, -0.45f), new(0.12f, 0.30f, 4.9f), 0.02f);
        // The wall: streaked concrete with weed at the foot
        float foot = s.Bottom - 0.6f; var wall = Real.Make("concrete", Colors.White, 0.26f, 1.1f, Hex("1a1f22"), 1.1f, 0.05f, inPlace: true, grime: 0.6f);
        Real.Sheet(this, wall, (int)(w * 5), 14, (u, v) => { float x = s.Left + 0.08f + u * (w - 0.16f), y = s.Top - 0.3f - v * (s.Top - 0.3f - foot); return new(x, y, 1.86f - 0.05f * Terrain.Layers(x * 0.8f, y * 1.1f, 41, 3)); }, (u, v) => { float x = u * w, run = Terrain.Noise(x * 2.6f, v * 0.7f, 43); return Hex("7d8486").Lerp(Hex("6a4630"), 0.7f * Mathf.SmoothStep(0.62f, 0.8f, run) * (1 - v * 0.6f)).Lerp(Hex("2c4030"), Mathf.SmoothStep(0.55f, 0.95f, v + 0.2f * Terrain.Noise(x * 1.7f, 2, 44))); });
        foreach (int k in Sides) Real.Block(this, wall, new(k < 0 ? s.Left + 0.6f : s.Right - 0.6f, (s.Top + foot) / 2 - 0.15f, -0.5f), new(1.1f, s.Top - foot - 0.3f, 4.6f), 0.05f); Real.Block(this, wall, new(cx, foot + 0.1f, -0.5f), new(w - 0.2f, 0.2f, 4.6f), 0.05f);
        // Tyres on chains, tarred timber fenders and a ladder
        int tyres = (int)(w / 3.2f); var rubber = Real.Make("leather", Hex("23252a"), 2.2f, 0.7f, Hex("0a0b0d"), 0.9f, 0.04f); var tar = Real.Make("wood", Hex("4a3a2c"), 0.7f, 1.0f, Hex("120d09"), 1.1f, 0.08f, inPlace: true);
        for (int i = 0; i < tyres; i++)
        {
            float x = s.Left + 1.5f + i * (w - 3.0f) / (tyres - 1); var t = Group(this, x, s.Top - 1.45f, 2.02f); t.RotationDegrees = new(0, 0, R(-8, 8)); const int N = 40; Real.Sheet(t, rubber, N * 2, 14, (u, v) => { float a = u * MathF.Tau, b = v * MathF.Tau, tread = MathF.Cos(b) > 0.55f && (int)(u * N * 2) % 2 == 0 ? 0.020f : 0, r = 0.47f + (0.16f + tread) * MathF.Sign(MathF.Cos(b)) * MathF.Pow(MathF.Abs(MathF.Cos(b)), 0.6f); return new(MathF.Cos(a) * r, MathF.Sin(a) * r, 0.17f * MathF.Sign(MathF.Sin(b)) * MathF.Pow(MathF.Abs(MathF.Sin(b)), 0.7f)); });
            var hung = Group(t, 0, 0, 0); for (int j = 0; j < 9; j++) { float y = 0.52f + j * 0.075f; var side = j % 2 == 0 ? new Vector3(0.03f, 0, 0) : new Vector3(0, 0, 0.025f); foreach (int k in Sides) Rod(hung, Iron, new Vector3(0, y, 0.05f) + side * k, new Vector3(0, y + 0.09f, 0.05f) + side * k, 0.012f, n: 5); }
            Merged(hung, Iron); if (i < tyres - 1) { float px = x + (w - 3.0f) / (tyres - 1) / 2; Real.Block(this, tar, new(px, (s.Top + foot) / 2 - 0.5f, 1.98f), new(0.30f, s.Top - foot - 0.1f, 0.26f), 0.05f); foreach (float y in new[] { -0.6f, -1.9f }) Real.Block(this, Iron, new(px, s.Top + y, 2.02f), new(0.36f, 0.09f, 0.26f), 0.02f); }
            foreach (float z in new[] { 1.0f, -1.9f }) Real.Turned(this, wall, new(x, -12, z), (0.44f, 0), (0.42f, 12 + foot));
        }
        // Mooring posts with a coil of rope, an oil drum, crates and a stack of pallets at the back
        var rope = Real.Make("canvas", Hex("7d6644"), 3, 0.8f, Hex("4a3820"), 1);
        for (int i = 0; i < 3; i++)
        {
            float x = s.Left + 1.0f + i * (w - 2.0f) / 2; Real.Turned(this, Painted("2c3138"), new(x, s.Top - 0.02f, -2.55f), (0.27f, 0), (0.27f, 0.05f), (0.17f, 0.10f), (0.15f, 0.34f), (0.25f, 0.42f), (0.26f, 0.50f), (0.16f, 0.57f), (0.001f, 0.58f));
            Sculptor.Pipe(this, rope, [.. Enumerable.Range(0, 50).Select(k => new Vector3(x + MathF.Cos(k * 0.5f) * (0.20f + 0.01f * MathF.Sin(k)), s.Top + 0.13f + k * 0.0036f, -2.55f + MathF.Sin(k * 0.5f) * 0.20f))], _ => 0.028f, rings: 150);
        }
        for (int i = 0; i < 3; i++) { float x = s.Left + 2.3f + i * 0.62f; var drum = Real.Turned(this, Painted(i == 1 ? "a87a22" : "1f5a60"), new(x, s.Top - 0.01f, -2.62f - 0.05f * (i % 2)), (0.001f, 0), (0.27f, 0), (0.28f, 0.03f), (0.26f, 0.05f), (0.26f, 0.27f), (0.28f, 0.29f), (0.26f, 0.31f), (0.26f, 0.53f), (0.28f, 0.55f), (0.26f, 0.57f), (0.26f, 0.80f), (0.28f, 0.82f), (0.25f, 0.83f), (0.24f, 0.80f), (0.001f, 0.80f)); drum.RotationDegrees = new(0, i * 40, 0); }
        var stack = Group(this, s.Right - 2.9f, s.Top - 0.01f, -2.55f); for (int i = 0; i < 4; i++) { float y = i * 0.135f; foreach (float z in new[] { -0.32f, 0, 0.32f }) Real.Block(stack, OldWood, new(0.03f * (i % 2), y + 0.045f, z), new(1.1f, 0.075f, 0.09f), 0.01f); for (int k = 0; k < 6; k++) Real.Block(stack, OldWood, new(-0.46f + k * 0.184f + 0.03f * (i % 2), y + 0.10f, 0), new(0.13f, 0.03f, 0.80f), 0.008f); }
        Merged(stack, OldWood);
        foreach (int k in Sides) Lamp(new(cx + k * w * 0.30f, 3.6f, 1.4f), "ffc584", 2.2f, 8, 0.4f);
    }

    // ---------------------------------------------------------------- across the water

    void DockQuay()
    {
        var stone = Real.Make("concrete", Hex("5d6468"), 0.12f, 1, Hex("171c20"), 1, inPlace: true, grime: 0.6f); Real.Block(this, stone, new(0, -7.6f, -38), new(260, 2.4f, 18), 0.1f); Real.Block(this, Painted("a87a22"), new(0, -6.5f, -28.9f), new(260, 0.28f, 0.2f), 0.05f);
        var paint = DockPaint.Select(c => Painted(Far(c))).ToArray();      // greyer and darker than the ones people fight on
        for (int i = 0; i < 24; i++) for (int k = 0; k < 1 + i * 7 % 4; k++) { var at = new Vector3(-70 + i * 6.1f + R(-0.10f, 0.10f), -6.4f + 1.25f + k * 2.52f, -32.5f - i % 3 * 2.4f + R(-0.10f, 0.10f)); SteelBox(this, paint[(i * 3 + k * 2) % 7], at, 5.7f, 2.5f, 2.5f); if ((i + k) % 7 == 0) Stencil(this, new[] { "HARBOUR LINE", "NORTH QUAY", "TIDEWAY" }[(i + k) / 7 % 3], at + new Vector3(0, 0.15f, 1.27f), 0.62f, "8f9a98", 0.5f); }
        // A brick warehouse with lit loft windows and a big open door
        var brick = Real.Make("stone", Hex("6e463a"), 0.35f, 0.9f, Hex("1e1210"), 1, inPlace: true); var slate = Real.Make("tiles", Hex("3c4650"), 0.3f, 1, Hex("10151a"), 1, 0.1f, byUv: true); var lit = Mats.Lamp("ffb45c", 2.4f); var glass = Real.Make("steel", Hex("26323a"), 0.6f, 0.05f, null, 0.6f, 0.18f, 0.3f);
        foreach (var (x0, n) in new[] { (-34f, 3), (30f, 4) }) for (int i = 0; i < n; i++)
        {
            var g = Group(this, x0 + i * 9, -6.4f, -46); Real.Block(g, brick, new(0, 4.5f, 0), new(8.8f, 9, 8), 0.08f); Real.Sheet(g, brick, 2, 2, (u, v) => new((u - 0.5f) * 8.8f * (1 - v), 9 + v * 2.6f, 3.98f)); foreach (int k in Sides) Real.Sheet(g, slate, 6, 6, (u, v) => new(k * v * 4.9f, 11.7f - v * 2.9f, (u - 0.5f) * 8.6f));
            for (int a = 0; a < 3; a++) for (int b = 0; b < 2; b++) { float x = (a - 1) * 2.6f, y = 5.0f + b * 2.4f; Real.Block(g, stone, new(x, y - 0.85f, 4.05f), new(1.7f, 0.18f, 0.3f), 0.04f); Box(g, (i * 5 + a * 3 + b * 2 + n) % 3 == 0 ? lit : glass, x, y, 4.02f, 1.4f, 1.6f, 0.04f); for (int q = -1; q <= 1; q++) { Box(g, Iron, x + q * 0.45f, y, 4.06f, 0.05f, 1.6f, 0.04f); Box(g, Iron, x, y + q * 0.5f, 4.06f, 1.4f, 0.05f, 0.04f); } }
            if (i % 2 == 1) Box(g, lit, 0, 1.7f, 4.02f, 3.4f, 3.2f, 0.04f); Real.Block(g, Painted("2b3f6e"), new(i % 2 == 1 ? 3.2f : 0, 1.7f, 4.1f), new(3.4f, 3.3f, 0.14f), 0.03f);
        }
        // Lamp posts, each with its pool of light and its streak on the water
        for (int i = 0; i < 10; i++)
        {
            float x = -58 + i * 13; bool cold = i % 4 == 0; string c = cold ? "9fd4ff" : "ff9636"; var post = Group(this, x, -6.4f, -29.6f); Real.Turned(post, Iron, V0, (0.26f, 0), (0.24f, 0.6f), (0.12f, 0.8f), (0.08f, 9.4f)); Rod(post, Iron, new(0, 9.3f, 0), new(0.0f, 9.8f, 1.0f), 0.06f); Real.Block(post, Iron, new(0, 9.82f, 1.3f), new(0.42f, 0.16f, 0.9f), 0.06f); NoShadow(Box(post, Mats.Lamp(c, 9), 0, 9.72f, 1.3f, 0.32f, 0.06f, 0.7f));
            Lamp(new(x, 2.6f, -28), c, 9, 15); Mats.Beam(this, c, 0.13f, new(x, 3.2f, -28.2f), new(x, -6.3f, -28.2f), 7.5f, 0.05f); Mats.Beam(this, c, 0.24f, new(x, -7.9f, -26), new(x, -17, -26), 1.3f, 0.8f);
        }
        // The town on the far shore: dark roofs and a scatter of windows
        var night = Real.Make("concrete", Hex("1a2a34"), 0.05f, 0.4f, Hex("0b141b"), 0.8f, inPlace: true); for (int i = 0; i < 40; i++) Real.Block(this, night, new(-160 + i * 8.2f, -6 + (3 + i * 7 % 9) * 0.5f, -120 - i % 3 * 6), new(R(5, 9), 7 + i * 7 % 9, 6), 0.05f);
        for (int i = 0; i < 110; i++) { int b = i % 40; NoShadow(Box(this, Mats.Lamp(i % 5 == 0 ? "cfe6ff" : "ffb45c", 1.8f), -160 + b * 8.2f + R(-2, 2), -6 + R(0.5f, 6.5f), -116.5f - b % 3 * 6, 0.5f, 0.65f, 0.05f)); }
    }

    // ---------------------------------------------------------------- cranes, a ship, floodlights

    void DockCranes()
    {
        for (int i = 0; i < 4; i++)
        {
            float x = -47 + i * 30, side = i % 2 == 0 ? 1 : -1; var c = Group(this, x, -6.4f, -40 - i % 2 * 5); var m = Painted(i % 2 == 0 ? "7a3a22" : "2a4c5a"); var steel = Group(c, 0, 0, 0);
            void Truss(Vector3 a, Vector3 b, float wide, int bays, float r) { var d = (b - a).Normalized(); var u = d.Cross(Vector3.Back).Normalized() * wide / 2; foreach (int k in Sides) foreach (int z in Sides) Rod(steel, m, a + u * k + new Vector3(0, 0, wide / 2 * z), b + u * k + new Vector3(0, 0, wide / 2 * z), r, n: 6); for (int q = 0; q < bays; q++) { var p0 = a.Lerp(b, q / (float)bays); var p1 = a.Lerp(b, (q + 1f) / bays); int k = q % 2 == 0 ? 1 : -1; foreach (int z in Sides) { var o = new Vector3(0, 0, wide / 2 * z); Rod(steel, m, p0 + u * k + o, p1 - u * k + o, r * 0.55f, n: 5); Rod(steel, m, p1 + u + o, p1 - u + o, r * 0.55f, n: 5); } } }
            foreach (int k in Sides) { Truss(new(3.6f * k, 0.8f, 0), new(3.1f * k, 20, 0), 1.1f, 11, 0.13f); Real.Block(steel, m, new(3.6f * k, 0.45f, 0), new(3.0f, 0.7f, 1.8f), 0.08f); for (int q = -1; q <= 1; q++) Real.Turned(steel, m, new(3.6f * k + q * 0.9f, 0.3f, 0.95f), (0.001f, -0.1f), (0.34f, -0.1f), (0.34f, 0.1f), (0.001f, 0.1f)).RotationDegrees = new(90, 0, 0); }
            Truss(new(-4.2f, 13.5f, 0), new(4.2f, 13.5f, 0), 1.0f, 7, 0.12f); Truss(new(-13f * side, 20.6f, 0), new(21f * side, 20.6f, 0), 1.3f, 22, 0.13f); Truss(new(0, 21, 0), new(0.4f * side, 29, 0), 1.0f, 5, 0.12f);
            foreach (float q in new[] { 9f, 19.5f, -12f }) Rod(steel, m, new(0.4f * side, 28.8f, 0), new(q * side, 21.3f, 0), 0.07f, n: 6); Real.Block(steel, m, new(-10.5f * side, 19.0f, 0), new(4.6f, 2.0f, 2.2f), 0.1f);
            for (int q = 0; q < 26; q++) Real.Block(steel, m, new(4.4f, 1.2f + q * 0.7f, 0.75f), new(0.6f, 0.05f, 0.05f), 0.01f); foreach (int k in Sides) Rod(steel, m, new(4.4f + 0.3f * k, 1, 0.75f), new(4.4f + 0.3f * k, 19.6f, 0.75f), 0.04f, n: 5); Merged(steel, m);
            // The driver's cab, its lit glass, and the load on its lines
            var cab = Group(c, 6.2f * side, 18.6f, 0.4f); Real.Block(cab, Painted("9a948a"), V0, new(2.2f, 1.9f, 1.8f), 0.15f); Box(cab, Mats.Lamp("ffcf86", 2.2f), 0, 0.15f, 0.92f, 1.7f, 1.0f, 0.04f); Box(cab, Iron, 0, 0.15f, 0.95f, 0.07f, 1.0f, 0.04f);
            float lx = 14.5f * side; foreach (int k in Sides) Rod(c, Iron, new(lx + 1.6f * k, 20, 0), new(lx + 1.6f * k, 11.2f, 0), 0.035f, n: 5); Real.Block(c, Painted("d99e18"), new(lx, 11.1f, 0), new(4.6f, 0.35f, 1.6f), 0.06f); SteelBox(c, Painted(Far(DockPaint[(i * 2 + 1) % 7])), new(lx, 9.6f, 0), 5.7f, 2.5f, 2.5f);
            for (int q = 0; q < 4; q++) NoShadow(Box(c, Mats.Lamp("ffe2ae", 7), (-8 + q * 7.5f) * side, 19.8f, 0.8f, 0.6f, 0.16f, 0.2f)); var red = Ball(c, Mats.Lamp("ff3a24", 7), 0.4f * side, 29.4f, 0, 0.24f, 0.24f, 0.24f); NoShadow(red); float ph = i; moving.Add((_, t) => red.Visible = MathF.Sin(t * 2.2f + ph) > -0.3f);
        }
    }

    void DockShip()
    {
        var ship = Group(this, -20, -7.2f, -66); var hull = Real.Make("rust", Hex("7a2a20"), 0.12f, 0.6f, Hex("24100a"), 1, 0.08f, 0.2f, grime: 0.6f); var top = Real.Make("rust", Hex("1f262e"), 0.12f, 0.6f, Hex("2a140c"), 1, 0.08f, 0.2f, grime: 0.6f); var white = Painted("b8b4a8", false);
        // The hull flares towards the bow and curves in under the stern
        Vector3 Side(float u, float v) { float x = -34 + 68 * u, bow = Mathf.SmoothStep(0.80f, 1, u), stern = Mathf.SmoothStep(0.10f, 0, u), y = v * (7.5f + 2.4f * bow); return new(x + bow * v * 5 - stern * v * 1.5f, y, 5.2f * (1 - bow * (1 - 0.35f * v)) * (1 - 0.35f * stern)); }
        Real.Sheet(ship, hull, 60, 4, (u, v) => Side(u, v * 0.45f)); Real.Sheet(ship, top, 60, 5, (u, v) => Side(u, 0.45f + v * 0.55f)); Real.Sheet(ship, white, 60, 1, (u, v) => Side(u, 0.445f + v * 0.02f) + new Vector3(0, 0, 0.03f)); Real.Sheet(ship, top, 60, 2, (u, v) => { var p = Side(u, 1); return p with { Z = Mathf.Lerp(p.Z, -5, v) }; });
        for (int i = 0; i < 6; i++) for (int k = 0; k < 2 + i * 5 % 3; k++) SteelBox(ship, Painted(Far(DockPaint[(i * 5 + k) % 7])), new(-10 + i * 6.0f, 8.8f + k * 2.52f, 2.4f), 5.7f, 2.5f, 2.5f);
        var house = Group(ship, -24, 7.5f, 0); for (int i = 0; i < 4; i++) { Real.Block(house, white, new(0, 1.2f + i * 2.5f, 0), new(11 - i * 1.3f, 2.4f, 8 - i), 0.1f); Real.Block(house, Painted("4a4f55", false), new(0, 2.45f + i * 2.5f, 0.2f), new(11.8f - i * 1.3f, 0.12f, 8.8f - i), 0.04f); for (int k = 0; k < 7 - i; k++) NoShadow(Box(house, (i * 3 + k * 5) % 4 == 0 ? Iron : Mats.Lamp("ffcf86", 2.4f), (k - (6 - i) / 2f) * 1.4f, 1.4f + i * 2.5f, 4.05f - i * 0.5f, 0.7f, 0.7f, 0.06f)); }
        Real.Turned(house, hull, new(-3, 10, -0.5f), (1.3f, 0), (1.15f, 4.4f), (1.25f, 4.5f), (0.9f, 4.5f)); Rod(house, white, new(2, 10, 0), new(2, 17, 0), 0.12f); NoShadow(Ball(house, Mats.Lamp("ffffff", 6), 2, 17.2f, 0, 0.2f, 0.2f, 0.2f)); moving.Add((_, t) => ship.RotationDegrees = new(0, 0, 0.5f * MathF.Sin(t * 0.5f)));
        // The moon behind thin cloud
        NoShadow(Ball(this, Mats.Lamp("d8ecf2", 1.7f), -45, 44, -150, 4.2f, 4.2f, 1));
    }

    void DockFloodlights(StageDef s)
    {
        foreach (int k in Sides)
        {
            float x = (s.Right + 4.8f) * k; var f = Group(this, x, 0, -5.5f); var m = Painted("4a4f55"); var steel = Group(f, 0, 0, 0); foreach (int a in Sides) foreach (int z in Sides) Rod(steel, m, new(0.45f * a, -9, 0.45f * z), new(0.28f * a, 9.2f, 0.28f * z), 0.055f, n: 6);
            for (int i = 0; i < 14; i++) { float y = -8.6f + i * 1.28f, q = Mathf.Lerp(0.45f, 0.28f, (y + 9) / 18); int a = i % 2 == 0 ? 1 : -1; Rod(steel, m, new(q * a, y, q), new(-q * a, y + 1.28f, q), 0.03f, n: 5); Rod(steel, m, new(-q, y, q), new(q, y, q), 0.03f, n: 5); }
            Real.Block(steel, m, new(0, 9.4f, 0.2f), new(3.0f, 0.12f, 0.7f), 0.03f); Merged(steel, m);
            for (int i = 0; i < 6; i++) { var head = Group(f, -1.0f + i % 3 * 1.0f, 9.75f + i / 3 * 0.72f, 0.35f); head.RotationDegrees = new(24, -14 * k, 0); Real.Block(head, Iron, new(0, 0, -0.1f), new(0.78f, 0.56f, 0.26f), 0.06f); NoShadow(Box(head, Mats.Lamp("fff0cc", 9), 0, 0, 0.04f, 0.64f, 0.42f, 0.03f)); }
            Mats.Beam(this, "ffe6b4", 0.17f, new(x, 9.8f, -4.6f), new(x - 11.5f * k, -1.2f, -4.6f), 8.5f, 0.16f); Lamp(new(x - 1.5f * k, 6, -1), "ffe0aa", 4.5f, 12, 0.25f);
        }
    }
}
