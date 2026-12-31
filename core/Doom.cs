using System.Numerics;

namespace StanleyCup.Core;

public sealed partial class Fighter
{
    /// Struck this very moment and frozen before being sent flying.
    public bool AboutToFly => launchPending && Hitstop > 0;

    /// True when the hit just landed knocks this fighter out whichever way they steer: they cross the edge while still helpless, touching nothing on the way.
    /// It only looks, so it never changes the fight. Another hit in mid-air could still save them.
    public bool SureKo()
    {
        if (!AboutToFly || State != State.Hitstun) return false;
        float speed = pendingLaunch.Length(); if (speed < 5) return false;
        // Steering is strongest straight across the path, so between the two ends every bend is possible
        for (int i = -4; i <= 4; i++) if (!Leaves(Turned(pendingLaunch, i / 4f * R.SteerDegrees * MathF.PI / 180))) return false;
        return true;
    }

    static Vector2 Turned(Vector2 v, float bend) => new(v.X * MathF.Cos(bend) - v.Y * MathF.Sin(bend), v.X * MathF.Sin(bend) + v.Y * MathF.Cos(bend));

    /// The steering is over once they fly, so a hit that wasn't certain when it landed may be certain now.
    bool SureNow() => State == State.Hitstun && Launch.Length() >= 5 && Leaves(Launch);

    /// Whether they are out within a few frames whatever anyone does: falling past the bottom, or drifting off the side.
    public bool AboutToLeave(int frames)
    {
        if (State is State.Dead or State.Respawn or State.Out || Hitstop > 0) return false;
        var s = W.Stage; var p = Pos + new Vector2(0, Def.Height / 2) + (Vel + Launch) * Dt * frames; return p.X <= s.BlastLeft || p.X >= s.BlastRight || p.Y <= s.BlastBottom || p.Y > s.BlastTop && State == State.Hitstun;
    }

    bool Leaves(Vector2 v)
    {
        var s = W.Stage; float h = Def.Height;
        if (Grounded && v.Y < 0) v.Y *= -0.8f;
        if (Grounded && v.Y <= 1.5f) return false;       // slides along the floor instead
        var p = Pos; float fall = 0;
        for (int left = Hitstun - 1; left > 3; left--)      // a few frames to spare, for a gust of wind
        {
            // The same sums as Integrate
            var was = p; float before = fall, top = p.Y < s.Top ? TopFall * R.OffstageFall : TopFall;
            fall = MathF.Max(fall - Feel.Gravity * Dt, MathF.Min(-top, fall < -top ? fall + 60 * Dt : -top));
            float mean = (before + fall) / 2; p += new Vector2(v.X, mean + v.Y) * Dt; v *= R.LaunchDecay; if (v.LengthSquared() < 0.25f) v = Vector2.Zero;
            if (mean + v.Y <= 0)
            {
                if (was.Y >= s.Top - 1e-3f && p.Y <= s.Top && p.X >= s.Left && p.X <= s.Right) return false;
                foreach (var q in W.Platforms) if (W.Solid(q) && was.Y >= q.Y - 0.3f && p.Y <= q.Y + 0.3f && p.X >= q.Left - 1 && p.X <= q.Right + 1) return false;
            }
            float depth = s.Top - p.Y, hw = MathF.Min(0.4f, depth * 0.6f);
            if (depth > 0 && p.Y + h > s.Bottom && p.X + hw > s.Left && p.X - hw < s.Right) return false;
            float mid = p.Y + h / 2;
            if (p.X <= s.BlastLeft - 0.6f || p.X >= s.BlastRight + 0.6f || mid <= s.BlastBottom || mid >= s.BlastTop) return true;
        }
        return false;
    }
}
