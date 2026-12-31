using Godot;
using static StanleyCup.Rig;

namespace StanleyCup;

/// Shaped surfaces, for bodies and clothes that a few balls can't make: a puffer coat, a fitted suit, muscles.
public static class Tailor
{
    /// Builds a smooth surface from a formula. a goes round the body in radians (0 is the front), v runs from v0 to v1.
    public static MeshInstance3D Surface(Node3D parent, Material m, Func<float, float, Vector3> at, float v0, float v1, float a0 = -MathF.PI, float a1 = MathF.PI, int round = 40, int rows = 24, bool lid = false)
    {
        int w = round + 1, h = rows + 1; var pos = new List<Vector3>(w * h); var nor = new List<Vector3>(w * h); var idx = new List<int>(round * rows * 6);
        for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
        {
            float a = Mathf.Lerp(a0, a1, i / (float)round), v = Mathf.Lerp(v0, v1, j / (float)rows), e = (v1 - v0) / rows * 0.4f; const float d = 0.02f;
            pos.Add(at(a, v)); var n = (at(a, v + e) - at(a, v - e)).Cross(at(a + d, v) - at(a - d, v));
            nor.Add(n.LengthSquared() > 1e-14f ? n.Normalized() : Vector3.Up * MathF.Sign(e));
        }
        // Whichever way the formula runs, the outside faces away from the middle
        var mid = pos.Aggregate(Vector3.Zero, (s, p) => s + p) / pos.Count; var axis = at(0, v1) - at(0, v0); var pivot = a1 - a0 > 6 ? mid : Vector3.Zero; float side = 0;
        for (int k = 0; k < pos.Count; k++) { var o = pos[k] - pivot; o.Y = 0; side += nor[k].Dot(o); }
        bool flip = side < 0; if (flip) for (int k = 0; k < nor.Count; k++) nor[k] = -nor[k];
        for (int j = 0; j < rows; j++) for (int i = 0; i < round; i++)
        {
            int p = j * w + i; int[] q = [p, p + 1, p + w + 1, p, p + w + 1, p + w];
            for (int t = 0; t < 6; t += 3)
            {
                var (x, y, z) = (q[t], q[t + 1], q[t + 2]); var face = (pos[y] - pos[x]).Cross(pos[z] - pos[x]);
                // Godot draws the side whose corners run clockwise
                if (face.Dot(nor[x] + nor[y] + nor[z]) > 0) (y, z) = (z, y); idx.Add(x); idx.Add(y); idx.Add(z);
            }
        }
        if (lid) foreach (int j in new[] { 0, rows })
        {
            var c = Vector3.Zero; for (int i = 0; i < round; i++) c += pos[j * w + i]; c /= round; var n = (j == 0 ? at(0, v0) - at(0, v1) : at(0, v1) - at(0, v0)).Normalized(); int b = pos.Count;
            pos.Add(c); nor.Add(n); for (int i = 0; i < w; i++) { pos.Add(pos[j * w + i]); nor.Add(n); }
            for (int i = 0; i < round; i++) { int y = b + 1 + i, z = b + 2 + i; if ((pos[y] - pos[b]).Cross(pos[z] - pos[b]).Dot(n) > 0) (y, z) = (z, y); idx.Add(b); idx.Add(y); idx.Add(z); }
        }
        var data = new Godot.Collections.Array(); data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex] = pos.ToArray(); data[(int)Mesh.ArrayType.Normal] = nor.ToArray(); data[(int)Mesh.ArrayType.Index] = idx.ToArray();
        var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data);
        var node = new MeshInstance3D { Mesh = mesh, MaterialOverride = m }; parent.AddChild(node); return node;
    }

    /// A smooth curve through a few points, for outlines.
    public static float Curve(float v, params (float v, float y)[] p)
    {
        if (v <= p[0].v) return p[0].y;
        for (int i = 1; i < p.Length; i++) if (v <= p[i].v) { float t = (v - p[i - 1].v) / (p[i].v - p[i - 1].v); return Mathf.Lerp(p[i - 1].y, p[i].y, t * t * (3 - 2 * t)); }
        return p[^1].y;
    }

    public static float Bump(float x, float at, float wide) { float d = (x - at) / wide; return MathF.Exp(-d * d); }
    static float Around(float a, float at, float wide) { float d = MathF.IEEERemainder(a - at, MathF.Tau) / wide; return MathF.Exp(-d * d); }

    /// A ring of a body: a rounded box when square is above 2.
    static Vector3 Ring(float a, float rx, float rz, float square = 2.3f)
    {
        float c = MathF.Cos(a), s = MathF.Sin(a), k = MathF.Pow(MathF.Pow(MathF.Abs(c), square) + MathF.Pow(MathF.Abs(s), square), -1 / square);
        return new(c * k * rx, 0, s * k * rz);
    }

    // ---------------------------------------------------------------- Luc's puffer

    public static void Puffer(Rig r, Material main, Material yoke, Material seam, Material trim, Material lining, Material patch)
    {
        const float hem = -0.13f, top = 0.655f; const int rolls = 6;
        // Each quilted roll swells between two stitched seams and puckers a little beside them
        Vector3 Coat(float a, float v)
        {
            float y = Mathf.Lerp(hem, top, v), q = v * rolls, k = MathF.Abs(MathF.Sin(MathF.PI * q)); float puff = MathF.Pow(k + 1e-4f, 0.55f);
            float rx = Curve(v, (0, 0.225f), (0.12f, 0.25f), (0.5f, 0.262f), (0.78f, 0.25f), (0.92f, 0.19f), (1, 0.12f)), rz = Curve(v, (0, 0.265f), (0.12f, 0.295f), (0.5f, 0.325f), (0.78f, 0.345f), (0.92f, 0.25f), (1, 0.13f));
            float pucker = 0.0075f * (1 - k) * MathF.Cos(a * 17 + MathF.Floor(q) * 2.1f), sag = 0.012f * MathF.Sin(a * 3 + q * 1.7f) * k;
            float slim = MathF.Min(1, (1 - v) * 6 + 0.35f), grow = 0.052f * puff * slim + pucker * slim, zip = 1 - 0.45f * Around(a, 0, 0.13f);
            var p = Ring(a, rx + grow * zip, rz + grow, 2.25f); p.Y = y + sag * 0.6f; return p;
        }
        Vector3 Just(float a, float v, float up) { var p = Coat(a, v); var o = new Vector3(p.X, 0, p.Z).Normalized() * up; return p + o; }
        const float split = 4f / rolls;
        Surface(r.Chest, main, Coat, 0, split, round: 72, rows: 56, lid: true); Surface(r.Chest, yoke, Coat, split, 1, round: 72, rows: 30);
        for (int i = 1; i < rolls; i++) { float at = i / (float)rolls; Surface(r.Chest, seam, (a, v) => Just(a, v, 0.0035f), at - 0.007f, at + 0.007f, round: 72, rows: 2); }
        Surface(r.Chest, trim, (a, v) => { var p = Ring(a, 0.243f, 0.285f, 2.25f); p.Y = hem - 0.035f + v * 0.05f; return p * new Vector3(1 + 0.03f * MathF.Sin(MathF.PI * v), 1, 1 + 0.03f * MathF.Sin(MathF.PI * v)); }, 0, 1, round: 48, rows: 6, lid: true);
        // Zip with its flap, two slanted pockets and a plain sewn patch
        Surface(r.Chest, trim, (a, v) => Just(a, v, 0.010f), 0.0f, 0.97f, -0.055f, 0.055f, 4, 50); Surface(r.Chest, patch, (a, v) => Just(a, v, 0.016f), 0.0f, 0.95f, -0.012f, 0.012f, 2, 50);
        Box(r.Chest, patch, 0.302f, 0.505f, 0, 0.02f, 0.05f, 0.02f);
        foreach (int s in new[] { -1, 1 }) Surface(r.Chest, seam, (a, v) => Just(a - s * (v - 0.25f) * 0.9f, v, 0.006f), 0.17f, 0.32f, s * 0.62f - 0.035f, s * 0.62f + 0.035f, 3, 12);
        Surface(r.Chest, patch, (a, v) => Just(a, v, 0.008f), 0.71f, 0.765f, 0.42f, 0.66f, 6, 4);
        // Tall padded collar, open at the front so the chin shows, with the lining inside
        Vector3 Collar(float a, float v)
        {
            float puff = MathF.Pow(MathF.Abs(MathF.Sin(MathF.PI * v * 2)) + 1e-4f, 0.6f), open = 1 - 0.55f * Around(a, 0, 0.75f);
            var p = Ring(a, 0.165f + 0.03f * v + 0.028f * puff, 0.175f + 0.04f * v + 0.028f * puff, 2.1f); p.Y = 0.60f + v * 0.20f * open; return p + new Vector3(-0.005f - 0.02f * v, 0, 0);
        }
        Surface(r.Chest, yoke, Collar, 0, 1, round: 48, rows: 26);
        Surface(r.Chest, seam, (a, v) => { var p = Collar(a, v); return p + new Vector3(p.X, 0, p.Z).Normalized() * 0.0035f; }, 0.48f, 0.52f, round: 48, rows: 2);
        Surface(r.Chest, lining, (a, v) => { var p = Collar(a, 1); return new(p.X * (1 - 0.32f * v), p.Y - 0.10f * v * v + 0.006f, p.Z * (1 - 0.32f * v)); }, 0, 1, round: 48, rows: 6);

        for (int o = 0; o <= 2; o += 2)
        {
            void Sleeve(Node3D joint, float len, int n, float r0, float r1, float lift, int darkRolls)
            {
                Vector3 At(float a, float v)
                {
                    float k = MathF.Abs(MathF.Sin(MathF.PI * v * n)), puff = MathF.Pow(k + 1e-4f, 0.55f), rad = Mathf.Lerp(r0, r1, v) + 0.034f * puff + 0.005f * (1 - k) * MathF.Cos(a * 11 + v * 9);
                    if (lift > 0) rad *= MathF.Sqrt(MathF.Min(1, 0.25f + v * 5));
                    return new(MathF.Cos(a) * rad, lift - v * (len + lift), MathF.Sin(a) * rad);
                }
                float cut = darkRolls / (float)n; if (cut > 0) Surface(joint, yoke, At, 0, cut, round: 36, rows: 14, lid: true);
                Surface(joint, main, At, cut, 1, round: 36, rows: 16 * (n - darkRolls), lid: true);
                for (int i = 1; i < n; i++) Surface(joint, seam, (a, v) => At(a, v) * new Vector3(1.03f, 1, 1.03f), i / (float)n - 0.013f, i / (float)n + 0.013f, round: 36, rows: 2);
            }
            Sleeve(r.J[o], r.Upper + 0.03f, 3, 0.112f, 0.102f, 0.085f, 1); Sleeve(r.J[o + 1], r.Fore - 0.02f, 2, 0.104f, 0.086f, 0.03f, 0);
            Cone(r.J[o + 1], trim, 0, -r.Fore + 0.005f, 0, 0.078f, 0.088f, 0.05f);
        }
    }

    // ---------------------------------------------------------------- Mr. Pog's suit

    /// A very strong upper body. fat adds an even layer on top, for clothes.
    static Vector3 Torso(float a, float v, float fat, float cut)
    {
        float b = MathF.Abs(MathF.IEEERemainder(a, MathF.Tau));        // both sides alike, 0 at the front, pi at the back
        float rx = Curve(v, (0, 0.165f), (0.18f, 0.158f), (0.55f, 0.205f), (0.82f, 0.205f), (0.95f, 0.14f), (1, 0.08f)), rz = Curve(v, (0, 0.225f), (0.18f, 0.215f), (0.55f, 0.335f), (0.8f, 0.385f), (0.93f, 0.26f), (1, 0.10f));
        float pec = 0.082f * MathF.Pow(Bump(b, 0.52f, 0.46f), 0.8f) * Curve(v, (0.47f, 0), (0.545f, 1), (0.70f, 0.92f), (0.86f, 0));
        float crease = -0.030f * Bump(b, 0, 0.085f) * Curve(v, (0.08f, 0.5f), (0.4f, 0.8f), (0.6f, 1.2f), (0.85f, 0.3f)) - 0.020f * Bump(v, 0.485f, 0.022f) * Bump(b, 0.5f, 0.55f);
        float rows = 0; foreach (float y in new[] { 0.12f, 0.25f, 0.385f }) rows += Bump(v, y, 0.052f);
        float abs = 0.030f * rows * Bump(b, 0.27f, 0.17f), oblique = 0.018f * Bump(b, 0.95f, 0.2f) * Bump(v, 0.3f, 0.16f);
        float lat = 0.045f * Bump(b, 1.95f, 0.45f) * Bump(v, 0.56f, 0.2f), blade = 0.040f * Bump(b, 2.55f, 0.35f) * Bump(v, 0.7f, 0.14f), spine = -0.030f * Bump(b, MathF.PI, 0.14f) * Bump(v, 0.5f, 0.35f);
        float more = pec + (crease + abs + oblique + spine) * cut + lat + blade + fat;
        var p = Ring(a, rx + more, rz + more, 2.35f); p.Y = -0.06f + v * 0.72f; return p;
    }

    public static void Suit(Rig r, Material cloth, Material dark, Material lapel, Material shirt, Material tie, Material gold, Material fur, Material light)
    {
        Surface(r.Chest, shirt, (a, v) => Torso(a, v, 0.006f, 0.8f), 0, 1, round: 72, rows: 64, lid: true);
        // The shirt is a size too small: shadow lines under the chest, down the middle and between the stomach muscles
        var crease = r.M("a99cb8", 0); void Line(Node3D on, Material m, Func<float, Vector3> path, float w0, Func<Vector3, Vector3> outward)
        {
            const int n = 14; for (int i = 0; i < n; i++) { Vector3 a = path(i / (float)n), b = path((i + 1) / (float)n), c = (a + b) / 2; float w = w0 * MathF.Sin(MathF.PI * (i + 0.5f) / n) + 0.0025f; c += outward(c) * 0.002f; var d = b - a; var o = Ball(on, m, c.X, c.Y, c.Z, 1, 1, 1); var y = d.Normalized(); var x = outward(c); x = (x - y * x.Dot(y)).Normalized(); o.Transform = new(new Basis(x * w * 0.6f, y * d.Length() * 0.75f, x.Cross(y) * w), c); }
        }
        Vector3 Flat(Vector3 q) => new Vector3(q.X, 0, q.Z).Normalized();
        foreach (int s in new[] { -1, 1 })
        {
            Line(r.Chest, crease, t => Torso(s * (0.06f + 0.80f * t), 0.545f + 0.075f * t * t, 0.007f, 0.8f), 0.013f, Flat);
            foreach (var (v, far) in new[] { (0.43f, 0.46f), (0.33f, 0.40f), (0.24f, 0.30f) }) Line(r.Chest, crease, t => Torso(s * (0.05f + far * t), v + 0.012f * t, 0.007f, 0.8f), 0.009f, Flat);
        }
        // How far each front edge sits from the middle: closed at the button, a deep V above it, cut away below
        float Edge(float v) => v < 0.16f ? 0.05f + 0.55f * MathF.Pow((0.16f - v) / 0.36f, 1.4f) : 0.05f + 0.86f * MathF.Pow((v - 0.16f) / 0.84f, 0.62f);
        float Hang(float v) => v < 0.12f ? 0.10f * (0.12f - v) / 0.32f : 0;
        Vector3 Coat(float a, float v, float up) => v >= 0 ? Torso(a, v, 0.030f + Hang(v) + up, 0.55f) : Torso(a, 0, 0.030f + Hang(v) + up, 0.55f) + new Vector3(0, v * 0.72f, 0);
        Surface(r.Chest, cloth, (t, v) => { float e = Edge(v); return Coat(Mathf.Lerp(e, MathF.Tau - e, t), v, 0); }, -0.20f, 1, 0, 1, 96, 72);
        foreach (int s in new[] { -1, 1 })
        {
            // Lapels follow the V, with a notch near the top, and stand a little proud of the jacket
            float Wide(float v) => 0.40f * Curve(v, (0.17f, 0.02f), (0.45f, 0.55f), (0.72f, 1), (0.755f, 1.02f), (0.765f, 0.55f), (0.80f, 0.6f), (0.95f, 0.75f));
            Surface(r.Chest, lapel, (t, v) => Coat(s * (Edge(v) - 0.01f + t * Wide(v)), v, 0.016f), 0.17f, 0.95f, 0, 1, 8, 60);
            Surface(r.Chest, dark, (t, v) => Coat(s * (0.72f + 0.42f * t), v, 0.007f), 0.085f, 0.13f, 0, 1, 8, 4);     // pocket flaps
        }
        Surface(r.Chest, tie, (a, v) => Coat(a, 0.64f, 0.004f), 0.625f, 0.655f, 0.95f, 1.0f, 2, 2);
        Surface(r.Chest, tie, (t, v) => { float wide = Curve(v, (0.26f, 0.115f), (0.8f, 0.07f), (0.86f, 0.055f)); return Torso(t * wide, v, 0.040f - 0.012f * t * t, 0.1f) + new Vector3(0.012f, 0, 0); }, 0.28f, 0.86f, -1, 1, 8, 30);
        Ball(r.Chest, tie, 0.235f, 0.565f, 0, 0.034f, 0.036f, 0.045f);
        var at = Coat(0, 0.13f, 0.012f); Ball(r.Chest, gold, at.X + 0.004f, at.Y, 0, 0.014f, 0.024f, 0.024f);
        // Pocket square, in the same gold as the tie
        var pq = Coat(0.98f, 0.665f, 0.012f); foreach (int k in new[] { -1, 0, 1 }) Cone(r.Chest, tie, pq.X - 0.012f * k, pq.Y + 0.012f, pq.Z + 0.03f * k, 0.022f, 0.002f, 0.06f, 14 * k);

        for (int side = 0; side < 2; side++)
        {
            int o = side * 2; float s = side == 0 ? 1 : -1;
            // One arm: v runs down it, a = 0 is the front, pi / 2 the outside
            Vector3 UpperArm(float a, float v, float fat)
            {
                float outside = Around(a, MathF.PI / 2 * s, 1.2f), front = Around(a, 0, 0.85f), back = Around(a, MathF.PI, 0.9f);
                float rad = Curve(v, (0, 0.03f), (0.06f, 0.095f), (0.2f, 0.122f), (0.6f, 0.104f), (1, 0.092f)) + 0.055f * Bump(v, 0.24f, 0.15f) * outside + 0.058f * Bump(v, 0.60f, 0.17f) * front + 0.040f * Bump(v, 0.52f, 0.2f) * back - 0.022f * Bump(v, 0.43f, 0.035f) * outside + fat;
                return new(MathF.Cos(a) * rad, 0.12f - v * (r.Upper + 0.15f), MathF.Sin(a) * rad);
            }
            Vector3 ForeArm(float a, float v, float fat)
            {
                float outside = Around(a, MathF.PI / 2 * s, 1.0f), inside = Around(a, 0, 0.9f);
                float rad = Curve(v, (0, 0.092f), (0.28f, 0.108f), (0.75f, 0.078f), (1, 0.072f)) + 0.036f * Bump(v, 0.26f, 0.18f) * outside + 0.028f * Bump(v, 0.32f, 0.2f) * inside - 0.010f * Bump(v, 0.35f, 0.3f) * Around(a, MathF.PI / 4 * s, 0.14f) + fat;
                return new(MathF.Cos(a) * rad, 0.02f - v * (r.Fore + 0.02f), MathF.Sin(a) * rad);
            }
            Surface(r.J[o], cloth, (a, v) => UpperArm(a, v, 0.012f), 0, 1, round: 40, rows: 36, lid: true); Ball(r.J[o + 1], cloth, 0, 0, 0, 0.106f, 0.10f, 0.106f);
            foreach (var (from, to, v0, v1) in new[] { (0.55f, 0.62f, 0.40f, 0.86f), (2.35f, 2.2f, 0.36f, 0.88f) }) Line(r.J[o], dark, t => UpperArm(s * Mathf.Lerp(from, to, t), Mathf.Lerp(v0, v1, t), 0.013f), 0.010f, Flat);
            Line(r.J[o], dark, t => { float a = -0.3f + 2.9f * t; return UpperArm(s * a, 0.40f + 0.07f * MathF.Sin(MathF.PI * t), 0.013f); }, 0.012f, Flat);
            // Sleeves pushed up over the forearms, white cuffs turned back
            Surface(r.J[o + 1], fur, (a, v) => ForeArm(a, v, 0), 0, 1, round: 36, rows: 26, lid: true); Surface(r.J[o + 1], cloth, (a, v) => ForeArm(a, v, 0.016f + 0.006f * MathF.Sin(v * 60)), 0, 0.30f, round: 36, rows: 20, lid: true);
            Surface(r.J[o + 1], shirt, (a, v) => ForeArm(a, v, 0.026f), 0.29f, 0.40f, round: 36, rows: 6, lid: true);
            Ball(r.J[o + 1], light, 0, -r.Fore - 0.05f, 0, 0.14f, 0.133f, 0.126f);

            // Trousers cut close over the thigh and calf, with a crease
            int g = 4 + o;
            Surface(r.J[g], cloth, (a, v) =>
            {
                float rad = Curve(v, (0, 0.10f), (0.15f, 0.150f), (0.5f, 0.138f), (1, 0.104f)) + 0.026f * Bump(v, 0.45f, 0.24f) * Around(a, 0.35f * s, 0.7f) + 0.018f * Bump(v, 0.4f, 0.25f) * Around(a, MathF.PI, 0.8f) + 0.010f * Around(a, 0, 0.07f);
                return new(MathF.Cos(a) * rad, 0.07f - v * (r.Thigh + 0.09f), MathF.Sin(a) * rad);
            }, 0, 1, round: 40, rows: 24, lid: true);
            Surface(r.J[g + 1], cloth, (a, v) =>
            {
                float rad = Curve(v, (0, 0.104f), (0.3f, 0.106f), (0.8f, 0.094f), (1, 0.104f)) + 0.030f * Bump(v, 0.3f, 0.2f) * Around(a, MathF.PI, 0.9f) + 0.009f * Around(a, 0, 0.08f);
                return new(MathF.Cos(a) * rad, 0.04f - v * (r.Shin - 0.03f), MathF.Sin(a) * rad);
            }, 0, 1, round: 40, rows: 24, lid: true);
            foreach (float a in new[] { 0.75f, -0.25f }) Line(r.J[g], dark, t => { float v = 0.30f + 0.52f * t, rad = Curve(v, (0, 0.10f), (0.15f, 0.150f), (0.5f, 0.138f), (1, 0.104f)) + 0.026f * Bump(v, 0.45f, 0.24f) * Around(a * s, 0.35f * s, 0.7f); return new(MathF.Cos(a * s) * rad, 0.07f - v * (r.Thigh + 0.09f), MathF.Sin(a * s) * rad); }, 0.009f, Flat);
            Ball(r.J[g + 1], light, 0.19f * 0.35f, -r.Shin + 0.05f, 0, 0.19f, 0.09f, 0.13f);
        }
    }

    // ---------------------------------------------------------------- James's torn coat, from max's drawing

    public static void Outlaw(Rig r, Material coat, Material coatDark, Material shirt, Material neck, Material button, Material belt, Material gold, Material padded, Material seam, Material glove, Material trousers, Material boot, Material pouch, Material rope, Material glow)
    {
        Vector3 Body(float a, float v, float fat)
        {
            float rx = Curve(v, (0, 0.125f), (0.35f, 0.135f), (0.7f, 0.155f), (0.9f, 0.115f), (1, 0.065f)), rz = Curve(v, (0, 0.165f), (0.35f, 0.170f), (0.72f, 0.235f), (0.9f, 0.185f), (1, 0.070f));
            var p = Ring(a, rx + fat, rz + fat, 2.3f); p.Y = -0.05f + v * 0.72f; return p;
        }
        Surface(r.Chest, shirt, (a, v) => Body(a, v, 0.004f), 0, 1, round: 48, rows: 30, lid: true); Surface(r.Chest, seam, (a, v) => Body(a, v, 0.0065f), 0.02f, 0.86f, -0.10f, -0.07f, 2, 24);
        for (int i = 0; i < 3; i++) { var p = Body(0.03f, 0.22f + i * 0.21f, 0.010f); Ball(r.Chest, button, p.X, p.Y, p.Z, 0.008f, 0.019f, 0.017f); }
        // Pale collar in a V at the throat
        Surface(r.Chest, neck, (a, v) => { var p = Ring(a, 0.098f - 0.018f * v, 0.105f - 0.02f * v, 2.1f); p.Y = 0.575f + 0.13f * v - 0.075f * Around(a, 0, 0.7f) * (1 - v); return p; }, 0, 1, round: 40, rows: 8);
        // Coat, open down the front, longer behind, with a ragged hem
        float Edge(float v) => 0.44f + 0.12f * MathF.Max(0, v) + 0.10f * MathF.Max(0, -v);
        float Rag(float t) => 0.030f * MathF.Abs(MathF.IEEERemainder(t * 11, 1)) * 2;
        Surface(r.Chest, coat, (t, v) => { float e = Edge(v), a = Mathf.Lerp(e, MathF.Tau - e, t); return v >= 0 ? Body(a, v, 0.030f) : Body(a, 0, 0.030f - v * 0.10f) + new Vector3(0, v * 0.72f - Rag(t) * (v / -0.24f), 0); }, -0.24f, 0.985f, 0, 1, 88, 44);
        foreach (int s in new[] { -1, 1 })
        {
            // Big notched lapels that come to points
            float Wide(float v) => 0.62f * Curve(v, (0.40f, 0.02f), (0.58f, 1.0f), (0.605f, 0.55f), (0.66f, 0.62f), (0.80f, 1.0f), (0.83f, 0.55f), (0.97f, 0.42f));
            Surface(r.Chest, coatDark, (t, v) => Body(s * (Edge(v) - 0.05f + t * Wide(v)), v, 0.046f), 0.40f, 0.97f, 0, 1, 8, 48);
        }
        Surface(r.Chest, glow, (a, v) => Body(a, v, 0.036f), 0.05f, 0.62f, 1.50f, 1.66f, 3, 24);        // the light down one side
        // Belt, buckle, and the pouch with its strap
        Surface(r.Hips, belt, (a, v) => { var p = Ring(a, 0.158f, 0.190f, 2.3f); p.Y = 0.035f + v * 0.075f - 0.02f * MathF.Sin(a); return p; }, 0, 1, round: 40, rows: 3);
        foreach (int k in new[] { -1, 1 }) { Box(r.Hips, gold, 0.166f, 0.072f + 0.040f * k, 0.03f, 0.022f, 0.016f, 0.105f); Box(r.Hips, gold, 0.166f, 0.072f, 0.03f + 0.045f * k, 0.022f, 0.09f, 0.016f); }
        Box(r.Hips, gold, 0.172f, 0.072f, 0.03f, 0.014f, 0.012f, 0.05f);
        Ball(r.Hips, pouch, 0.01f, 0.00f, -0.245f, 0.095f, 0.115f, 0.065f); Box(r.Hips, rope, 0.0f, -0.15f, -0.262f, 0.032f, 0.13f, 0.016f); foreach (float y in new[] { -0.12f, -0.155f, -0.19f }) Box(r.Hips, pouch, 0.0f, y, -0.262f, 0.034f, 0.006f, 0.018f);

        for (int side = 0; side < 2; side++)
        {
            int o = side * 2; bool torn = side == 1; var top = r.J[o]; var low = r.J[o + 1];
            Vector3 Limb(float a, float v, float len, float up, float r0, float r1) { float rad = Mathf.Lerp(r0, r1, v) * MathF.Sqrt(MathF.Min(1, 0.2f + v * 7)); return new(MathF.Cos(a) * rad, up - v * (len + up), MathF.Sin(a) * rad); }
            if (torn)
            {
                // The coat sleeve is ripped off at the shoulder; the padded yellow sleeve shows underneath
                Surface(top, padded, (a, v) => { var p = Limb(a, v, r.Upper + 0.02f, 0.05f, 0.074f, 0.068f); float puff = 1 + 0.10f * MathF.Pow(MathF.Abs(MathF.Sin(MathF.PI * v * 3)), 0.6f); return new(p.X * puff, p.Y, p.Z * puff); }, 0, 1, round: 28, rows: 40, lid: true);
                Surface(low, padded, (a, v) => { var p = Limb(a, v, r.Fore - 0.04f, 0.03f, 0.070f, 0.062f); float puff = 1 + 0.10f * MathF.Pow(MathF.Abs(MathF.Sin(MathF.PI * v * 2)), 0.6f); return new(p.X * puff, p.Y, p.Z * puff); }, 0, 1, round: 28, rows: 28, lid: true);
                foreach (float y in new[] { 1 / 3f, 2 / 3f }) Surface(top, seam, (a, v) => Limb(a, v, r.Upper + 0.02f, 0.05f, 0.076f, 0.070f), y - 0.008f, y + 0.008f, round: 28, rows: 1); Surface(low, seam, (a, v) => Limb(a, v, r.Fore - 0.04f, 0.03f, 0.073f, 0.065f), 0.49f, 0.51f, round: 28, rows: 1);
                Surface(top, coat, (a, v) => { float rad = 0.100f * MathF.Sqrt(MathF.Min(1, 0.06f + v * 2.6f)); float rag = 0.055f * MathF.Abs(MathF.IEEERemainder(a * 1.11f, 1)) * 2; return new(MathF.Cos(a) * rad, 0.085f - v * (0.16f + rag), MathF.Sin(a) * rad); }, 0, 1, round: 56, rows: 14);
            }
            else
            {
                Surface(top, coat, (a, v) => Limb(a, v, r.Upper + 0.02f, 0.07f, 0.092f, 0.074f), 0, 1, round: 28, rows: 20, lid: true); Surface(low, coat, (a, v) => Limb(a, v, r.Fore - 0.06f, 0.03f, 0.076f, 0.076f), 0, 1, round: 28, rows: 16, lid: true);
                Cone(low, coatDark, 0, -r.Fore + 0.07f, 0, 0.090f, 0.094f, 0.09f);
                Surface(top, glow, (a, v) => { var p = Limb(a, v, r.Upper + 0.02f, 0.07f, 0.096f, 0.078f); return p; }, 0.22f, 0.95f, 1.35f, 1.75f, 3, 14);
            }
            // Gauntlets with turned cuffs
            Cone(low, glove, 0, -r.Fore + (torn ? 0.045f : 0.015f), 0, 0.074f, 0.098f, torn ? 0.11f : 0.05f); Ball(low, glove, 0.005f, -r.Fore - 0.055f, 0, 0.088f, 0.092f, 0.076f); Ball(low, glove, 0.060f, -r.Fore - 0.035f, 0.035f * (torn ? 1 : -1), 0.028f, 0.045f, 0.028f);

            int g = 4 + o; Surface(r.J[g], trousers, (a, v) => Limb(a, v, r.Thigh + 0.02f, 0.05f, 0.098f, 0.078f), 0, 1, round: 28, rows: 14, lid: true); Surface(r.J[g + 1], trousers, (a, v) => Limb(a, v, r.Shin * 0.5f, 0.04f, 0.080f, 0.080f), 0, 1, round: 28, rows: 10, lid: true);
            // Wide boots with a fat turned-down cuff
            Cone(r.J[g + 1], boot, 0.005f, -r.Shin * 0.66f, 0, 0.108f, 0.088f, r.Shin * 0.52f); Cone(r.J[g + 1], coatDark, 0, -r.Shin * 0.42f, 0, 0.110f, 0.114f, 0.09f);
            Ball(r.J[g + 1], boot, 0.075f, -r.Shin + 0.055f, 0, 0.195f, 0.088f, 0.112f);
        }
    }
}
