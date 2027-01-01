using Godot;
using StanleyCup.Core;
using static StanleyCup.Rig;

namespace StanleyCup;

/// The small things of the dockyard: every stone of the quay, the boats, the fishing gear and the town behind.
public sealed partial class StageView
{
    /// Many copies of one shape, drawn at once. Each has its own place and shade.
    void Many(Node3D to, Mesh mesh, Material m, List<(Transform3D at, Color c)> all, bool shadow = false)
    {
        if (all.Count == 0) return;
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = all.Count };
        for (int i = 0; i < all.Count; i++) { mm.SetInstanceTransform(i, all[i].at); mm.SetInstanceColor(i, all[i].c.SrgbToLinear()); }
        to.AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = m, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off });
    }

    static Mesh Shape(Func<Node3D, MeshInstance3D> make) { var g = new Node3D(); var mesh = make(g).Mesh; g.Free(); return mesh; }
    static Transform3D Put(Vector3 at, float turn = 0, float scale = 1) => new(new Basis(Vector3.Up, turn).Scaled(Vector3.One * scale), at);

    /// The top of the quay: rows of worn granite setts, lower in some places, so that the rain stands between them.
    void DockSetts(StageDef s, float w)
    {
        float Low(float x, float z) => Mathf.SmoothStep(0.58f, 0.70f, Terrain.Layers(x * 0.42f + 3, z * 0.75f, 77, 3));
        var water = Real.Make("skin", Hex("0b141a"), 0.25f, 0.03f, Hex("060b0f"), 0.1f, 0.55f, 0.1f, inPlace: true);
        Real.Sheet(this, water, 2, 2, (u, v) => new(s.Left + 0.04f + u * (w - 0.08f), s.Top - 0.034f, -2.88f + v * 4.8f), shadow: false);
        var mesh = new Mesh[3]; var stones = new List<(Transform3D, Color)>[3];
        for (int i = 0; i < 3; i++) { int k = i; mesh[i] = Shape(g => Real.Block(g, null!, Vector3.Zero, new(0.215f + 0.030f * k, 0.09f, 0.150f), 0.030f)); stones[i] = []; }
        string[] tones = ["7f868a", "6d757b", "8f928f", "5d666d", "87807a", "747c84"]; const float row = 0.163f; int rows = (int)(4.22f / row);
        for (int j = 0; j < rows; j++)
        {
            float z = -2.79f + j * row; if (MathF.Abs(z + 2.25f) < 0.13f || MathF.Abs(z + 1.55f) < 0.13f) continue;      // the crane rails run here
            for (float x = s.Left + 0.06f + (j % 2) * 0.10f; x < s.Right - 0.16f;)
            {
                int k = rng.Next(3); float len = 0.215f + 0.030f * k, at = x + len / 2; x += len + 0.013f; if (at + len / 2 > s.Right - 0.02f) break;
                float low = Low(at, z); var b = Basis.FromEuler(new(R(-0.035f, 0.035f), R(-0.03f, 0.03f), R(-0.03f, 0.03f)));
                stones[k].Add((new(b, new(at, s.Top - 0.045f - 0.006f - R(0, 0.007f) - 0.030f * low, z)), Hex(tones[rng.Next(6)]).Darkened(0.24f + R(0, 0.12f) + 0.20f * low)));
            }
        }
        var granite = Real.Make("concrete", Colors.White, 1.3f, 0.45f, Hex("262c31"), 0.8f, 0.30f, inPlace: true, grime: 0.35f); for (int i = 0; i < 3; i++) Many(this, mesh[i], granite, stones[i]);
        // Long kerb stones along the front, each with its own chips
        var kerb = Real.Make("concrete", Hex("565d61"), 0.9f, 0.6f, Hex("2c3236"), 0.9f, 0.22f, inPlace: true, grime: 0.55f); float X = s.Left + 0.03f; while (X < s.Right - 0.1f) { float len = MathF.Min(R(0.85f, 1.35f), s.Right - 0.03f - X); if (s.Right - X - len < 0.4f) len = s.Right - 0.03f - X; Real.Block(this, kerb, new(X + len / 2, s.Top - 0.095f - R(0, 0.004f), 1.655f), new(len - 0.016f, 0.18f, 0.42f), 0.028f, new(0, R(-0.15f, 0.15f), 0)); X += len; }
        // Iron covers and drains let into the stones, and bolts along the steel edge
        foreach (float f in new[] { 0.27f, 0.71f }) { float x = s.Left + w * f; Real.Turned(this, Iron, new(x, s.Top - 0.02f, -0.72f), (0.34f, -0.02f), (0.34f, 0.008f), (0.30f, 0.010f), (0.295f, 0.004f), (0.001f, 0.004f)); var ribs = Group(this, x, s.Top - 0.012f, -0.72f); for (int i = -3; i <= 3; i++) for (int k = -3; k <= 3; k++) if (i * i + k * k < 11) Real.Block(ribs, null!, new(i * 0.078f, 0, k * 0.078f), new(0.045f, 0.010f, 0.020f), 0.004f, new(0, (i + k) % 2 == 0 ? 45 : -45, 0)); Merged(ribs, Iron); }
        var bolts = new List<(Transform3D, Color)>(); for (float x = s.Left + 0.15f; x < s.Right; x += 0.31f) foreach (float y in new[] { -0.08f, -0.25f }) bolts.Add((Put(new(x, s.Top + y, 2.07f)), Colors.White)); Many(this, Shape(g => { var o = Real.Block(g, null!, Vector3.Zero, new(0.042f, 0.042f, 0.03f), 0.012f); return o; }), Iron, bolts);
    }

    /// Fishing gear at the back of the quay, behind where anybody fights.
    void DockGear(StageDef s, float w)
    {
        float y = s.Top - 0.012f; var rope = Real.Make("canvas", Hex("7d6644"), 3, 0.8f, Hex("4a3820"), 1); var net = Real.Make("canvas", Hex("2f6a63"), 5, 0.9f, Hex("0e2624"), 1.2f); var pale = Real.Make("canvas", Hex("b9b2a0"), 4, 0.8f, Hex("5a5446"), 1); var orange = Painted("d2541c"); var white = Painted("c9c6bb");
        // Lobster pots: a slatted floor, four hoops and netting
        void Pot(Vector3 at, float turn)
        {
            var g = Group(this, at.X, at.Y, at.Z); g.RotationDegrees = new(0, turn, 0); var slats = Group(g); for (int i = 0; i < 7; i++) Real.Block(slats, null!, new(0, 0.02f, -0.19f + i * 0.063f), new(0.72f, 0.022f, 0.042f), 0.005f); Merged(slats, OldWood);
            var hoops = Group(g); Vector3 Arch(float x, float t) { float a = MathF.PI * t; return new(x, 0.03f + 0.30f * MathF.Pow(MathF.Sin(a), 0.7f), -0.20f * MathF.Cos(a)); }
            for (int i = 0; i < 4; i++) for (int k = 0; k < 10; k++) Rod(hoops, null!, Arch(-0.33f + i * 0.22f, k / 10f), Arch(-0.33f + i * 0.22f, (k + 1) / 10f), 0.011f, n: 5); Merged(hoops, OldWood);
            var mesh = Group(g); const int A = 14, B = 12; Vector3 Knot(int i, int k) => Arch(-0.33f + 0.66f * i / A, (k + (i % 2) * 0.5f) / (B + 0.5f)) * new Vector3(1, 0.985f, 0.985f);
            for (int i = 0; i < A; i++) for (int k = 0; k <= B; k++) { Rod(mesh, null!, Knot(i, k), Knot(i + 1, k), 0.0035f, n: 3); int q = i % 2 == 0 ? k - 1 : k + 1; if (q >= 0 && q <= B) Rod(mesh, null!, Knot(i, k), Knot(i + 1, q), 0.0035f, n: 3); } Merged(mesh, net);
        }
        float px = s.Left + w * 0.30f; Pot(new(px, y, -2.52f), 6); Pot(new(px + 0.80f, y, -2.56f), -5); Pot(new(px + 0.38f, y + 0.345f, -2.55f), 3);
        // A heap of net with its floats
        float nx = s.Left + w * 0.62f; Real.Sheet(this, net, 46, 16, (u, v) => { float a = u * MathF.Tau, r = v * (0.56f + 0.10f * MathF.Sin(a * 3 + 1)); float h = 0.34f * MathF.Pow(MathF.Max(0, 1 - v * v), 0.7f) + 0.05f * MathF.Sin(a * 7 + v * 9) * (1 - v) * v * 4 + 0.018f * MathF.Sin(a * 23 + v * 31) * v; return new(nx + MathF.Cos(a) * r, y + MathF.Max(0.006f, h), -2.52f + MathF.Sin(a) * r * 0.52f); });
        for (int i = 0; i < 11; i++) { float a = i * 2.4f, r = 0.16f + 0.036f * i; Ball(this, i % 3 == 0 ? white : orange, nx + MathF.Cos(a) * r, y + 0.37f * (1 - r * r * 2.2f) + 0.02f, -2.52f + MathF.Sin(a) * r * 0.5f, 0.062f, 0.050f, 0.062f); }
        for (int i = 0; i < 5; i++) { int q = i; Sculptor.Pipe(this, pale, [.. Enumerable.Range(0, 8).Select(k => { float a = q * 1.3f + k * 0.22f, r = 0.14f + k * 0.055f; return new Vector3(nx + MathF.Cos(a) * r, y + 0.35f * (1 - r * r * 2.4f) + 0.012f, -2.52f + MathF.Sin(a) * r * 0.52f); })], _ => 0.010f); }
        // Fish boxes with ice, and two traffic cones
        float bx = s.Right - 1.9f; var plastic = Real.Make("leather", Hex("2c5f8a"), 2, 0.2f, Hex("16324a"), 0.6f, 0.2f); var ice = Real.Make("skin", Hex("cfe4ee"), 1.5f, 0.3f, Hex("8fb4c6"), 0.5f, 0.35f);
        for (int i = 0; i < 4; i++) { var b = Group(this, bx + (i % 2) * 0.64f, y + (i / 2) * 0.215f, -2.56f + 0.03f * (i % 2)); b.RotationDegrees = new(0, i * 7 % 9 - 4, 0); var sides = Group(b); foreach (int k in Sides) { Real.Block(sides, null!, new(0, 0.105f, 0.18f * k), new(0.58f, 0.20f, 0.022f), 0.008f); Real.Block(sides, null!, new(0.28f * k, 0.105f, 0), new(0.022f, 0.20f, 0.36f), 0.008f); Real.Block(sides, null!, new(0, 0.20f, 0.188f * k), new(0.61f, 0.026f, 0.03f), 0.008f); for (int q = 0; q < 5; q++) Real.Block(sides, null!, new(-0.22f + q * 0.11f, 0.10f, 0.193f * k), new(0.014f, 0.17f, 0.012f), 0.004f); } Real.Block(sides, null!, new(0, 0.015f, 0), new(0.57f, 0.02f, 0.36f), 0.006f); Merged(sides, i % 3 == 0 ? white : plastic);
            if (i >= 2) { var lumps = new List<(Transform3D, Color)>(); for (int q = 0; q < 110; q++) lumps.Add((new(Basis.FromEuler(new(R(0, 6), R(0, 6), R(0, 6))).Scaled(Vector3.One * R(0.6f, 1.3f)), new(R(-0.25f, 0.25f), 0.165f + R(0, 0.035f), R(-0.155f, 0.155f))), Colors.White)); Many(b, Shape(g => Real.Block(g, null!, Vector3.Zero, new(0.045f, 0.034f, 0.040f), 0.008f)), ice, lumps); } }
        foreach (float f in new[] { 0.475f, 0.865f }) { float x = s.Left + w * f; Real.Block(this, Painted("1d2024"), new(x, y + 0.015f, -2.62f), new(0.32f, 0.03f, 0.32f), 0.01f); Real.Turned(this, orange, new(x, y + 0.03f, -2.62f), (0.13f, 0), (0.098f, 0.15f), (0.098f, 0.15f)); Real.Turned(this, white, new(x, y + 0.18f, -2.62f), (0.099f, 0), (0.066f, 0.14f)); Real.Turned(this, orange, new(x, y + 0.32f, -2.62f), (0.065f, 0), (0.034f, 0.14f), (0.001f, 0.145f)); }
        // A chain hung between short posts along the back edge
        int posts = (int)(w / 2.0f); var link = Shape(g => { var t = Group(g); foreach (int a in Sides) Rod(t, null!, new(-0.030f, 0.014f * a, 0), new(0.030f, 0.014f * a, 0), 0.0075f, n: 5); foreach (int a in Sides) Rod(t, null!, new(0.030f * a, -0.016f, 0), new(0.030f * a, 0.016f, 0), 0.0075f, n: 5); return Merged(t, null!); }); var links = new List<(Transform3D, Color)>();
        for (int i = 0; i <= posts; i++)
        {
            float x0 = s.Left + 0.15f + i * (w - 0.3f) / posts, x1 = x0 + (w - 0.3f) / posts; Real.Turned(this, Iron, new(x0, y, -2.84f), (0.075f, 0), (0.075f, 0.02f), (0.036f, 0.035f), (0.032f, 0.66f), (0.052f, 0.68f), (0.055f, 0.73f), (0.001f, 0.775f)); if (i == posts) break;
            Vector3 At(float t) => new(Mathf.Lerp(x0, x1, t), y + 0.64f - 0.26f * 4 * t * (1 - t), -2.84f); int n = 38; for (int k = 0; k < n; k++) { var a = At(k / (float)n); var d = (At((k + 1f) / n) - a).Normalized(); links.Add((new(new Basis(Vector3.Back, MathF.Atan2(d.Y, d.X)) * new Basis(Vector3.Right, k % 2 * MathF.PI / 2), a), Colors.White)); }
        }
        Many(this, link, Iron, links);
    }

    /// Fishing boats tied up behind the quay. Their masts, ropes and lights fill the middle distance with fine lines.
    void DockBoats()
    {
        (float x, float z, string hull, int way)[] fleet = wide > 1.2f ? [(-17, -12.5f, "1f4f72", 1), (-5.5f, -15.5f, "7a2a20", -1), (7, -12.8f, "2f5a3c", 1), (19, -15, "20262e", -1)] : [(-11.5f, -12.5f, "1f4f72", 1), (1.8f, -16f, "7a2a20", -1), (12.5f, -12.8f, "2f5a3c", 1)];
        int turn = 0;
        foreach (var (x, z, colour, way) in fleet)
        {
            var b = Group(this, x, -7.4f, z); b.Scale = new(way, 1, 1); float ph = turn++ * 1.7f; var home = b.Position; moving.Add((_, t) => { b.Position = home + new Vector3(0, 0.07f * MathF.Sin(t * 0.8f + ph), 0); b.Rotation = new(0.012f * MathF.Sin(t * 0.6f + ph), 0, 0.014f * MathF.Sin(t * 0.7f + ph * 2)); });
            var hull = Painted(colour, false); var cream = Painted("cfc8b6", false); var dark = Painted("2a2f35", false); var varnish = Real.Make("wood", Hex("7a4a26"), 1.2f, 0.5f, Hex("2c180c"), 1, 0.25f);
            Vector3 Skin(float u, float v, int k) { float bow = Mathf.SmoothStep(0.55f, 1, u), top = 2.5f + 1.5f * bow * bow + 0.3f * (1 - u) * (1 - u); return new(-4.6f + 9.0f * u + 0.9f * bow * v, v * top, k * 1.75f * (1 - bow * bow * (1 - 0.18f * v)) * (0.72f + 0.28f * MathF.Pow(v, 0.5f))); }
            foreach (int k in Sides) { Real.Sheet(b, hull, 40, 8, (u, v) => Skin(u, v * 0.86f, k)); Real.Sheet(b, cream, 40, 2, (u, v) => Skin(u, 0.86f + v * 0.14f, k)); Sculptor.Pipe(b, varnish, [.. Enumerable.Range(0, 21).Select(i => Skin(i / 20f, 1, k) + new Vector3(0, 0.03f, 0))], _ => 0.07f); }
            Real.Sheet(b, hull, 2, 4, (u, v) => { var p = Skin(0, v, 1); return p with { Z = p.Z * (u * 2 - 1) }; }); Real.Sheet(b, varnish, 30, 2, (u, v) => { var p = Skin(u, 0.78f, 1); return p with { Z = p.Z * (v * 2 - 1) }; });
            // The wheelhouse
            var house = Group(b, 0.6f, 2.3f, 0); Real.Block(house, cream, new(0, 1.1f, 0), new(2.5f, 2.3f, 2.1f), 0.12f); Real.Block(house, dark, new(0.05f, 2.33f, 0), new(3.0f, 0.13f, 2.5f), 0.05f); Real.Block(house, varnish, new(0, 0.30f, 0), new(2.56f, 0.10f, 2.16f), 0.03f); var lit = Mats.Lamp("ffca80", 1.7f);
            for (int i = 0; i < 3; i++) { Real.Block(house, varnish, new(-0.78f + i * 0.78f, 1.45f, 1.05f), new(0.66f, 0.80f, 0.06f), 0.05f); NoShadow(Box(house, lit, -0.78f + i * 0.78f, 1.45f, 1.085f, 0.52f, 0.66f, 0.02f)); Box(house, varnish, -0.78f + i * 0.78f, 1.45f, 1.10f, 0.03f, 0.66f, 0.02f); }
            Real.Turned(house, dark, new(-0.7f, 2.4f, 0), (0.20f, 0), (0.20f, 0.9f), (0.25f, 0.92f), (0.25f, 1.0f), (0.15f, 1.0f)); var radar = Group(house, 0.5f, 2.95f, 0); Real.Turned(radar, cream, Vector3.Zero, (0.10f, -0.6f), (0.07f, 0f)); Real.Block(radar, cream, new(0, 0.06f, 0), new(1.1f, 0.12f, 0.12f), 0.04f); moving.Add((_, t) => radar.Rotation = new(0, t * 1.9f, 0));
            // Masts, booms and rigging
            var spars = Group(b); Rod(spars, null!, new(-1.2f, 2, 0), new(-1.2f, 10.2f, 0), 0.10f, 0.05f); Rod(spars, null!, new(3.1f, 2.4f, 0), new(3.1f, 8.4f, 0), 0.085f, 0.045f); Rod(spars, null!, new(-1.2f, 4.9f, 0), new(-4.9f, 7.6f, 0), 0.07f, 0.04f); Rod(spars, null!, new(-4.3f, 2.3f, 1.25f), new(-4.3f, 6.0f, 0.95f), 0.08f); Rod(spars, null!, new(-4.3f, 2.3f, -1.25f), new(-4.3f, 6.0f, -0.95f), 0.08f); Rod(spars, null!, new(-4.3f, 6.0f, 1.05f), new(-4.3f, 6.0f, -1.05f), 0.08f); Merged(spars, varnish);
            var lines = Group(b); void Line(Vector3 p, Vector3 q, float sag = 0.15f) { Vector3 last = p; for (int i = 1; i <= 8; i++) { float t = i / 8f; var at = p.Lerp(q, t) - new Vector3(0, sag * 4 * t * (1 - t), 0); Rod(lines, null!, last, at, 0.017f, n: 4); last = at; } }
            Line(new(-1.2f, 10, 0), new(4.9f, 4.1f, 0)); Line(new(-1.2f, 10, 0), new(-4.9f, 7.6f, 0)); Line(new(3.1f, 8.3f, 0), new(-1.2f, 9.8f, 0), 0.3f); Line(new(3.1f, 8.3f, 0), new(5.0f, 4.1f, 0)); Line(new(-4.9f, 7.6f, 0), new(-4.4f, 2.6f, 0), 0.02f);
            foreach (int k in Sides) { foreach (float q in new[] { -0.5f, 0.0f, 0.5f }) { Line(new(-1.2f, 9.4f, 0), new(-1.2f + q, 2.7f, 1.6f * k), 0.02f); } for (int i = 1; i < 11; i++) { float t = i / 12f; Line(new(-1.2f - 0.5f * t, 9.4f - 6.7f * t, 1.6f * k * t), new(-1.2f + 0.5f * t, 9.4f - 6.7f * t, 1.6f * k * t), 0); } Line(new(3.1f, 8.0f, 0), new(3.0f, 3.2f, 1.4f * k), 0.02f); }
            Merged(lines, Iron);
            // The net on its drum, old tyres over the side, lights
            Real.Turned(b, Real.Make("canvas", Hex("2f6a63"), 4, 1, Hex("0e2624"), 1.2f), new(-3.4f, 3.0f, 0.95f), (0.001f, 0), (0.62f, 0), (0.62f, -0.06f), (0.46f, -0.1f), (0.52f, -0.6f), (0.50f, -1.2f), (0.46f, -1.8f), (0.62f, -1.84f), (0.62f, -1.9f), (0.001f, -1.9f)).RotationDegrees = new(90, 0, 0);
            for (int i = 0; i < 4; i++) { var p = Skin(0.10f + i * 0.17f, 0.72f, 1); var ty = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 0.17f, OuterRadius = 0.36f }, MaterialOverride = dark, Position = p + new Vector3(0, 0, 0.1f), RotationDegrees = new(90, 0, 0) }; b.AddChild(ty); }
            foreach (var (at, c, big) in new[] { (new Vector3(-1.2f, 10.3f, 0), "fff2d8", 0.10f), (new Vector3(-4.3f, 6.1f, 0.9f), "ffd9a0", 0.13f), (new Vector3(-4.3f, 6.1f, -0.9f), "ffd9a0", 0.13f), (new Vector3(1.9f, 4.9f, 1.15f), way > 0 ? "40e07a" : "ff4030", 0.07f) }) NoShadow(Ball(b, Mats.Lamp(c, 6), at.X, at.Y, at.Z, big, big, big));
            Lamp(new(x - 3.4f * way, -1.6f, z + 1.6f), "ffcf90", 3.2f, 6.5f, 0.2f);
        }
    }

    /// Small bulbs strung between masts at the back of the quay.
    void DockBulbs(StageDef s, float w)
    {
        int spans = wide > 1.2f ? 4 : 3; float z = -4.2f, h = 6.6f; var wire = Group(this); var caps = new List<(Transform3D, Color)>(); var glass = new List<(Transform3D, Color)>();
        for (int i = 0; i <= spans; i++) { float x = s.Left - 0.6f + i * (w + 1.2f) / spans; Real.Turned(this, Iron, new(x, -8, z), (0.11f, 0), (0.09f, 8.2f), (0.05f, h + 8), (0.07f, h + 8.02f), (0.001f, h + 8.1f)); if (i == spans) break;
            float x1 = x + (w + 1.2f) / spans; Vector3 At(float t) => new(Mathf.Lerp(x, x1, t), h - 1.15f * 4 * t * (1 - t), z); const int N = 24; for (int k = 0; k < N; k++) { Rod(wire, null!, At(k / (float)N), At((k + 1f) / N), 0.010f, n: 4); if (k % 2 == 1) { var p = At(k / (float)N); caps.Add((Put(p), Colors.White)); glass.Add((Put(p - new Vector3(0, 0.125f, 0)), Colors.White)); } }
            Lamp(new((x + x1) / 2, h - 1.3f, z + 0.3f), "ffbe74", 1.5f, 7, 0.5f); }
        Merged(wire, Iron); Many(this, Shape(g => Real.Turned(g, null!, Vector3.Zero, (0.001f, 0), (0.026f, 0), (0.030f, -0.07f), (0.001f, -0.07f))), Iron, caps); Many(this, Shape(g => Real.Turned(g, null!, Vector3.Zero, (0.001f, 0.055f), (0.026f, 0.05f), (0.045f, 0.01f), (0.045f, -0.015f), (0.028f, -0.045f), (0.001f, -0.055f))), Mats.Lamp("ffc780", 4.2f), glass);
    }

    /// The harbour town across the water: narrow gabled houses, chimneys, a church and hundreds of windows.
    void DockTown()
    {
        string[] walls = ["3a4650", "4a4440", "35424a", "514a42", "2f3c46"]; var roof = Real.Make("tiles", Hex("2c3640"), 0.10f, 0.8f, Hex("10161c"), 1, 0.1f); var groups = walls.Select(_ => Group(this)).ToArray(); var roofs = Group(this); var panes = new List<(Transform3D, Color)>(); var frames = new List<(Transform3D, Color)>();
        for (int line = 0; line < 3; line++) for (float x = -96 + line * 3; x < 96;)
        {
            float wd = R(3.6f, 6.2f), h = R(5.5f, 10.5f) + line * 2.6f, rise = wd * R(0.55f, 0.85f), z = -74 - line * 9 + R(-1, 1), y = -7, c = x + wd / 2; int k = rng.Next(walls.Length); var g = groups[k]; x += wd + (rng.Next(6) == 0 ? R(1, 3) : 0.05f);
            Real.Block(g, null!, new(c, y + h / 2, z), new(wd, h, 6), 0.05f); Real.Sheet(g, null!, 2, 2, (u, v) => new(c + (u - 0.5f) * wd * (1 - v), y + h + v * rise, z + 2.98f)); foreach (int q in Sides) Real.Sheet(roofs, null!, 2, 2, (u, v) => new(c + q * v * (wd / 2 + 0.3f), y + h + rise + 0.08f - v * (rise + rise * 0.6f / wd), z + 3.25f - u * 6.5f));
            float cx = c + wd * 0.28f * (rng.Next(2) * 2 - 1); Real.Block(g, null!, new(cx, y + h + rise * 0.72f, z + R(-1, 1.5f)), new(0.7f, rise * 1.1f, 0.6f), 0.04f);
            int cols = wd > 5 ? 3 : 2, rows = (int)((h - 1.2f) / 2.2f); for (int a = 0; a < cols; a++) for (int b = 0; b < rows; b++) { var at = new Vector3(c + (a - (cols - 1) / 2f) * wd / (cols + 0.4f), y + 2.0f + b * 2.2f, z + 3.03f); frames.Add((Put(at), Colors.White)); if (rng.NextDouble() < 0.36) panes.Add((Put(at + new Vector3(0, 0, 0.06f)), Hex(new[] { "ffb75e", "ffcf8e", "ff9d48", "cfe2ff" }[rng.Next(4)]) * R(0.55f, 1.0f))); }
            if (rng.Next(3) == 0) panes.Add((Put(new(c, y + h + rise * 0.38f, z + 3.05f), 0, 0.7f), Hex("ffc078")));
        }
        // The church on the hill
        var ch = groups[1]; Real.Block(ch, null!, new(24, 6, -104), new(6, 27, 6), 0.1f); foreach (int q in Sides) foreach (int r in Sides) Real.Block(ch, null!, new(24 + 2.7f * q, 20.2f, -104 + 2.7f * r), new(0.7f, 2.4f, 0.7f), 0.1f); Real.Sheet(roofs, null!, 8, 6, (u, v) => { float a = u * MathF.Tau + MathF.PI / 8, r = 3.6f * (1 - v); return new(24 + MathF.Cos(a) * r, 19.5f + v * 15, -104 + MathF.Sin(a) * r); }); panes.Add((Put(new(24, 15, -100.9f), 0, 1.9f), Hex("ffd9a0")));
        for (int i = 0; i < walls.Length; i++) NoShadow(Merged(groups[i], Real.Make("plaster", Hex(walls[i]), 0.12f, 0.6f, Hex("161c22"), 1, inPlace: true, grime: 0.4f))); NoShadow(Merged(roofs, roof));
        var window = new BoxMesh { Size = new(0.85f, 1.25f, 0.05f) }; Many(this, new BoxMesh { Size = new(1.05f, 1.45f, 0.08f) }, Real.Make("steel", Hex("141b22"), 0.5f, 0.1f, null, 0.5f, 0.2f), frames);
        var glow = Mats.Lamp("ffffff", 1.5f); glow.VertexColorUseAsAlbedo = true; glow.VertexColorIsSrgb = false; Many(this, window, glow, panes);
        // A hill behind it all, with a few far lights
        Real.Sheet(this, Real.Make("turf", Hex("16242c"), 0.05f, 0.5f, Hex("0a1218"), 0.8f, inPlace: true), 60, 6, (u, v) => { float x = -190 + u * 380; return new(x, -8 + v * (15 + 9 * Terrain.Layers(x * 0.018f, 3, 91, 4) + 8 * MathF.Exp(-MathF.Pow((x - 30) / 45, 2))), -108 - v * 40); }, shadow: false);
    }
}
