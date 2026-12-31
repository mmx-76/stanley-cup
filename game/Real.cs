using Godot;

namespace StanleyCup;

/// Materials for real surfaces. Each takes the name of a texture in textures/, made by art/textures.py.
public static class Real
{
    static readonly Shader Solid = GD.Load<Shader>("res://shaders/real.gdshader"), Thin = new() { Code = Solid.Code.Replace("specular_schlick_ggx;", "specular_schlick_ggx, cull_disabled;") };
    static readonly Dictionary<string, Texture2D> kept = [];
    static Texture2D Tex(string id) => kept.TryGetValue(id, out var t) ? t : kept[id] = GD.Load<Texture2D>($"res://textures/{id}.png");

    /// size is tiles per metre. deep is the colour of the dark parts, or a darker version of the same colour.
    public static ShaderMaterial Make(string texture, Color c, float size, float dents = 0.5f, Color? deep = null, float contrast = 1, float shine = 0, float metal = 0, bool inPlace = false, bool byUv = false, bool thin = false, float through = 0, float grime = 0)
    {
        var m = new ShaderMaterial { Shader = thin ? Thin : Solid };
        m.SetShaderParameter("surface", Tex(texture)); m.SetShaderParameter("colour", c); m.SetShaderParameter("deep", deep ?? new Color(c.R * 0.34f, c.G * 0.31f, c.B * 0.33f)); m.SetShaderParameter("size", size); m.SetShaderParameter("dents", dents); m.SetShaderParameter("contrast", contrast);
        m.SetShaderParameter("shine", shine); m.SetShaderParameter("metal", metal); m.SetShaderParameter("in_place", inPlace); m.SetShaderParameter("by_uv", byUv); m.SetShaderParameter("through", through); m.SetShaderParameter("grime", grime); return m;
    }

    /// Adds a woven check.
    public static ShaderMaterial Check(this ShaderMaterial m, string colour, float perMetre, float strength = 0.8f) { m.SetShaderParameter("lines", new Color(colour) with { A = strength }); m.SetShaderParameter("check", perMetre); return m; }
    public static ShaderMaterial With(this ShaderMaterial m, string name, Variant v) { m.SetShaderParameter(name, v); return m; }

    /// A sheet made from a formula: u and v run from 0 to 1. Its pattern is measured along the sheet, in metres.
    public static MeshInstance3D Sheet(Node3D parent, Material m, int nu, int nv, Func<float, float, Vector3> at, Func<float, float, Color>? tint = null, bool shadow = true)
    {
        var pos = new Vector3[(nu + 1) * (nv + 1)]; var nor = new Vector3[pos.Length]; var uv = new Vector2[pos.Length]; var col = new Color[pos.Length]; var idx = new int[nu * nv * 6]; int W = nu + 1;
        for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++)
        {
            int k = j * W + i; float u = i / (float)nu, v = j / (float)nv; pos[k] = at(u, v); col[k] = (tint?.Invoke(u, v) ?? Colors.White).SrgbToLinear();
            uv[k] = new(i == 0 ? 0 : uv[k - 1].X + pos[k].DistanceTo(pos[k - 1]), j == 0 ? 0 : uv[k - W].Y + pos[k].DistanceTo(pos[k - W]));
        }
        for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++)
        {
            Vector3 P(int a, int b) => pos[Math.Clamp(b, 0, nv) * W + Math.Clamp(a, 0, nu)]; var n = (P(i, j + 1) - P(i, j - 1)).Cross(P(i + 1, j) - P(i - 1, j)); nor[j * W + i] = n.LengthSquared() > 1e-12f ? n.Normalized() : Vector3.Up;
        }
        int q = 0; for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { int a = j * W + i; foreach (int k in new[] { a, a + 1, a + W, a + 1, a + W + 1, a + W }) idx[q++] = k; }
        // Godot draws the side whose corners run clockwise, which is the side the normals point to when they agree with this
        if (idx.Length > 0) { var f = Vector3.Zero; var s = Vector3.Zero; for (int t = 0; t < idx.Length; t += 3) { var face = (pos[idx[t + 2]] - pos[idx[t]]).Cross(pos[idx[t + 1]] - pos[idx[t]]); if (face.Dot(nor[idx[t]]) < 0) (idx[t + 1], idx[t + 2]) = (idx[t + 2], idx[t + 1]); } }
        return Add(parent, m, pos, nor, uv, col, idx, shadow);
    }

    static MeshInstance3D Add(Node3D parent, Material m, Vector3[] pos, Vector3[] nor, Vector2[] uv, Color[] col, int[] idx, bool shadow)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = pos; a[(int)Mesh.ArrayType.Normal] = nor; a[(int)Mesh.ArrayType.TexUV] = uv; a[(int)Mesh.ArrayType.Color] = col; a[(int)Mesh.ArrayType.Index] = idx;
        var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off }; parent.AddChild(n); return n;
    }

    /// A box with worn, rounded edges.
    public static MeshInstance3D Block(Node3D parent, Material m, Vector3 at, Vector3 size, float round = 0.03f, Vector3 turn = default)
    {
        round = MathF.Min(round, MathF.Min(size.X, MathF.Min(size.Y, size.Z)) * 0.45f); var pos = new List<Vector3>(); var nor = new List<Vector3>(); var idx = new List<int>(); const int N = 5; var inner = size / 2 - Vector3.One * round;
        for (int f = 0; f < 6; f++)
        {
            int ax = f / 2, s = f % 2 == 0 ? 1 : -1, b0 = pos.Count; int u = (ax + 1) % 3, v = (ax + 2) % 3;
            for (int j = 0; j <= N; j++) for (int i = 0; i <= N; i++)
            {
                // Points gather at the edges, where the rounding is
                float Spot(int k, int axis) => k switch { 0 => -size[axis] / 2, 1 => -inner[axis] - round * 0.35f, 2 => -inner[axis], 3 => inner[axis], 4 => inner[axis] + round * 0.35f, _ => size[axis] / 2 };
                var p = Vector3.Zero; p[ax] = s * size[ax] / 2; p[u] = Spot(i, u); p[v] = Spot(j, v); var c = p.Clamp(-inner, inner); var n = (p - c).Normalized(); pos.Add(c + n * round); nor.Add(n);
            }
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { int a = b0 + j * (N + 1) + i; int[] q = s > 0 ? [a, a + N + 1, a + 1, a + 1, a + N + 1, a + N + 2] : [a, a + 1, a + N + 1, a + 1, a + N + 2, a + N + 1]; idx.AddRange(q); }
        }
        var o = Add(parent, m, [.. pos], [.. nor], new Vector2[pos.Count], [.. pos.Select(_ => Colors.White)], [.. idx], true); o.Position = at; o.RotationDegrees = turn; return o;
    }

    /// Something turned on a lathe: bottles, posts, plates, cakes. Each point is radius, height.
    public static MeshInstance3D Turned(Node3D parent, Material m, Vector3 at, params (float r, float y)[] line)
    {
        const int N = 28; int rows = line.Length; var o = Sheet(parent, m, N, rows - 1, (u, v) => { int k = (int)MathF.Round(v * (rows - 1)); float a = -u * MathF.Tau; return new(MathF.Cos(a) * line[k].r, line[k].y, MathF.Sin(a) * line[k].r); }); o.Position = at; return o;
    }

    static ArrayMesh? leaf;
    /// Leaves, all drawn at once. where gives each one's place, which way it faces, its size and its colour.
    public static MultiMeshInstance3D Leaves(Node3D parent, int count, Func<Random, (Vector3 at, Vector3 face, float size, Color c)> where, int seed, float through = 0.6f, bool shadow = true)
    {
        if (leaf == null)
        {
            // A leaf folded along its middle
            Vector3[] p = [new(0, -0.5f, 0), new(-0.30f, -0.05f, 0.10f), new(0, 0, 0), new(0.30f, -0.05f, 0.10f), new(0, 0.55f, 0.08f)]; var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = p; a[(int)Mesh.ArrayType.Normal] = new Vector3[] { new(0, 0, 1), new(-0.3f, 0, 0.95f), new(0, 0, 1), new(0.3f, 0, 0.95f), new(0, 0.1f, 1) };
            a[(int)Mesh.ArrayType.Color] = new[] { new Color(0.6f, 0.6f, 0.6f), Colors.White, new Color(0.75f, 0.75f, 0.75f), Colors.White, Colors.White }; a[(int)Mesh.ArrayType.TexUV] = p.Select(q => new Vector2(q.X, q.Y)).ToArray(); a[(int)Mesh.ArrayType.Index] = new[] { 0, 1, 2, 0, 2, 3, 1, 4, 2, 2, 4, 3 }; leaf = new ArrayMesh(); leaf.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
        }
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = leaf, InstanceCount = count }; var r = new Random(seed);
        for (int i = 0; i < count; i++)
        {
            var (at, face, size, c) = where(r); var z = (face.Normalized() + new Vector3((float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f) * 0.9f).Normalized(); var x = z.Cross(MathF.Abs(z.Y) > 0.95f ? Vector3.Right : Vector3.Up).Normalized(); var b = new Basis(x, z.Cross(x), z) * new Basis(Vector3.Back, (float)r.NextDouble() * 6.28f);
            mm.SetInstanceTransform(i, new(b.Scaled(Vector3.One * size), at)); mm.SetInstanceColor(i, c.SrgbToLinear());
        }
        var m = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = Make("leather", Colors.White, 1.5f, 0.2f, new(0.5f, 0.5f, 0.5f), 0.5f, 0.1f, thin: true, through: through), CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off }; parent.AddChild(m); return m;
    }
}
