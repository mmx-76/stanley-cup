using System.Numerics;

namespace StanleyCup.Core;

public enum Ev { MoveStart, Swing, Hit, Launched, Jump, DoubleJump, Land, Dash, FastFall, Ko, Respawn, Stun, Trip, Tech, Bonk, Spawn, Vanish, Tether, ChargeFull }

/// Something that happened this frame, for the graphics and sound to react to.
public readonly record struct GameEvent(Ev Type, Vector2 Pos, int Fighter, float Value, string Text, int Other);

/// A projectile or trap.
public sealed class Entity(ProjectileDef def, int owner, Vector2 pos, int facing, float damageMult)
{
    public readonly ProjectileDef Def = def;
    public readonly int Owner = owner, Facing = facing;
    public readonly float DamageMult = damageMult;
    public Vector2 Pos = pos, Vel;
    public int Age, Hitstop, Uid;
    public bool Dead, Grounded;
    public readonly HashSet<int> Hit = [];
    public bool Armed => Age >= Def.ArmDelay;
}

/// The whole fight. It has no graphics, sound or clock of its own: call Step once per frame.
public sealed class World
{
    public readonly RulesDef Rules;
    public FeelDef Feel;
    public readonly StageDef Stage;
    public bool PlatformsOn;
    public readonly List<Fighter> Fighters = [];
    public readonly List<Entity> Entities = [];
    public readonly List<GameEvent> Events = [];
    public int Tick;
    int nextUid;

    public World(RulesDef rules, FeelDef feel, StageDef stage, params FighterDef[] fighters)
    {
        Rules = rules; Feel = feel; Stage = stage;
        for (int i = 0; i < fighters.Length; i++)
        {
            var f = new Fighter(this, i, fighters[i]);
            Fighters.Add(f);
            float x = stage.Spawns[i % stage.Spawns.Length];
            f.Place(new Vector2(x, stage.Top), x <= 0 ? 1 : -1);
        }
    }

    public void Emit(Ev t, Vector2 pos, int fighter, float value = 0, string text = "", int other = -1) => Events.Add(new(t, pos, fighter, value, text, other));

    public void Step(ReadOnlySpan<InputFrame> inputs)
    {
        Events.Clear();
        Tick++;
        for (int i = 0; i < Fighters.Count; i++) Fighters[i].Step(i < inputs.Length ? inputs[i] : default);
        foreach (var e in Entities) StepEntity(e);
        ResolveHits();
        foreach (var e in Entities) if (e.Dead) Emit(Ev.Vanish, e.Pos, e.Owner, 0, e.Def.Id);
        Entities.RemoveAll(e => e.Dead);
        foreach (var f in Fighters) CheckBlast(f);
    }

    // Every hit this frame is found first and applied after, so two fighters can trade blows.
    readonly List<(Fighter? from, Entity? ent, Fighter to, HitDef hit, Vector2 at)> found = [];

    void ResolveHits()
    {
        found.Clear();
        foreach (var a in Fighters)
        {
            if (a.State != State.Attack) continue;
            foreach (var (h, shape) in a.ActiveHits())
                foreach (var t in Fighters)
                {
                    if (t == a || t.State is State.Dead or State.Respawn || a.AlreadyHit(h.Group, t.Id)) continue;
                    var hurt = t.Hurtbox();
                    if (!shape.Overlaps(hurt)) continue;
                    a.MarkHit(h.Group, t.Id);
                    if (t.Invincible > 0) continue;
                    found.Add((a, null, t, h, Contact(shape, hurt)));
                }
        }
        foreach (var e in Entities)
        {
            if (e.Dead || !e.Armed || e.Hitstop > 0) continue;
            var shape = Fighter.Shape(e.Def.Hit, e.Pos, e.Facing);
            foreach (var t in Fighters)
            {
                if (t.Id == e.Owner || t.State is State.Dead or State.Respawn || t.Invincible > 0 || e.Hit.Contains(t.Id)) continue;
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
                if (from.Move?.Charge is ChargeDef c && from.ChargeFrames > 0)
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
            to.TakeHit(h, dmg, knock, dir, owner.Id, stop);
            if (from != null) from.Hitstop = Math.Max(from.Hitstop, stop);
            else { ent!.Hitstop = stop; if (ent.Def.VanishOnHit) ent.Dead = true; }
            Emit(Ev.Hit, at, to.Id, dmg, source, owner.Id);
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
        for (int i = 0; i <= mine.Count - p.Limit; i++) mine[i].Dead = true;
        var pos = f.Pos + new Vector2(p.X * f.Facing, p.Y);
        if (f.Grounded) pos.X = Math.Clamp(pos.X, Stage.Left + 0.3f, Stage.Right - 0.3f);
        Entities.Add(new Entity(p, f.Id, pos, f.Facing, f.StaleFactor(p.Id)) { Vel = new(p.Speed * f.Facing, 0), Uid = ++nextUid });
        f.CountStale(p.Id);
        Emit(Ev.Spawn, pos, f.Id, 0, p.Id);
    }

    void StepEntity(Entity e)
    {
        if (e.Hitstop > 0) { e.Hitstop--; return; }
        if (++e.Age > e.Def.Life) { e.Dead = true; return; }
        var before = e.Pos;
        if (e.Def.Gravity && !e.Grounded) e.Vel.Y = MathF.Max(e.Vel.Y - Feel.Gravity * Fighter.Dt, -Feel.FallSpeed);
        e.Pos += e.Vel * Fighter.Dt;
        if (e.Def.Gravity)
        {
            float floor = Stage.Top + e.Def.Y;
            bool over = e.Pos.X >= Stage.Left && e.Pos.X <= Stage.Right;
            if (over && before.Y >= floor - 1e-3f && e.Pos.Y <= floor) { e.Pos.Y = floor; e.Vel.Y = 0; e.Grounded = true; }
            else if (!over) e.Grounded = false;
        }
        if (e.Pos.X < Stage.BlastLeft || e.Pos.X > Stage.BlastRight || e.Pos.Y < Stage.BlastBottom) e.Dead = true;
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
        if (f.State is State.Dead or State.Respawn || f.Hitstop > 0) return;
        var p = f.Pos + new Vector2(0, f.Def.Height / 2);
        bool outTop = p.Y > Stage.BlastTop && f.State == State.Hitstun;   // you can't KO yourself by jumping high
        if (p.X > Stage.BlastLeft && p.X < Stage.BlastRight && p.Y > Stage.BlastBottom && !outTop) return;
        f.Falls++;
        if (f.LastHitBy >= 0 && f.LastHitBy != f.Id) Fighters[f.LastHitBy].Kos++;
        Emit(Ev.Ko, p, f.Id, f.Damage, "", f.LastHitBy);
        f.Damage = 0;
        f.LastHitBy = -1;
        f.StaleQueue.Clear();
        f.Vel = f.Launch = Vector2.Zero;
        f.Set(State.Dead);
    }

    public void Respawn(Fighter f)
    {
        f.Place(new Vector2(Stage.Spawns[f.Id % Stage.Spawns.Length] * 0.7f, Stage.Top + Stage.RespawnHeight), f.Id == 0 ? 1 : -1);
        f.Set(State.Respawn);
        f.Invincible = 0;
        Emit(Ev.Respawn, f.Pos, f.Id);
    }
}
