using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// The trail an attack leaves: it follows the blade, fist, foot or prop along the path it really takes, and its outer edge reaches exactly as far as the attack hits.
public sealed partial class FighterView
{
    public enum Kind { Swing, Thrust, Ring, Charge }
    /// One hit area's trail, for a fighter facing right at x 0. Each point has an outer and an inner edge; the last point is where the limb ends up.
    public sealed class Trail { public Kind Kind; public readonly List<(Vector2 o, Vector2 i)> Points = []; public Vector2 Mid, Along; public float R; public string Limb = ""; public int Turn = 1; public Vector2 A, B; }
    readonly Dictionary<(string, int, bool), Trail[]> trails = [];
    ShaderMaterial trailMat = null!; float[]? reach; (Node3D? hilt, Node3D? tip)[] marks = [];

    static Vector2 Flat(Vector3 v) => new(v.X, v.Y);
    static float Wrap(float a) { while (a > MathF.PI) a -= MathF.Tau; while (a < -MathF.PI) a += MathF.Tau; return a; }

    /// How far down from a joint its model goes: a knife or a bat hangs below the hand.
    float Below(Node3D joint)
    {
        float low = 0; var inv = joint.GlobalTransform.AffineInverse();
        void Look(Node n) { if (n is MeshInstance3D { Mesh: not null, Visible: true } m) { var b = (inv * m.GlobalTransform) * m.GetAabb(); if (b.Size.Length() < 2.5f) low = MathF.Max(low, -b.Position.Y); } foreach (var c in n.GetChildren()) Look(c); }
        foreach (var c in joint.GetChildren()) Look(c); return Math.Clamp(low, 0, 1.4f);
    }

    /// Plays the strike through on the model, in small steps, and notes where every limb goes.
    (string name, Vector2[] root, Vector2[] tip)[] Limbs(MoveDef m)
    {
        // A model with markers on its blades (blade_r_base, blade_r_tip and the same with l) says for itself where they are
        if (reach == null) { Node3D? Mark(string n) => R.Turn.FindChild(n, true, false) as Node3D; marks = [(Mark("blade_r_base"), Mark("blade_r_tip")), (Mark("blade_l_base"), Mark("blade_l_tip"))]; reach = [Below(R.J[10]), Below(R.J[11])]; for (int i = 0; i < 2; i++) if (marks[i] is ({ } from0, { } to0)) reach[i] = from0.GlobalPosition.DistanceTo(to0.GlobalPosition) / 0.7f; }
        int from = Math.Max(1, m.Startup - 2), end = m.Startup + m.Active; var times = new List<float>(); for (int i = 0; i <= 12; i++) times.Add(from + i * 0.25f);
        if (book.Move(m.Id) is { } p && (MathF.Abs(p.Strike.Spin) > 60 || MathF.Abs(p.Strike.Flip) > 60)) for (float t = from + 3.5f; t <= end; t += 0.5f) times.Add(t);
        string[] names = ["right hand", "left hand", "right foot", "left foot", "head"]; var made = names.Select(n => (n, new Vector2[times.Count], new Vector2[times.Count])).ToArray(); var inv = GlobalTransform.AffineInverse(); float mid = F.Def.Height / 2 / R.Size, face = F.Facing;
        for (int i = 0; i < times.Count; i++)
        {
            var q = MovePose(m, times[i]); R.Show(q, F.Grounded); float a = Mathf.DegToRad(q.Root + q.Flip), pivot = q.Flip != 0 ? mid - 1 : 0; R.Body.Rotation = new(0, 0, a); R.Body.Position += new Vector3(pivot * MathF.Sin(a), pivot * (1 - MathF.Cos(a)), 0);
            R.Turn.Rotation = new(0, Mathf.DegToRad(Mathf.Lerp(F.Facing > 0 ? -28 : -152, -86, q.Front) + q.Spin), 0); R.Turn.Scale = Vector3.One * R.Size;
            for (int l = 0; l < 5; l++) { var (root, tip) = l < 2 ? (R.J[l * 2], R.J[10 + l]) : l < 4 ? (R.J[l * 2], R.J[l * 2 + 1]) : (R.J[8], R.J[9]); var end3 = l < 2 ? new Vector3(0, -reach[l] - 0.05f, 0) : l < 4 ? new Vector3(0, -R.Shin - 0.05f, 0) : new Vector3(0, 0.45f, 0); var u = Flat(inv * root.GlobalPosition); var v = Flat(inv * (l < 2 && marks[l].tip is { } mark ? mark.GlobalPosition : tip.GlobalTransform * end3)); made[l].Item2[i] = u with { X = u.X * face }; made[l].Item3[i] = v with { X = v.X * face }; }
        }
        return made;
    }

    static float ToSegment(Vector2 p, Vector2 a, Vector2 b) => Geo.PointSegment(new(p.X, p.Y), new(a.X, a.Y), new(b.X, b.Y));
    /// Where a ray from o leaves a rounded hit area, and where it came in. Nothing if it misses.
    static (float i, float o)? Across(Vector2 o, float angle, Vector2 a, Vector2 b, float r)
    {
        var d = new Vector2(MathF.Cos(angle), MathF.Sin(angle)); float first = -1, last = -1; for (float s = 0; s < 6; s += 0.02f) if (ToSegment(o + d * s, a, b) <= r) { if (first < 0) first = s; last = s; } return first < 0 ? null : (first, last);
    }

    Trail[] TrailsOf(MoveDef m)
    {
        var key = (m.Id, F.Facing, F.Grounded); if (trails.TryGetValue(key, out var done)) return done; var limbs = Limbs(m); var drift = m.Motion.Count > 0 ? m.Motion.Max(q => MathF.Abs(q.Vx ?? 0)) : 0; int n = 0; var line = m.Hits.Where(h => h.Effect is not ("wind" or "grab" or "stun")).ToArray();
        return trails[key] = [.. m.Hits.Select(h => h.Effect is "wind" or "grab" or "stun" ? new Trail() : Plan(h, limbs, drift, n++))];
    }

    Trail Plan(HitDef h, (string name, Vector2[] root, Vector2[] tip)[] limbs, float drift, int n)
    {
        Vector2 a = new(h.X, h.Y), b = new(h.X2 ?? h.X, h.Y2 ?? h.Y); float r = h.R; var middle = (a + b) / 2; var trail = new Trail { R = r, A = a, B = b, Mid = middle }; var body = new Vector2(0, F.Def.Height * 0.52f);
        // The limb that ends up nearest the hit area after moving the furthest
        float Score((string, Vector2[] root, Vector2[] tip) l) { float far = 0; for (int i = 1; i < l.tip.Length; i++) far += l.tip[i].DistanceTo(l.tip[i - 1]); return MathF.Max(0, ToSegment(l.tip[Math.Min(12, l.tip.Length - 1)], a, b) - r) - 0.30f * MathF.Min(far, 2.5f); }
        var best = limbs.MinBy(Score); trail.Limb = best.name; int at = Math.Min(12, best.tip.Length - 1); var root = best.root[at]; var tip = best.tip[at];
        // All round the body: a ring, or the front of a charge
        bool round = ToSegment(body, a, b) < r * 0.75f && MathF.Abs(middle.X) < MathF.Max(0.45f, r * 0.5f);
        if (round)
        {
            trail.Kind = drift > 6.5f ? Kind.Charge : Kind.Ring; float turn = 0; for (int i = 1; i < best.tip.Length; i++) turn += Wrap((best.tip[i] - body).Angle() - (best.tip[i - 1] - body).Angle()); trail.Turn = turn > 0 ? 1 : -1; return trail;
        }
        // The swing seen from where the arm or leg joins the body
        var o = root; var far = a.DistanceTo(o) > b.DistanceTo(o) ? a : b; if (far.DistanceTo(o) < 0.35f) { o = body; } if (far.DistanceTo(o) < 0.2f) o = body - new Vector2(0.3f, 0);
        float aim = (far - o).Angle(), start = 0, last = (best.tip[0] - o).Angle(), sweep = 0; for (int i = 1; i < best.tip.Length; i++) { float now = (best.tip[i] - o).Angle(); sweep += Wrap(now - last); last = now; } start = last - sweep;
        float lo = 0, hi = 0; for (int i = 1; i <= 90; i++) { float g = i * MathF.PI / 90; if (hi == (i - 1) * MathF.PI / 90 && Across(o, aim + g, a, b, r) != null) hi = g; if (lo == -(i - 1) * MathF.PI / 90 && Across(o, aim - g, a, b, r) != null) lo = -g; } lo = MathF.Max(lo, -1.3f); hi = MathF.Min(hi, 1.3f);
        trail.Along = (far - o).Normalized(); float back = Wrap(start - aim); trail.Turn = back > 0 ? -1 : 1;
        float blade = best.name.EndsWith("hand") && reach![best.name[0] == 'r' ? 0 : 1] is > 0.25f and var down ? MathF.Min(0.75f, 0.30f + down * 0.5f) : best.name.EndsWith("foot") ? 0.44f : 0.40f;
        if (MathF.Abs(sweep) < 0.55f || MathF.Abs(back) < 0.35f)
        {
            // Straight out: a slim streak along the arm, to exactly as far as it hits
            trail.Kind = Kind.Thrust; var end = far + trail.Along * r; var begin = o + trail.Along * MathF.Min(0.2f, far.DistanceTo(o) * 0.25f); var side = new Vector2(-trail.Along.Y, trail.Along.X);
            for (int i = 0; i <= 28; i++) { float u = i / 28f; trail.Points.Add((begin.Lerp(end, u) + side * r * 0.46f * MathF.Pow(u, 0.8f) * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(u, 5))), begin.Lerp(end, u))); } return trail;
        }
        // Round in an arc: from where the limb started, at most 160 degrees before, to where it ends, and always past the middle of the hit area
        float finish = trail.Turn * MathF.Max(0, Wrap(start + sweep - aim) * trail.Turn), stop = Math.Clamp(finish, lo * 0.9f, hi * 0.9f); if (MathF.Abs(stop) < 0.45f * MathF.Abs(trail.Turn > 0 ? hi : lo)) stop = 0.45f * (trail.Turn > 0 ? hi : lo);
        float go = Math.Clamp(back, -2.8f, 2.8f); float edge = MathF.Abs(trail.Turn > 0 ? lo : hi); go = -trail.Turn * Math.Clamp(MathF.Abs(go), edge + 0.35f, edge + 0.75f); float most = Across(o, aim, a, b, r)?.o ?? far.DistanceTo(o) + r, arm = MathF.Min(most, MathF.Max(most * 0.55f, MathF.Min(most * 0.8f, tip.DistanceTo(o))));
        for (int i = 0; i <= 48; i++)
        {
            float u = i / 48f, g = Mathf.Lerp(go, stop, u), outer = arm + (most - arm) * MathF.Exp(-g * g / 0.7f); var d = new Vector2(MathF.Cos(aim + g), MathF.Sin(aim + g));
            trail.Points.Add((o + d * outer, o + d * (outer - MathF.Min(blade, outer * 0.58f) * MathF.Pow(MathF.Sin(MathF.PI * (0.02f + 0.66f * u)), 0.75f))));
        }
        return trail;
    }

    public Trail[] TrailNow => F.Move == null ? [] : TrailsOf(F.Move);

    void MakeTrails()
    {
        trailMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/trail.gdshader"), RenderPriority = 1 }; if (Paints.TryGetValue(F.Def.Name, out var look)) { trailMat.SetShaderParameter("core", new Color(look.core)); trailMat.SetShaderParameter("body", new Color(look.body[0])); trailMat.SetShaderParameter("body2", new Color(look.body[1])); }
        swoosh.MaterialOverride = trailMat; swoosh.ExtraCullMargin = 4; way = Ways.GetValueOrDefault(F.Def.Name);
    }
    int way;
    static readonly Dictionary<string, int> Ways = new() { ["Cal (Bulk)"] = Liquid, ["Glug"] = Liquid, ["Luc"] = Fire, ["Ajay"] = Strands, ["Arun"] = Code, ["James"] = Cloth, ["Gog"] = Powder };

    int quads;
    void Ribbon(Func<float, (Vector2 o, Vector2 i)> at, float from, float to, float gone, float seed, float strong, int n, float z = 0.40f)
    {
        if (to - from < 0.01f || gone > 0.98f) return; if (quads++ == 0) swooshMesh.SurfaceBegin(Mesh.PrimitiveType.Triangles); var tint = new Color(seed % 1, way / 8f, strong, 1 - gone); (Vector2 o, Vector2 i) p = at(from); float u0 = 0; float face = F.Facing;
        for (int k = 1; k <= n; k++) { float u = k / (float)n; var q = at(Mathf.Lerp(from, to, u)); foreach (var (v, x, y) in new[] { (p.o, u0, 0f), (p.i, u0, 1f), (q.o, u, 0f), (q.o, u, 0f), (p.i, u0, 1f), (q.i, u, 1f) }) { swooshMesh.SurfaceSetColor(tint); swooshMesh.SurfaceSetUV(new(x, y)); swooshMesh.SurfaceAddVertex(new(v.X * face, v.Y, z)); } p = q; u0 = u; }
    }

    void DrawTrails(float k)
    {
        quads = 0; if (F.State != State.Attack || F.Move is not { } m || m.Hits.Count == 0) return; float f = F.MoveFrame - m.Startup + (F.Hitstop > 0 ? 0 : k - 1); if (f < -2.5f || f > m.Hits.Max(h => Math.Min(h.To, m.Active)) + 9) return; var all = TrailsOf(m); float wide = F.Zone?.Size ?? 1;
        // A charged attack burns hotter the longer it was held
        bool big = m.Charge != null; var heat = F.Zone is { } zone ? new Color(zone.Colour) : new Color(1, 0.50f, 0.10f); trailMat.SetShaderParameter("burn", big ? heat with { A = 0.25f + 0.5f * Math.Clamp(F.ChargeFrames / (float)m.Charge!.MaxFrames, 0, 1) } : new Color(0, 0, 0, 0));
        var seen = new List<Trail>();
        for (int n = 0; n < m.Hits.Count; n++)
        {
            var h = m.Hits[n]; var t = all[n]; if (t.R == 0) continue; float now = f - h.From, last = Math.Min(h.To, m.Active - 1) - h.From; if (now < -2.2f || now > last + 7) continue; if (h.From > 0 && now < -1) continue;
            // Two hit areas along one blade share a trail: only the one that reaches further is drawn
            if (t.Kind != Kind.Ring && m.Hits.Where((x, j) => j != n && all[j].R > 0 && all[j].Kind == t.Kind && all[j].Limb == t.Limb && x.From <= h.To && x.To >= h.From && all[j].Along.Dot(t.Along) > 0.93f).Any(x => { int j = m.Hits.IndexOf(x); float mine = (t.Points.Count > 0 ? t.Points[^1].o : t.Mid).Length(), other = (all[j].Points.Count > 0 ? all[j].Points[^1].o : all[j].Mid).Length(); return other > mine || other == mine && j < n; })) continue;
            float head = Mathf.SmoothStep(0, 1, Math.Clamp((now + 2.2f) / 2.6f, 0, 1)), after = MathF.Max(0, now - MathF.Max(last, 1)), gone = Math.Clamp(after / 6.5f, 0, 1), seed = 0.13f * (n + m.Id.Length % 7); Vector2 Big(Vector2 v) => wide == 1 ? v : t.Mid + (v - t.Mid) * wide + new Vector2(t.Mid.X * (wide - 1), 0); var pts = t.Points;
            (Vector2 o, Vector2 i) Point(float u) { float x = Math.Clamp(u, 0, 1) * (pts.Count - 1); int j = Math.Min((int)x, pts.Count - 2); var (p, q) = (pts[j], pts[j + 1]); return (Big(p.o.Lerp(q.o, x - j)), Big(p.i.Lerp(q.i, x - j))); }
            switch (t.Kind)
            {
                case Kind.Swing:
                    Ribbon(Point, 0.35f * Math.Clamp(now / 6, 0, 1) + 0.45f * gone, head, gone, seed, 1, 36); break;
                case Kind.Thrust:
                    {
                        // The streak itself, lit along its middle, and a short curve in front that is as tall as the hit
                        float from = 0.25f * Math.Clamp(now / 6, 0, 1) + 0.55f * gone; foreach (int s in Two) Ribbon(u => { var (o, i) = Point(u); return (i, s > 0 ? o : i * 2 - o); }, from, head, gone, seed + s * 0.2f, 1, 26);
                        if (now > -1) { var tip = t.Along.X * t.A.X + t.Along.Y * t.A.Y > t.Along.X * t.B.X + t.Along.Y * t.B.Y ? t.A : t.B; float g0 = t.Along.Angle(), open = 1.15f * Math.Clamp((now + 1.6f) / 2, 0.2f, 1); foreach (int s in Two) Ribbon(u => { float g = g0 + s * open * (1 - u); var v = new Vector2(MathF.Cos(g), MathF.Sin(g)); return (Big(tip + v * t.R), Big(tip + v * t.R * (1 - 0.34f * u))); }, 0, 1, gone, seed + 0.1f * s, 0.9f, 14, 0.42f); }
                        break;
                    }
                case Kind.Ring:
                    {
                        var d = t.B - t.A; float lng = d.Length(), turn = now * 0.55f + 0.6f, len = MathF.Min(4.6f, 1.2f + (now + 2.2f) * 1.1f);
                        (Vector2, Vector2) Edge(float g, float deep) { var v = new Vector2(MathF.Cos(g), MathF.Sin(g)); float e = Across(t.Mid, g, t.A, t.B, t.R)?.o ?? t.R; return (Big(t.Mid + v * e), Big(t.Mid + v * e * (1 - deep))); }
                        foreach (int s in new[] { 0, 1 }) Ribbon(u => Edge(t.Turn * (turn - (1 - u) * len * 0.5f) + s * MathF.PI, 0.30f * Crescent(u) * (1 - 0.5f * gone)), 0, 1, gone, seed + s * 0.3f, 1, 26); break;
                    }
                default:
                    {
                        // The front of the charge, with two lines streaming back from it
                        var go = F.Vel.Length() > 1 ? new Vector2(F.Vel.X * F.Facing, F.Vel.Y).Normalized() : Vector2.Right; var side = new Vector2(-go.Y, go.X); float g0 = go.Angle(), stream = MathF.Min(1.6f, F.Vel.Length() * 0.10f) * head;
                        (Vector2, Vector2) Bow(float u) { float w = (u - 0.5f) * 2, a = MathF.Abs(w); if (a <= 0.5f) { float g = g0 + w * 2 * 1.45f; var v = new Vector2(MathF.Cos(g), MathF.Sin(g)); float e = Across(t.Mid, g, t.A, t.B, t.R)?.o ?? t.R; return (Big(t.Mid + v * e), Big(t.Mid + v * e * (1 - 0.34f * MathF.Cos(w * 2) + 0.04f))); } { float g = g0 + MathF.Sign(w) * 1.45f; var v = new Vector2(MathF.Cos(g), MathF.Sin(g)); float e = Across(t.Mid, g, t.A, t.B, t.R)?.o ?? t.R, back = (a - 0.5f) * 2; return (Big(t.Mid + v * e - go * back * stream), Big(t.Mid + v * e * (0.84f + 0.15f * back) - go * back * stream)); } }
                        Ribbon(u => Bow(0.5f - u * 0.5f), 0, 1, Math.Clamp(gone + 0.1f, 0, 1), seed, 0.9f, 30); Ribbon(u => Bow(0.5f + u * 0.5f), 0, 1, Math.Clamp(gone + 0.1f, 0, 1), seed + 0.3f, 0.9f, 30); break;
                    }
            }
        }
        if (quads > 0) swooshMesh.SurfaceEnd();
    }
}
