using System.Numerics;

namespace StanleyCup.Core;

/// A single-use item. No item changes a fighter's moves.
public sealed class ItemDef
{
    public string Name { get; set; } = "";
    public string Model { get; set; } = "";
    /// How likely it is to be the next one, compared with the others.
    public float Weight { get; set; } = 1;
    /// Eaten when picked up, taking off this much damage.
    public float Heal { get; set; }
    /// Thrown at this speed, forwards and up.
    public float Speed { get; set; }
    public float Lift { get; set; }
    /// Frames before it goes off, or gives up, once used.
    public int Fuse { get; set; } = 600;
    /// Frames before it can affect anybody.
    public int Arm { get; set; }
    /// Goes off when it touches a fighter: hits everyone this close.
    public float Burst { get; set; }
    /// Sends whoever steps on it straight up at this speed.
    public float Bounce { get; set; }
    /// Rises at this speed, looking like whoever let it go.
    public float Rise { get; set; }
    /// What it does to somebody it hits.
    public HitDef? Hit { get; set; }
}

public enum ItemState { Falling, Lying, Held, Used }

public sealed class Item(ItemDef def, string id, Vector2 pos)
{
    public readonly ItemDef Def = def;
    public readonly string Id = id;
    public Vector2 Pos = pos, Vel;
    public ItemState State = ItemState.Falling;
    public int Age, Owner = -1, Popped;    // Age restarts whenever State changes
    public Platform? On;
    public bool Gone;
    public void Set(ItemState s) { State = s; Age = 0; }
}

/// A stage hazard: a warning, then something sweeps across.
public sealed class HazardDef
{
    /// "avalanche", "cheese" and "column" cross the ground, "hook" swings from above.
    public string Kind { get; set; } = "";
    public int First { get; set; } = 900;
    public int EveryMin { get; set; } = 1200;
    public int EveryMax { get; set; } = 1800;
    public int Warn { get; set; } = 120;
    public float Speed { get; set; } = 10;
    /// Its size, and how high its middle travels.
    public float R { get; set; } = 1;
    public float Y { get; set; } = 1;
    public HitDef Hit { get; set; } = new();
}

public sealed partial class World
{
    public readonly List<Item> Drops = [];
    int nextItem;

    // Hazard: Wait counts down, then Warning, then it crosses
    public int HazardWait = -1, HazardWarning, HazardFrame;
    public bool HazardOn;
    public int HazardDir = 1;
    public Vector2 HazardPos;
    readonly HashSet<int> hazardHit = [];

    /// The hook hangs this far above the stage on a rope this long.
    public const float HookRope = 11.5f;

    void StepExtras()
    {
        if (Items && ItemDefs.Count > 0) DropItems();
        foreach (var i in Drops) StepItem(i);
        Drops.RemoveAll(i => i.Gone);
        if (Hazards && Stage.Hazard is { } h) StepHazard(h);
    }

    void DropItems()
    {
        if (nextItem == 0) nextItem = Rng.Next(Rules.ItemEveryMin, Rules.ItemEveryMax + 1) / 2;
        if (--nextItem > 0) return;
        nextItem = Rng.Next(Rules.ItemEveryMin, Rules.ItemEveryMax + 1);
        if (Drops.Count(i => i.State != ItemState.Used) >= Rules.ItemMost) return;
        float roll = (float)Rng.NextDouble() * ItemDefs.Values.Sum(d => d.Weight);
        foreach (var (id, d) in ItemDefs)
            if ((roll -= d.Weight) <= 0) { AddItem(id, new(Stage.Left + 1.5f + (float)Rng.NextDouble() * (Stage.Right - Stage.Left - 3), Stage.Top + 8)); break; }
    }

    public Item AddItem(string id, Vector2 at)
    {
        var i = new Item(ItemDefs[id], id, at); Drops.Add(i);
        Emit(Ev.Item, at, -1, 0, "drop");
        return i;
    }

    /// The nearest item this fighter could pick up.
    public Item? InReach(Fighter f) => Drops.Where(i => !i.Gone && i.State is ItemState.Lying or ItemState.Falling && !i.Gone && MathF.Abs(i.Pos.X - f.Pos.X) < 0.95f && i.Pos.Y > f.Pos.Y - 0.5f && i.Pos.Y < f.Pos.Y + f.Def.Height).MinBy(i => MathF.Abs(i.Pos.X - f.Pos.X));

    public void Take(Fighter f, Item i)
    {
        if (i.Def.Heal > 0)
        {
            f.Damage = MathF.Max(0, f.Damage - i.Def.Heal); i.Gone = true;
            Emit(Ev.Item, f.Pos + new Vector2(0, 1), f.Id, i.Def.Heal, "eat");
            return;
        }
        i.Set(ItemState.Held); i.Owner = f.Id; f.Item = i;
        Emit(Ev.Item, i.Pos, f.Id, 0, "take");
    }

    public void Use(Fighter f)
    {
        var i = f.Item!; f.Item = null; i.Owner = f.Id; i.Set(ItemState.Used); i.On = null;
        if (i.Def.Speed > 0)
        {
            bool up = f.In.Y > 0.5f, down = f.In.Y < -0.5f && !f.Grounded;
            i.Pos = f.Pos + new Vector2(0.5f * f.Facing, f.Def.Height * 0.7f);
            i.Vel = up ? new(f.Facing * 1.5f, i.Def.Speed * 1.15f) : down ? new(0, -i.Def.Speed) : new(f.Facing * i.Def.Speed + f.Vel.X * 0.4f, i.Def.Lift);
        }
        else { i.Pos = f.Pos + new Vector2(f.Facing * (i.Def.Rise > 0 ? 0.3f : 0.75f), 0.1f); if (f.Grounded && i.Def.Rise <= 0) i.Pos.X = Math.Clamp(i.Pos.X, (f.OnPlatform?.Left ?? Stage.Left) + 0.2f, (f.OnPlatform?.Right ?? Stage.Right) - 0.2f); i.Vel = default; }
        Emit(Ev.Item, i.Pos, f.Id, 0, i.Def.Speed > 0 ? "throw" : i.Def.Rise > 0 ? "float" : "place");
    }

    void StepItem(Item i)
    {
        i.Age++;
        if (i.State == ItemState.Held)
        {
            var f = Fighters[i.Owner];
            if (f.Item != i) { i.Set(ItemState.Falling); i.Vel = new(0, 5); }
            else { i.Pos = f.Pos + new Vector2(0, f.Def.Height + 0.15f); return; }
        }
        if (i.State == ItemState.Lying && i.Age > Rules.ItemLife) { i.Gone = true; Emit(Ev.Item, i.Pos, -1, 0, "fade"); return; }
        if (i.Def.Rise > 0 && i.State == ItemState.Used) i.Vel = new(MathF.Sin(i.Age * 0.05f) * 0.5f, i.Def.Rise * MathF.Min(1, i.Age / 40f));
        else if (i.On is { } ride) { i.Pos += ride.Move; if (i.Pos.X < ride.Left || i.Pos.X > ride.Right || !Solid(ride)) i.On = null; }
        else if (i.State != ItemState.Lying && !(i.State == ItemState.Used && Resting(i)))
        {
            i.Vel.Y = MathF.Max(i.Vel.Y - Feel.Gravity * 0.6f * Fighter.Dt, -(i.State == ItemState.Falling ? 6 : 16));
        }
        var before = i.Pos;
        i.Pos += i.Vel * Fighter.Dt;
        if (i.Vel.Y < 0)
        {
            float? floor = null; Platform? on = null;
            if (i.Pos.X >= Stage.Left && i.Pos.X <= Stage.Right && before.Y >= Stage.Top - 0.02f && i.Pos.Y <= Stage.Top) floor = Stage.Top;
            else foreach (var p in Platforms) if (Solid(p) && i.Pos.X >= p.Left && i.Pos.X <= p.Right && before.Y >= p.Y - p.Move.Y - 0.02f && i.Pos.Y <= p.Y) { floor = p.Y; on = p; }
            if (floor is float y)
            {
                i.Pos.Y = y; i.Vel = default; i.On = on;
                if (i.State == ItemState.Falling) i.Set(ItemState.Lying);
                else if (i.Def.Burst > 0 && i.State == ItemState.Used) { }      // rolls to a stop and waits for its fuse
            }
        }
        if (i.State == ItemState.Used) Work(i);
        if (i.Pos.X < Stage.BlastLeft || i.Pos.X > Stage.BlastRight || i.Pos.Y < Stage.BlastBottom || i.Pos.Y > Stage.BlastTop + 2) i.Gone = true;
    }

    bool Resting(Item i) => i.Vel == default && i.Pos.Y <= Stage.Top + 0.001f && i.Pos.Y >= Stage.Top - 0.01f && i.Pos.X >= Stage.Left && i.Pos.X <= Stage.Right;

    void Work(Item i)
    {
        var d = i.Def;
        if (d.Rise > 0)
        {
            // Any attack pops it, or time does
            var body = new Capsule(i.Pos + new Vector2(0, 0.5f), i.Pos + new Vector2(0, 1.6f), 0.45f);
            bool hit = Fighters.Any(f => f.State == State.Attack && f.ActiveHits().Any(h => h.hit.Effect is not ("wind" or "grab") && h.shape.Overlaps(body))) || Entities.Any(e => e.Armed && e.Def.Speed > 0 && Fighter.Shape(e.Def.Hit, e.Pos, e.Facing).Overlaps(body));
            if (hit && i.Age > d.Arm || i.Age > d.Fuse) { i.Gone = true; Emit(Ev.Item, i.Pos + new Vector2(0, 1), i.Owner, 0, "pop"); }
            return;
        }
        bool armed = i.Age > d.Arm;
        if (i.Age > d.Fuse && d.Burst <= 0) { i.Gone = true; Emit(Ev.Item, i.Pos, i.Owner, 0, "fade"); return; }
        Fighter? on = null;
        foreach (var f in Fighters)
        {
            if (f.State is State.Dead or State.Respawn or State.Out || f.Untouchable) continue;
            bool own = f.Id == i.Owner || Friends(f.Id, i.Owner);
            if (d.Burst > 0 ? own : !armed || !f.Grounded || f.State is State.Ledge or State.Held or State.Tripped) continue;
            if (d.Hit?.Effect == "trip" && f.EffectImmune > 0) continue;
            if (new Capsule(i.Pos, i.Pos + new Vector2(0, 0.25f), 0.3f).Overlaps(f.Hurtbox())) { on = f; break; }
        }
        if (d.Burst > 0)
        {
            if (on == null && i.Age <= d.Fuse) return;
            i.Gone = true; Emit(Ev.Item, i.Pos, i.Owner, 0, "burst");
            foreach (var f in Fighters)
                if (f.State is not (State.Dead or State.Respawn or State.Out) && !f.Untouchable && (f.Id == i.Owner || !Friends(f.Id, i.Owner)) && new Capsule(i.Pos, i.Pos, d.Burst).Overlaps(f.Hurtbox())) Strike(f, d.Hit!, i.Pos.X, i.Owner, i.Id);
        }
        else if (on != null)
        {
            i.Gone = true;
            if (d.Bounce > 0) { on.Spring(d.Bounce); Emit(Ev.Item, i.Pos, on.Id, 0, "bounce"); }
            else Strike(on, d.Hit!, i.Pos.X, i.Owner, i.Id);
        }
    }

    /// Hurts somebody with something that isn't a fighter's own move. Shields work as usual.
    void Strike(Fighter f, HitDef h, float from, int by, string what)
    {
        int dir = MathF.Abs(f.Pos.X - from) < 0.05f ? 1 : MathF.Sign(f.Pos.X - from), stop = f.HitstopFor(h.Damage);
        var at = f.Pos + new Vector2(0, f.Def.Height / 2);
        if (f.Shielding && !h.Unblockable) { f.BlockHit(h.Damage, dir, stop); Emit(Ev.Block, at, f.Id, h.Damage, what, by); return; }
        // A hazard finishes the job for whoever hit them last
        f.TakeHit(h, h.Damage, 1, dir, by >= 0 ? by : f.LastHitBy, stop);
        Emit(Ev.Hit, at, f.Id, h.Damage, what, by);
    }

    // ---------------------------------------------------------------- hazards

    void StepHazard(HazardDef h)
    {
        if (HazardWait < 0) HazardWait = h.First;
        if (HazardOn)
        {
            HazardFrame++;
            if (h.Kind == "hook")
            {
                float a = -HazardDir * 1.15f * MathF.Cos(MathF.PI * MathF.Min(1, HazardFrame / (float)h.Speed));
                HazardPos = new Vector2(MathF.Sin(a) * HookRope, Stage.Top + h.Y + HookRope - MathF.Cos(a) * HookRope);
                if (HazardFrame >= h.Speed) EndHazard(h);
            }
            else
            {
                HazardPos.X += HazardDir * h.Speed * Fighter.Dt;
                if (h.Kind is "cheese" or "column" && (HazardPos.X * HazardDir > Stage.Right + 0.3f)) HazardPos.Y -= (HazardPos.X * HazardDir - Stage.Right) * 0.06f;
                if (HazardPos.X * HazardDir > Stage.BlastRight + 3) EndHazard(h);
            }
            if (!HazardOn) return;
            float tall = h.Kind == "avalanche" ? 1.2f : 0;
            var shape = new Capsule(HazardPos, HazardPos - new Vector2(HazardDir * tall, 0), h.R);
            foreach (var f in Fighters)
                if (f.State is not (State.Dead or State.Respawn or State.Out) && !f.Untouchable && !hazardHit.Contains(f.Id) && shape.Overlaps(f.Hurtbox())) { hazardHit.Add(f.Id); Strike(f, h.Hit, HazardPos.X - HazardDir, -1, h.Kind); }
            return;
        }
        if (HazardWarning > 0)
        {
            if (--HazardWarning > 0) return;
            HazardOn = true; HazardFrame = 0; hazardHit.Clear();
            HazardPos = new(-HazardDir * (Stage.Right + 7), Stage.Top + h.Y);
            Emit(Ev.Hazard, HazardPos, -1, 1, h.Kind);
        }
        else if (--HazardWait <= 0) { HazardDir = Rng.Next(2) == 0 ? 1 : -1; HazardWarning = h.Warn; Emit(Ev.Hazard, default, -1, 0, h.Kind); }
    }

    void EndHazard(HazardDef h) { HazardOn = false; HazardWait = Rng.Next(h.EveryMin, h.EveryMax + 1); }
}
