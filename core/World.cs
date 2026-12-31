using System.Numerics;

namespace StanleyCup.Core;

public enum Ev { MoveStart, Swing, Hit, Launched, Jump, DoubleJump, Land, Dash, FastFall, Ko, Respawn, Stun, Trip, Tech, Bonk, Spawn, Vanish, Tether, ChargeFull, Shield, Block, ShieldBreak, Dodge, Grab, Escape, Ledge, Reflect, Item, Hazard, Finisher }

/// Something that happened this frame, for the graphics and sound to react to.
public readonly record struct GameEvent(Ev Type, Vector2 Pos, int Fighter, float Value, string Text, int Other);

/// A projectile or trap.
public sealed class Entity(ProjectileDef def, int owner, Vector2 pos, int facing, float damageMult)
{
    public readonly ProjectileDef Def = def;
    public int Owner = owner, Facing = facing;
    public float DamageMult = damageMult;
    public Vector2 Pos = pos, Vel;
    public int Age, Hitstop, Uid, Bounced;
    public bool Returning;
    public Platform? On;
    public bool Dead, Grounded;
    public readonly HashSet<int> Hit = [];
    public bool Armed => Age >= Def.ArmDelay;
}

/// The whole fight. It has no graphics, sound or clock of its own: call Step once per frame.
public sealed partial class World
{
    public readonly RulesDef Rules;
    public FeelDef Feel;
    public readonly StageDef Stage;
    public bool Hazards, Items;
    public Random Rng = new(1);
    public Dictionary<string, ItemDef> ItemDefs = [];
    public bool PlatformsOn, TeamDamage;   // PlatformsOn adds the optional ones
    public readonly List<Platform> Platforms;
    public readonly List<Fighter> Fighters = [];
    public readonly List<Entity> Entities = [];
    public readonly List<GameEvent> Events = [];
    public int Tick;
    int nextUid;
    readonly int[] slots;

    public bool Solid(Platform p) => PlatformsOn || !p.Def.Optional;
    float SpawnX(int id) => Stage.SpawnFor(slots[id], Fighters.Count);

    public World(RulesDef rules, FeelDef feel, StageDef stage, params FighterDef[] fighters) : this(rules, feel, stage, null, fighters) { }

    /// Teams, if given, start side by side.
    public World(RulesDef rules, FeelDef feel, StageDef stage, int[]? teams, FighterDef[] fighters)
    {
        slots = new int[fighters.Length];
        var order = Enumerable.Range(0, fighters.Length).OrderBy(i => teams?[i] ?? 0).ToArray();
        for (int i = 0; i < order.Length; i++) slots[order[i]] = i;
        Rules = rules; Feel = feel; Stage = stage;
        Platforms = stage.Platforms.Select(p => new Platform(p)).ToList();
        for (int i = 0; i < fighters.Length; i++)
        {
            var f = new Fighter(this, i, fighters[i]);
            Fighters.Add(f);
            if (teams != null) f.Team = teams[i];
            float x = stage.SpawnFor(slots[i], fighters.Length);
            f.Place(new Vector2(x, stage.Top), x <= 0 ? 1 : -1);
        }
    }

    public void Emit(Ev t, Vector2 pos, int fighter, float value = 0, string text = "", int other = -1) => Events.Add(new(t, pos, fighter, value, text, other));

    public void Step(ReadOnlySpan<InputFrame> inputs)
    {
        Events.Clear();
        Tick++;
        foreach (var p in Platforms) p.Step(Tick);
        for (int i = 0; i < Fighters.Count; i++) Fighters[i].Step(i < inputs.Length ? inputs[i] : default);
        foreach (var f in Fighters) f.PinHeld();
        foreach (var e in Entities) StepEntity(e);
        StepExtras();
        ResolveHits();
        foreach (var e in Entities) if (e.Dead) Emit(Ev.Vanish, e.Pos, e.Owner, 0, e.Def.Id);
        Entities.RemoveAll(e => e.Dead);
        foreach (var f in Fighters) CheckBlast(f);
    }

    // Every hit this frame is found first and applied after, so two fighters can trade blows.
    public bool Friends(int a, int b) => a == b || !TeamDamage && Fighters[a].Team == Fighters[b].Team;

    readonly List<(Fighter? from, Entity? ent, Fighter to, HitDef hit, Vector2 at)> found = [];

    void ResolveHits()
    {
        found.Clear();
        GuardProjectiles();
        foreach (var a in Fighters)
        {
            if (a.State != State.Attack) continue;
            foreach (var (h, shape) in a.ActiveHits())
                foreach (var t in Fighters)
                {
                    if (t == a || t.State is State.Dead or State.Respawn or State.Out || Friends(a.Id, t.Id) || h.Effect != "wind" && a.AlreadyHit(h.Group, t.Id)) continue;
                    if (h.Effect == "grab" && (t.GrabImmune > 0 || t.GrabbedBy != null || t.State is State.Down or State.Ledge or State.Hitstun)) continue;
                    var hurt = t.Hurtbox();
                    if (!shape.Overlaps(hurt)) continue;
                    if (h.Effect == "wind") { if (!t.Untouchable && !t.Shielding) t.Wind += new Vector2(MathF.Sign(t.Pos.X - a.Pos.X) * h.Base, 0); continue; }
                    a.MarkHit(h.Group, t.Id);
                    if (t.Untouchable) continue;
                    found.Add((a, null, t, h, Contact(shape, hurt)));
                }
        }
        foreach (var e in Entities)
        {
            if (e.Dead || !e.Armed || e.Hitstop > 0) continue;
            var shape = Fighter.Shape(e.Def.Hit, e.Pos, e.Facing);
            foreach (var t in Fighters)
            {
                if (Friends(t.Id, e.Owner) || t.State is State.Dead or State.Respawn or State.Out || t.Untouchable || e.Hit.Contains(t.Id)) continue;
                if (e.Def.Slip) { if (t.Grounded && shape.Overlaps(t.Hurtbox())) { t.Slip = 24; if (e.Hit.Add(t.Id)) { t.Damage += e.Def.Hit.Damage; Emit(Ev.Trip, t.Pos, t.Id, 1); } } continue; }
                if (e.Def.Hit.Effect == "trip" && (!t.Grounded || t.EffectImmune > 0 || t.State == State.Tripped)) continue;
                var hurt = t.Hurtbox();
                if (!shape.Overlaps(hurt)) continue;
                e.Hit.Add(t.Id);
                found.Add((null, e, t, e.Def.Hit, Contact(shape, hurt)));
            }
        }
        foreach (var (from, ent, to, h, at) in found)
        {
            var owner = from ?? Fighters[ent!.Owner];
            float dmg = h.Damage * owner.Def.Damage / 100f, knock = 1;
            string source;
            if (from != null)
            {
                source = from.Move?.Id ?? "";
                if (from.Zone is { } zone) { dmg *= zone.Damage; knock *= zone.Knockback; }
                else if (from.Move?.Charge is ChargeDef c && from.ChargeFrames > 0)
                {
                    float k = (float)from.ChargeFrames / c.MaxFrames;
                    dmg *= 1 + (c.Damage - 1) * k;
                    knock *= 1 + (c.Knockback - 1) * k;
                }
                float stale = from.MoveStale;
                dmg *= stale;
                knock *= (1 + stale) / 2;
                from.CountStale(source);
            }
            else { source = ent!.Def.Id; dmg *= ent.DamageMult; }

            int stop = owner.HitstopFor(dmg);
            int facing = from?.Facing ?? ent!.Facing;
            var centre = from?.Pos ?? ent!.Pos;
            int dir = h.Away ? (MathF.Abs(to.Pos.X - centre.X) < 0.05f ? facing : MathF.Sign(to.Pos.X - centre.X)) : facing;
            if (h.Effect == "grab") { grabs.Add((from!, to)); continue; }
            if (to.Shielding && !h.Unblockable)
            {
                to.BlockHit(dmg, dir, Math.Max(2, stop * 2 / 3));
                if (from != null) from.Hitstop = Math.Max(from.Hitstop, Math.Max(2, stop * 2 / 3));
                else if (ent!.Def.VanishOnHit) ent.Dead = true;
                Emit(Ev.Block, at, to.Id, dmg, source, owner.Id);
                continue;
            }
            to.TakeHit(h, dmg, knock, dir, owner.Id, stop);
            if (from != null) from.Hitstop = Math.Max(from.Hitstop, stop);
            else { ent!.Hitstop = stop; if (ent.Def.VanishOnHit) ent.Dead = true; }
            Emit(Ev.Hit, at, to.Id, dmg, source, owner.Id);
        }
        // Grabs come last: anyone hit on the same frame loses theirs, so attacks beat grabs
        foreach (var (a, t) in grabs)
            if (a.State == State.Attack && a.Hitstop == 0 && t.Hitstop == 0 && !t.Untouchable && t.State != State.Dead) a.Seize(t);
        grabs.Clear();
    }

    readonly List<(Fighter from, Fighter to)> grabs = [];

    /// Moves that stop or return projectiles act before those projectiles can hit.
    void GuardProjectiles()
    {
        foreach (var f in Fighters)
        {
            if (f.State != State.Attack || f.Hitstop > 0 || f.Move?.Guard is not { } g || f.MoveFrame < g.From || f.MoveFrame > g.To) continue;
            var zone = new Capsule(f.Pos + new Vector2(g.X * f.Facing, g.Y), f.Pos + new Vector2((g.X2 ?? g.X) * f.Facing, g.Y2 ?? g.Y), g.R);
            foreach (var e in Entities)
            {
                if (e.Dead || e.Def.Speed <= 0 || Friends(f.Id, e.Owner) || g.Count > 0 && f.GuardUsed >= g.Count || !zone.Overlaps(Fighter.Shape(e.Def.Hit, e.Pos, e.Facing))) continue;
                f.GuardUsed++;
                if (g.Reflect)
                {
                    e.Owner = f.Id; e.Facing = f.Facing; e.Hit.Clear(); e.Age = Math.Min(e.Age, e.Def.Life / 3); e.Returning = false; e.DamageMult *= 1.15f;
                    e.Vel = new(f.Facing * MathF.Max(MathF.Abs(e.Vel.X) * 1.15f, 8), MathF.Abs(e.Vel.Y) * 0.5f + 1);
                }
                else e.Dead = true;
                Emit(Ev.Reflect, e.Pos, f.Id, g.Reflect ? 1 : 0, e.Def.Id);
            }
        }
    }

    static Vector2 Contact(in Capsule hit, in Capsule hurt)
    {
        // The point on the rival's body nearest the end of the swing, so sparks appear on them.
        var ab = hurt.B - hurt.A;
        float l = ab.LengthSquared();
        float t = l < 1e-6f ? 0 : Math.Clamp(Vector2.Dot(hit.B - hurt.A, ab) / l, 0, 1);
        return Vector2.Lerp(hurt.A + ab * t, hit.B, 0.35f);
    }

    public void SpawnEntity(Fighter f, ProjectileDef p)
    {
        var mine = Entities.Where(e => e.Owner == f.Id && e.Def == p && !e.Dead).ToList();
        for (int i = 0; i < mine.Count + p.Count - p.Limit * p.Count && i < mine.Count; i++) mine[i].Dead = true;
        var pos = f.Pos + new Vector2(p.X * f.Facing, p.Y);
        if (f.Grounded) { var (l, r) = f.OnPlatform is { } on ? (on.Left, on.Right) : (Stage.Left, Stage.Right); pos.X = Math.Clamp(pos.X, l + 0.3f, r - 0.3f); }
        float mult = f.StaleFactor(p.Id);
        for (int i = 0; i < p.Count; i++)
        {
            float a = ((i - (p.Count - 1) / 2f) * p.Fan + Math.Clamp(f.In.Y, -1, 1) * p.Aim) * MathF.PI / 180;
            var v = new Vector2(p.Speed * MathF.Cos(a), p.Vy + p.Speed * MathF.Sin(a));
            Entities.Add(new Entity(p, f.Id, pos, f.Facing, mult) { Vel = new(v.X * f.Facing, v.Y), Uid = ++nextUid });
        }
        f.CountStale(p.Id);
        Emit(Ev.Spawn, pos, f.Id, 0, p.Id);
    }

    void StepEntity(Entity e)
    {
        if (e.Hitstop > 0) { e.Hitstop--; return; }
        var d = e.Def;
        if (++e.Age > d.Life) { e.Dead = true; return; }
        var before = e.Pos;
        bool falls = d.Gravity || d.DropAfter > 0 && e.Age > d.DropAfter;
        if (falls && !e.Grounded) e.Vel.Y = MathF.Max(e.Vel.Y - Feel.Gravity * d.Heaviness * Fighter.Dt, -Feel.FallSpeed * 1.4f);
        if (d.DropAfter > 0 && e.Age > d.DropAfter) e.Vel.X *= 0.95f;
        if (d.Curve != 0) e.Vel.Y += d.Curve * Fighter.Dt;
        if (d.Seek > 0)
        {
            Fighter? near = null; float best = 7;
            foreach (var f in Fighters)
            {
                float ahead = (f.Pos.X - e.Pos.X) * MathF.Sign(e.Vel.X);
                if (!Friends(f.Id, e.Owner) && f.State is not (State.Dead or State.Out or State.Respawn) && ahead > -0.2f && ahead < best) { best = ahead; near = f; }
            }
            if (near != null) e.Pos.Y += Math.Clamp(near.Pos.Y + near.Def.Height * 0.5f - e.Pos.Y, -d.Seek * Fighter.Dt, d.Seek * Fighter.Dt);
        }
        if (d.ReturnAfter > 0)
        {
            if (e.Age == d.ReturnAfter) { e.Returning = true; e.Hit.Clear(); }
            var home = Fighters[e.Owner].Pos + new Vector2(0, 1.1f);
            if (e.Returning)
            {
                var to = home - e.Pos;
                if (to.Length() < 0.8f) { e.Dead = true; return; }
                e.Vel = Vector2.Lerp(e.Vel, Vector2.Normalize(to) * d.Speed, 0.12f);
            }
            else if (e.Age > d.ReturnAfter * 0.6f) e.Vel *= 0.9f;
        }
        e.Pos += e.Vel * Fighter.Dt;
        if (d.Wave > 0) e.Pos.Y += d.Wave * MathF.Tau / d.WavePeriod * MathF.Cos((e.Age + e.Uid * 7) * MathF.Tau / d.WavePeriod);

        if (e.On is { } ride)
        {
            e.Pos += ride.Move; before += ride.Move;
            if (e.Pos.X < ride.Left || e.Pos.X > ride.Right) { e.On = null; e.Grounded = false; }
        }
        else if (e.Grounded && (e.Pos.X < Stage.Left || e.Pos.X > Stage.Right)) e.Grounded = false;
        if (!e.Grounded && e.Vel.Y <= 0)
        {
            // It rests at the height it was made at above the floor
            float rest = falls && d.Bounces == 0 ? d.Y : 0.25f;
            float? floor = null; Platform? on = null;
            if (e.Pos.X >= Stage.Left && e.Pos.X <= Stage.Right && before.Y >= Stage.Top + rest - 1e-3f && e.Pos.Y <= Stage.Top + rest) floor = Stage.Top;
            else foreach (var p in Platforms)
                if (falls && Solid(p) && e.Pos.X >= p.Left && e.Pos.X <= p.Right && before.Y >= p.Y + rest - p.Move.Y - 1e-3f && e.Pos.Y <= p.Y + rest) { floor = p.Y; on = p; }
            if (floor is float y)
            {
                e.Pos.Y = y + rest;
                if (e.Bounced < d.Bounces) { e.Bounced++; e.Vel.Y = d.BounceSpeed; e.Hit.Clear(); Emit(Ev.Bonk, e.Pos, e.Owner, 1, d.Id); }
                else if (d.Bounces > 0 || d.DropAfter > 0 || d.Speed > 0 && d.VanishOnHit) e.Dead = true;
                else { e.Vel.Y = 0; if (falls) { e.Grounded = true; e.On = on; } }
            }
        }
        bool inside = e.Pos.Y < Stage.Top - 0.1f && e.Pos.Y > Stage.Bottom && e.Pos.X > Stage.Left && e.Pos.X < Stage.Right;
        if (inside || e.Pos.X < Stage.BlastLeft || e.Pos.X > Stage.BlastRight || e.Pos.Y < Stage.BlastBottom || e.Pos.Y > Stage.BlastTop + 4) e.Dead = true;
    }

    /// Where a rope would pull this fighter, if a ledge is in reach.
    public Vector2? FindLedge(Fighter f, float range)
    {
        if (f.Pos.X >= Stage.Left && f.Pos.X <= Stage.Right) return null;   // over or under the stage: nothing to hook
        bool left = f.Pos.X < (Stage.Left + Stage.Right) / 2;
        var corner = new Vector2(left ? Stage.Left : Stage.Right, Stage.Top);
        var hand = f.Pos + new Vector2(0, f.Def.Height * 0.8f);
        if (Vector2.Distance(hand, corner) > range) return null;
        return corner + new Vector2(left ? -0.45f : 0.45f, -1.2f);
    }

    void CheckBlast(Fighter f)
    {
        if (f.State is State.Dead or State.Respawn or State.Out || f.Hitstop > 0) return;
        var p = f.Pos + new Vector2(0, f.Def.Height / 2);
        bool outTop = p.Y > Stage.BlastTop && f.State == State.Hitstun;   // you can't KO yourself by jumping high
        if (p.X > Stage.BlastLeft && p.X < Stage.BlastRight && p.Y > Stage.BlastBottom && !outTop) return;
        f.Release(); f.Item = null;
        f.Falls++;
        if (f.LastHitBy >= 0 && f.LastHitBy != f.Id) Fighters[f.LastHitBy].Kos++;
        Emit(Ev.Ko, p, f.Id, f.Damage, "", f.LastHitBy);
        f.Damage = 0;
        f.LastHitBy = -1;
        f.StaleQueue.Clear();
        f.Vel = f.Launch = Vector2.Zero;
        if (f.Lives > 0) f.Lives--;
        f.Set(f.Lives == 0 ? State.Out : State.Dead);
    }

    /// Back to the starting place, for a decider.
    public void Restart(Fighter f)
    {
        float x = SpawnX(f.Id);
        f.Place(new Vector2(x, Stage.Top), x <= 0 ? 1 : -1);
    }

    public void Respawn(Fighter f)
    {
        f.Place(new Vector2(SpawnX(f.Id) * 0.7f, Stage.Top + Stage.RespawnHeight), SpawnX(f.Id) <= 0 ? 1 : -1);
        f.Set(State.Respawn);
        f.Invincible = 0;
        Emit(Ev.Respawn, f.Pos, f.Id);
    }
}
