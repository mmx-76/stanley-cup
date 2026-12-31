using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Light attacks as painted strokes in each fighter's own way. The strokes are laid along the real hit areas, so what you see is what hits.
public sealed partial class FighterView
{
    ImmediateMesh strokes = null!, bits = null!; readonly List<(float at, Vector3 grip, Vector3 tip)>[] trail = [[], []]; readonly List<Label3D> letters = []; bool spinning; float spinWidth; int warm = 6, letterCount, bitCount, strokeCount;
    public static bool HasStrikes(string name) => StageView.Studio && Paints.ContainsKey(name);
    public bool Strikes => HasStrikes(F.Def.Name);

    void MakeStrikes()
    {
        if (!Strikes) return; var look = Paints[F.Def.Name];
        strokes = new(); bits = new(); var slash = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/slash.gdshader"), RenderPriority = 1 };
        slash.SetShaderParameter("core", new Color(look.core)); slash.SetShaderParameter("ink", new Color(look.ink)); slash.SetShaderParameter("spark", new Color(look.spark)); slash.SetShaderParameter("power", look.power); for (int i = 0; i < 3; i++) slash.SetShaderParameter("body" + (i + 1), new Color(look.body[i]));
        var flat = Mats.Flat(Colors.White); flat.VertexColorUseAsAlbedo = true; flat.VertexColorIsSrgb = true; flat.Transparency = BaseMaterial3D.TransparencyEnum.Alpha; flat.CullMode = BaseMaterial3D.CullModeEnum.Disabled; flat.RenderPriority = 2;
        foreach (var (mesh, mat) in new (ImmediateMesh, Material)[] { (strokes, slash), (bits, flat) }) AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 4 });
    }

    /// A strip of paint along any line. grow is how much of it has been drawn, gone how far it has faded, way how the paint behaves and shade which of the three colours it is.
    void Paint(Func<float, Vector3> line, Func<float, float> width, float grow, float gone, float seed, int way, float shade, int n = 26)
    {
        if (gone >= 0.995f) return; if (strokeCount++ == 0) strokes.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        var tint = new Color(seed % 1, way / 8f, shade, 1 - gone); Vector3 a0 = default, b0 = default; float u0 = 0; var side = Vector3.Up;
        for (int i = 0; i <= n; i++)
        {
            float u = i / (float)n, t = u * grow; var c = line(t); var d = line(t + 0.01f) - line(t - 0.01f); d.Z = 0; if (d.LengthSquared() > 1e-10f) side = new Vector3(-d.Y, d.X, 0).Normalized() * F.Facing; float w = spinning ? MathF.Min(width(t), spinWidth) : width(t); Vector3 a = c + side * w, b = c - side * w;
            if (i > 0) foreach (var (p, x, y) in new[] { (a0, u0, 0f), (b0, u0, 1f), (a, u, 0f), (a, u, 0f), (b0, u0, 1f), (b, u, 1f) }) { strokes.SurfaceSetColor(tint); strokes.SurfaceSetUV(new(x, y)); strokes.SurfaceAddVertex(p); }
            a0 = a; b0 = b; u0 = u;
        }
    }

    /// A crescent of paint along a bowed line, its cutting edge on the outside of the bow.
    void Stroke(Vector3 a, Vector3 b, Vector3 bow, float half, float grow, float gone, float seed) { var d = b - a; float s = bow.Dot(new Vector3(-d.Y, d.X, 0)) * F.Facing < 0 ? -1 : 1; Paint(t => a.Lerp(b, t) + bow * (4 * t * (1 - t)), t => half * Crescent(t) * s, grow, gone, seed, Bristle, 0); }

    void Tri(Vector3 a, Vector3 b, Vector3 c, Color k) { if (bitCount++ == 0) bits.SurfaceBegin(Mesh.PrimitiveType.Triangles); foreach (var v in new[] { a, b, c }) { bits.SurfaceSetColor(k); bits.SurfaceAddVertex(v); } }
    void Bit(Vector3 at, Vector3 along, float length, float width, Color c)
    {
        if (length < 0.004f || c.A <= 0.01f) return; var d = along.Normalized(); var s = new Vector3(-d.Y, d.X, 0).Normalized() * width; Vector3 p = at - d * length, q = at + d * length; Tri(p, at + s, q, c); Tri(p, q, at - s, c);
    }

    void DrawStrikes(float k)
    {
        strokes.ClearSurfaces(); bits.ClearSurfaces(); bitCount = strokeCount = letterCount = 0; float face = F.Facing;
        bool on = F.State == State.Attack && F.Move is { Charge: null } mv && mv.Swooshes.Count > 0 && mv.Hits.Count > 0;
        // Where Tom's blades have just been
        if (F.Def.Name == "Perfect Tom") for (int s = 0; s < 2; s++)
        {
            var t = trail[s]; var j = R.J[10 + s]; float now = clock + k; if (!on || F.MoveFrame < F.Move!.Startup - 1) { t.Clear(); continue; }
            var g = GlobalTransform.AffineInverse() * j.GlobalTransform; if (F.Hitstop == 0 || t.Count == 0) t.Add((now, g * new Vector3(0, -0.16f, 0), g * new Vector3(0, -0.56f, 0))); t.RemoveAll(q => now - q.at > 5.5f); if (t.Count < 4) continue;
            float length = 0; for (int i = 1; i < t.Count; i++) length += t[i].tip.DistanceTo(t[i - 1].tip); if (length < 0.35f) continue; if (strokeCount++ == 0) strokes.SurfaceBegin(Mesh.PrimitiveType.Triangles);
            void Put(int i, int v) { float u = i / (t.Count - 1f); strokes.SurfaceSetColor(new(0.3f + s * 0.2f, 0, 0, 0.35f + 0.55f * u)); strokes.SurfaceSetUV(new(u, v)); strokes.SurfaceAddVertex(v == 0 ? t[i].tip : t[i].grip.Lerp(t[i].tip, 0.35f)); }
            for (int i = 1; i < t.Count; i++) { Put(i - 1, 0); Put(i - 1, 1); Put(i, 0); Put(i, 0); Put(i - 1, 1); Put(i, 1); }
        }
        if (on)
        {
            var m = F.Move!; float f = F.MoveFrame - m.Startup + (F.Hitstop > 0 ? 0 : k - 1); int n = 0;
            foreach (var h in m.Hits)
            {
                n++; if (h.Effect is "wind" or "grab") continue; float t = f - h.From, last = Math.Min(h.To, m.Active - 1) - h.From; if (t < -0.6f || t > last + 7) continue; float grow = Math.Clamp((t + 1.4f) / 2.2f, 0.05f, 1), gone = Math.Clamp((t - MathF.Max(1, last * 0.6f)) / 6.5f, 0, 1);
                Vector3 a = new(h.X * face, h.Y, 0.42f), b = new((h.X2 ?? h.X) * face, h.Y2 ?? h.Y, 0.42f), body = new(0, F.Def.Height * 0.5f, 0.42f); var d = b - a; if (d.Length() < 0.05f) { d = new(face * 0.6f, 0.8f, 0); d *= 0.02f; }
                d = d.Normalized(); var up = new Vector3(-d.Y, d.X, 0); if (up.Dot((a + b) / 2 - body + new Vector3(0, 0.3f, 0)) < 0) up = -up; float r = h.R;
                PaintMark(new(m.Id, n, a - d * r * 0.85f, b + d * r * 0.98f, d, up, r, t, grow, gone, 0.1f + 0.13f * (n + (m.Id.Length % 5)), F.Grounded && h.Y - r < 0.35f, m.Active >= 8 && m.Id is "air_neutral" or "getup_attack"));
            }
        }
        // Drawn once, far too small to see, so the first attack of a fight does not wait for its paint
        if (warm > 0) { warm--; spinning = false; for (int i = 0; i < 1; i++) { var at = new Vector3(0, 1, 0); Paint(t => at + Vector3.Right * t * 0.002f, _ => 0.001f, 1, 0, 0, Bristle, 0, 2); Tri(at, at + Vector3.Up * 0.001f, at + Vector3.Right * 0.001f, Colors.White); } }
        if (strokeCount > 0) strokes.SurfaceEnd(); if (bitCount > 0) bits.SurfaceEnd(); for (int i = letterCount; i < letters.Count; i++) letters[i].Visible = false;
    }
}
