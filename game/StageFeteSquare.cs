using Godot;
using StanleyCup.Core;
using static StanleyCup.Rig;

namespace StanleyCup;

/// The ground of the village fête: an old stone terrace in front of the square, laid stone by stone.
public sealed partial class StageView
{
    /// Pieces that share a material, gathered while building and drawn as one mesh at the end.
    sealed class Heap(Node3D root)
    {
        readonly Dictionary<Material, Node3D> parts = [];
        public Node3D On(Material m) { if (!parts.TryGetValue(m, out var g)) parts[m] = g = Group(root); return g; }
        public Node3D On(Material m, Vector3 at, float turn = 0) { var g = Group(On(m), at.X, at.Y, at.Z); g.RotationDegrees = new(0, turn, 0); return g; }
        public void Done(bool shadow) { foreach (var (m, g) in parts) { if (g.GetChildCount() == 0) continue; var one = Merged(g, m); if (!shadow) NoShadow(one); } }
    }

    /// A plain box, for small things far from the camera.
    static MeshInstance3D Slab(Node3D to, Vector3 at, Vector3 size, Vector3 turn = default)
    {
        var a = new BoxMesh { Size = size }.GetMeshArrays(); int n = a[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length; a[(int)Mesh.ArrayType.Tangent] = default; a[(int)Mesh.ArrayType.TexUV] = new Vector2[n]; a[(int)Mesh.ArrayType.Color] = Enumerable.Repeat(Colors.White, n).ToArray();
        var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); var o = new MeshInstance3D { Mesh = mesh, Position = at, RotationDegrees = turn }; to.AddChild(o); return o;
    }

    /// The worn top of a cobble: domed, with soft corners.
    static Mesh Cobble(float w, float d, float h) => Shape(g => Real.Sheet(g, null!, 6, 6, (u, v) => { float x = u * 2 - 1, z = v * 2 - 1, r = MathF.Pow(MathF.Pow(MathF.Abs(x), 7) + MathF.Pow(MathF.Abs(z), 7), 1 / 7f), k = 1 - 0.08f * x * x * z * z; return new(x * w / 2 * k, -h * (0.16f * r * r + 0.84f * MathF.Pow(MathF.Min(1, r), 9)), z * d / 2 * k); }));

    void FeteNew(StageDef s)
    {
        FeteLight(); float w = s.Right - s.Left, cx = (s.Left + s.Right) / 2;
        Done("light"); FeteCobbles(s, w); Done("setts"); FeteWall(s, w, cx); Done("wall"); FeteGear(s, w); Done("gear"); FeteStrings(); Done("strings"); FeteSquare(s);
        // Dust in the low sun
        for (int i = 0; i < 60; i++) { var f = Ball(this, Mats.Lamp("ffd890", 1.5f), R(-14, 14) * wide, R(-1, 8), R(-6, 2.0f), 0.011f, 0.011f, 0.011f); NoShadow(f); float ph = R(0, 6), v = R(0.1f, 0.35f); var home = f.Position; moving.Add((_, t) => f.Position = home + new Vector3(MathF.Sin(t * v + ph) * 1.4f, MathF.Sin(t * v * 1.7f + ph) * 0.8f, 0)); }
    }

    static readonly string[] Warm = ["b3a48c", "9c9080", "c2b295", "938a7c", "b8a98d", "a79a86"];

    /// Small square setts laid in arcs, as in French market places, with sand and moss in the joints.
    void FeteCobbles(StageDef s, float w)
    {
        var bed = Real.Make("soil", Colors.White, 0.8f, 0.8f, Hex("2a2218"), 1, inPlace: true);
        float Moss(float x, float z) => Mathf.SmoothStep(0.50f, 0.70f, Terrain.Layers(x * 0.5f + 7, z * 0.8f, 61, 3) + 0.16f * Mathf.SmoothStep(-1.4f, -2.8f, z));
        Real.Sheet(this, bed, (int)(w * 3), 12, (u, v) => new(s.Left + 0.03f + u * (w - 0.06f), s.Top - 0.030f, -2.95f + v * 4.66f), (u, v) => Hex("6b5c46").Lerp(Hex("4f5f2a"), Moss(s.Left + u * w, -2.95f + v * 4.66f)), shadow: false);
        const float size = 0.150f, span = 1.68f, back = -2.92f, front = 1.42f; var mesh = new Mesh[3]; var stones = new List<(Transform3D, Color)>[3]; for (int i = 0; i < 3; i++) { mesh[i] = Cobble(size - 0.009f + 0.005f * (i - 1), size - 0.008f, 0.040f); stones[i] = []; }
        int cols = (int)MathF.Ceiling(w / span); float wide1 = w / cols, rad = wide1 * 0.78f, reach = MathF.Asin(wide1 / 2 / rad);
        for (int c = 0; c < cols; c++) for (float z0 = back - 0.7f; z0 < front + 0.1f; z0 += size)
        {
            int n = (int)MathF.Round(2 * reach * rad / size); for (int i = 0; i < n; i++)
            {
                float a = -reach + (i + 0.5f) * 2 * reach / n, x = s.Left + (c + 0.5f) * wide1 + MathF.Sin(a) * rad, z = z0 + rad * (1 - MathF.Cos(a)); if (z < back || z > front || x < s.Left + 0.08f || x > s.Right - 0.08f) continue;
                float moss = Moss(x, z), worn = Terrain.Layers(x * 0.35f, z * 0.6f + 4, 71, 3); var b = Basis.FromEuler(new(R(-0.05f, 0.05f), -a + R(-0.05f, 0.05f), R(-0.05f, 0.05f)));
                stones[rng.Next(3)].Add((new(b, new(x, s.Top - 0.004f - R(0, 0.010f) - 0.008f * moss, z)), Hex(Warm[rng.Next(6)]).Darkened(0.10f + R(0, 0.13f) + 0.22f * (0.6f - worn)).Lerp(Hex("55602f"), 0.30f * moss)));
            }
        }
        var rock = Real.Make("concrete", Colors.White, 1.6f, 0.6f, Hex("5a4d3c"), 0.8f, 0.12f, inPlace: true, grime: 0.28f); for (int i = 0; i < 3; i++) Many(this, mesh[i], rock, stones[i]);
        // Long stones along the front edge, each worn in its own way
        var kerb = Real.Make("concrete", Hex("a3947a"), 0.9f, 0.7f, Hex("54483a"), 1, 0.06f, inPlace: true, grime: 0.45f); float X = s.Left - 0.02f; while (X < s.Right - 0.1f) { float len = MathF.Min(R(0.7f, 1.25f), s.Right + 0.02f - X); if (s.Right - X - len < 0.4f) len = s.Right + 0.02f - X; Real.Block(this, kerb, new(X + len / 2, s.Top - 0.115f - R(0, 0.005f), 1.78f), new(len - 0.014f, 0.22f, 0.64f), 0.045f, new(0, R(-0.3f, 0.3f), 0)); X += len; }
        // Grass where nobody treads, and a little in the joints
        void Blades(float per, float z0, float z1, float low, float tall, int seed) => FineGrass((int)(w * per), q => { float x = s.Left + 0.08f + (float)q.NextDouble() * (w - 0.16f), z = z0 + (z1 - z0) * (float)q.NextDouble(); return (new(x, s.Top - 0.03f, z), (low + tall * (float)q.NextDouble()) * Mathf.Clamp(Moss(x, z) * 1.5f - 0.15f, 0.02f, 1.2f)); }, Hex("3c5a1e"), Hex("8a9c42"), seed);
        Blades(260, -2.95f, -2.1f, 0.10f, 0.22f, 6); Blades(210, -2.1f, 1.4f, 0.02f, 0.05f, 7);
        // Leaves, straw and paper left over from the afternoon
        Real.Leaves(this, (int)(w * 9), q => (new(s.Left + 0.3f + (float)q.NextDouble() * (w - 0.6f), s.Top + 0.012f, -2.6f + 4.1f * MathF.Pow((float)q.NextDouble(), 1.5f)), Vector3.Up * 3, 0.05f + 0.05f * (float)q.NextDouble(), Hex(q.Next(4) switch { 0 => "9c5e28", 1 => "b98432", 2 => "7c4a24", _ => "6d7434" })), 12, 0.2f, false);
        string[] paper = ["b8423a", "d9a63a", "4a77a8", "e2d8c2", "5d9160"]; var bits = new List<(Transform3D, Color)>(); for (int i = 0; i < (int)(w * 22); i++) bits.Add((new(Basis.FromEuler(new(R(-0.3f, 0.3f), R(0, 6), R(-0.3f, 0.3f))), new(s.Left + 0.2f + R(0, w - 0.4f), s.Top + 0.010f, R(-2.7f, 1.6f))), Hex(paper[rng.Next(5)]).Darkened(0.12f)));
        Many(this, Shape(g => Slab(g, Vector3.Zero, new(0.030f, 0.003f, 0.022f))), Real.Make("cotton", Colors.White, 2, 0.2f, null, 0.4f), bits);
    }

    /// The front of the terrace: courses of limestone, with swags of green, small bulbs and ivy. It stands on old vaults.
    void FeteWall(StageDef s, float w, float cx)
    {
        var mortar = Real.Make("soil", Hex("6d604c"), 0.7f, 0.8f, Hex("2c241a"), 1, inPlace: true); float foot = s.Bottom; var masonry = Real.Make("concrete", Colors.White, 0.9f, 1.0f, Hex("463a2c"), 1.1f, inPlace: true, grime: 0.40f); string[] tones = ["a8987c", "978870", "b5a587", "8a7c66", "a0907a", "9b8260"];
        Real.Block(this, mortar, new(cx, (s.Top - 0.2f + foot) / 2, -0.55f), new(w - 0.16f, s.Top - 0.2f - foot, 4.66f), 0.03f);
        var unit = Enumerable.Range(0, 3).Select(i => Shape(g => Real.Block(g, null!, Vector3.Zero, new(0.34f + 0.16f * i, 0.25f, 0.24f), 0.045f))).ToArray(); var laid = new List<(Transform3D, Color)>[] { [], [], [] }; float y = s.Top - 0.235f;
        while (y > foot + 0.05f)
        {
            float tall = MathF.Min(R(0.19f, 0.30f), y - foot); if (y - foot - tall < 0.14f) tall = y - foot; float deep = (s.Top - y) / (s.Top - foot);
            void Row(float from, float to, Func<float, Vector3> at, bool side) { float q = from + R(-0.2f, 0); while (q < to - 0.02f) { int k = rng.Next(3); float len = (0.34f + 0.16f * k) * R(0.85f, 1.2f); float a = MathF.Max(q, from), b = MathF.Min(q + len, to); q += len; if (b - a < 0.06f) continue; var c = Hex(tones[rng.Next(6)]).Darkened(R(0, 0.16f) + 0.18f * deep); var turn = new Basis(Vector3.Up, side ? MathF.PI / 2 : 0) * Basis.FromEuler(new(R(-0.02f, 0.02f), R(-0.03f, 0.03f), R(-0.012f, 0.012f))); laid[k].Add((new(turn * Basis.FromScale(new((b - a - 0.016f) / (0.34f + 0.16f * k), (tall - 0.016f) / 0.25f, 1)), at((a + b) / 2) + new Vector3(0, y - tall / 2, 0)), c)); } }
            Row(s.Left, s.Right, x => new(x, 0, 1.78f + R(-0.015f, 0.025f)), false); foreach (int k in Sides) Row(-2.85f, 1.86f, z => new((k < 0 ? s.Left + 0.12f : s.Right - 0.12f) + R(-0.02f, 0.01f) * k, 0, z), true); y -= tall;
        }
        for (int i = 0; i < 3; i++) Many(this, unit[i], masonry, laid[i], true);
        // Vaults: piers that go down into the shade, with arches between them, well behind the fight
        int bays = (int)MathF.Round(w / 4.2f); var dark = Real.Make("stone", Hex("8d7d64"), 0.42f, 1, Hex("2e261c"), 1, inPlace: true, grime: 0.5f); float bay = (w - 1.6f) / bays;
        for (int i = 0; i <= bays; i++) { float x = s.Left + 0.8f + i * bay; Real.Block(this, dark, new(x, foot - 4.6f, -2.0f), new(0.95f, 9.2f, 1.1f), 0.08f); Real.Block(this, masonry, new(x, foot - 1.45f, -2.0f), new(1.15f, 0.18f, 1.3f), 0.04f); if (i == bays) break; const int N = 13; var arch = new List<(Transform3D, Color)>(); for (int k = 0; k < N; k++) { float a = MathF.PI * (k + 0.5f) / N, r = (bay - 0.95f) / 2 + 0.14f; arch.Add((new(new Basis(Vector3.Back, a - MathF.PI / 2), new(x + bay / 2 - MathF.Cos(MathF.PI - a) * -r, foot - 1.35f + MathF.Sin(a) * 1.25f, -1.45f)), Hex(tones[k % 6]).Darkened(0.25f))); } Many(this, unit[0], masonry, arch); }
        // Swags between iron rings, with a few bulbs
        int swags = (int)MathF.Round(w / 2.1f); float step = (w - 0.9f) / swags; var green = new List<(Vector3, float)>(); var bulbs = new List<(Transform3D, Color)>(); Vector3 On(int i, float t) => new(s.Left + 0.45f + (i + t) * step, s.Top - 0.42f - 0.42f * 4 * t * (1 - t), 1.97f);
        for (int i = 0; i <= swags; i++) { var at = On(i, 0); AddChild(new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 0.045f, OuterRadius = 0.07f }, MaterialOverride = Iron, Position = at + new Vector3(0, 0.05f, -0.01f), RotationDegrees = new(90, 0, 0) }); if (i == swags) break; for (int k = 0; k <= 40; k++) green.Add((On(i, k / 40f), k / 40f)); for (int k = 1; k < 8; k++) bulbs.Add((Put(On(i, k / 8f) + new Vector3(0, -0.06f, 0.07f)), Colors.White)); }
        Real.Leaves(this, green.Count * 13, q => { var (at, t) = green[q.Next(green.Count)]; float a = (float)q.NextDouble() * 6.28f, r = 0.075f * MathF.Sqrt((float)q.NextDouble()); return (at + new Vector3(0, MathF.Sin(a) * r, MathF.Cos(a) * r * 0.7f), new(MathF.Cos(a), MathF.Sin(a), 0.9f), 0.075f, q.Next(11) == 0 ? Hex(q.Next(2) == 0 ? "c9414a" : "e8d9b4") : Hex("3a5524").Lerp(Hex("76863a"), (float)q.NextDouble())); }, 31, 0.3f, false);
        Many(this, Shape(g => Real.Turned(g, null!, Vector3.Zero, (0.001f, 0.03f), (0.022f, 0.02f), (0.026f, 0), (0.016f, -0.025f), (0.001f, -0.03f))), Mats.Lamp("ffc070", 3.6f), bulbs);
        // Ivy that has found the corners and some of the joints
        foreach (float f in new[] { 0.02f, 0.36f, 0.81f, 0.97f }) { float x0 = s.Left + w * f; int sd = (int)(f * 100); Real.Leaves(this, 420, q => { float t = (float)q.NextDouble(), a = ((float)q.NextDouble() + (float)q.NextDouble() - 1) * (0.75f - 0.45f * t); return (new(Mathf.Clamp(x0 + a + 0.18f * MathF.Sin(t * 7 + sd), s.Left, s.Right), s.Top - 0.22f - t * 2.0f, 1.93f + 0.05f * (float)q.NextDouble()), new(0, 0.3f, 1), 0.10f + 0.05f * (float)q.NextDouble(), Hex("33481f").Lerp(Hex("7d8238"), (float)q.NextDouble())); }, 70 + sd, 0.3f, false); }
    }

    /// Flower pots, barrels, baskets and a bicycle at the back of the terrace, behind where anybody fights.
    void FeteGear(StageDef s, float w)
    {
        float y = s.Top - 0.01f; var clay = Real.Make("plaster", Hex("a85a38"), 1.2f, 0.5f, Hex("4e2414"), 1); var h = new Heap(this); var wicker = Real.Make("canvas", Hex("a47a44"), 6, 1.2f, Hex("3f2812"), 1.3f); string[] bloom = ["c8323c", "d8809c", "e6dcc6", "c8323c", "8a5fb0"];
        void Pot(float x, float z, float size, int k) { Real.Turned(h.On(clay), null!, new(x, y, z), (0.001f, 0), (0.15f * size, 0), (0.21f * size, 0.27f * size), (0.24f * size, 0.27f * size), (0.24f * size, 0.34f * size), (0.20f * size, 0.34f * size), (0.19f * size, 0.30f * size), (0.001f, 0.30f * size)); Real.Leaves(this, 230, q => { var d = new Vector3((float)q.NextDouble() - 0.5f, (float)q.NextDouble() - 0.3f, (float)q.NextDouble() - 0.5f).Normalized(); return (new Vector3(x, y + 0.50f * size, z) + d * 0.26f * size * (0.55f + 0.5f * (float)q.NextDouble()), d, 0.095f * size, q.Next(5) < 2 && d.Y > -0.2f ? Hex(bloom[k % 5]) : Hex("35511f").Lerp(Hex("6c8434"), (float)q.NextDouble())); }, 90 + k, 0.4f, false); }
        float[] pots = [0.03f, 0.075f, 0.29f, 0.335f, 0.68f, 0.72f, 0.93f, 0.97f]; for (int i = 0; i < pots.Length; i++) Pot(s.Left + w * pots[i], -2.66f + 0.07f * (i % 2), i % 3 == 0 ? 1.15f : 0.9f, i);
        // Wine barrels with iron hoops, staves and all
        void Barrel(Vector3 at, bool lying, float turn)
        {
            var g = h.On(DarkWood, at, turn); var i = h.On(Iron, at, turn); if (lying) { g.RotationDegrees = new(90, turn, 0); i.RotationDegrees = new(90, turn, 0); }
            float Belly(float v) => 0.25f + 0.07f * MathF.Sin(MathF.PI * v); Real.Sheet(g, null!, 96, 10, (u, v) => { float a = -u * MathF.Tau, r = Belly(v) - (u * 24 % 1 < 0.12f ? 0.007f : 0); return new(MathF.Cos(a) * r, v * 0.84f, MathF.Sin(a) * r); }); foreach (float e in new[] { 0.03f, 0.80f }) Real.Turned(g, null!, new(0, e, 0), (0.001f, 0), (0.245f, 0), (0.245f, 0.006f), (0.001f, 0.006f));
            foreach (float v in new[] { 0.05f, 0.24f, 0.76f, 0.95f }) Real.Turned(i, null!, new(0, v * 0.84f, 0), (Belly(v) + 0.002f, -0.025f), (Belly(v) + 0.008f, -0.022f), (Belly(v) + 0.008f, 0.022f), (Belly(v) + 0.002f, 0.025f));
        }
        Barrel(new(s.Left + w * 0.155f, y, -2.60f), false, 10); Barrel(new(s.Left + w * 0.195f, y, -2.66f), false, 70); Barrel(new(s.Left + w * 0.845f, y, -2.62f), false, 30);
        // Bread in baskets and a crate of bottles on top of the barrels
        void Basket(Vector3 at, float r, float tall) { Real.Sheet(h.On(wicker, at), null!, 80, 12, (u, v) => { float a = -u * MathF.Tau, q = r * (0.80f + 0.2f * v) + 0.007f * MathF.Sin(u * 40 * MathF.PI + (int)(v * 12) % 2 * MathF.PI); return new(MathF.Cos(a) * q, v * tall, MathF.Sin(a) * q); }); for (int k = 0; k < 26; k++) { float a = k * MathF.Tau / 26, b = (k + 1.3f) * MathF.Tau / 26; Rod(h.On(wicker, at), null!, new(MathF.Cos(a) * r, tall, MathF.Sin(a) * r), new(MathF.Cos(b) * r, tall + 0.012f * (k % 2), MathF.Sin(b) * r), 0.016f, n: 5); } }
        var crust = Real.Make("bark", Hex("c68a44"), 1.6f, 0.6f, Hex("6a3a14"), 0.8f); Basket(new(s.Left + w * 0.845f, y + 0.84f, -2.62f), 0.20f, 0.22f); for (int i = 0; i < 7; i++) { float a = i * 0.9f; var b0 = new Vector3(s.Left + w * 0.845f + 0.08f * MathF.Cos(a), y + 0.88f, -2.62f + 0.07f * MathF.Sin(a)); Sculptor.Pipe(this, crust, [b0, b0 + new Vector3(0.05f * MathF.Cos(a), 0.28f, 0.04f * MathF.Sin(a)), b0 + new Vector3(0.11f * MathF.Cos(a), 0.52f, 0.06f * MathF.Sin(a))], t => 0.036f * Sculptor.Ends(t, 0.2f, 0.2f), rings: 12); }
        var box = h.On(OldWood, new(s.Left + w * 0.175f, y + 0.845f, -2.63f), 6); foreach (int k in Sides) { for (int j = 0; j < 2; j++) Real.Block(box, null!, new(0, 0.05f + j * 0.095f, 0.15f * k), new(0.50f, 0.075f, 0.016f), 0.005f); Real.Block(box, null!, new(0.24f * k, 0.10f, 0), new(0.018f, 0.19f, 0.30f), 0.005f); } for (int i = 0; i < 8; i++) Real.Turned(h.On(Bottle, new(s.Left + w * 0.175f - 0.17f + i % 4 * 0.113f, y + 0.855f, -2.70f + i / 4 * 0.13f)), null!, Vector3.Zero, (0.040f, 0), (0.043f, 0.18f), (0.017f, 0.25f), (0.017f, 0.33f), (0.020f, 0.335f), (0.001f, 0.34f));
        // A bicycle against the barrels
        var bike = Group(this, s.Left + w * 0.235f, y, -2.50f); bike.RotationDegrees = new(-9, 8, 0); var paint = Real.Make("steel", Hex("2f6a5a"), 1, 0.1f, Hex("123028"), 0.5f, 0.3f, 0.3f); var rubber = Real.Make("leather", Hex("25211e"), 3, 0.3f); var bh = new Heap(bike); Vector3 rear = new(-0.48f, 0.33f, 0), axle = new(0.50f, 0.33f, 0), crank = new(-0.06f, 0.30f, 0), seat = new(-0.20f, 0.80f, 0), head = new(0.33f, 0.78f, 0);
        foreach (var (a, b, r) in new[] { (crank, seat, 0.017f), (seat, head, 0.016f), (crank, head, 0.018f), (rear, crank, 0.010f), (rear, seat, 0.010f), (head, axle, 0.014f), (head, head + new Vector3(-0.03f, 0.16f, 0), 0.014f) }) Rod(bh.On(paint), null!, a, b, r); foreach (int k in Sides) { Rod(bh.On(Iron), null!, head + new Vector3(-0.03f, 0.16f, 0), head + new Vector3(0.03f, 0.20f, 0.21f * k), 0.011f); Rod(bh.On(rubber), null!, head + new Vector3(0.03f, 0.20f, 0.21f * k), head + new Vector3(-0.11f, 0.18f, 0.24f * k), 0.015f); }
        foreach (var hub in new[] { rear, axle }) { for (int i = 0; i < 40; i++) { float a = i * MathF.Tau / 40, b = (i + 1.1f) * MathF.Tau / 40; Vector3 P(float q, float r) => hub + new Vector3(MathF.Cos(q) * r, MathF.Sin(q) * r, 0); Rod(bh.On(rubber), null!, P(a, 0.325f), P(b, 0.325f), 0.017f, n: 6); Rod(bh.On(Iron), null!, P(a, 0.305f), P(b, 0.305f), 0.008f, n: 4); if (i % 2 == 0) Rod(bh.On(Iron), null!, hub + new Vector3(0, 0, i % 4 == 0 ? 0.03f : -0.03f), P(a + 0.2f, 0.305f), 0.0022f, n: 3); Real.Sheet(bh.On(paint), null!, 1, 2, (u, v) => i is > 2 and < 21 ? P(Mathf.Lerp(a, b, u), 0.365f) + new Vector3(0, 0, (v - 0.5f) * 0.06f) : hub); } }
        Real.Block(bh.On(rubber), null!, seat + new Vector3(-0.02f, 0.07f, 0), new(0.25f, 0.06f, 0.14f), 0.03f); Rod(bh.On(Iron), null!, seat, seat + new Vector3(0, 0.06f, 0), 0.012f); Rod(bh.On(Iron), null!, crank + new Vector3(0.11f, -0.11f, 0.06f), crank + new Vector3(-0.11f, 0.11f, -0.06f), 0.010f); foreach (int k in Sides) Real.Block(bh.On(rubber), null!, crank + new Vector3(0.11f * k, -0.11f * k, 0.11f * k), new(0.09f, 0.02f, 0.08f), 0.008f); bh.Done(true);
        // Straw bales: bound twice, with loose ends
        var straw = Real.Make("hair", Hex("c09a4c"), 1.6f, 1.2f, Hex("5a4014"), 1.3f); foreach (var (f, up, turn) in new[] { (0.775f, 0f, 3f), (0.815f, 0f, -4f), (0.795f, 0.37f, 2f) }) { var at = new Vector3(s.Left + w * f - (f == 0.815f ? -0.10f : 0), y + up, -2.60f); Real.Block(h.On(straw, at, turn), null!, new(0, 0.185f, 0), new(0.78f, 0.36f, 0.44f), 0.06f); foreach (int k in Sides) Real.Block(h.On(wicker, at, turn), null!, new(0.20f * k, 0.185f, 0), new(0.014f, 0.372f, 0.452f), 0.005f); int sd = (int)(f * 1000); FineGrass(240, q => { float a = (float)q.NextDouble(), b = (float)q.NextDouble(); return (at + new Vector3((a - 0.5f) * 0.8f, 0.01f + b * 0.34f, 0.19f + 0.05f * (float)q.NextDouble()), 0.05f + 0.07f * (float)q.NextDouble()); }, Hex("8a6a2c"), Hex("d8b460"), sd); }
        h.Done(true);
    }
}
