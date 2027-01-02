using System.Numerics;

namespace StanleyCup.Core;

/// Shields, dodges, grabs and ledges. The same code runs for every fighter.
public sealed partial class Fighter
{
    public const float FullShield = 50;
    public float Shield = FullShield;
    public int DodgeStale;                 // how many recent dodges still count against you
    int dodgeCalm, dodgeSafe, dodgeLag;
    public bool UsedAirDodge;
    public Fighter? Grabbed, GrabbedBy;    // who I hold, who holds me
    public int HoldLeft, GrabImmune;
    public int LedgeSide;                  // -1 or 1 while on a ledge
    int ledgeLock;                         // frames before another ledge grab is allowed
    bool ledgeFresh = true;                // false after a grab until landing or being hit
    int bufGrab, bufShield;
    public bool Broken;                    // stunned by a shield break, which can be mashed
    public int Slip;                       // frames left on a slippery surface

    public bool Shielding => State is State.Shield or State.ShieldStun;
    public bool Dodging => State is State.SpotDodge or State.Roll or State.AirDodge or State.LedgeRoll;
    /// Nothing can hit or grab a fighter during these frames.
    public bool Untouchable => Invincible > 0 || (State is State.SpotDodge or State.Roll or State.AirDodge) && Frame > R.DodgeStart && Frame <= R.DodgeStart + dodgeSafe
        || (State == State.Attack && Move is { } m && m.SafeTo > 0 && MoveFrame >= m.SafeFrom && MoveFrame <= m.SafeTo);
    public float ShieldRadius => (0.55f + 0.65f * MathF.Max(0, Shield) / FullShield) * (Def.Height / 2) * 1.12f;

    void DefenceTimers()
    {
        if (!Shielding && State != State.Stunned && Shield < FullShield) Shield = MathF.Min(FullShield, Shield + R.ShieldRegen);
        if (GrabImmune > 0) GrabImmune--;
        if (ledgeLock > 0) ledgeLock--;
        if (Slip > 0) Slip--;
        if (!Dodging && DodgeStale > 0 && ++dodgeCalm >= R.DodgeForget) { dodgeCalm = 0; DodgeStale--; }
    }

    /// An item being carried. The grab button picks one up, and pressing it again uses it.
    public Item? Item;

    bool TryItem()
    {
        if (bufGrab == 0) return false;
        if (Item != null)
        {
            if (MathF.Abs(In.X) > Soft) Facing = MathF.Sign(In.X);
            bufGrab = 0; W.Use(this); return true;
        }
        if (W.Drops.Count > 0 && W.InReach(this) is { } i) { bufGrab = 0; W.Take(this, i); return true; }
        return false;
    }

    /// Thrown straight up by a bounce pad. It doesn't hurt, and jumps come back.
    public void Spring(float speed)
    {
        DropHolds(); Move = null; Charging = false; TetherTo = null; Grounded = false; OnPlatform = null;
        Vel = new(Vel.X * 0.5f, speed); Launch = Vector2.Zero; JumpsLeft = 1; UsedRecovery = false; riseWindow = 0; Set(State.Air);
    }

    bool TryDefend()
    {
        if (TryItem()) return false;
        if (Grounded && bufGrab > 0 && Def.Moves.TryGetValue("grab", out var g))
        {
            bufGrab = 0;
            if (MathF.Abs(In.X) > Soft) Facing = MathF.Sign(In.X);
            StartMove(g);
            return true;
        }
        if (Grounded && In.Shield) { Set(State.Shield); Frame = 1; if (!ShieldMoves()) W.Emit(Ev.Shield, Pos, Id); return true; }
        if (!Grounded && bufShield > 0 && !UsedAirDodge)
        {
            if (Tumbling && techLeft > 0 && Vel.Y < 0 && Pos.Y - W.Stage.Top is > -0.5f and < 1.6f) return false;   // close to the floor it's a tech
            bufShield = 0; UsedAirDodge = true; Tumbling = false;
            StartDodge(State.AirDodge, R.AirDodgeSafe, R.AirDodgeFrames);
            return true;
        }
        return false;
    }

    /// Starts a roll at once, for tests and pictures.
    public void TestRoll(int dir) { rollDir = dir; StartDodge(State.Roll, R.RollSafe, R.DodgeRollFrames); }

    void StartDodge(State s, int safe, int total)
    {
        // Each recent dodge makes the next one safe for less time and slower to recover from
        dodgeSafe = Math.Max(2, (int)MathF.Round(safe * (1 - R.DodgeStaleSafe * DodgeStale)));
        dodgeLag = total + (safe - dodgeSafe) + R.DodgeStaleLag * DodgeStale;
        DodgeStale = Math.Min(R.DodgeStaleMax, DodgeStale + 1);
        dodgeCalm = 0;
        Set(s); Frame = 1;
        W.Emit(Ev.Dodge, Pos, Id);
    }

    /// Rolls, spot dodges, jumps and grabs out of a shield.
    bool ShieldMoves()
    {
        if (bufJump > 0) { bufJump = 0; Set(State.JumpSquat); Frame = 1; return true; }
        if ((bufGrab > 0 || (bufAct > 0 && !bufSpecial)) && Def.Moves.TryGetValue("grab", out var g)) { bufGrab = bufAct = 0; StartMove(g); return true; }
        if (bufAct > 0 && bufSpecial && bufY >= Soft && !UsedRecovery) return TryAct();
        if (MathF.Abs(In.X) >= Hard && xAge <= 3)
        {
            rollDir = MathF.Sign(In.X);
            StartDodge(State.Roll, R.RollSafe, R.DodgeRollFrames);
            return true;
        }
        if (In.Y <= -Hard && yAge <= 3) { StartDodge(State.SpotDodge, R.SpotDodgeSafe, R.SpotDodgeFrames); return true; }
        return false;
    }

    void StepDefence()
    {
        switch (State)
        {
            case State.Shield:
                Friction(1);
                Shield -= FullShield / R.ShieldFrames;
                if (Shield <= 0) { BreakShield(); return; }
                if (ShieldMoves()) return;
                if (!In.Shield && Frame >= 3) { Set(State.ShieldDrop); Frame = 1; }
                break;
            case State.ShieldStun:
                Friction(0.6f);
                if (--Hitstun <= 0) { Set(In.Shield ? State.Shield : State.ShieldDrop); }
                break;
            case State.ShieldDrop:
                Friction(1);
                if (bufJump > 0) { bufJump = 0; Set(State.JumpSquat); Frame = 1; }
                else if (Frame > R.ShieldDrop) Set(State.Idle);
                break;
            case State.SpotDodge:
                Friction(1.5f);
                if (Frame > dodgeLag) Set(State.Idle);
                break;
            case State.Roll:
                float t = R.DodgeRollFrames - 8;
                Vel.X = Frame <= t ? rollDir * R.DodgeRollDistance * Def.Roll.Share(Math.Max(1, Frame), (int)t) / Dt : 0;
                if (Frame == (int)t) Facing = -rollDir;
                if (Frame > dodgeLag) Set(State.Idle);
                break;
            case State.AirDodge:
                AirControl(0.35f);
                if (Frame > dodgeLag) Set(State.Air);
                break;
            case State.Holding: StepHolding(); break;
            case State.Held:
                if (Mashed()) HoldLeft -= R.MashFrames;
                HoldLeft--;
                Vel = Launch = Vector2.Zero;
                if (GrabbedBy == null) Set(Grounded ? State.Idle : State.Air);
                else if (HoldLeft <= 0 && GrabbedBy.State == State.Holding && GrabbedBy.Move == null) BreakHold();
                break;
            case State.Released:
                Friction(0.5f);
                if (Frame >= 24) Set(Grounded ? State.Idle : State.Air);
                break;
            case State.Ledge: StepLedge(); break;
            case State.LedgeClimb: case State.LedgeRoll:
                bool roll = State == State.LedgeRoll;
                int total = roll ? R.LedgeRollFrames : R.LedgeClimbFrames;
                Vel = Vector2.Zero;
                float corner = LedgeSide < 0 ? W.Stage.Left : W.Stage.Right;
                float k = Math.Clamp((Frame - 6f) / (total - 14f), 0, 1);
                Pos = new(corner - LedgeSide * MathF.Max(0.02f, k * (roll ? 3.6f : 0.9f)) + (Frame < 6 ? LedgeSide * 0.4f : 0), W.Stage.Top - MathF.Max(0, 1 - Frame / 8f) * 1.7f);
                if (Frame >= total) { Pos.Y = W.Stage.Top; Grounded = true; LandReset(); Set(State.Idle); }
                break;
        }
    }

    bool Mashed() => In.Jump && !prev.Jump || In.Attack && !prev.Attack || In.Special && !prev.Special || In.Shield && !prev.Shield || xAge == 0 || yAge == 0;

    void BreakShield()
    {
        Shield = FullShield * 0.6f;
        Broken = true;
        EffectLeft = R.ShieldBreakStun;
        Launch = Vector2.Zero;
        Set(State.Stunned);
        W.Emit(Ev.ShieldBreak, Pos, Id);
    }

    /// How long a blocked hit holds the shield up. Aerials and smashes hold it for less than their strength would.
    public void BlockHit(float damage, int dir, int hitstop, string move = "")
    {
        Shield -= damage * R.ShieldDamage;
        Hitstop = hitstop;
        Hitstun = (int)(R.ShieldStunBase + damage * R.ShieldStunPerDamage * (move.StartsWith("air_") ? R.ShieldStunAir : move.StartsWith("smash_") ? R.ShieldStunSmash : 1));
        Vel.X = dir * (1.5f + damage * 0.28f);
        if (Shield <= 0) BreakShield(); else Set(State.ShieldStun);
    }

    // ---------------------------------------------------------------- grabs

    public void Seize(Fighter t)
    {
        if (t.GrabbedBy != null || t.Grabbed != null || Grabbed != null) return;
        Grabbed = t; t.GrabbedBy = this;
        t.Move = null; t.Charging = false; t.TetherTo = null; t.Tumbling = false; t.Hitstun = 0; t.launchPending = false; t.riseWindow = 0;
        t.HoldLeft = (int)MathF.Min(R.HoldMax, R.HoldBase + t.Damage * R.HoldPerDamage);
        t.Vel = t.Launch = Vector2.Zero; t.Facing = -Facing;
        t.Set(State.Held);
        Move = null; Vel = new(0, Grounded ? 0 : MathF.Min(Vel.Y, 0)); Launch = Vector2.Zero;
        bufAct = 0;
        Set(State.Holding);
        W.Emit(Ev.Grab, t.Pos, t.Id, 0, "", Id);
    }

    void StepHolding()
    {
        if (Grounded) Friction(2);
        if (Grabbed == null) { Move = null; Set(Grounded ? State.Idle : State.Air); return; }
        if (Move != null)
        {
            MoveFrame++;
            if (MoveFrame == Move.Startup + 1 && Move.Id == "pummel")
            {
                float d = Move.Hits[0].Damage * Def.Damage / 100f;
                Grabbed.Damage += d; Grabbed.Hitstop = 4; Grabbed.LastHitBy = Id; Hitstop = 4;
                W.Emit(Ev.Hit, Grabbed.Pos + new Vector2(0, 1.2f), Grabbed.Id, d, "pummel", Id);
            }
            if (MoveFrame > Move.Total) Move = null;
            return;
        }
        string? dir = null;
        if (MathF.Abs(In.X) >= Soft || MathF.Abs(In.Y) >= Soft) dir = DirOf(In.X, In.Y);
        if (dir != null && Frame > 4)
        {
            string id = dir == "side" ? MathF.Sign(In.X) == Facing ? "throw_forward" : "throw_back" : "throw_" + dir;
            if (Def.Moves.TryGetValue(id, out var m)) { bufAct = 0; StartMove(m); return; }
        }
        if (bufAct > 0 && !bufSpecial && Def.Moves.TryGetValue("pummel", out var p)) { bufAct = 0; Move = p; MoveFrame = 1; W.Emit(Ev.MoveStart, Pos, Id, 0, p.Id); }
    }

    /// Called on a throw's first active frame.
    void ThrowNow(MoveDef m)
    {
        var t = Grabbed;
        if (t == null) return;
        LetGo();
        if (m.Hits.Count == 0) return;
        var h = m.Hits[0];
        float d = h.Damage * Def.Damage / 100f * MoveStale;
        CountStale(m.Id);
        int stop = HitstopFor(d);
        t.GrabImmune = R.GrabImmunity;
        t.TakeHit(h, d, (1 + MoveStale) / 2, Facing, Id, stop);
        Hitstop = stop;
        W.Emit(Ev.Hit, t.Pos + new Vector2(0, 1), t.Id, d, m.Id, Id);
    }

    void LetGo() { if (Grabbed != null) { Grabbed.GrabbedBy = null; Grabbed = null; } }

    void BreakHold()
    {
        var g = GrabbedBy!;
        g.LetGo();
        GrabImmune = R.GrabImmunity;
        foreach (var (f, dir) in new[] { (this, -Facing), (g, -g.Facing) })
        {
            f.Move = null; f.Vel.X = dir * 5; f.Set(State.Released);
        }
        W.Emit(Ev.Escape, Pos, Id);
    }

    /// Breaks any hold this fighter is part of. The other fighter goes free.
    void DropHolds()
    {
        if (Grabbed is { } t) { LetGo(); if (t.State == State.Held) t.Set(t.Grounded ? State.Idle : State.Air); }
        if (GrabbedBy is { } g) { g.LetGo(); g.Move = null; if (g.State is State.Holding or State.Attack) g.Set(g.Grounded ? State.Idle : State.Air); }
    }

    public void Release() => DropHolds();

    public void PinHeld()
    {
        if (Grabbed is not { } t) return;
        float x = 0.55f + t.Def.Width, y = 0;
        if (State == State.Attack && Move is { } m && m.HoldX is float hx) { float k = Math.Clamp(MoveFrame / (float)m.Startup, 0, 1); x = x * (1 - k) + hx * k; y = (m.HoldY ?? 0) * k; }
        t.Pos = Pos + new Vector2(x * Facing, y);
        t.Grounded = Grounded && y < 0.05f && t.Pos.X > W.Stage.Left && t.Pos.X < W.Stage.Right;
        if (Grounded) t.OnPlatform = OnPlatform;
    }

    // ---------------------------------------------------------------- ledges

    bool TryLedge()
    {
        if (ledgeLock > 0 || Grounded || In.Y <= -Soft || Hitstop > 0) return false;
        bool may = State is State.Air or State.Helpless or State.AirDodge || State == State.Attack && Move!.Id == "special_up" && MoveFrame > Move.Startup;
        if (!may) return false;
        if (State == State.Air && Vel.Y > 3) return false;
        var s = W.Stage;
        float hand = Pos.Y + Def.Height * 0.95f;
        int side = Pos.X < s.Left ? -1 : Pos.X > s.Right ? 1 : 0;
        if (side == 0) return false;
        float out_ = side < 0 ? s.Left - Pos.X : Pos.X - s.Right;
        if (out_ > R.LedgeReach || hand < s.Top - 0.5f || hand > s.Top + 1.3f || Pos.Y > s.Top - 0.35f) return false;
        if (Tumbling && Launch.Length() > 8) return false;
        GrabLedge(side);
        return true;
    }

    void GrabLedge(int side)
    {
        foreach (var o in W.Fighters)
            if (o != this && o.State == State.Ledge && o.LedgeSide == side) { o.ledgeLock = 45; o.Vel = new(side * 4, 5); o.Set(State.Air); }
        LedgeSide = side; Facing = -side;
        Vel = Launch = Vector2.Zero;
        Move = null; TetherTo = null; Charging = false; Tumbling = false; FastFalling = false; UsedRecovery = false; UsedAirDodge = false; JumpsLeft = 1; riseWindow = 0;
        bufAct = bufJump = 0;
        Set(State.Ledge); Frame = 1;
        // A second grab without landing or being hit first gives no protection, so it can't be stalled
        Invincible = ledgeFresh ? (int)MathF.Round(R.LedgeSafe + (R.LedgeSafeHurt - R.LedgeSafe) * Math.Clamp(Damage / 100, 0, 1)) : 0;
        ledgeFresh = false;
        PinLedge();
        W.Emit(Ev.Ledge, Pos, Id, side);
    }

    void PinLedge() => Pos = new((LedgeSide < 0 ? W.Stage.Left : W.Stage.Right) + LedgeSide * 0.42f, W.Stage.Top - Def.Height * 0.92f);

    void StepLedge()
    {
        PinLedge();
        if (Frame < 8) return;
        bool attack = bufAct > 0 && !bufSpecial;
        if (bufJump > 0)
        {
            bufJump = 0; ledgeLock = 20; Vel = new(-LedgeSide * 3.5f, HopSpeed(FullHop + Def.Height * 0.9f)); Pos.X += LedgeSide * 0.05f;
            Invincible = Math.Min(Invincible, 12); Set(State.Air); Frame = 1; W.Emit(Ev.Jump, Pos, Id);
        }
        else if (attack && Def.Moves.TryGetValue("ledge_attack", out var a))
        {
            bufAct = 0;
            Pos = new((LedgeSide < 0 ? W.Stage.Left : W.Stage.Right) - LedgeSide * 0.3f, W.Stage.Top);
            Grounded = true; LandReset(); Invincible = 0; StartMove(a);
        }
        else if (bufShield > 0) { bufShield = 0; Set(State.LedgeRoll); Frame = 1; Invincible = R.LedgeRollSafe; }
        else if (In.Y >= Hard || MathF.Abs(In.X) >= Hard && MathF.Sign(In.X) == -LedgeSide && xAge < Frame) { Set(State.LedgeClimb); Frame = 1; Invincible = R.LedgeClimbSafe; }
        else if (In.Y <= -Hard || MathF.Abs(In.X) >= Hard && MathF.Sign(In.X) == LedgeSide && xAge < Frame || Frame > R.LedgeMax)
        {
            ledgeLock = 30; Invincible = Math.Min(Invincible, 4); Vel = new(0, -1); Set(State.Air);
        }
    }

    /// Everything that comes back when you touch the ground.
    void LandReset() { JumpsLeft = 1; UsedRecovery = false; UsedAirDodge = false; FastFalling = false; riseWindow = 0; Coyote = 0; ledgeFresh = true; Vel.Y = 0; Launch.Y = 0; }

    void ClearDefence()
    {
        DropHolds();
        Shield = FullShield; DodgeStale = 0; UsedAirDodge = false; HoldLeft = GrabImmune = ledgeLock = Slip = 0; ledgeFresh = true; Broken = false; bufGrab = bufShield = 0;
    }
}
