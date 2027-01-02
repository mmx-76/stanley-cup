using System.Numerics;

namespace StanleyCup.Core;

/// One frame of controls. X and Y run from -1 to 1; anything under 0.75 counts as a gentle push.
public struct InputFrame
{
    public float X, Y;
    public bool Jump, Attack, Special, Shield, Grab;
    /// Forces a smash, whatever the timing. Used by the right stick and by CPU players.
    public bool Flick;
    /// Forces a tilt, even while running. Used by the right stick when somebody has set it to tilts.
    public bool Tilt;
}

public enum State
{
    Idle, Walk, Dash, Run, Crouch, JumpSquat, Air, Landing, Attack,
    Hitstun, Down, Getup, GetupRoll, Tech, TechRoll, Stunned, Tripped, Helpless, Dead, Respawn,
    Shield, ShieldStun, ShieldDrop, SpotDodge, Roll, AirDodge, Holding, Held, Released, Ledge, LedgeClimb, LedgeRoll, Out,
}

public sealed partial class Fighter(World world, int id, FighterDef def)
{
    public const float Dt = 1f / 60f;
    const float Hard = 0.75f, Soft = 0.2f;

    public readonly int Id = id;
    public int Team = id;
    public int Lives = -1;       // -1 is endless
    public FighterDef Def = def;
    public World World => W;
    readonly World W = world;
    /// The shared rules, with this fighter's own timings on top.
    readonly RulesDef R = world.Rules.With(def);
    public RulesDef Rules => R;
    FeelDef Feel => W.Feel;

    // Body
    public Vector2 Pos, Vel, Launch;
    public int Facing = 1;
    public bool Grounded, FastFalling, Tumbling;
    public State State = State.Idle;
    public int Frame;            // frames spent in this state, 1 on its first frame
    public int JumpsLeft = 1, Coyote;
    public bool UsedRecovery;
    public Platform? OnPlatform;
    int dropThrough;
    int riseWindow;              // frames left in which letting go of jump gives a short hop
    float takeoffY;
    bool jumpReleased;

    // Fighting
    public float Damage;
    public int Kos, Falls;
    public int Hitstop, Hitstun, Invincible, EffectImmune, EffectLeft;
    public MoveDef? Move;
    public int MoveFrame, ChargeFrames;
    public bool Charging;
    public Vector2? TetherTo;
    readonly Dictionary<int, HashSet<int>> hitBy = [];
    bool staleCounted;
    public float MoveStale = 1;  // fixed when the move starts, so its own first hit can't weaken its second
    public readonly List<string> StaleQueue = [];
    public int LastHitBy = -1;
    Vector2 pendingLaunch;
    bool launchPending;
    public float LastLaunchSpeed;
    int rollDir;
    /// The way the last roll went.
    public int RollDir => rollDir;
    public int GuardUsed, SinceHit;
    public Vector2 Wind;         // pushed along this frame, without being hurt
    Vector2 aim;

    // Controls
    public InputFrame In;
    InputFrame prev;
    int xAge = 999, yAge = 999;
    int bufJump, bufAct;
    bool bufSpecial;
    float bufX, bufY;
    bool bufFlick, bufTilt;
    bool downHeld, wantFall; int fallAge;
    int techLeft, techLock;

    public float SpeedMul => Def.Speed / 100f;
    public float FullHop => Feel.FullHop * Def.Jump / 100f;
    public float TopFall => Feel.FallSpeed * Def.FallSpeed / 100f;
    /// Slower once you are below the stage, so there is time to get back.
    public float FallLimit => FastFalling ? TopFall * R.FastFall : Pos.Y < W.Stage.Top ? TopFall * R.OffstageFall : TopFall;
    public float AirMax => R.AirSpeed * SpeedMul;
    public bool OnGroundState => State is State.Idle or State.Walk or State.Dash or State.Run or State.Crouch;
    public bool Actionable => OnGroundState || State == State.Air;
    public bool Lying => State is State.Down or State.Tripped;

    public void Set(State s) { State = s; Frame = 0; }

    // ---------------------------------------------------------------- controls

    void ReadInput(in InputFrame i)
    {
        prev = In;
        In = i;
        bool hardX = MathF.Abs(i.X) >= Hard, hardY = MathF.Abs(i.Y) >= Hard;
        xAge = hardX && (MathF.Abs(prev.X) < Hard || MathF.Sign(prev.X) != MathF.Sign(i.X)) ? 0 : Math.Min(xAge + 1, 999);
        yAge = hardY && (MathF.Abs(prev.Y) < Hard || MathF.Sign(prev.Y) != MathF.Sign(i.Y)) ? 0 : Math.Min(yAge + 1, 999);

        if (bufJump > 0) bufJump--;
        if (bufAct > 0) bufAct--;
        if (bufGrab > 0) bufGrab--;
        if (bufShield > 0) bufShield--;
        if (techLeft > 0) techLeft--;
        if (techLock > 0) techLock--;

        if (i.Jump && !prev.Jump) { bufJump = R.BufferFrames + 1; jumpReleased = false; }
        if (!i.Jump) jumpReleased = true;
        bool atk = i.Attack && !prev.Attack, spc = i.Special && !prev.Special;
        if (atk || spc)
        {
            bufAct = R.BufferFrames + 1;
            bufSpecial = spc;
            bufX = i.X; bufY = i.Y;
            bufTilt = i.Tilt; bufFlick = i.Flick || !i.Tilt && (hardY ? yAge <= R.SmashWindow : hardX && xAge <= R.SmashWindow);
        }
        else if (bufAct > 0 && bufX == 0 && bufY == 0 && (xAge == 0 || yAge == 0) && bufAct >= R.BufferFrames + 1 - R.LateDirection)
        {
            bufX = i.X; bufY = i.Y; bufFlick = true; bufTilt = false;
        }
        NoteFall(i, atk || spc);
        if (i.Grab && !prev.Grab) bufGrab = R.BufferFrames + 1;
        if (i.Shield && !prev.Shield) bufShield = R.BufferFrames + 1;
        if (i.Shield && !prev.Shield && techLock == 0) { techLeft = R.TechWindow; techLock = R.TechLockout; }
    }

    /// Remembers a press of down in the air until it can be used, so it never matters exactly when it was made.
    void NoteFall(in InputFrame i, bool acted)
    {
        // Lighter than a full push, so down while drifting sideways on a stick counts too
        bool down = downHeld ? i.Y < -0.35f : i.Y <= -0.55f && MathF.Abs(i.Y) >= MathF.Abs(i.X) * 0.7f, pressed = down && !downHeld; downHeld = down;
        if (Grounded && State != State.JumpSquat || i.Y > 0.35f || State is State.Hitstun or State.Dead or State.Respawn or State.Ledge) { wantFall = false; return; }
        if (pressed && !i.Attack && !i.Special) { wantFall = true; fallAge = 0; }
        else if (acted && i.Y < 0 && Vel.Y > 0) wantFall = false;      // the press was for a down air or a down special
        else if (wantFall) fallAge++;
    }

    static string DirOf(float x, float y) =>
        MathF.Abs(y) > Soft && MathF.Abs(y) >= MathF.Abs(x) ? (y > 0 ? "up" : "down") : MathF.Abs(x) > Soft ? "side" : "neutral";

    string ResolveMove()
    {
        string dir = DirOf(bufX, bufY);
        if (bufSpecial) return "special_" + dir;
        if (!Grounded)
            return dir switch
            {
                "side" => MathF.Sign(bufX) == Facing ? "air_forward" : "air_back",
                _ => "air_" + dir,
            };
        if (dir == "neutral") return State == State.Run ? "dash_attack" : "jab1";
        if (bufFlick) return "smash_" + dir;
        if (!bufTilt && dir == "side" && MathF.Abs(bufX) >= Hard && State == State.Run) return "dash_attack";
        return "tilt_" + dir;
    }

    /// Starts a jump, attack or special if one was pressed in the last few frames.
    bool TryAct()
    {
        if (bufJump > 0)
        {
            if (Grounded) { bufJump = 0; Set(State.JumpSquat); Frame = 1; return true; }
            if (Coyote > 0) { bufJump = 0; Takeoff(); return true; }
            if (JumpsLeft > 0) { bufJump = 0; DoubleJump(); return true; }
        }
        if (bufAct > 0)
        {
            string id = ResolveMove();
            if (id == "special_up" && UsedRecovery) { bufAct = 0; return false; }
            if (!Def.Moves.TryGetValue(id, out var m)) { bufAct = 0; return false; }
            bool turn = MathF.Abs(bufX) > Soft && (Grounded || bufSpecial) && DirOf(bufX, bufY) != "down";
            if (turn) Facing = MathF.Sign(bufX);
            bufAct = 0;
            StartMove(m);
            return true;
        }
        return false;
    }

    public void StartMove(MoveDef m)
    {
        Move = m;
        MoveFrame = 1;
        GuardUsed = 0; aim = Vector2.Zero;
        ChargeFrames = 0;
        Charging = false;
        TetherTo = null;
        hitBy.Clear();
        staleCounted = false;
        MoveStale = StaleFactor(m.Id);
        Tumbling = false;
        if (m.OncePerAir) UsedRecovery = true;
        if (m.Invincible > 0) Invincible = Math.Max(Invincible, m.Invincible);
        Set(State.Attack);
        Frame = 1;
        W.Emit(Ev.MoveStart, Pos, Id, 0, m.Id);
    }

    void EndMove()
    {
        bool helpless = Move!.Helpless && !Grounded;
        Move = null;
        Charging = false;
        TetherTo = null;
        Set(Grounded ? State.Idle : helpless ? State.Helpless : State.Air);
    }

    /// Gliding down after a recovery move: attack or special lets go and attacks. The climb can't be cut short.
    bool DropGlide()
    {
        if (Vel.Y > 0 || bufAct == 0 || !Def.Moves.TryGetValue("special_up", out var up) || up.Glide >= 1) return false;
        if (bufSpecial && DirOf(bufX, bufY) == "up") return false;   // the recovery is spent, so mashing it keeps the glide
        Set(State.Air);
        return TryAct();
    }

    // ---------------------------------------------------------------- one frame

    public void Step(in InputFrame input)
    {
        ReadInput(input);
        if (State == State.Out) return;
        if (State == State.Dead)
        {
            if (++Frame >= R.RespawnDelay) W.Respawn(this);
            return;
        }
        if (Hitstop > 0)
        {
            if (--Hitstop == 0 && launchPending) ReleaseLaunch();
            return;
        }
        if (Invincible > 0) Invincible--;
        if (EffectImmune > 0) EffectImmune--;
        if (dropThrough > 0) dropThrough--;
        DefenceTimers();
        if (++SinceHit > 240 && Grounded) LastHitBy = -1;   // falling long after a hit is nobody's KO
        Frame++;
        if (State is State.Walk or State.Dash or State.Run) Stride += MathF.Abs(Vel.X) * 0.034f + 0.02f; if (Tuck > 0) Tuck = State == State.Air ? Tuck - 1 : 0;

        switch (State)
        {
            case State.Idle: case State.Walk: case State.Dash: case State.Run: case State.Crouch: GroundControl(); break;
            case State.JumpSquat:
                Friction(0.3f);
                if (Frame > R.JumpSquat) { Takeoff(); if (bufAct > 0) TryAct(); }
                break;
            case State.Air:
                ShortHopCheck();
                if (!TryDefend() && !TryAct()) AirControl(1);
                if (Coyote > 0) Coyote--;
                break;
            case State.Helpless: if (!DropGlide()) AirControl(0.8f); break;
            case State.Landing:
                Friction(1);
                if (Frame > R.LandFrames && Frame > EffectLeft) { Set(State.Idle); GroundControl(); }
                break;
            case State.Attack: StepMove(); break;
            case State.Hitstun:
                if (Grounded) Friction(0.4f);
                if (--Hitstun <= 0)
                {
                    Set(Grounded ? State.Idle : State.Air);
                    if (Grounded) Tumbling = false;
                }
                break;
            case State.Stunned: case State.Tripped:
                Friction(1);
                if (Broken && Mashed()) EffectLeft -= R.MashFrames;
                if (--EffectLeft <= 0) { Broken = false; EffectImmune = R.EffectImmunity; Set(Grounded ? State.Idle : State.Air); }
                break;
            case State.Down: StepDown(); break;
            case State.Getup: Friction(1); if (Frame >= R.GetupFrames) Set(State.Idle); break;
            case State.Tech: Friction(2); if (Frame >= R.TechFrames) Set(State.Idle); break;
            case State.GetupRoll: case State.TechRoll:
                Vel.X = Frame < R.RollFrames - 5 ? rollDir * R.RollDistance / ((R.RollFrames - 5) * Dt) : 0;
                if (Frame >= R.RollFrames) { Vel.X = 0; Set(State.Idle); }
                break;
            case State.Respawn:
                Vel = Vector2.Zero;
                bool wants = Frame > 12 && (MathF.Abs(In.X) >= Hard || MathF.Abs(In.Y) >= Hard || bufJump > 0 || bufAct > 0);
                if (wants || Frame >= R.RespawnHover) { Set(State.Air); Invincible = R.RespawnInvincible; }
                return;
            default: StepDefence(); break;
        }
        if (Hitstop > 0 || State is State.Ledge or State.LedgeClimb or State.LedgeRoll or State.Held) return;
        Integrate();
        TryLedge();
    }

    void Friction(float k) => Vel.X = Geo.Toward(Vel.X, 0, R.GroundFriction * k * (Slip > 0 ? R.SlipGrip : 1) * Dt);

    float Grip => R.GroundAccel * (Slip > 0 ? R.SlipGrip : 1);

    void GroundControl()
    {
        if (TryDefend() || TryAct()) return;
        Tumbling = false;
        float x = In.X;
        int dir = MathF.Sign(x);

        if (In.Y <= -Hard && MathF.Abs(x) < Hard)
        {
            if (State != State.Crouch) { Set(State.Crouch); Frame = 1; }
            Friction(1);
            if (OnPlatform != null && yAge == R.SmashWindow + 1)
            {
                dropThrough = 8; Grounded = false; OnPlatform = null; Coyote = 0;
                Vel.Y = -2; Set(State.Air);
            }
            return;
        }
        if (MathF.Abs(x) < Soft)
        {
            if (State != State.Idle) Set(State.Idle);
            Friction(1);
            return;
        }
        if (MathF.Abs(x) < Hard)
        {
            Facing = dir;
            if (State != State.Walk) { Set(State.Walk); Frame = 1; }
            Vel.X = Geo.Toward(Vel.X, x / Hard * R.WalkSpeed * SpeedMul * 1.5f, Grip * Dt);
            return;
        }
        // A hard push starts a dash straight away, then settles into a run.
        if (State is State.Idle or State.Walk or State.Crouch || dir != Facing)
        {
            bool turning = State is State.Run or State.Dash;
            Facing = dir;
            Set(State.Dash); Frame = 1;
            if (Slip == 0) Vel.X = dir * R.DashSpeed * SpeedMul * (turning && Vel.X * dir < 0 ? 0.35f : 1);
            W.Emit(Ev.Dash, Pos, Id, dir);
            return;
        }
        if (State == State.Dash)
        {
            Vel.X = Geo.Toward(Vel.X, dir * R.DashSpeed * SpeedMul, Grip * Dt);
            if (Frame > R.DashFrames) Set(State.Run);
            return;
        }
        Vel.X = Geo.Toward(Vel.X, dir * R.RunSpeed * SpeedMul, Grip * Dt);
    }

    float HopSpeed(float height) => MathF.Sqrt(2 * Feel.Gravity * height);

    void Takeoff()
    {
        LeaveGround();
        Coyote = 0;
        Vel.Y = HopSpeed(FullHop);
        takeoffY = Pos.Y;
        riseWindow = R.ShortHopWindow;
        float vx = Vel.X * R.JumpCarry;
        if (MathF.Abs(In.X) > Soft) vx += In.X * AirMax * 0.35f;
        float cap = MathF.Max(AirMax, MathF.Abs(Vel.X) * R.JumpCarry);
        Vel.X = Math.Clamp(vx, -cap, cap);
        Set(State.Air); Frame = 1;
        W.Emit(Ev.Jump, Pos, Id);
        ShortHopCheck();
    }

    void ShortHopCheck()
    {
        if (riseWindow <= 0) return;
        riseWindow--;
        if (!jumpReleased) return;
        riseWindow = 0;
        float left = takeoffY + Feel.ShortHop * Def.Jump / 100f - Pos.Y;
        Vel.Y = MathF.Min(Vel.Y, left > 0 ? HopSpeed(left) : 0);
    }

    void DoubleJump()
    {
        JumpsLeft--; wantFall = false;
        Vel.Y = HopSpeed(FullHop * R.DoubleJump);
        if (MathF.Abs(In.X) > Soft) Vel.X = In.X * AirMax;
        FastFalling = false;
        Tumbling = false;
        Launch *= 0.5f;
        riseWindow = 0;
        Set(State.Air); Frame = 1;
        Tuck = 14; W.Emit(Ev.DoubleJump, Pos, Id);
    }

    void AirControl(float k)
    {
        float accel = R.AirAccel * SpeedMul * Feel.AirControl * k;
        if (MathF.Abs(In.X) > Soft)
        {
            float target = In.X * AirMax;
            bool over = MathF.Abs(Vel.X) > AirMax && MathF.Sign(Vel.X) == MathF.Sign(In.X);
            Vel.X = Geo.Toward(Vel.X, target, (over ? R.AirFriction : accel) * Dt);
        }
        else Vel.X = Geo.Toward(Vel.X, 0, R.AirFriction * Dt);

        // Down fast-falls from the top of the jump. Pressing it slightly early works too.
        // On the way up, a press on its own ends the rise early. A few frames' wait leaves room for it to become a down air.
        if (wantFall && Vel.Y > 0 && State == State.Air && !Tumbling && fallAge >= R.FallWait) { riseWindow = 0; Vel.Y = MathF.Max(0, Vel.Y * R.FallBrake - 0.5f); }
        if (!FastFalling && Vel.Y <= 0 && (wantFall || In.Y <= -Hard && yAge <= 8)) { wantFall = false; FastFalling = true; Vel.Y = -TopFall * R.FastFall; W.Emit(Ev.FastFall, Pos, Id); }
    }

    void LeaveGround() { Grounded = false; OnPlatform = null; FastFalling = false; }

    // ---------------------------------------------------------------- moves

    bool Plunging => State == State.Attack && Move is { Through: true } m && MoveFrame <= m.Startup + m.Active;

    void StepMove()
    {
        var m = Move!;
        if (m.Through && Grounded)
        {
            Vel.X = 0;
            if (MoveFrame >= m.Startup + m.Active) { Move = null; Lag(m.LandLag); return; }
            MoveFrame++; if (MoveFrame == m.Startup + 1) W.Emit(Ev.Swing, Pos, Id, m.Hits.Count > 0 ? m.Hits[0].Damage : 0, m.Id);
            return;
        }
        // A direction pressed just after the button still picks the directional move.
        if (MoveFrame <= R.LateDirection && (xAge == 0 || yAge == 0) && (m.Id is "jab1" or "air_neutral" or "special_neutral"))
        {
            bufX = In.X; bufY = In.Y; bufFlick = true; bufSpecial = m.Id == "special_neutral"; bufTilt = false;
            string id = ResolveMove();
            if (!(id == "special_up" && UsedRecovery) && Def.Moves.TryGetValue(id, out var better))
            {
                if (MathF.Abs(bufX) > Soft && (Grounded || bufSpecial) && DirOf(bufX, bufY) == "side") Facing = MathF.Sign(bufX);
                StartMove(better);
                return;
            }
        }

        if (TetherTo is Vector2 anchor) { StepTether(anchor, m); return; }

        if (m.Charge != null && MoveFrame == m.Charge.HoldFrame && (m.Charge.Zones.Count > 0 ? In.Special : In.Attack) && ChargeFrames < m.Charge.MaxFrames)
        {
            Charging = true;
            ChargeFrames++;
            Friction(1);
            if (m.Charge.Zones.Count == 0 ? ChargeFrames == m.Charge.MaxFrames : Zone!.Best && !m.Charge.ZoneAt(ChargeFrames - 1)!.Best) W.Emit(Ev.ChargeFull, Pos, Id);
            return;
        }
        Charging = false;
        MoveFrame++;

        if (m.JumpFrom > 0 && MoveFrame >= m.JumpFrom && bufJump > 0 && Grounded) { bufJump = 0; Move = null; Takeoff(); return; }
        if (m.Next != null && MoveFrame >= m.NextFrom && bufAct > 0 && !bufSpecial && DirOf(bufX, bufY) == "neutral")
        {
            bufAct = 0;
            StartMove(Def.Moves[m.Next]);
            return;
        }
        if (MoveFrame > m.Total) { EndMove(); if (Actionable) { if (Grounded) GroundControl(); else if (!TryAct()) AirControl(1); } return; }

        if (MoveFrame == m.Startup + 1)
        {
            W.Emit(Ev.Swing, Pos, Id, m.Hits.Count > 0 ? m.Hits[0].Damage : 0, m.Id);
            if (m.Id.StartsWith("throw_")) ThrowNow(m);
            if (m.Spawn != null) W.SpawnEntity(this, Def.Projectiles[m.Spawn]);
            if (m.Tether != null && W.FindLedge(this, m.Tether.Range) is Vector2 a) { TetherTo = a; W.Emit(Ev.Tether, a, Id); return; }
        }

        bool moved = false;
        if (m.Aim is { } am && MoveFrame >= am.From && MoveFrame <= am.To)
        {
            if (MoveFrame == am.From)
            {
                var hold = new Vector2(In.X, In.Y);
                if (am.Level) aim = new(MathF.Abs(In.X) > Soft ? MathF.Sign(In.X) : Facing, 0);
                else if (am.Full) aim = hold.Length() < Soft ? Vector2.UnitY : Vector2.Normalize(hold);
                else { float a = (90 - Math.Clamp(In.X, -1, 1) * am.Tilt) * MathF.PI / 180; aim = new(MathF.Cos(a), MathF.Sin(a)); }
                if (Grounded && aim.Y < 0) aim.Y = 0;
                if (!am.Level && MathF.Abs(aim.X) > 0.2f) Facing = MathF.Sign(aim.X);
            }
            Vel = aim * am.Speed; moved = true;
            if (aim.Y > 0 && Grounded) LeaveGround();
        }
        else if (m.Aim is { Full: true } done && MoveFrame == done.To + 1) Vel *= 0.15f;
        foreach (var mo in m.Motion)
        {
            if (MoveFrame < mo.From || MoveFrame > mo.To) continue;
            if (mo.Vx is float vx) { Vel.X = vx * Facing; moved = true; }
            if (mo.Vy is float vy)
            {
                Vel.Y = vy;
                if (vy > 0 && Grounded) LeaveGround();
            }
        }
        if (Grounded) { if (!moved) Friction(1); }
        else if (!moved) AirControl(m.Id.StartsWith("air_") ? 1 : 0.7f);
    }

    public bool VerticalHeld
    {
        get
        {
            if (State != State.Attack || Move == null) return false;
            if (Move.Aim is { Level: false } a && MoveFrame >= a.From && MoveFrame <= a.To) return true;
            foreach (var mo in Move.Motion) if (mo.Vy != null && MoveFrame >= mo.From && MoveFrame <= mo.To) return true;
            return false;
        }
    }

    /// The rope pulls the fighter to the ledge.
    void StepTether(Vector2 ledge, MoveDef m)
    {
        var d = ledge - Pos;
        float step = m.Tether!.PullSpeed * Dt;
        Launch = Vector2.Zero;
        LeaveGround();
        if (d.Length() > step) { Vel = Vector2.Normalize(d) * m.Tether.PullSpeed; return; }
        GrabLedge(ledge.X < W.Stage.Left + 1 ? -1 : 1);
    }

    public IEnumerable<(HitDef hit, Capsule shape)> ActiveHits()
    {
        if (State != State.Attack || Move == null || Hitstop > 0 || TetherTo != null || Charging) yield break;
        int f = MoveFrame - Move.Startup - 1;
        if (f < 0 || f >= Move.Active) yield break;
        for (int i = 0; i < Move.Hits.Count; i++)
            if (Move.Hits[i] is var h && f >= h.From && f <= h.To) yield return (h, Carried(h, i, f));
    }

    /// The colour a timed charge is in, or was let go in.
    public ZoneDef? Zone => State == State.Attack ? Move?.Charge?.ZoneAt(ChargeFrames) : null;

    public static Capsule Shape(HitDef h, Vector2 pos, int facing, float size = 1) => new(
        pos + new Vector2(h.X * size * facing, h.Y),
        pos + new Vector2((h.X2 ?? h.X) * size * facing, h.Y2 ?? h.Y), h.R * size);

    public bool AlreadyHit(int group, int target) => hitBy.TryGetValue(group, out var s) && s.Contains(target);
    public void MarkHit(int group, int target) { if (!hitBy.TryGetValue(group, out var s)) hitBy[group] = s = []; s.Add(target); }

    /// One plain shape round the whole fighter, for shields, tumbling and rough guesses. What can really be hit is in Body.cs.
    public Capsule Hurtbox()
    {
        float h = Def.Height, r = Def.Width;
        if (Lying) return new(Pos + new Vector2(-0.6f, 0.3f), Pos + new Vector2(0.6f, 0.3f), 0.3f);
        if (State == State.Crouch) h *= 0.65f;
        if (State == State.Attack && Move!.Id is "dash_attack" or "tilt_down") h *= 0.7f;
        return new(Pos + new Vector2(0, r), Pos + new Vector2(0, h - r), r);
    }

    // ---------------------------------------------------------------- being hit

    public float StaleFactor(string move)
    {
        float k = 1;
        for (int i = 0; i < StaleQueue.Count && i < R.StaleSteps.Length; i++) if (StaleQueue[i] == move) k -= R.StaleSteps[i];
        return k;
    }

    public void CountStale(string move)
    {
        if (staleCounted) return;
        staleCounted = true;
        StaleQueue.Insert(0, move);
        if (StaleQueue.Count > R.StaleSteps.Length) StaleQueue.RemoveAt(StaleQueue.Count - 1);
    }

    public int HitstopFor(float damage) => Math.Clamp((int)MathF.Round(R.HitstopBase + damage * R.HitstopPerDamage), R.HitstopMin, R.HitstopMax);

    /// Launch speed = (base + growth x damage) / weight. Damage includes the hit that just landed.
    public float LaunchSpeed(HitDef h, float mult) => (h.Base + h.Growth * Damage) / (Def.Weight / 100f) * mult * Feel.Knockback;

    public void TakeHit(HitDef h, float damage, float knockMult, int dir, int attacker, int hitstop)
    {
        Damage = MathF.Min(999, Damage + damage);
        LastHitBy = attacker; SinceHit = 0;
        Hitstop = hitstop;
        DropHolds(); if (damage >= 8) Item = null;       // a solid hit knocks it loose
        Move = null; Charging = false; TetherTo = null; Broken = false;
        UsedRecovery = false; UsedAirDodge = false; ledgeFresh = true;
        riseWindow = 0;
        if (h.Effect != "")
        {
            if (EffectImmune > 0 || (h.Effect == "trip" && !Grounded))
            {
                Hitstun = 8;                 // too soon to be stunned again: just a flinch
                Set(State.Hitstun);
                return;
            }
            EffectLeft = h.EffectFrames;
            Launch = Vector2.Zero;
            Vel = Grounded ? Vector2.Zero : Vel * 0.3f;
            Set(h.Effect == "trip" ? State.Tripped : State.Stunned);
            W.Emit(h.Effect == "trip" ? Ev.Trip : Ev.Stun, Pos, Id);
            return;
        }
        float speed = LaunchSpeed(h, knockMult);
        LastLaunchSpeed = speed;
        float a = h.Angle * MathF.PI / 180;
        pendingLaunch = new Vector2(MathF.Cos(a) * dir, MathF.Sin(a)) * speed;
        launchPending = true;
        Hitstun = (int)MathF.Round((R.HitstunBase + speed * R.HitstunPerSpeed) * Feel.Hitstun);
        Tumbling = speed >= R.TumbleSpeed;
        Set(State.Hitstun);
        if (attacker >= 0 && attacker != Id && (doomed = SureKo())) W.Emit(Ev.Finisher, Pos + new Vector2(0, Def.Height / 2), Id, MathF.Atan2(pendingLaunch.Y, pendingLaunch.X), "", attacker);
    }

    bool doomed;        // the hit they are frozen by was already called a sure KO
    void ReleaseLaunch()
    {
        launchPending = false;
        var v = pendingLaunch;
        float speed = v.Length();
        if (speed < 0.01f) return;
        // Launch steering: holding across the flight path bends it by up to SteerDegrees.
        var hold = new Vector2(In.X, In.Y);
        if (hold.Length() > 1) hold = Vector2.Normalize(hold);
        var u = v / speed;
        float across = u.X * hold.Y - u.Y * hold.X;
        float t = across * R.SteerDegrees * MathF.PI / 180;
        v = new Vector2(v.X * MathF.Cos(t) - v.Y * MathF.Sin(t), v.X * MathF.Sin(t) + v.Y * MathF.Cos(t));
        if (Grounded && v.Y < 0) v.Y *= -0.8f;
        Vel = Vector2.Zero;
        Launch = v;
        FastFalling = false;
        if (Grounded && v.Y > 1.5f) LeaveGround();
        W.Emit(Ev.Launched, Pos, Id, speed);
        if (!doomed && LastHitBy >= 0 && LastHitBy != Id && SureNow()) W.Emit(Ev.Finisher, Pos + new Vector2(0, Def.Height / 2), Id, MathF.Atan2(v.Y, v.X), "late", LastHitBy);
        doomed = false;
    }

    void StepDown()
    {
        Friction(1);
        if (Frame < R.DownMin) return;
        bool roll = MathF.Abs(In.X) >= Hard;
        if (bufAct > 0 && !bufSpecial && Def.Moves.TryGetValue("getup_attack", out var g)) { bufAct = 0; StartMove(g); }
        else if (roll) StartRoll(State.GetupRoll, MathF.Sign(In.X), R.GetupInvincible);
        else if (bufJump > 0 || In.Y >= Hard || Frame >= R.DownMax) { bufJump = 0; Set(State.Getup); Invincible = R.GetupInvincible; }
    }

    void StartRoll(State s, int dir, int inv) { rollDir = dir; Set(s); Invincible = inv; }

    // ---------------------------------------------------------------- moving through the stage

    void Integrate()
    {
        var before = Pos;
        float vy0 = Vel.Y;
        if (Grounded) Vel.Y = 0;
        else if (!VerticalHeld && TetherTo == null)
        {
            float top = FallLimit;
            if (State == State.Helpless && Def.Moves.TryGetValue("special_up", out var upMove)) top *= upMove.Glide;
            Vel.Y = MathF.Max(Vel.Y - Feel.Gravity * Dt, MathF.Min(-top, Vel.Y < -top ? Vel.Y + 60 * Dt : -top));
        }
        else vy0 = Vel.Y;
        float vyAvg = Grounded ? 0 : (vy0 + Vel.Y) / 2;
        Pos += new Vector2(Vel.X + Launch.X + Wind.X, vyAvg + Launch.Y + Wind.Y) * Dt;
        Wind = Vector2.Zero;
        Launch *= R.LaunchDecay;
        if (Launch.LengthSquared() < 0.25f) Launch = Vector2.Zero;

        var s = W.Stage;
        if (Grounded)
        {
            if (OnPlatform is { } ride) { Pos.X += ride.Move.X; Pos.Y = ride.Y; }
            float l = OnPlatform?.Left ?? s.Left, r = OnPlatform?.Right ?? s.Right;
            if (Pos.X >= l && Pos.X <= r) return;
            bool holdEdge = State is State.Attack or State.Getup or State.GetupRoll or State.TechRoll or State.Tech or State.Down or State.Tripped or State.Stunned or State.Landing
                || (State is State.Idle or State.Crouch or State.Shield or State.ShieldStun or State.ShieldDrop or State.Roll or State.SpotDodge or State.Holding or State.Held or State.Released);
            if (holdEdge) { Pos.X = Math.Clamp(Pos.X, l, r); Vel.X = 0; Launch.X = 0; return; }
            LeaveGround();
            Coyote = R.CoyoteFrames;
            if (State != State.Hitstun) Set(State.Air);
            else Tumbling = true;
            return;
        }

        float fall = vyAvg + Launch.Y;
        if (TetherTo != null) return;
        if (fall <= 0)
        {
            if (before.Y >= s.Top - 1e-3f && Pos.Y <= s.Top && Pos.X >= s.Left && Pos.X <= s.Right) { Land(s.Top, null); return; }
            if (dropThrough == 0 && !Plunging)
                foreach (var p in W.Platforms)
                    if (W.Solid(p) && before.Y >= p.Y - p.Move.Y - 1e-3f && Pos.Y <= p.Y && Pos.X >= p.Left && Pos.X <= p.Right) { Land(p.Y, p); return; }
        }

        // Sides and underside of the main stage
        float depth = s.Top - Pos.Y, h = Def.Height;
        float hw = MathF.Min(0.4f, depth * 0.6f);
        if (depth > 0 && Pos.Y + h > s.Bottom && Pos.X + hw > s.Left && Pos.X - hw < s.Right)
        {
            if (before.Y + h <= s.Bottom + 1e-3f)
            {
                Pos.Y = s.Bottom - h;
                Vel.Y = MathF.Min(0, Vel.Y);
                if (Launch.Y > 0) { Launch.Y *= -0.5f; W.Emit(Ev.Bonk, Pos + new Vector2(0, h), Id, Launch.Length()); }
                return;
            }
            bool left = before.X < (s.Left + s.Right) / 2;
            Pos.X = left ? s.Left - hw : s.Right + hw;
            int outward = left ? -1 : 1;
            if (Vel.X * outward < 0 && Vel.Y <= 0) Vel.X = 0;   // while rising, keep pressing in so you clear the lip
            if (Launch.X * outward < 0)
            {
                if (techLeft > 0 && Tumbling)
                {
                    techLeft = 0; Launch = Vector2.Zero; Hitstun = 0; Tumbling = false; Invincible = R.TechInvincible;
                    Set(State.Air); W.Emit(Ev.Tech, Pos, Id);
                }
                else { Launch.X *= -0.6f; W.Emit(Ev.Bonk, Pos + new Vector2(0, h / 2), Id, Launch.Length()); }
            }
        }
    }

    void Land(float y, Platform? platform)
    {
        float impact = -(Vel.Y + Launch.Y);
        Pos.Y = y;
        Grounded = true;
        OnPlatform = platform;
        LandReset();
        W.Emit(Ev.Land, Pos, Id, impact);

        if (Tumbling && (State is State.Hitstun or State.Air))
        {
            Tumbling = false;
            Hitstun = 0;
            Launch.X *= 0.4f;
            if (techLeft > 0)
            {
                techLeft = 0; Launch = Vector2.Zero;
                if (MathF.Abs(In.X) >= Hard) StartRoll(State.TechRoll, MathF.Sign(In.X), R.TechInvincible + 4);
                else { Set(State.Tech); Invincible = R.TechInvincible; }
                W.Emit(Ev.Tech, Pos, Id);
            }
            else { Set(State.Down); W.Emit(Ev.Bonk, Pos, Id, impact); }
            return;
        }
        switch (State)
        {
            case State.Hitstun: case State.Stunned: break;
            case State.Helpless: Lag(14); break;
            case State.AirDodge: Lag(R.AirDodgeLand); break;
            case State.Holding: break;
            case State.Attack:
                var m = Move!;
                bool aerial = m.Id.StartsWith("air_");
                if (Plunging && MoveFrame > m.Startup / 2) { Vel = Vector2.Zero; break; }     // StepMove ends it after the strike
                if (m.OnLand != null && MoveFrame > m.Startup) { StartMove(Def.Moves[m.OnLand]); MoveFrame = 0; break; }
                if (!aerial && !m.Helpless) break;           // other specials carry on after landing
                bool struck = MoveFrame > m.Startup / 2 && MoveFrame < m.Total - 4;
                Move = null; TetherTo = null;
                Lag(m.Helpless || struck ? m.LandLag : R.LandFrames);
                break;
            default: Lag(R.LandFrames); break;
        }
    }

    void Lag(int frames) { EffectLeft = frames; Set(State.Landing); }

    // ---------------------------------------------------------------- practice helpers

    public void Place(Vector2 p, int facing)
    {
        Pos = p; Vel = Launch = Vector2.Zero; Facing = facing;
        Grounded = p.Y <= W.Stage.Top + 1e-3f && p.X >= W.Stage.Left && p.X <= W.Stage.Right;
        if (Grounded) Pos.Y = W.Stage.Top;
        OnPlatform = null; Move = null; Charging = false; TetherTo = null;
        ClearDefence(); Item = null;
        Hitstop = Hitstun = Invincible = EffectImmune = EffectLeft = 0;
        launchPending = false; Tumbling = false; FastFalling = false;
        JumpsLeft = 1; UsedRecovery = false; Coyote = 0; riseWindow = 0; dropThrough = 0;
        bufJump = bufAct = 0; techLeft = techLock = 0;
        Set(Grounded ? State.Idle : State.Air);
    }
}
