using Godot;

namespace StanleyCup;

/// One lump of clay: an egg, a tapering roll from A to B, or a rounded block. Lumps close to each other melt together.
public readonly record struct Clay(int Kind, Vector3 A, Vector3 B, float Ra, float Rb, Color Tint)
{
    public static Clay Egg(float x, float y, float z, float rx, float ry, float rz, Color? c = null) => new(0, new(x, y, z), new(rx, ry, rz), 0, 0, c ?? Colors.White);
    public static Clay Roll(Vector3 a, Vector3 b, float ra, float rb, Color? c = null) => new(1, a, b, ra, rb, c ?? Colors.White);
    public static Clay Block(float x, float y, float z, float sx, float sy, float sz, float round, Color? c = null) => new(2, new(x, y, z), new(sx, sy, sz), round, 0, c ?? Colors.White);

    /// Pushed in instead of added on, like a thumb into clay.
    public static Clay Dent(float x, float y, float z, float rx, float ry, float rz, Color? c = null) => new(3, new(x, y, z), new(rx, ry, rz), 0, 0, c ?? Colors.White);

    public float Far(Vector3 p)
    {
        if (Kind is 0 or 3) { var q = p - A; float k0 = (q / B).Length(), k1 = (q / (B * B)).Length(); return k1 < 1e-6f ? -MathF.Min(B.X, MathF.Min(B.Y, B.Z)) : k0 * (k0 - 1) / k1; }
        if (Kind == 1) { var v = B - A; float t = Math.Clamp((p - A).Dot(v) / v.LengthSquared(), 0, 1); return (p - A - v * t).Length() - Mathf.Lerp(Ra, Rb, t); }
        var d = (p - A).Abs() - B + Vector3.One * Ra; return new Vector3(MathF.Max(d.X, 0), MathF.Max(d.Y, 0), MathF.Max(d.Z, 0)).Length() + MathF.Min(MathF.Max(d.X, MathF.Max(d.Y, d.Z)), 0) - Ra;
    }
    public Aabb Room() { if (Kind != 1) return new(A - B, B * 2); var r = Vector3.One * MathF.Max(Ra, Rb); return new Aabb(A - r, r * 2).Merge(new(B - r, r * 2)); }
}

/// Turns clay into one smooth surface, so a body or a hand has no joins in it. Shapes are kept, so each is only worked out once.
public static class Sculptor
{
    static readonly Dictionary<int, ArrayMesh> kept = [];

    public static MeshInstance3D Blob(Node3D parent, Material m, float melt, float cell, params Clay[] clay)
    {
        var h = new HashCode(); h.Add(melt); h.Add(cell); foreach (var c in clay) h.Add(c); int key = h.ToHashCode();
        lock (kept) if (!kept.TryGetValue(key, out _)) kept[key] = Shape(clay, melt, cell);
        var n = new MeshInstance3D { Mesh = kept[key], MaterialOverride = m }; parent.AddChild(n); return n;
    }

    static float Field(Clay[] clay, Vector3 p, float melt)
    {
        float d = clay[0].Far(p); for (int i = 1; i < clay.Length; i++) { if (clay[i].Kind == 3) continue; float e = clay[i].Far(p), k = MathF.Max(melt - MathF.Abs(d - e), 0) / melt; d = MathF.Min(d, e) - k * k * melt * 0.25f; }
        foreach (var c in clay) if (c.Kind == 3) { float e = -c.Far(p), soft = 0.045f, k = MathF.Max(soft - MathF.Abs(d - e), 0) / soft; d = MathF.Max(d, e) + k * k * soft * 0.25f; }
        return d;
    }

    static ArrayMesh Shape(Clay[] clay, float melt, float cell)
    {
        var box = clay.Where(c => c.Kind != 3).Select(c => c.Room()).Aggregate((a, b) => a.Merge(b)).Grow(cell * 2 + melt * 0.3f); int nx = (int)(box.Size.X / cell) + 2, ny = (int)(box.Size.Y / cell) + 2, nz = (int)(box.Size.Z / cell) + 2;
        var f = new float[nx * ny * nz]; int At(int x, int y, int z) => (z * ny + y) * nx + x;
        System.Threading.Tasks.Parallel.For(0, nz, z => { for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) f[At(x, y, z)] = Field(clay, box.Position + new Vector3(x, y, z) * cell, melt); });
        // One point in every cell the surface passes through, joined to its neighbours
        var spot = new int[f.Length]; Array.Fill(spot, -1); var pos = new List<Vector3>(); var idx = new List<int>();
        for (int z = 0; z < nz - 1; z++) for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
        {
            var sum = Vector3.Zero; int hits = 0;
            for (int e = 0; e < 12; e++)
            {
                int axis = e / 4, u = e & 1, v = e >> 1 & 1; var a = axis switch { 0 => new Vector3I(0, u, v), 1 => new(u, 0, v), _ => new(u, v, 0) }; var b = a; b[axis] = 1;
                float fa = f[At(x + a.X, y + a.Y, z + a.Z)], fb = f[At(x + b.X, y + b.Y, z + b.Z)]; if (fa < 0 == fb < 0) continue;
                var p = (Vector3)a; p[axis] = fa / (fa - fb); sum += p; hits++;
            }
            if (hits > 0) { spot[At(x, y, z)] = pos.Count; pos.Add(box.Position + (new Vector3(x, y, z) + sum / hits) * cell); }
        }
        for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
        {
            float here = f[At(x, y, z)];
            for (int axis = 0; axis < 3; axis++)
            {
                float there = axis switch { 0 => f[At(x + 1, y, z)], 1 => f[At(x, y + 1, z)], _ => f[At(x, y, z + 1)] }; if (here < 0 == there < 0) continue;
                int a = spot[At(x, y, z)], b, c, d;
                if (axis == 0) (b, c, d) = (spot[At(x, y - 1, z)], spot[At(x, y - 1, z - 1)], spot[At(x, y, z - 1)]); else if (axis == 1) (b, c, d) = (spot[At(x, y, z - 1)], spot[At(x - 1, y, z - 1)], spot[At(x - 1, y, z)]); else (b, c, d) = (spot[At(x - 1, y, z)], spot[At(x - 1, y - 1, z)], spot[At(x, y - 1, z)]);
                if (a < 0 || b < 0 || c < 0 || d < 0) continue; if (here < 0) (b, d) = (d, b); idx.AddRange([a, b, c, a, c, d]);
            }
        }
        var nor = new Vector3[pos.Count]; var col = new Color[pos.Count]; float g = cell * 0.6f;
        for (int i = 0; i < pos.Count; i++)
        {
            var p = pos[i]; for (int s = 0; s < 2; s++) { var n = new Vector3(Field(clay, p + new Vector3(g, 0, 0), melt) - Field(clay, p - new Vector3(g, 0, 0), melt), Field(clay, p + new Vector3(0, g, 0), melt) - Field(clay, p - new Vector3(0, g, 0), melt), Field(clay, p + new Vector3(0, 0, g), melt) - Field(clay, p - new Vector3(0, 0, g), melt)).Normalized(); p -= n * Field(clay, p, melt) * 0.8f; nor[i] = n; }
            pos[i] = p; float all = 0, best = clay.Where(c => c.Kind != 3).Min(c => c.Far(p)); var mix = Vector3.Zero; foreach (var c in clay) { if (c.Kind == 3) continue; float w = MathF.Exp(-(c.Far(p) - best) / (melt * 0.10f + 0.003f)); var t = c.Tint.SrgbToLinear(); mix += new Vector3(t.R, t.G, t.B) * w; all += w; } mix /= all; foreach (var c in clay) if (c.Kind == 3) { var t = c.Tint.SrgbToLinear(); mix = mix.Lerp(new(t.R, t.G, t.B), 1 - Math.Clamp(c.Far(p) / 0.016f, 0, 1)); } col[i] = new(mix.X, mix.Y, mix.Z);
        }
        // Godot draws the side whose corners run clockwise
        for (int t = 0; t < idx.Count; t += 3) if ((pos[idx[t + 1]] - pos[idx[t]]).Cross(pos[idx[t + 2]] - pos[idx[t]]).Dot(nor[idx[t]] + nor[idx[t + 1]] + nor[idx[t + 2]]) > 0) (idx[t + 1], idx[t + 2]) = (idx[t + 2], idx[t + 1]);
        return Mesh(pos.ToArray(), nor, col, idx.ToArray());
    }

    static ArrayMesh Mesh(Vector3[] pos, Vector3[] nor, Color[]? col, int[] idx)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = pos; a[(int)Godot.Mesh.ArrayType.Normal] = nor; if (col != null) a[(int)Godot.Mesh.ArrayType.Color] = col; a[(int)Godot.Mesh.ArrayType.Index] = idx;
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, a); return m;
    }

    // ---------------------------------------------------------------- pipes: tails, spouts, handles, hooks

    static Vector3 Along(IReadOnlyList<Vector3> p, float t)
    {
        t = Math.Clamp(t, 0, 0.9999f) * (p.Count - 1); int i = (int)t; float f = t - i; var b = p[i]; var c = p[i + 1]; var a = i > 0 ? p[i - 1] : b * 2 - c; var d = i + 2 < p.Count ? p[i + 2] : c * 2 - b;
        return 0.5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f);
    }

    /// Fills a mesh with a smooth pipe through some points. Used again every frame for a tail that moves.
    public static void Pipe(ArrayMesh mesh, IReadOnlyList<Vector3> path, Func<float, float> thick, Func<float, Color>? tint = null, int rings = 28, int round = 18)
    {
        var pos = new Vector3[(rings + 1) * (round + 1)]; var nor = new Vector3[pos.Length]; var col = new Color[pos.Length]; var uv = new Vector2[pos.Length]; var uv2 = new Vector2[pos.Length]; float whole = 0; for (int i = 1; i < path.Count; i++) whole += path[i].DistanceTo(path[i - 1]); var idx = new int[rings * round * 6]; var side = Vector3.Zero; int q = 0;
        for (int j = 0; j <= rings; j++)
        {
            float t = j / (float)rings; var c = Along(path, t); var d = (Along(path, MathF.Min(1, t + 0.02f)) - Along(path, MathF.Max(0, t - 0.02f))).Normalized();
            if (side == Vector3.Zero) side = MathF.Abs(d.Z) < 0.9f ? Vector3.Back : Vector3.Up; side = (side - d * side.Dot(d)).Normalized(); var up = d.Cross(side); float r = thick(t), slope = (thick(MathF.Min(1, t + 0.02f)) - thick(MathF.Max(0, t - 0.02f))) / 0.04f / MathF.Max(0.05f, (path[^1] - path[0]).Length() * 1.3f); var tone = (tint?.Invoke(t) ?? Colors.White).SrgbToLinear();
            for (int i = 0; i <= round; i++) { float a = i % round * MathF.Tau / round; var o = side * MathF.Cos(a) + up * MathF.Sin(a); int k = j * (round + 1) + i; pos[k] = c + o * r; nor[k] = (o - d * Math.Clamp(slope, -3, 3)).Normalized(); col[k] = tone; uv[k] = new(i / (float)round, t * whole); uv2[k] = new(1, r); }
        }
        for (int j = 0; j < rings; j++) for (int i = 0; i < round; i++) { int a = j * (round + 1) + i, b = a + 1, c = a + round + 1, e = c + 1; foreach (int v in new[] { a, c, b, b, c, e }) idx[q++] = v; }
        if ((pos[idx[1]] - pos[idx[0]]).Cross(pos[idx[2]] - pos[idx[0]]).Dot(nor[idx[0]]) > 0 || (pos[idx[rings * round * 3 + 1]] - pos[idx[rings * round * 3]]).Cross(pos[idx[rings * round * 3 + 2]] - pos[idx[rings * round * 3]]).Dot(nor[idx[rings * round * 3]]) > 0) for (int t = 0; t < idx.Length; t += 3) (idx[t + 1], idx[t + 2]) = (idx[t + 2], idx[t + 1]);
        var arr = new Godot.Collections.Array(); arr.Resize((int)Godot.Mesh.ArrayType.Max); arr[(int)Godot.Mesh.ArrayType.Vertex] = pos; arr[(int)Godot.Mesh.ArrayType.Normal] = nor; arr[(int)Godot.Mesh.ArrayType.Color] = col; arr[(int)Godot.Mesh.ArrayType.TexUV] = uv; arr[(int)Godot.Mesh.ArrayType.TexUV2] = uv2; arr[(int)Godot.Mesh.ArrayType.Index] = idx;
        mesh.ClearSurfaces(); mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arr);
    }
    public static MeshInstance3D Pipe(Node3D parent, Material m, IReadOnlyList<Vector3> path, Func<float, float> thick, Func<float, Color>? tint = null, int rings = 28) { var mesh = new ArrayMesh(); Pipe(mesh, path, thick, tint, rings); var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m }; parent.AddChild(n); return n; }
    /// Thickness that closes to a point or a dome at each end.
    public static float Ends(float t, float first, float last) => MathF.Sqrt(Math.Clamp(first <= 0 ? 1 : t / first, 0.0004f, 1)) * MathF.Sqrt(Math.Clamp(last <= 0 ? 1 : (1 - t) / last, 0.0004f, 1));
}
