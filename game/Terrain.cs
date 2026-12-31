using Godot;

namespace StanleyCup;

/// Land made from numbers: hills, mountain ranges, the rock a stage stands on, lumpy leaves and boulders, and grass.
public static class Terrain
{
    static float Hash(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
    static float Smooth(float t) => t * t * (3 - 2 * t);
    public static float Noise(float x, float y, int s)
    {
        int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y); float u = Smooth(x - i), v = Smooth(y - j);
        return Mathf.Lerp(Mathf.Lerp(Hash(i, j, s), Hash(i + 1, j, s), u), Mathf.Lerp(Hash(i, j + 1, s), Hash(i + 1, j + 1, s), u), v);
    }
    public static float Layers(float x, float y, int s, int n = 5) { float a = 0.5f, t = 0; for (int k = 0; k < n; k++) { t += a * Noise(x, y, s + k); x *= 2.03f; y *= 2.03f; a *= 0.5f; } return t; }
    /// The same, folded so that it makes sharp crests.
    public static float Crests(float x, float y, int s, int n = 5) { float a = 0.5f, t = 0, w = 1; for (int k = 0; k < n; k++) { float r = 1 - MathF.Abs(Noise(x, y, s + k) * 2 - 1); r *= r * w; w = Math.Clamp(r * 1.8f, 0, 1); t += a * r; x *= 2.07f; y *= 2.07f; a *= 0.5f; } return t; }

    /// A sheet of land. height gives the ground at each place; colour is given the place, the height and how flat it is (1 is level).
    public static MeshInstance3D Land(Node3D parent, float x0, float x1, float z0, float z1, int nx, int nz, Func<float, float, float> height, Func<float, float, float, float, Color> colour, float grain = 0.4f, float fine = 0.5f)
    {
        var h = new float[nx + 1, nz + 1]; for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++) h[i, j] = height(x0 + (x1 - x0) * i / nx, z0 + (z1 - z0) * j / nz);
        float dx = (x1 - x0) / nx, dz = (z1 - z0) / nz; var pos = new Vector3[(nx + 1) * (nz + 1)]; var nor = new Vector3[pos.Length]; var col = new Color[pos.Length]; var idx = new int[nx * nz * 6];
        for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++)
        {
            int k = j * (nx + 1) + i; float x = x0 + dx * i, z = z0 + dz * j;
            var n = new Vector3((h[Math.Max(0, i - 1), j] - h[Math.Min(nx, i + 1), j]) / (2 * dx), 1, (h[i, Math.Max(0, j - 1)] - h[i, Math.Min(nz, j + 1)]) / (2 * dz)).Normalized();
            pos[k] = new(x, h[i, j], z); nor[k] = n; col[k] = colour(x, z, h[i, j], n.Y).SrgbToLinear();
        }
        int q = 0; for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1; foreach (int v in new[] { a, b, c, b, d, c }) idx[q++] = v; }
        return Add(parent, pos, nor, col, idx, Mats.Make(Colors.White, 0, null, 0, grain, 0.04f, fine));
    }

    /// The body under a stage: straight along the top edge, then broken rock that narrows towards the bottom.
    public static MeshInstance3D Cliff(Node3D parent, float left, float right, float top, float depth, float zBack, float zFront, float narrow, int seed, Func<float, float, float, Color> colour, float rough = 0.5f)
    {
        const int around = 220, down = 26; float cx = (left + right) / 2, cz = (zBack + zFront) / 2, hx = (right - left) / 2, hz = (zFront - zBack) / 2;
        var pos = new Vector3[(around + 1) * (down + 1)]; var nor = new Vector3[pos.Length]; var col = new Color[pos.Length]; var idx = new int[around * down * 6];
        for (int j = 0; j <= down; j++) for (int i = 0; i <= around; i++)
        {
            float t = j / (float)down, a = i * MathF.Tau / around; int s = i % around; float ca = MathF.Cos(s * MathF.Tau / around), sa = MathF.Sin(s * MathF.Tau / around);
            // A rounded box seen from above
            const float round = 0.22f; float bx = MathF.Sign(ca) * MathF.Pow(MathF.Abs(ca), round), bz = MathF.Sign(sa) * MathF.Pow(MathF.Abs(sa), round);
            float along = bx * hx, lump = Crests((along + bz * 3) * 0.32f + 40, t * 1.5f + 7, seed, 4), chip = Layers((along + bz * 5) * 1.3f + 9, t * 5, seed + 9, 3) - 0.45f;
            float x = bx * hx * (1 - narrow * MathF.Pow(t, 1.5f)), z = bz * hz * (1 - 0.55f * MathF.Pow(t, 1.3f)), give = MathF.Min(1, t * 5) * rough;
            float hang = 0.55f + 0.75f * Crests(along * 0.17f + 20, bz * 0.3f + 3, seed + 3, 3) * 1.4f * (1 - 0.45f * MathF.Abs(bx));
            x -= bx * give * (lump * 0.9f - chip * 0.5f); z -= bz * give * (lump * 1.3f - chip * 0.7f);
            pos[j * (around + 1) + i] = new(cx + x, top - depth * hang * t, cz + z);
        }
        for (int j = 0; j <= down; j++) for (int i = 0; i <= around; i++)
        {
            Vector3 At(int u, int v) => pos[Math.Clamp(v, 0, down) * (around + 1) + (u + around) % around]; int k = j * (around + 1) + i;
            var n = (At(i, j - 1) - At(i, j + 1)).Cross(At(i + 1, j) - At(i - 1, j)); nor[k] = n.LengthSquared() > 1e-9f ? n.Normalized() : Vector3.Down; if (nor[k].Dot(new((pos[k].X - cx) / hx, -0.25f, (pos[k].Z - cz) / hz)) < 0) nor[k] = -nor[k];
            col[k] = colour(pos[k].X, top - pos[k].Y, j / (float)down).SrgbToLinear();
        }
        int q = 0; for (int j = 0; j < down; j++) for (int i = 0; i < around; i++) { int a = j * (around + 1) + i, b = a + 1, c = a + around + 1, d = c + 1; foreach (int v in new[] { a, c, b, b, c, d }) idx[q++] = v; }
        return Add(parent, pos, nor, col, idx, Mats.Make(Colors.White, 0, null, 0, 0.32f, 0.08f, 2.2f, true));
    }

    static readonly Dictionary<int, ArrayMesh> lumps = [];
    /// A ball that has been knocked about: leaves, bushes, boulders, snow.
    public static MeshInstance3D Lump(Node3D parent, Material m, Vector3 at, Vector3 size, int seed, float rough = 0.35f)
    {
        seed %= 5; int key = seed * 100 + (int)(rough * 50);
        if (!lumps.TryGetValue(key, out var mesh))
        {
            const int a = 28, b = 16; var pos = new Vector3[(a + 1) * (b + 1)]; var nor = new Vector3[pos.Length]; var idx = new int[a * b * 6]; int q = 0;
            for (int j = 0; j <= b; j++) for (int i = 0; i <= a; i++) { float u = (i % a) * MathF.Tau / a, v = j * MathF.PI / b; var d = new Vector3(MathF.Sin(v) * MathF.Cos(u), MathF.Cos(v), MathF.Sin(v) * MathF.Sin(u)); pos[j * (a + 1) + i] = d * (1 - rough * 0.5f + rough * 1.3f * (Layers(d.X * 2.1f + d.Z * 1.3f + 20, d.Y * 2.4f + d.Z * 1.1f + 20, seed * 31, 4) - 0.2f)); }
            for (int j = 0; j < b; j++) for (int i = 0; i < a; i++) { int k = j * (a + 1) + i; foreach (int v in new[] { k, k + 1, k + a + 1, k + 1, k + a + 2, k + a + 1 }) idx[q++] = v; }
            for (int t = 0; t < idx.Length; t += 3) { var n = (pos[idx[t + 2]] - pos[idx[t]]).Cross(pos[idx[t + 1]] - pos[idx[t]]); for (int e = 0; e < 3; e++) nor[idx[t + e]] += n; }
            for (int j = 0; j <= b; j++) { var s = nor[j * (a + 1)] + nor[j * (a + 1) + a]; nor[j * (a + 1)] = nor[j * (a + 1) + a] = s; }
            for (int k = 0; k < nor.Length; k++) nor[k] = nor[k].LengthSquared() > 0 && nor[k].Dot(pos[k]) > 0 ? nor[k].Normalized() : pos[k].Normalized();
            lumps[key] = mesh = Make(pos, nor, null, idx);
        }
        var o = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = at, Scale = size, RotationDegrees = new(0, seed * 71, 0) }; parent.AddChild(o); return o;
    }

    /// Blades of grass, all drawn at once.
    public static void Grass(Node3D parent, int count, Func<Random, (Vector3 at, float tall)> where, Color low, Color high, int seed)
    {
        Vector3[] pos = [new(-0.035f, 0, 0), new(0.035f, 0, 0), new(-0.022f, 0.55f, 0.03f), new(0.022f, 0.55f, 0.03f), new(0, 1, 0.12f)]; var nor = Enumerable.Repeat(new Vector3(0, 0.85f, 0.5f).Normalized(), 5).ToArray();
        var dark = new Color(0.55f, 0.55f, 0.55f); var mid = new Color(0.85f, 0.85f, 0.85f); var mesh = Make(pos, nor, [dark, dark, mid, mid, Colors.White], [0, 2, 1, 1, 2, 3, 2, 4, 3]);
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = count }; var rng = new Random(seed);
        for (int i = 0; i < count; i++)
        {
            var (at, tall) = where(rng); float turn = (float)rng.NextDouble() * 1.6f - 0.8f, bend = (float)rng.NextDouble() * 0.7f - 0.2f;
            mm.SetInstanceTransform(i, new Transform3D(Basis.FromEuler(new(bend, turn, (float)rng.NextDouble() * 0.6f - 0.3f)).Scaled(new(1, tall, 1)), at)); mm.SetInstanceColor(i, low.Lerp(high, (float)rng.NextDouble()).SrgbToLinear());
        }
        var mat = Mats.Make(Colors.White, 0, null, 0, 0, 0.1f, 7, true);
        parent.AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    static ArrayMesh Make(Vector3[] pos, Vector3[] nor, Color[]? col, int[] idx)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = pos; a[(int)Mesh.ArrayType.Normal] = nor; if (col != null) a[(int)Mesh.ArrayType.Color] = col; a[(int)Mesh.ArrayType.Index] = idx;
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return m;
    }
    static MeshInstance3D Add(Node3D parent, Vector3[] pos, Vector3[] nor, Color[] col, int[] idx, Material m) { var n = new MeshInstance3D { Mesh = Make(pos, nor, col, idx), MaterialOverride = m }; parent.AddChild(n); return n; }
}
