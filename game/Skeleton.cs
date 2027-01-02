using System.Globalization;
using System.Text;
using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Measures the model in every pose, for the fight rules: where each part of the body is, and how each attack follows its limb.
public sealed partial class FighterView
{
    /// Puts the model itself in a pose, standing still at its full size.
    void PoseModel(Pose q, bool ground)
    {
        R.Show(q, ground); float mid = F.Def.Height / 2 / R.Size, a = Mathf.DegToRad(q.Root + q.Flip), pivot = RollStyle == "commando" ? 0.12f : q.Flip != 0 ? mid - 1 : 0; R.Body.Rotation = new(0, 0, a); R.Body.Position += new Vector3(pivot * MathF.Sin(a), pivot * (1 - MathF.Cos(a)), 0);
        R.Turn.Rotation = new(0, Mathf.DegToRad(Mathf.Lerp(F.Facing > 0 ? -28 : -152, -86, q.Front) + q.Spin), 0); R.Turn.Scale = Vector3.One * R.Size;
    }

    int[] Measure(Pose q, bool ground)
    {
        PoseModel(q, ground); var inv = GlobalTransform.AffineInverse(); var at = new List<int>(); void Point(Node3D on, Vector3 off) { var p = inv * (on.GlobalTransform * off); at.Add((int)MathF.Round(p.X * 100)); at.Add((int)MathF.Round(p.Y * 100)); }
        float belly = F.Def.Parts.Body / R.Size; Point(R.Hips, new(0, 0.02f, 0)); Point(R.Chest, new(0, MathF.Max(0.12f, R.J[0].Position.Y + 0.06f - belly * 0.75f), 0)); Point(R.J[9], new(0.02f, F.Def.Parts.Head / R.Size * 0.85f, 0));
        foreach (int s in new[] { 0, 2 }) { Point(R.J[s], default); Point(R.J[s + 1], default); Point(R.J[s + 1], new(0, -R.Fore - 0.02f, 0)); }
        foreach (int s in new[] { 4, 6 }) { Point(R.J[s], default); Point(R.J[s + 1], default); Point(R.J[s + 1], new(0, -R.Shin + 0.02f, 0)); } return [.. at];
    }

    public string Skeleton()
    {
        var b = new StringBuilder("{\n  // Made by scripts/bodies.ps1 from the model. Centimetres from the feet, facing right.\n  \"states\": {\n"); string Row(int[] p) => "[" + string.Join(",", p) + "]"; var rows = new List<string>();
        void One(string name, IEnumerable<int[]> poses) => rows.Add($"    \"{name}\": [{string.Join(",", poses.Select(Row))}]"); var was = F.State; var grounded = F.Grounded;
        One("idle", [Measure(book["guard"], true)]); foreach (var s in new[] { "crouch", "squat", "spot", "stunned", "holding" }) One(s, [Measure(book[s], true)]); foreach (var s in new[] { "rise", "fall", "djump", "helpless", "airdodge", "held", "ledge" }) One(s, [Measure(book[s], false)]); foreach (var s in new[] { "hurt", "lying", "tripped" }) One(s, [Measure(book[s], true)]);
        One("climb", Enumerable.Range(0, 13).Select(i => Measure(Pose.Lerp(book["ledge"], book["climb"], i / 12f), true)));
        foreach (var (name, st) in new[] { ("walk", State.Walk), ("run", State.Run) }) { F.Set(st); F.Frame = 20; float stride = F.Stride; One(name, Enumerable.Range(0, 8).Select(i => { F.Stride = i / 8f * 1.35f; return Measure(StatePose(), true); }).ToArray()); F.Stride = stride; }
        F.TestRoll(F.Facing); F.Vel = new(F.Facing * 5, 0); One("roll", Enumerable.Range(1, 30).Select(i => { F.Frame = i; return Measure(StatePose(), !(RollStyle == "jet" && RollAt < 0.8f)); }).ToArray()); F.Vel = default; F.Set(State.Idle);
        b.Append(string.Join(",\n", rows)).Append("\n  },\n  \"moves\": {\n"); rows.Clear();
        foreach (var (id, m) in F.Def.Moves)
        {
            F.Grounded = !(id.StartsWith("air_") || id is "special_up"); trails.Clear(); var at = new SortedSet<int> { 1, m.Total }; for (int f = 1; f < m.Total; f += 3) at.Add(f); for (int f = Math.Max(1, m.Startup - 2); f <= m.Startup + Math.Min(m.Active, 6) + 1; f++) at.Add(Math.Min(f, m.Total)); if (book.Move(id) is { } p && (MathF.Abs(p.Strike.Spin) > 60 || MathF.Abs(p.Strike.Flip) > 60)) for (int f = m.Startup; f <= m.Startup + m.Active; f++) at.Add(f);
            var poses = at.Select(f => Measure(MovePose(m, f), F.Grounded)).ToArray(); var hits = id.StartsWith("throw") || id == "pummel" || m.Hits.Count == 0 ? [] : Paths(m);
            rows.Add($"    \"{id}\": {{\"at\": [{string.Join(",", at)}], \"pose\": [{string.Join(",", poses.Select(Row))}], \"hits\": [{string.Join(", ", hits)}]}}");
        }
        F.Grounded = grounded; F.Set(was); trails.Clear(); return b.Append(string.Join(",\n", rows)).Append("\n  }\n}\n").ToString();
    }

    /// For each hit area: which limb makes it, and where that limb is on each active frame.
    IEnumerable<string> Paths(MoveDef m)
    {
        var all = TrailsOf(m); string N(float v) => v.ToString("0.##", CultureInfo.InvariantCulture); var moment = Limbs(m, Enumerable.Range(1, m.Active).Select(i => (float)(m.Startup + i))); bool prop = m.Id.EndsWith("_land") || looks.TryGetValue(m.Id, out var look) && look.Prop != "" || book.Move(m.Id) is { } turns && MathF.Abs(turns.Strike.Spin) > 60;
        for (int n = 0; n < m.Hits.Count; n++)
        {
            var h = m.Hits[n]; var t = all[n]; int from = Math.Clamp(h.From, 0, m.Active - 1), to = Math.Clamp(h.To, from, m.Active - 1); var turn = new int[m.Active]; var reach = Enumerable.Repeat(1f, m.Active).ToArray(); var joint = new Vector2[m.Active]; string limb = "";
            // Parts of a move that share one area, an early and a late hit say, are one swing
            var twins = m.Hits.Where(o => o.X == h.X && o.Y == h.Y && o.X2 == h.X2 && o.Y2 == h.Y2).ToArray(); int first = Math.Clamp(twins.Min(o => o.From), 0, m.Active - 1), last = Math.Clamp(twins.Max(o => o.To), first, m.Active - 1);
            float Opens(int i) => Math.Clamp((i - first + 1f) / Math.Min(last - first + 1, 5), 0, 1); Array.Fill(joint, t.Kind == Kind.Ring ? t.Mid : new Vector2(0, MathF.Min(t.Mid.Y, F.Def.Height * 0.55f)));
            if (t.R > 0)
            {
                var (name, root, tip) = t.Limb == "" ? moment[0] : moment.First(l => l.name == t.Limb); var far = t.A.DistanceTo(root[to]) > t.B.DistanceTo(root[to]) ? t.A : t.B; float Off(int i) => MathF.Abs(Wrap((tip[i] - root[i]).Angle() - (far - root[to]).Angle())); var frames = Enumerable.Range(from, to - from + 1).ToArray(); var swing = Enumerable.Range(first, last - first + 1).ToArray();
                // A limb only carries the area if it really points there at some moment
                if (!prop && t.Kind is Kind.Swing or Kind.Thrust && !prop && t.Limb != "" && swing.Min(Off) < 0.7f)
                {
                    limb = name; float longest = swing.Max(i => tip[i].DistanceTo(root[i])); // A swing that starts behind only counts from where it comes round to the front, and on one frame at least it points just where the attack was designed to land
                    float aim = (far - root[to]).Angle(), wide = MathF.Sin(aim) > 0.6f ? 1.75f : 1.05f; int best = swing.Where(i => Opens(i) >= 0.6f).MinBy(Off); float miss = Wrap((tip[best] - root[best]).Angle() - (far - root[best]).Angle()), low = F.Grounded ? t.R * 0.6f : -99, whole = far.DistanceTo(root[to]);
                    foreach (int i in frames)
                    {
                        joint[i] = root[i]; float way = Math.Clamp(Wrap((tip[i] - root[i]).Angle() - aim - miss), -wide, wide);
                        // and nobody hits the floor they stand on
                        for (int g = 0; g < 40 && root[i].Y + MathF.Sin(aim + way) * whole < MathF.Min(low, far.Y); g++) way += MathF.Cos(aim + way) >= 0 ? 0.05f : -0.05f;
                        if (i == best) { turn[i] = (int)MathF.Round(Mathf.RadToDeg((far - root[i]).Angle())); reach[i] = MathF.Max(0.5f, far.DistanceTo(root[i]) / whole); continue; }
                        turn[i] = (int)MathF.Round(Mathf.RadToDeg(Wrap(aim + way))); reach[i] = Math.Clamp(MathF.Min(tip[i].DistanceTo(root[i]) / longest, 0.6f + 0.4f * Opens(i)), 0.5f, 1);
                    }
                }
                else if (t.Kind != Kind.Charge) foreach (int i in frames) reach[i] = 0.55f + 0.45f * Opens(i);
            }
            yield return $"{{\"limb\": \"{limb}\", \"x\": [{string.Join(",", joint.Select(j => N(j.X)))}], \"y\": [{string.Join(",", joint.Select(j => N(j.Y)))}], \"turn\": [{string.Join(",", turn)}], \"reach\": [{string.Join(",", reach.Select(N))}]}}";
        }
    }
}
