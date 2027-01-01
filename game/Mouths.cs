using Godot;

namespace StanleyCup;

/// Mouths that lie on the face instead of sticking out of it: a flat shape pressed onto whatever is behind it.
public sealed partial class Rig
{
    static readonly Dictionary<string, (ArrayMesh open, ArrayMesh teeth, ArrayMesh shut)> Pressed = [];

    /// Replaces the open mouth, and the shut one too if asked. y is its height on the head, w half its width, lift how far off the surface it sits.
    public void Lips(string id, Node3D on, float y, float w, float lift = 0.004f, bool shut = false, bool teeth = true, float tall = 1)
    {
        (ArrayMesh open, ArrayMesh teeth, ArrayMesh shut) m = Shared.Get(Pressed, id, () =>
        {
            var tris = new List<Vector3>(); Gather(on, Transform3D.Identity, tris, y, w * 1.6f);
            float X(float py, float pz)
            {
                float best = -9;
                for (int i = 0; i + 2 < tris.Count; i += 3)
                {
                    Vector3 a = tris[i], b = tris[i + 1], c = tris[i + 2]; float d = (b.Z - a.Z) * (c.Y - a.Y) - (c.Z - a.Z) * (b.Y - a.Y); if (MathF.Abs(d) < 1e-9f) continue;
                    float u = ((pz - a.Z) * (c.Y - a.Y) - (c.Z - a.Z) * (py - a.Y)) / d, v = ((b.Z - a.Z) * (py - a.Y) - (pz - a.Z) * (b.Y - a.Y)) / d; if (u < -0.001f || v < -0.001f || u + v > 1.001f) continue;
                    best = MathF.Max(best, a.X + u * (b.X - a.X) + v * (c.X - a.X));
                }
                return best;
            }
            // Across from -1 to 1 and down from 0 to 1, between a top and a bottom edge
            ArrayMesh Press(float half, Func<float, float> top, Func<float, float> bottom, float off)
            {
                const int cols = 16, rows = 6; var at = new Vector3[(cols + 1) * (rows + 1)]; float last = 0.2f;
                for (int r = 0; r <= rows; r++) for (int c = 0; c <= cols; c++) { float s = c * 2f / cols - 1, py = y + Mathf.Lerp(top(s), bottom(s), r / (float)rows), pz = s * half, x = X(py, pz); if (x < -8) x = last; last = x; at[r * (cols + 1) + c] = new(x + off, py, pz); }
                var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); st.SetColor(Colors.White);
                for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) { int i = r * (cols + 1) + c; foreach (int k in new[] { i, i + cols + 1, i + 1, i + 1, i + cols + 1, i + cols + 2 }) { st.SetNormal(new Vector3(1, 0.1f, at[k].Z * 3).Normalized()); st.SetColor(Colors.White); st.AddVertex(at[k]); } }
                return st.Commit();
            }
            float Round(float s) => MathF.Sqrt(MathF.Max(0, 1 - s * s)); float wide = w * 0.78f, h = w * 0.95f * tall;
            float Top(float s) => h * 0.30f + h * 0.10f * s * s;
            return (Press(wide, Top, s => Top(s) - h * Round(s), lift), Press(wide * 0.80f, s => Top(s) - h * 0.02f, s => Top(s) - h * 0.24f * MathF.Pow(Round(s), 0.6f), lift + 0.002f),
                Press(w * 0.9f, s => w * (0.24f * s * s - 0.06f) + 0.0045f * Round(s), s => w * (0.24f * s * s - 0.06f) - 0.0045f * Round(s), lift));
        });
        void Put(Node3D to, ArrayMesh mesh, string colour) => to.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = M(colour, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        foreach (var n in MouthOpen.GetChildren()) { MouthOpen.RemoveChild(n); n.Free(); }
        Put(MouthOpen, m.open, "3a1a1e"); if (teeth) Put(MouthOpen, m.teeth, "f1ece2");
        if (!shut) return;
        foreach (var n in MouthShut.GetChildren()) { MouthShut.RemoveChild(n); n.Free(); }
        Put(MouthShut, m.shut, "3a1a1e");
    }

    /// The corners of every triangle. Mesh.GetFaces keeps its answer inside the mesh, and the game crashed when two threads asked the same mesh at once.
    public static Vector3[] Corners(Mesh mesh)
    {
        var all = new List<Vector3>();
        for (int s = 0; s < mesh.GetSurfaceCount(); s++)
        {
            using var a = mesh.SurfaceGetArrays(s); var at = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var index = a[(int)Mesh.ArrayType.Index]; if (index.VariantType == Variant.Type.Nil) all.AddRange(at); else foreach (int k in index.AsInt32Array()) all.Add(at[k]);
        }
        return [.. all];
    }

    void Gather(Node3D n, Transform3D t, List<Vector3> into, float y, float near)
    {
        foreach (var child in n.GetChildren())
        {
            if (child is not Node3D c || c == MouthOpen || c == MouthShut || c == Eyes || c == Shut) continue; var at = t * c.Transform;
            if (c is MeshInstance3D { Mesh: { } mesh } i && i.CastShadow != GeometryInstance3D.ShadowCastingSetting.ShadowsOnly && !((string)i.Name).StartsWith("hair"))
            {
                var f = Corners(mesh);
                for (int k = 0; k + 2 < f.Length; k += 3)
                {
                    Vector3 a = at * f[k], b = at * f[k + 1], d = at * f[k + 2]; if (MathF.Max(a.X, MathF.Max(b.X, d.X)) < 0) continue;
                    if (MathF.Min(a.Y, MathF.Min(b.Y, d.Y)) > y + near || MathF.Max(a.Y, MathF.Max(b.Y, d.Y)) < y - near || MathF.Min(a.Z, MathF.Min(b.Z, d.Z)) > near || MathF.Max(a.Z, MathF.Max(b.Z, d.Z)) < -near) continue;
                    into.Add(a); into.Add(b); into.Add(d);
                }
            }
            Gather(c, at, into, y, near);
        }
    }
}
