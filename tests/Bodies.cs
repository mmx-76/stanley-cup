using System.Numerics;
using StanleyCup.Core;

/// The parts that can be hit follow the head, body, arms and legs, and attacks follow the limb that makes them.
static class Bodies
{
    public static void Run(GameData data, Action<bool, string> check)
    {
        foreach (var (id, def) in data.Fighters)
        {
            check(def.Body != null, $"{id} has a measured skeleton (scripts/bodies.ps1)"); if (def.Body is not { } body) continue;
            var w = new World(data.Rules, data.Feels["balanced"], data.Stages["practice_yard"], def, data.Fighters["foxy"]); var f = w.Fighters[0]; w.Fighters[1].Place(new(50, 0), -1);
            foreach (var (name, m) in def.Moves)
            {
                if (!body.Moves.TryGetValue(name, out var b)) { check(false, $"{id} {name} is measured"); continue; }
                check(b.At.Length > 0 && b.At[^1] == m.Total && b.At.Length == b.Pose.Length && b.Pose.All(p => p.Length == BodyDef.Points * 2), $"{id} {name}: measured for a move of another length, run scripts/bodies.ps1");
                if (m.Hits.Count == 0 || name.StartsWith("throw") || name == "pummel") continue;
                check(b.Hits.Count == m.Hits.Count && b.Hits.All(h => new[] { h.X.Length, h.Y.Length, h.Turn.Length, h.Reach.Length }.All(n => n == m.Active)), $"{id} {name}: its hit areas have changed since they were measured, run scripts/bodies.ps1");
                // On one frame at least the area is where the fighter's file puts it
                f.Place(new(0, 0), 1); f.StartMove(m); var near = Enumerable.Repeat(99f, m.Hits.Count).ToArray();
                for (int i = m.Startup + 1; i <= m.Startup + m.Active; i++) { f.MoveFrame = i; foreach (var (h, c) in f.ActiveHits()) { var full = Fighter.Shape(h, f.Pos, f.Facing, f.Zone?.Size ?? 1); int n = m.Hits.IndexOf(h); near[n] = MathF.Min(near[n], MathF.Min(MathF.Max(0, Vector2.Distance(c.B, full.B)), Vector2.Distance(c.B, full.A))); } }
                // Parts that share one area are one swing, and it is enough that one of them gets there
                for (int i = 0; i < near.Length; i++) for (int j = 0; j < near.Length; j++) if (m.Hits[i] is var p && m.Hits[j] is var q && p.X == q.X && p.Y == q.Y && p.X2 == q.X2 && p.Y2 == q.Y2) near[i] = MathF.Min(near[i], near[j]);
                for (int i = 0; i < near.Length; i++) check(near[i] < 0.15f, $"{id} {name}: hit area {i + 1} comes no nearer than {near[i]:0.00} m to where it should land");
            }
            // Mirrored exactly, and ducking gets the head out of the way
            f.Set(State.Idle); f.Move = null; f.Place(new(0, 0), 1); f.Grounded = true; var right = f.Parts().ToArray(); f.Facing = -1; var left = f.Parts().ToArray(); check(right.Length == BodyDef.Count && right.Zip(left).All(p => MathF.Abs(p.First.A.X + p.Second.A.X) < 1e-4f), $"{id}: the same body facing left");
            float top = right.Max(c => MathF.Max(c.A.Y, c.B.Y) + c.R); f.Set(State.Crouch); float low = f.Parts().Max(c => MathF.Max(c.A.Y, c.B.Y) + c.R); check(low < top - 0.1f, $"{id} ducks: {top:0.00} to {low:0.00} m"); check(MathF.Abs(top - def.Height) < 0.45f, $"{id} is {def.Height:0.00} m tall and can be hit up to {top:0.00}");
            var over = new Vector2(0, (top + low) / 2 + 0.12f); var swing = new Capsule(over with { X = -1 }, over with { X = 1 }, 0.1f); f.Set(State.Idle); check(f.Touched(swing, out _), $"{id} standing is hit by a high swing"); f.Set(State.Crouch); if (top - low > 0.3f) check(!f.Touched(swing, out _), $"{id} ducks under a high swing");
        }
    }
}
