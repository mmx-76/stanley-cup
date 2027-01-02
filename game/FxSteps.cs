using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Dust from the feet, and what the dodges leave behind them.
public sealed partial class Fx
{
    sealed class Step { public int Facing; public State State; public float Vel; public int Since = 99; public Node3D? Beer; public int Poured = 999; public float From, Long; public int Way; }
    readonly Dictionary<int, Step> steps = [];

    /// What lies on the ground of each stage.
    Color Ground => Game.StageId.Replace("_big", "") switch { "snowy_mountain" => new(0.93f, 0.95f, 1, 0.85f), "night_dockyard" => new(0.60f, 0.64f, 0.72f, 0.65f), "sky_ruins" => new(0.88f, 0.82f, 0.70f, 0.75f), _ => new(0.90f, 0.82f, 0.68f, 0.75f) };

    /// A puff that is pushed along the ground and curls up as it slows. way is the way it goes, strong is 1 for setting off at a run.
    public void Kick(System.Numerics.Vector2 p, float way, float strong)
    {
        var c = Ground; int n = (int)(3 + 4 * strong);
        for (int i = 0; i < n; i++)
        {
            float u = i / (float)n; var tint = c * R(0.92f, 1.05f); tint.A = c.A * R(0.7f, 1);
            Add(new(p.X + way * (0.10f + 0.34f * u * strong), p.Y + 0.07f + 0.10f * u, R(-0.25f, 0.35f)), new(way * (1.0f + 3.6f * u) * strong + R(-0.3f, 0.3f), 0.35f + 1.5f * u * strong, 0), Vector3.One * (0.10f + 0.075f * strong * (1 - 0.4f * u)) * R(0.85f, 1.2f), R(16, 24) + 6 * strong, tint, 0.9f, 0.88f);
        }
        for (int i = 0; i < 3 * strong; i++) Add(new(p.X, p.Y + 0.05f, R(-0.1f, 0.4f)), new(way * R(2, 6), R(1.5f, 4), 0), Vector3.One * R(0.018f, 0.035f), R(10, 16), c with { A = 1 }, 0, 0.9f);
    }

    /// Puffs on both sides: a landing, or a jump.
    void Burst(System.Numerics.Vector2 p, float strong) { Kick(p, 1, strong * 0.75f); Kick(p, -1, strong * 0.75f); }

    public void Steps(World w, IReadOnlyList<FighterView> views)
    {
        for (int i = 0; i < views.Count; i++)
        {
            var v = views[i]; var f = v.F; if (!steps.TryGetValue(i, out var s)) steps[i] = s = new() { Facing = f.Facing, State = f.State }; s.Since++;
            bool feet = f.Grounded && f.Hitstop == 0;
            // Turning on the spot, turning at a run, and stopping. Setting off has its own event
            if (feet && f.Facing != s.Facing && f.State is State.Walk or State.Idle or State.Crouch && f.Facing != s.Facing && f.Grounded && s.Since > 6) { Kick(f.Pos, -f.Facing, 0.45f); s.Since = 0; }
            if (feet && s.State is State.Run && f.State is State.Idle or State.Crouch && s.State is State.Run && f.Grounded && MathF.Abs(s.Vel) > 4) { Kick(f.Pos + new System.Numerics.Vector2(0.25f * MathF.Sign(s.Vel), 0), MathF.Sign(s.Vel), 0.7f); s.Since = 0; }
            if (feet && f.State == State.Run && f.Frame % 15 == 7) Kick(f.Pos, -f.Facing, 0.25f);
            Dodge(w, v, s); s.Facing = f.Facing; s.State = f.State; s.Vel = f.Vel.X;
        }
    }

    void Dodge(World w, FighterView v, Step s)
    {
        var f = v.F; float t = v.RollAt; int way = f.RollDir; bool first = t >= 0 && s.State != f.State;
        if (f.Hitstop == 0) switch (v.RollStyle)
        {
            case "commando":
                if (first) Kick(f.Pos, -way, 0.8f); if (f.Frame is 8 or 12 or 16) Kick(f.Pos, -way, 0.35f); if (f.Frame == 21) Kick(f.Pos, way, 0.6f); break;
            case "jet":
                if (t is > 0.10f and < 0.82f)
                {
                    var back = f.Pos + new System.Numerics.Vector2(-0.55f * way, 0.62f); for (int k = 0; k < 2; k++) Puff("fire", new(back.X + R(-0.1f, 0.1f), back.Y + R(-0.08f, 0.08f), R(-0.1f, 0.2f)), -way, Colors.White, -0.1f);
                    Add(new(back.X - 0.35f * way, back.Y, R(-0.2f, 0.1f)), new(-way * R(1, 3), R(-0.4f, 0.8f), 0), Vector3.One * R(0.13f, 0.20f), R(18, 28), new(0.93f, 0.93f, 0.96f, 0.75f), 1.1f); if (f.Frame % 3 == 0) Kick(f.Pos, -way, 0.4f);
                }
                if (f.Frame is 20 or 23) Kick(f.Pos + new System.Numerics.Vector2(0.3f * way, 0), way, 0.7f); break;
            case "slide":
                if (first) { s.Poured = 0; s.Way = way; s.From = f.Pos.X + 0.25f * way; s.Long = 4.0f; Pour(f, s); }
                if (f.Frame is > 1 and < 8) for (int k = 0; k < 4; k++) Puff("beer", new(f.Pos.X + way * R(0.5f, 1.3f), f.Pos.Y + R(0.1f, 1.0f), R(0, 0.5f)), way, Colors.White, 0.1f);
                if (t is > 0.38f and < 1.05f) for (int k = 0; k < 3; k++) Add(new(f.Pos.X + way * R(0.5f, 1.0f), f.Pos.Y + 0.06f, R(0.1f, 0.6f)), new(way * R(2, 6), R(1.5f, 4.5f), 0), Vector3.One * R(0.035f, 0.08f), R(12, 22), rng.Next(3) == 0 ? new(1, 0.98f, 0.9f) : new(1, 0.74f, 0.20f), 0, 0.93f); break;
        }
        if (s.Beer == null || s.Poured > 90) { if (s.Beer != null) s.Beer.Visible = false; return; }
        // It runs out ahead of him, lies there for a second, and drains away
        float grow = Math.Clamp(s.Poured / 9f, 0.03f, 1), gone = Math.Clamp((s.Poured - 62) / 26f, 0, 1); s.Beer.Visible = true; s.Beer.Scale = new(grow * s.Long * s.Way, 1, 1 - gone); s.Poured++;
    }

    void Pour(Fighter f, Step s)
    {
        if (s.Beer == null) { s.Beer = Props.BeerSlick(); AddChild(s.Beer); }
        // Only as far as the floor goes
        float left = f.World.Stage.Left, right = f.World.Stage.Right; foreach (var pl in f.World.Platforms) if (MathF.Abs(pl.Y - f.Pos.Y) < 0.12f && pl.Y > f.World.Stage.Top + 0.3f) { left = pl.Left; right = pl.Right; }
        s.Long = Math.Clamp(s.Way > 0 ? right - s.From : s.From - left, 0.3f, 4.0f); s.Beer.Position = new(s.From, f.Pos.Y + 0.012f, 0.12f);
    }
}
