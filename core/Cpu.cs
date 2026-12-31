using System.Numerics;

namespace StanleyCup.Core;

/// What a computer player knows about a move, worked out from the fighter's data file.
sealed class MoveInfo
{
    public required MoveDef Def;
    public float MinX, MaxX, MinY, MaxY, Damage, Base, Growth, Angle;
    public bool Shoots, Grabs, Guards;
    public float Forward;        // how far it carries the fighter before the end of its active frames
    public float Rise;
}

/// A computer player. It sees the same fight as a person, a few frames late, and presses the same buttons.
/// Nothing here is written for one particular fighter: it reads their moves from the data.
public sealed class Cpu
{
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<FighterDef, Dictionary<string, MoveInfo>> Known = [];
    readonly Random rng; int misjudged;
    readonly int level, react;
    readonly float skill;
    readonly Queue<InputFrame> plan = new();
    int think, target = -1, retarget, patience, sinceSeen, mash;
    float wander;
    readonly Dictionary<string, float> recent = [];   // how much each move has been used lately

    public Cpu(int level, int seed)
    {
        this.level = Math.Clamp(level, 1, 9);
        rng = new Random(seed);
        skill = (this.level - 1) / 8f;
        react = (int)MathF.Round(22 - 15 * skill);
    }

    bool Chance(float p) => rng.NextDouble() < p;

    static Dictionary<string, MoveInfo> Info(FighterDef d)
    {
        lock (Known)
        {
            if (Known.TryGetValue(d, out var known)) return known;
            var map = new Dictionary<string, MoveInfo>();
            foreach (var (id, m) in d.Moves)
            {
                var i = new MoveInfo { Def = m, MinX = 99, MaxX = -99, MinY = 99, MaxY = -99 };
                float fx = 0, fy = 0, vy = 0;
                var offs = new Vector2[m.Total + 2];
                for (int t = 1; t <= m.Total; t++)
                {
                    float vx = 0; bool vertical = false;
                    foreach (var mo in m.Motion) if (t >= mo.From && t <= mo.To) { vx = mo.Vx ?? vx; if (mo.Vy is float v) { vy = v; vertical = true; } }
                    if (m.Aim is { } a && t >= a.From && t <= a.To) { if (a.Level || a.Full) vx = a.Speed; else { vy = a.Speed; vertical = true; } }
                    fx += vx / 60; fy += vy / 60; if (!vertical) vy = MathF.Max(0, vy - 38f / 60);
                    offs[t] = new(fx, fy);
                    if (t <= m.Startup + m.Active) { i.Forward = fx; }
                    i.Rise = MathF.Max(i.Rise, fy);
                }
                foreach (var h in m.Hits)
                {
                    if (h.Effect == "wind") continue;
                    foreach (int t in new[] { m.Startup + 1 + h.From, Math.Min(m.Startup + m.Active, m.Startup + 1 + h.To) })
                    {
                        var o = offs[Math.Clamp(t, 0, m.Total)];
                        i.MinX = MathF.Min(i.MinX, MathF.Min(h.X, h.X2 ?? h.X) - h.R + o.X); i.MaxX = MathF.Max(i.MaxX, MathF.Max(h.X, h.X2 ?? h.X) + h.R + o.X);
                        i.MinY = MathF.Min(i.MinY, MathF.Min(h.Y, h.Y2 ?? h.Y) - h.R + o.Y); i.MaxY = MathF.Max(i.MaxY, MathF.Max(h.Y, h.Y2 ?? h.Y) + h.R + o.Y);
                    }
                    i.Base = h.Base; i.Growth = MathF.Max(i.Growth, h.Growth); i.Angle = h.Angle;
                    if (h.Effect == "grab") i.Grabs = true;
                }
                // Several boxes in one group are one hit, wherever it lands
                i.Damage += m.Hits.Where(h => h.Effect != "wind").GroupBy(h => h.Group).Sum(g => g.Max(h => h.Damage + (h.Effect is "stun" or "trip" ? 7 : 0)));
                for (var n = m; n.Next != null && d.Moves.TryGetValue(n.Next, out var after) && after != m; n = after) i.Damage += after.Hits.Max(h => h.Damage) * 0.8f;
                if (m.Spawn != null)
                {
                    var p = d.Projectiles[m.Spawn];
                    i.Shoots = true; i.Damage += p.Hit.Damage;
                    float reach = p.ReturnAfter > 0 ? p.Speed * p.ReturnAfter / 60f * 0.8f : p.Speed * p.Life / 60f;
                    if (p.Gravity && p.Speed > 0 && p.Bounces == 0 && p.VanishOnHit) reach = MathF.Min(reach, p.Speed * 0.8f);
                    i.MinX = 0; i.MaxX = p.Speed > 0 ? MathF.Min(11, reach) : p.X + 0.5f; i.MinY = -0.3f; i.MaxY = p.Y + 1;
                }
                i.Guards = m.Guard != null;
                map[id] = i;
            }
            Known.Add(d, map);
            return map;
        }
    }

    public InputFrame Think(World w, Fighter me)
    {
        if (me.State is State.Out or State.Dead) { plan.Clear(); return default; }
        if (plan.Count > 0 && !Interrupted(me)) return plan.Dequeue();
        plan.Clear();
        if (--retarget <= 0 || target < 0 || Gone(w.Fighters[target])) { target = Pick(w, me); retarget = 90 + rng.Next(90); }
        if (target < 0) return default;
        var foe = w.Fighters[target];
        var s = w.Stage;

        switch (me.State)
        {
            case State.Respawn: return new() { X = me.Frame > 40 ? (foe.Pos.X > me.Pos.X ? 1 : -1) : 0 };
            case State.Hitstun: return Survive(w, me);
            case State.Held: case State.Stunned: return Mash(me);
            case State.Down: return me.Frame > w.Rules.DownMin + (int)((1 - skill) * 18) ? Rise(w, me, foe) : default;
            case State.Holding: return Throw(w, me);
            case State.Ledge: return OnLedge(me, foe);
            case State.Shield: case State.ShieldStun: return InShield(w, me, foe);
        }
        if (OffStage(w, me)) return Recover(w, me);
        if (me.State == State.Attack && me.Move is { } mv)
        {
            // A timed charge: wait for the best colour, or swing early at somebody walking into it. Weaker players misjudge the moment by more
            if (mv.Charge is { Zones.Count: > 0 } timed && me.MoveFrame <= timed.HoldFrame)
            {
                if (me.ChargeFrames <= 1) misjudged = (int)MathF.Round((float)(rng.NextDouble() + rng.NextDouble() - 1) * (3 + 22 * (1 - skill)));
                int seen = me.ChargeFrames + misjudged; int best = timed.Zones.FindIndex(z => z.Best), from = best > 0 ? timed.Zones[best - 1].Until : 0;
                var gap = foe.Pos + (foe.Vel + foe.Launch) * 0.08f - me.Pos; float reach = mv.Hits[0].X2 ?? mv.Hits[0].X;
                bool near = gap.X * me.Facing > -0.3f && gap.X * me.Facing < reach + 0.9f && MathF.Abs(gap.Y) < 1.8f && !foe.Untouchable;
                bool now = near && seen >= from + 1 || near && best > 1 && seen >= timed.Zones[best - 2].Until && !Helpless(foe) || seen >= timed.Zones[best].Until - 2;
                return new() { Special = !now };
            }
            // Charge a smash while the target is helpless, and keep a jab combo going
            if (mv.Charge != null && me.Charging) return new() { Attack = Helpless(foe) && foe.EffectLeft > mv.Startup - mv.Charge.HoldFrame + 4 };
            if (mv.Next != null && MathF.Abs(foe.Pos.X - me.Pos.X) < 2 && me.MoveFrame >= mv.NextFrom - 1) return new() { Attack = !me.In.Attack };
            float drift = me.Grounded ? 0 : MathF.Sign(foe.Pos.X - me.Pos.X) * 0.9f;
            return new() { X = SafeX(w, me, drift) };
        }
        if (--think > 0 && !me.Grounded) return Drift(w, me, foe);
        if (Extras(w, me, foe) is { } extra) return extra;
        if (Threat(w, me) is { } reaction) return reaction;
        if (!me.Actionable) return default;
        if (think <= 0 || me.Grounded && think <= 0)
        {
            think = 2 + rng.Next(Math.Max(1, react / 2));
            if (Attack(w, me, foe) is { } hit) return hit;
        }
        return Approach(w, me, foe);
    }

    static bool Gone(Fighter f) => f.State is State.Out or State.Dead;
    static bool Helpless(Fighter f) => f.State is State.Stunned or State.Tripped || f.State == State.Held;
    bool Interrupted(Fighter me) => me.State is State.Hitstun or State.Held or State.Stunned or State.Ledge or State.Holding or State.ShieldStun or State.Respawn;

    int Pick(World w, Fighter me)
    {
        int best = -1; float bd = 1e9f;
        foreach (var f in w.Fighters)
        {
            if (w.Friends(me.Id, f.Id) || f.Team == me.Team || Gone(f)) continue;
            float d = Vector2.Distance(f.Pos, me.Pos) - f.Damage * 0.02f + (float)rng.NextDouble() * 3 + (f.State == State.Respawn ? 6 : 0);
            if (d < bd) { bd = d; best = f.Id; }
        }
        return best;
    }

    // ------------------------------------------------------------ staying alive

    static bool OffStage(World w, Fighter me) => !me.Grounded && (me.Pos.X < w.Stage.Left - 0.1f || me.Pos.X > w.Stage.Right + 0.1f || me.Pos.Y < w.Stage.Top - 0.4f);

    float SafeX(World w, Fighter me, float x)
    {
        // Don't drift off the edge
        float ahead = me.Pos.X + me.Vel.X * 0.25f;
        if (x > 0 && ahead > w.Stage.Right - 0.8f) return me.Grounded ? 0 : -1;
        if (x < 0 && ahead < w.Stage.Left + 0.8f) return me.Grounded ? 0 : 1;
        return x;
    }

    InputFrame Survive(World w, Fighter me)
    {
        // Steer the launch up and in, and tech when about to hit the floor
        var i = new InputFrame();
        if (Chance(0.3f + 0.7f * skill)) { i.X = me.Pos.X > (w.Stage.Left + w.Stage.Right) / 2 ? -1 : 1; if (MathF.Abs(me.Launch.X) > MathF.Abs(me.Launch.Y)) i.Y = 1; }
        bool close = me.Tumbling && me.Vel.Y + me.Launch.Y < 0 && me.Pos.Y < w.Stage.Top + 1.3f && me.Pos.Y > w.Stage.Top;
        if (close && !me.In.Shield && Chance(0.05f + 0.25f * skill)) i.Shield = true;
        return i;
    }

    InputFrame Mash(Fighter me)
    {
        if (++mash % Math.Max(2, 9 - level / 2) != 0) return default;
        return mash % 2 == 0 ? new() { Attack = true } : new() { Jump = true };
    }

    InputFrame Rise(World w, Fighter me, Fighter foe)
    {
        float d = foe.Pos.X - me.Pos.X;
        return rng.Next(4) switch
        {
            0 when MathF.Abs(d) < 2 => new() { Attack = true },
            1 => new() { X = -MathF.Sign(d) },
            2 => new() { X = MathF.Sign(d) },
            _ => new() { Y = 1 },
        };
    }

    InputFrame Recover(World w, Fighter me)
    {
        var s = w.Stage;
        bool left = me.Pos.X < (s.Left + s.Right) / 2;
        float inward = left ? 1 : -1;
        float outBy = left ? s.Left - me.Pos.X : me.Pos.X - s.Right;
        float below = s.Top - me.Pos.Y;
        if (me.State is State.Helpless or State.AirDodge or State.Attack)
        {
            // Aim up specials: lean in, more so when far out
            float lean = me.Move?.Aim is { Full: true } ? 0.8f * MathF.Min(1, MathF.Max(outBy, 0.1f) / MathF.Max(0.5f, below)) : 1;
            if (outBy < -0.05f && below > 0.3f) return new() { X = -inward };          // under the stage: get out first
            return new() { X = inward * lean, Y = me.State == State.Attack && me.Move?.Aim != null ? 1 : 0 };
        }
        if (!me.Actionable) return new() { X = inward };
        if (outBy < 0 && below > 0.5f) inward = -inward;
        var i = new InputFrame { X = inward };
        var info = Info(me.Def);
        float rise = info.TryGetValue("special_up", out var up) ? up.Rise : 0;
        if (me.Vel.Y > 0.5f) return i;
        float reachY = below - me.Def.Height * 0.9f;                                    // how far the hands are under the ledge
        bool falling = below > -0.5f;
        float landsAt = outBy - me.AirMax * MathF.Max(0, (me.Def.Height * 0.9f - below + 1) / me.TopFall);
        if (landsAt <= 0.3f && reachY < -0.3f) return i;                                // drifting in is enough
        if (me.JumpsLeft > 0 && (falling || outBy > 4)) { i.Jump = !me.In.Jump; return i; }
        bool must = reachY > rise * 0.35f || reachY > -0.4f && landsAt > 0.2f || outBy > 5;
        if (!me.UsedRecovery && up != null && must && me.JumpsLeft == 0) { i.Special = !me.In.Special; i.Y = 1; i.X = inward * 0.95f; }
        return i;
    }

    InputFrame OnLedge(Fighter me, Fighter foe)
    {
        if (me.Frame < 10 + rng.Next(6) + (int)((1 - skill) * 25)) return default;
        if (!Chance(0.12f)) return default;
        float d = MathF.Abs(foe.Pos.X - me.Pos.X);
        int r = rng.Next(10);
        if (d < 2.6f && foe.Pos.Y < 1 && r < 4) return new() { Attack = true };
        if (r < 6) return new() { Shield = !me.In.Shield };
        if (r < 8) return new() { Jump = true, X = -me.LedgeSide };
        return new() { Y = 1 };
    }

    // ------------------------------------------------------------ holding and defending

    InputFrame Throw(World w, Fighter me)
    {
        if (me.Move != null || me.Grabbed is not { } t) return default;
        if (me.Frame < 5) return default;
        if (t.HoldLeft > 45 && t.Damage > 30 && Chance(0.5f)) return new() { Attack = !me.In.Attack };
        float mid = (w.Stage.Left + w.Stage.Right) / 2;
        bool edgeAhead = MathF.Sign(me.Pos.X - mid) == me.Facing;
        int r = rng.Next(10);
        if (t.Damage > 90 && r < 6) return new() { X = edgeAhead ? me.Facing : -me.Facing };
        if (r < 3) return new() { Y = -1 };
        if (r < 5) return new() { Y = 1 };
        return new() { X = edgeAhead || Chance(0.4f) ? me.Facing : -me.Facing };
    }

    InputFrame InShield(World w, Fighter me, Fighter foe)
    {
        if (me.State == State.ShieldStun) return new() { Shield = true };
        float d = MathF.Abs(foe.Pos.X - me.Pos.X);
        bool still = Danger(w, me, 14) != null;
        if (still && me.Shield > 12) return new() { Shield = true };
        if (d < 1.5f && MathF.Abs(foe.Pos.Y - me.Pos.Y) < 1 && Chance(0.25f + 0.5f * skill)) return new() { Shield = true, Grab = true, X = 0 };
        if (Chance(0.15f)) return new() { Shield = true, X = foe.Pos.X > me.Pos.X ? -1 : 1 };
        if (Chance(0.2f)) return new() { Shield = true, Jump = true };
        return default;
    }

    /// The nearest thing about to hit, and how many frames away it is.
    (int frames, bool shot)? Danger(World w, Fighter me, int within)
    {
        var body = me.Hurtbox();
        foreach (var e in w.Entities)
        {
            if (w.Friends(me.Id, e.Owner) || e.Def.Speed <= 0 || e.Hit.Contains(me.Id)) continue;
            var rel = me.Pos + new Vector2(0, 1) - e.Pos;
            if (MathF.Abs(rel.Y) > 1.8f || MathF.Abs(e.Vel.X) < 0.5f || MathF.Sign(rel.X) != MathF.Sign(e.Vel.X)) continue;
            int t = (int)((MathF.Abs(rel.X) - 0.6f) / MathF.Abs(e.Vel.X) * 60);
            if (t <= within) return (Math.Max(0, t), true);
        }
        foreach (var f in w.Fighters)
        {
            if (w.Friends(me.Id, f.Id) || f.State != State.Attack || f.Move == null || f.MoveFrame > f.Move.Startup + f.Move.Active || f.MoveFrame < 3) continue;
            int left = f.Charging ? 30 : f.Move.Startup - f.MoveFrame;
            if (left > within) continue;
            if (!Info(f.Def).TryGetValue(f.Move.Id, out var m) || m.Shoots) continue;
            float dx = (me.Pos.X - f.Pos.X) * f.Facing, dy = me.Pos.Y - f.Pos.Y;
            if (dx > m.MinX - 0.6f && dx < m.MaxX + 0.6f && dy < m.MaxY + 0.3f && dy + me.Def.Height > m.MinY - 0.3f) return (Math.Max(0, left), false);
        }
        return null;
    }

    InputFrame? Threat(World w, Fighter me)
    {
        if (Danger(w, me, 12) is not { } d) { sinceSeen = 0; return null; }
        if (++sinceSeen < react / 2) return null;
        if (sinceSeen > react / 2) return null;                  // one decision for each threat
        if (!Chance(0.15f + 0.65f * skill)) return null;
        if (d.shot && me.Def.Moves.FirstOrDefault(m => m.Value.Guard != null) is { Value: { } g } && Chance(0.5f)) return Do(g.Id, me, me.Facing);
        if (me.Grounded)
        {
            int r = rng.Next(10);
            if (r < 6 && me.Shield > 15) { for (int i = 0; i < 6 + d.frames; i++) plan.Enqueue(new() { Shield = true }); return new() { Shield = true }; }
            if (r < 8) { plan.Enqueue(new() { Shield = true, X = Chance(0.5f) ? 1 : -1 }); return new() { Shield = true }; }
            if (r < 9) { plan.Enqueue(new() { Shield = true, Y = -1 }); return new() { Shield = true }; }
            return Hop(me, 0, true);
        }
        return !me.UsedAirDodge && Chance(0.35f) ? new() { Shield = !me.In.Shield } : null;
    }

    // ------------------------------------------------------------ items and hazards

    InputFrame? Extras(World w, Fighter me, Fighter foe)
    {
        if (!me.Actionable) return null;
        if (w.HazardOn && w.Stage.Hazard is { } h)
        {
            float gap = (me.Pos.X - w.HazardPos.X) * w.HazardDir, soon = h.Kind == "hook" ? 3.2f : h.Speed * 0.35f;
            if (gap > 0 && gap < soon && me.Grounded && me.Pos.Y < w.Stage.Top + 1.2f && Chance(0.05f + 0.2f * skill))
            {
                if (Chance(0.5f)) return Hop(me, 0, true);
                for (int k = 0; k < 22; k++) plan.Enqueue(new() { Shield = true });
                return new() { Shield = true };
            }
        }
        if (me.Item is { } held)
        {
            float d = foe.Pos.X - me.Pos.X; bool level = MathF.Abs(foe.Pos.Y - me.Pos.Y) < 1.5f;
            bool now = held.Def.Speed > 0 ? level && MathF.Abs(d) is > 1.5f and < 6 && Chance(0.12f) : me.Grounded && Chance(0.03f);
            return now && !me.In.Grab ? new() { Grab = true, X = held.Def.Speed > 0 ? 0.4f * MathF.Sign(d) : 0 } : null;
        }
        if (w.Drops.Count == 0 || !me.Grounded) return null;
        if (w.InReach(me) is not null && !me.In.Grab && Chance(0.25f)) return new() { Grab = true };
        var near = w.Drops.Where(i => i.State == ItemState.Lying && MathF.Abs(i.Pos.Y - me.Pos.Y) < 0.6f && MathF.Abs(i.Pos.X - me.Pos.X) < 4).MinBy(i => MathF.Abs(i.Pos.X - me.Pos.X));
        if (near != null && MathF.Abs(foe.Pos.X - me.Pos.X) > MathF.Abs(near.Pos.X - me.Pos.X) + 0.8f && MathF.Abs(near.Pos.X - me.Pos.X) > 0.6f) return new() { X = MathF.Sign(near.Pos.X - me.Pos.X) };
        return null;
    }

    // ------------------------------------------------------------ fighting

    InputFrame Hop(Fighter me, float x, bool full)
    {
        int hold = full ? 9 : 2;
        for (int i = 0; i < hold - 1; i++) plan.Enqueue(new() { Jump = true, X = x });
        plan.Enqueue(new() { X = x });
        return new() { Jump = true, X = x };
    }

    /// The buttons that bring out a move.
    InputFrame Do(string id, Fighter me, int dir)
    {
        foreach (var k in recent.Keys) recent[k] *= 0.8f;
        recent[id] = recent.GetValueOrDefault(id) + 1;
        var i = id switch
        {
            "grab" => new InputFrame { Grab = true, X = 0.5f * dir },
            "jab1" => new() { Attack = true },
            "dash_attack" => new() { Attack = true, X = me.In.X },
            "tilt_side" => new() { Attack = true, X = 0.5f * dir },
            "tilt_up" => new() { Attack = true, Y = 0.5f },
            "tilt_down" => new() { Attack = true, Y = -0.5f },
            "smash_side" => new() { Attack = true, X = dir, Flick = true },
            "smash_up" => new() { Attack = true, Y = 1, Flick = true },
            "smash_down" => new() { Attack = true, Y = -1, Flick = true },
            "air_neutral" => new() { Attack = true },
            "air_forward" => new() { Attack = true, X = me.Facing },
            "air_back" => new() { Attack = true, X = -me.Facing },
            "air_up" => new() { Attack = true, Y = 1 },
            "air_down" => new() { Attack = true, Y = -1 },
            "special_neutral" => new() { Special = true },
            "special_side" => new() { Special = true, X = dir },
            "special_up" => new() { Special = true, Y = 1 },
            "special_down" => new() { Special = true, Y = -1 },
            _ => new InputFrame(),
        };
        if (me.In.Attack || me.In.Special || me.In.Grab) { plan.Enqueue(i); return new() { X = i.X * 0.5f }; }
        return i;
    }

    static readonly string[] Ground = ["jab1", "tilt_side", "tilt_up", "tilt_down", "smash_side", "smash_up", "smash_down", "special_neutral", "special_side", "special_down", "special_up", "grab"];
    static readonly string[] Air = ["air_neutral", "air_forward", "air_back", "air_up", "air_down", "special_neutral", "special_side", "special_down"];
    static readonly string[] Running = ["dash_attack", "grab", "special_side", "special_neutral", "smash_up"];

    InputFrame? Attack(World w, Fighter me, Fighter foe)
    {
        if (foe.State == State.Respawn || foe.Invincible > 20) return null;
        var info = Info(me.Def);
        var list = !me.Grounded ? Air : me.State == State.Run ? Running : Ground;
        string? best = null; float bs = 0; int bdir = me.Facing;
        float see = (1 - skill) * 0.5f;
        var fv = foe.Vel + foe.Launch * 0.7f;
        float mid = (w.Stage.Left + w.Stage.Right) / 2;
        foreach (string id in list)
        {
            if (!info.TryGetValue(id, out var m)) continue;
            if (id == "special_up" && (me.Damage > 40 || !Chance(0.08f))) continue;
            if (m.MaxX < m.MinX && !m.Guards) continue;
            int wait = m.Def.Charge is { Zones.Count: > 0 } ch ? ch.Zones[0].Until + 8 : 0;      // a timed charge has to be held first
            int start = m.Def.Startup + 1 + wait;
            // Where the target will be, relative to me, once the move is out
            float t = start / 60f;
            var gap = foe.Pos + new Vector2(fv.X * t * 0.7f, foe.Grounded ? 0 : fv.Y * t * 0.5f) - me.Pos - (me.Grounded ? Vector2.Zero : new Vector2(me.Vel.X * t, me.Vel.Y * t * 0.6f));
            gap += new Vector2((float)(rng.NextDouble() - 0.5) * see * 2, (float)(rng.NextDouble() - 0.5) * see * 2);
            int dir = gap.X >= 0 ? 1 : -1;
            if (id.StartsWith("air_")) dir = me.Facing;
            float dx = gap.X * dir, hw = foe.Def.Width * 0.8f;
            if (m.Def.Aim is { Level: true } && dx < 0) dx = -dx;
            bool fits = dx + hw > m.MinX && dx - hw < m.MaxX && gap.Y < m.MaxY && gap.Y + foe.Def.Height * 0.95f > m.MinY;
            if (!fits) continue;
            if (m.Shoots && MathF.Abs(dx) < 2.2f && m.MaxX > 2) continue;
            if (m.Forward > 1.2f && me.Pos.X + dir * m.Forward is var end && (end > w.Stage.Right + 0.2f || end < w.Stage.Left - 0.2f) && !me.Grounded) continue;
            float dmg = m.Damage * me.StaleFactor(m.Def.Spawn ?? id) * me.Def.Damage / 100;
            float score = m.Grabs ? 7 + foe.Damage * 0.02f : dmg;
            if (m.Grabs && (!foe.Grounded || foe.GrabImmune > 0)) continue;
            // Prefer whatever finishes a life, and quick moves when the target is ready to hit back
            float speed = (m.Base + m.Growth * (foe.Damage + dmg)) / (foe.Def.Weight / 100);
            if (id.StartsWith("smash_")) speed *= 1.05f;
            float need = 62 + 3 * MathF.Max(0, 8 - MathF.Abs(foe.Pos.X - mid));
            if (speed > need && !m.Grabs) score += 16;
            bool busy = Helpless(foe) || foe.State is State.Landing or State.Released or State.Down || foe.State == State.Attack && foe.Move != null && foe.MoveFrame > foe.Move.Startup + foe.Move.Active;
            score -= ((m.Def.Startup + wait) * (busy ? 0.12f : 0.32f)) + m.Def.Recovery * 0.05f;
            if (foe.Shielding) score += m.Grabs || m.Def.Hits.Any(h => h.Unblockable) ? 14 : -5;
            score -= 4.5f * recent.GetValueOrDefault(id);
            if (m.Shoots) score -= 1.5f;
            score += (float)rng.NextDouble() * (4 + 8 * (1 - skill));
            if (score > bs) { bs = score; best = id; bdir = dir; }
        }
        if (best == null) return null;
        // Weaker players often hesitate
        if (!Chance(0.35f + 0.6f * skill)) return null;
        return Do(best, me, bdir);
    }

    InputFrame Drift(World w, Fighter me, Fighter foe)
    {
        if (OffStage(w, me)) return Recover(w, me);
        float d = foe.Pos.X - me.Pos.X;
        var i = new InputFrame { X = SafeX(w, me, MathF.Abs(d) < 0.5f ? 0 : MathF.Sign(d)) };
        if (me.Vel.Y < 0 && !me.FastFalling && foe.Pos.Y < me.Pos.Y - 1.5f && Chance(0.05f) && me.Pos.X > w.Stage.Left && me.Pos.X < w.Stage.Right) i.Y = -1;
        return i;
    }

    InputFrame Approach(World w, Fighter me, Fighter foe)
    {
        float d = foe.Pos.X - me.Pos.X, ad = MathF.Abs(d), up = foe.Pos.Y - me.Pos.Y;
        int dir = d >= 0 ? 1 : -1;
        bool foeOff = foe.Pos.X < w.Stage.Left || foe.Pos.X > w.Stage.Right;
        if (!me.Grounded) return Drift(w, me, foe);

        if (patience > 0)
        {
            // Hold some space for a moment instead of always rushing in
            patience--;
            if (ad < 2.2f || Helpless(foe)) patience = 0;
            return new() { X = SafeX(w, me, wander) };
        }
        if (foeOff || foe.State == State.Respawn)
        {
            float edge = foe.Pos.X < 0 ? w.Stage.Left + 2.4f : w.Stage.Right - 2.4f;
            float gap = (foe.State == State.Respawn ? 0 : edge) - me.Pos.X;
            return MathF.Abs(gap) < 0.6f ? default : new() { X = MathF.Abs(gap) < 1.5f ? 0.5f * MathF.Sign(gap) : MathF.Sign(gap) };
        }
        if (me.OnPlatform != null && up < -1.2f) return Chance(0.3f) ? Drop() : new() { X = dir };
        if (up > 1.6f && ad < 3.5f && Chance(0.12f)) return Hop(me, SafeX(w, me, ad > 0.6f ? dir : 0), true);
        if (ad > 2.6f && ad < 5 && Chance(0.03f + 0.03f * skill)) return Hop(me, SafeX(w, me, dir), Chance(0.35f));
        if (ad > 2.4f && Chance(0.012f)) { patience = 12 + rng.Next(30); wander = rng.Next(3) - 1; }
        if (me.State == State.Run && (ad < 1.1f)) return default;
        float want = ad > 2.8f || level < 3 && ad > 2 ? 1 : ad > 0.9f ? 0.5f : 0;
        if (me.State is State.Run or State.Dash && ad > 1.1f) want = 1;
        if (want == 0 && me.Facing != dir) want = 0.3f;
        return new() { X = SafeX(w, me, want * dir) };
    }

    InputFrame Drop()
    {
        for (int i = 0; i < 8; i++) plan.Enqueue(new() { Y = -1 });
        return new() { Y = -1 };
    }
}
