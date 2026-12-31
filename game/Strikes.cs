using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Light attacks as painted strokes in each fighter's own way. The strokes are laid along the real hit areas, so what you see is what hits.
public sealed partial class FighterView
{
    ImmediateMesh strokes = null!, bits = null!; readonly List<(float at, Vector3 grip, Vector3 tip)>[] trail = [[], []];
    public static bool HasStrikes(string name) => StageView.Studio && name == "Perfect Tom";
    public bool Strikes => HasStrikes(F.Def.Name);

    void MakeStrikes()
    {
        strokes = new(); bits = new(); var slash = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/slash.gdshader"), RenderPriority = 1 };
        var flat = Mats.Flat(Colors.White); flat.VertexColorUseAsAlbedo = true; flat.Transparency = BaseMaterial3D.TransparencyEnum.Alpha; flat.CullMode = BaseMaterial3D.CullModeEnum.Disabled; flat.RenderPriority = 2;
        foreach (var (mesh, mat) in new (ImmediateMesh, Material)[] { (strokes, slash), (bits, flat) }) AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 4 });
    }

    /// A crescent of paint along a line. grow is how much of it has been drawn, gone how far it has faded.
    void Stroke(Vector3 a, Vector3 b, Vector3 bow, float half, float grow, float gone, float seed)
    {
        const int N = 26; strokes.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip); var along = (b - a).Normalized(); var side = bow.LengthSquared() > 1e-6f ? bow.Normalized() : new Vector3(-along.Y, along.X, 0);
        for (int i = 0; i <= N; i++)
        {
            float u = i / (float)N, t = u * grow; var c = a.Lerp(b, t) + bow * (4 * t * (1 - t)); float w = half * MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow(Math.Clamp(t, 0.001f, 0.999f), 1.25f)), 0.75f);
            foreach (int v in new[] { 0, 1 }) { strokes.SurfaceSetColor(new(seed, 0, 0, 1 - gone)); strokes.SurfaceSetUV(new(u, v)); strokes.SurfaceAddVertex(c + side * (v == 0 ? w : -w)); }
        }
        strokes.SurfaceEnd();
    }

    int bitCount;
    void Bit(Vector3 at, Vector3 along, float length, float width, Color c)
    {
        if (length < 0.004f || c.A <= 0.01f) return; if (bitCount++ == 0) bits.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        var d = along.Normalized(); var s = new Vector3(-d.Y, d.X, 0).Normalized() * width; Vector3 p = at - d * length, q = at + d * length; foreach (var v in new[] { p, at + s, q, p, q, at - s }) { bits.SurfaceSetColor(c); bits.SurfaceAddVertex(v); }
    }

    void DrawStrikes(float k)
    {
        strokes.ClearSurfaces(); bits.ClearSurfaces(); bitCount = 0; float face = F.Facing;
        bool on = F.State == State.Attack && F.Move is { Charge: null } mv && mv.Swooshes.Count > 0 && mv.Hits.Count > 0;
        // Where the blades have just been
        for (int s = 0; s < 2; s++)
        {
            var t = trail[s]; var j = R.J[10 + s]; float now = clock + k; if (!on || F.MoveFrame < F.Move!.Startup - 1) { t.Clear(); continue; }
            var g = GlobalTransform.AffineInverse() * j.GlobalTransform; if (F.Hitstop == 0 || t.Count == 0) t.Add((now, g * new Vector3(0, -0.16f, 0), g * new Vector3(0, -0.56f, 0))); t.RemoveAll(q => now - q.at > 5.5f); if (t.Count < 4) continue;
            float length = 0; for (int i = 1; i < t.Count; i++) length += t[i].tip.DistanceTo(t[i - 1].tip); if (length < 0.35f) continue; strokes.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
            for (int i = 0; i < t.Count; i++) { float u = i / (t.Count - 1f); foreach (int v in new[] { 0, 1 }) { strokes.SurfaceSetColor(new(0.3f + s * 0.2f, 0, 0, 0.35f + 0.55f * u)); strokes.SurfaceSetUV(new(u, v)); strokes.SurfaceAddVertex(v == 0 ? t[i].tip : t[i].grip.Lerp(t[i].tip, 0.35f)); } } strokes.SurfaceEnd();
        }
        if (!on) return; var m = F.Move!; float f = F.MoveFrame - m.Startup + (F.Hitstop > 0 ? 0 : k - 1); int n = 0;
        foreach (var h in m.Hits)
        {
            n++; if (h.Effect is "wind" or "grab") continue; float t = f - h.From, last = Math.Min(h.To, m.Active - 1) - h.From; if (t < -0.6f || t > last + 7) continue; float grow = Math.Clamp((t + 1.4f) / 2.2f, 0.05f, 1), gone = Math.Clamp((t - MathF.Max(1, last * 0.6f)) / 6.5f, 0, 1);
            Vector3 a = new(h.X * face, h.Y, 0.42f), b = new((h.X2 ?? h.X) * face, h.Y2 ?? h.Y, 0.42f), body = new(0, F.Def.Height * 0.5f, 0.42f); var d = b - a; if (d.Length() < 0.05f) { d = new(face * 0.6f, 0.8f, 0); d *= 0.02f; }
            d = d.Normalized(); var up = new Vector3(-d.Y, d.X, 0); if (up.Dot((a + b) / 2 - body + new Vector3(0, 0.3f, 0)) < 0) up = -up; float r = h.R; Vector3 p = a - d * r * 0.85f, q = b + d * r * 0.98f; float turn = n % 2 == 0 ? -1 : 1, seed = 0.1f + 0.13f * (n + (m.Id.Length % 5));
            // The main cut, and a thinner one crossing under it from the other knife
            Stroke(p, q, up * r * 0.34f, r * 0.80f, grow, gone, seed); Stroke(p - up * r * 0.35f, q - up * r * 0.12f - d * r * 0.3f, -up * r * 0.30f, r * 0.34f, Math.Clamp(grow * 1.1f - 0.15f, 0.05f, 1), Math.Clamp(gone * 1.2f, 0, 1), seed + 0.4f);
            // A glint where the points land, sparks off the steel, and cut grass when it is low
            float age = MathF.Max(0, t), shine = MathF.Exp(-age * 0.42f); var star = q - d * r * 0.25f; var white = new Color(3.2f, 3.0f, 2.6f, Math.Clamp(shine * 1.4f, 0, 1));
            Bit(star, new(0.25f, 1, 0), 0.62f * shine * (0.5f + r), 0.030f, white); Bit(star, new(1, -0.25f, 0), 0.42f * shine * (0.5f + r), 0.024f, white); Bit(star, new(1, 1, 0), 0.20f * shine, 0.016f, white); Bit(star, new(1, -1, 0), 0.20f * shine, 0.016f, white);
            for (int i = 0; i < 13; i++)
            {
                float x = Terrain.Noise(i * 3.7f, n * 5.1f, 9), y = Terrain.Noise(i * 7.3f, n * 2.9f, 31), z = Terrain.Noise(i * 1.9f, n, 77); var v = d * (0.05f + 0.13f * x) + up * (0.15f * (y - 0.35f)); var at = p.Lerp(q, 0.35f + 0.65f * x) + up * r * (y - 0.3f) + v * age * 1.2f - new Vector3(0, 0.0035f * age * age, 0); at.Z += (z - 0.5f) * 0.5f;
                Bit(at, v - new Vector3(0, 0.007f * age, 0), 0.09f * (1 - age / 11) * (0.5f + z), 0.009f, new Color(1.0f, 0.50f + 0.35f * z, 0.16f, Math.Clamp(1.2f - age / 9, 0, 1)));
            }
            if (F.Grounded && h.Y - r < 0.35f) for (int i = 0; i < 18; i++)
            {
                float x = Terrain.Noise(i * 2.3f, n * 4.1f, 5), y = Terrain.Noise(i * 5.9f, n, 13); var at = new Vector3(Mathf.Lerp(p.X, q.X, x), 0.05f, 0.1f + y * 0.6f) + new Vector3(face * 0.03f * y, 0.09f + 0.07f * y, 0) * age - new Vector3(0, 0.0075f * age * age, 0); float w = age * (0.3f + y) + i;
                Bit(at, new(MathF.Cos(w), MathF.Sin(w), 0), 0.055f, 0.012f, new Color("6f9a3a").Lerp(new("c2b060"), x) with { A = Math.Clamp(2 - age / 6, 0, 1) });
            }
        }
        if (bitCount > 0) bits.SurfaceEnd();
    }
}
