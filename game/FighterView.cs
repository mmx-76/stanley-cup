using Godot;
using StanleyCup.Core;

namespace StanleyCup;

public sealed class Look { public string Prop { get; set; } = ""; public string Held { get; set; } = "";     /* in the right hand for the whole move, pointing along the arm */ public string Puff { get; set; } = ""; public string Worn { get; set; } = "";     /* on the body for the whole move */ }

/// Poses one fighter's model from the fight state, and draws what goes with it: swooshes, props, shields, stars.
public sealed partial class FighterView : Node3D
{
    public Fighter F = null!;
    public Rig R = null!;
    PoseBook book = null!;
    Dictionary<string, Look> looks = [];
    readonly Dictionary<string, Node3D?> props = [];
    Node3D? prop;
    Node3D sparkle = null!, stars = null!, rope = null!, loop = null!, snareLoop = null!, bubble = null!, cloud = null!;
    ShaderMaterial bubbleMat = null!; float shieldUp, shieldHit; bool wasStunned;
    MeshInstance3D shadow = null!, swoosh = null!;
    ImmediateMesh swooshMesh = null!;
    public Color Tint = Colors.White;
    Dance moves = null!; int won; Dance? emote; int emoted;
    /// Only for show: it changes nothing in the fight, and anything the fighter does or suffers ends it.
    public void Emote(Dance d) { if (F.State != State.Idle || F.Hitstop > 0 || Won || Lost) return; emote = d; emoted = 0; blendFrom = cur; blend = 9; }
    public bool Emoting => emote != null;
    /// Stops a dance and goes back to their normal stance.
    public void Calm() { if (emote == null) return; emote = null; blendFrom = cur; blend = 9; }
    public bool Won, Lost;       // poses for the end of a match

    Pose cur = null!, last = null!, blendFrom = null!;
    int blend;
    State lastState;
    int lastFacing;
    float yaw, lastYaw, squash = 1, lastSquash = 1, tumbleSpin, lastTumble, flash, lastTime;
    System.Numerics.Vector2 pos, lastPos;
    int djump;
    int lastStop;
    int clock, nextBlink = 60;
    float leanX, leanV, rise, riseV, lookUp; System.Numerics.Vector2 velWas;

    public void Setup(Fighter f, string id, PoseBook b, Dance d, Dictionary<string, Look> looks, int skin, Color tint)
    {
        F = f; book = b; moves = d; this.looks = looks; Tint = tint;
        R = Models.Build(id, skin); AddChild(R.Turn);
        BuildExtras();
        cur = last = blendFrom = book["guard"];
        yaw = lastYaw = f.Facing > 0 ? -28 : -152;
        lastFacing = f.Facing;
        pos = lastPos = f.Pos;
    }

    /// The same body for the same fighter in another telling of the fight.
    public void Follow(Fighter f)
    {
        F = f; Won = Lost = false; emote = null; won = blend = djump = 0; cur = last = blendFrom = book["guard"]; yaw = lastYaw = f.Facing > 0 ? -28 : -152; lastFacing = f.Facing; lastState = f.State; pos = lastPos = f.Pos; velWas = f.Vel;
        tumbleSpin = lastTumble = flash = leanX = leanV = rise = riseV = 0; squash = lastSquash = 1;
    }

    void BuildExtras()
    {
        sparkle = new Node3D { Position = new(0.30f, 0.07f, 0.05f), Visible = false }; R.Head.AddChild(sparkle);
        var shine = Mats.Flat(new("fff27a"), true);
        for (int i = 0; i < 4; i++) Mats.Ball(sparkle, shine, default, i < 2 ? new(0.02f, 0.42f, 0.02f) : new(0.016f, 0.22f, 0.016f), new(0, 0, i < 2 ? i * 90 : 45 + i * 90));
        stars = new Node3D { Visible = false }; AddChild(stars);
        var y = Mats.Flat(new("ffe14d"));
        for (int i = 0; i < 4; i++)
        {
            var st = new Node3D(); stars.AddChild(st);
            float a = i * MathF.Tau / 4;
            st.Position = new(MathF.Cos(a) * 0.45f, 0, MathF.Sin(a) * 0.45f);
            for (int k = 0; k < 3; k++) Mats.Ball(st, y, default, new(0.03f, 0.11f, 0.03f), new(0, 0, k * 60));
        }
        var ropeMat = Mats.Make(new("d9b36a"), 0.012f);
        rope = new Node3D { Visible = false }; AddChild(rope);
        bool climber = F.Def.Name == "Marcus"; Mats.Cone(rope, climber ? Mats.Make(new("e0402f"), 0.010f) : ropeMat, new(0, 0.5f, 0), 0.03f, 0.03f, 1);     // Tom throws a lasso, Marcus a climbing rope with a clip on the end
        if (climber) for (int i = 0; i < 9; i++) Mats.Cone(rope, Mats.Make(new("ffe08a"), 0), new(0, 0.08f + i * 0.105f, 0), 0.034f, 0.034f, 0.03f);
        loop = Mats.Ring(this, climber ? Mats.Make(new("d5dde6"), 0.010f) : ropeMat, default, climber ? 0.14f : 0.24f, climber ? 0.035f : 0.03f, new(90, 0, 0)); loop.Visible = false;
        snareLoop = Mats.Ring(this, ropeMat, new(0, 0.25f, 0), 0.30f, 0.04f); snareLoop.Visible = false;

        bubbleMat = Mats.Bubble(Tint);
        bubble = Mats.BigBall(this, bubbleMat); bubble.Visible = false; ((MeshInstance3D)bubble).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        cloud = new Node3D { Visible = false }; AddChild(cloud);
        for (int i = 0; i < 3; i++) Mats.Ball(cloud, Mats.Make(new("ffffff"), 0.02f), new((i - 1) * 0.42f, -0.16f - 0.03f * (i % 2), 0), new(0.4f, 0.17f, 0.34f));

        shadow = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 0.01f }, MaterialOverride = Mats.Flat(new(0, 0, 0, 0.2f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(shadow); shadow.TopLevel = true;
        swooshMesh = new ImmediateMesh();
        var m = Mats.Flat(new(1, 1, 1, 0.9f)); m.VertexColorUseAsAlbedo = true;
        swoosh = new MeshInstance3D { Mesh = swooshMesh, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(swoosh); MakeTrails(); MakeStrikes();
    }

    // ---------------------------------------------------------------- one fight frame

    static float EaseOut(float t) => 1 - (1 - t) * (1 - t);

    /// Frames from wind-up to full strike. It starts two frames before the move hits and ends on its last frame, or on its fifth if it lasts longer.
    public static float Swing(MoveDef m) => Math.Max(1, m.Startup - 2) is var from ? m.Startup + Math.Clamp(m.Active, 1, 5) - from : 3;

    Pose MovePose(MoveDef m, float? moment = null)
    {
        var p = book.Move(m.Id); if (F.Facing < 0 && p?.Left is { } turned) p = turned;
        var guard = F.Grounded ? book["guard"] : book["fall"];
        if (p == null) return guard;
        float f = moment ?? F.MoveFrame;
        int strikeAt = Math.Max(1, m.Startup - 2);
        if (f <= strikeAt)
        {
            float t = EaseOut(Math.Clamp(f / MathF.Max(1, strikeAt * 0.6f), 0, 1));
            var w = Pose.Lerp(guard, p.Windup, t);
            if (F.Charging) { w.X += (clock % 4 < 2 ? 0.02f : -0.02f) * (1 + F.ChargeFrames / 30f); w.Squat += F.ChargeFrames * 0.12f; }
            return w;
        }
        int end = m.Startup + m.Active;
        if (f <= end)
        {
            // The limb swings through while the move strikes, so what it hits is where it really is
            float whole = Swing(m), past = f - strikeAt - whole;
            // Then it carries on a little past the end, so nothing stops dead
            var s = past <= 0 ? Pose.Lerp(p.Windup, p.Strike, (f - strikeAt) / whole) : Pose.Past(p.Windup, p.Strike, 0.09f * EaseOut(MathF.Min(1, past / 5)));
            float turnBy = Math.Clamp((f - strikeAt) / (end - strikeAt), 0, 1);
            s.Spin = p.Strike.Spin * turnBy; s.Flip = p.Strike.Flip * turnBy;
            return s;
        }
        float r = (f - end) / Math.Max(1, m.Recovery);
        var done = Pose.Past(p.Windup, p.Strike, 0.09f * EaseOut(Math.Clamp((end - strikeAt - Swing(m)) / 5f, 0, 1))); done.Spin = done.Flip = 0;
        var rec = p.Recover; 
        return r < 0.45f ? Pose.Lerp(done, rec, EaseOut(r / 0.45f)) : Pose.Lerp(rec, guard, (r - 0.45f) / 0.55f);
    }

    Pose StatePose()
    {
        switch (F.State)
        {
            case State.Attack: return MovePose(F.Move!);
            case State.Walk: case State.Dash: case State.Run:
            {
                if (Glides) return Glide();
                float speed = MathF.Abs(F.Vel.X);
                float s = MathF.Sin(F.Stride * MathF.Tau / 1.35f), c = MathF.Cos(F.Stride * MathF.Tau / 1.35f);
                float k = F.State == State.Walk ? 0.5f : 1;
                var p = book["guard"].Copy();
                p.A[4] = new(8 + 52 * k * s, 0, 0); p.A[5] = new(-22 - 48 * k * MathF.Max(0, c), 0, 0);
                p.A[6] = new(8 - 52 * k * s, 0, 0); p.A[7] = new(-22 - 48 * k * MathF.Max(0, -c), 0, 0);
                p.A[0] = new(10 - 55 * k * s, 12, 0); p.A[1] = new(80, 0, 0);
                p.A[2] = new(10 + 55 * k * s, -12, 0); p.A[3] = new(80, 0, 0);
                p.A[8] = new(-10 - 16 * k, 0, 16 * k * s); p.A[9] = new(12 * k, 0, -12 * k * s);
                if (F.Def.Name == "Bonk") p.A[10] = default;      // the bat swings with the arm when he runs
                p.Squat = 8; p.Y = 0.05f * MathF.Abs(c) * k;
                if (F.State == State.Dash && F.Frame < 6) { p.A[8] = new(-38, 0, 0); p.Squat = 22; }
                return p;
            }
            case State.Crouch: return book["crouch"];
            case State.JumpSquat: case State.Landing: return book["squat"];
            case State.Air:
                if (F.Tumbling) return book["tumble"];
                if (djump > 0) return book["djump"];
                return Pose.Lerp(book["rise"], book["fall"], (4 - F.Vel.Y) / 8);
            case State.Helpless: return book["helpless"];
            case State.Hitstun: return book[F.Tumbling ? "tumble" : "hurt"];
            case State.Down: return book["lying"];
            case State.Tripped: return book["tripped"];
            case State.Stunned: return book["stunned"];
            case State.Getup: return Pose.Lerp(book["lying"], book["crouch"], F.Frame / 12f);
            case State.Tech: return Pose.Lerp(book["roll"], book["crouch"], F.Frame / 10f);
            case State.GetupRoll: case State.TechRoll:
            {
                if (RollStyle != "") return OwnRoll();
                var p = book["roll"].Copy();
                p.Root = -360f * F.Frame / 24f * (F.Vel.X * F.Facing >= 0 ? 1 : -1);
                if (F.Frame > 22) p.Root = 0;
                p.Y = 0.0f;
                return p;
            }
            case State.Respawn: return book["guard"];
            case State.Shield: case State.ShieldStun: return book["shield"];
            case State.SpotDodge: return book["spot"];
            case State.AirDodge: return book["airdodge"];
            case State.Roll: case State.LedgeRoll:
            {
                if (RollStyle != "") return OwnRoll();
                var p = book["roll"].Copy();
                p.Flip = -360f * Math.Clamp(F.Frame / 24f, 0, 1) * (F.Vel.X * F.Facing >= 0 ? 1 : -1);
                return p;
            }
            case State.Holding: return book["holding"];
            case State.Held: { var p = book["held"].Copy(); p.A[4].X += 24 * MathF.Sin(clock * 0.6f); p.A[6].X -= 24 * MathF.Sin(clock * 0.6f); return p; }
            case State.Ledge: return book["ledge"];
            case State.LedgeClimb: return Pose.Lerp(book["ledge"], book["climb"], F.Frame / 12f);
            default:
            {
                if (Won) { var d = moves.At(won++ / 60f); float turn = Math.Clamp(won / 14f, 0, 1); d.Spin += turn * (-80 - yaw); return d; }
                if (emote != null) { var d = emote.At(emoted++ / 60f); float turn = Math.Clamp(emoted / 12f, 0, 1); if (!emote.Loops) turn = MathF.Min(turn, Math.Clamp((emote.Seconds * 60 - emoted) / 12f, 0, 1)); d.Spin += turn * (-80 - yaw); if (!emote.Loops && emoted > emote.Seconds * 60) { emote = null; blendFrom = cur; blend = 9; } return d; }
                if (Lost) { var q = book["clap"].Copy(); float w = MathF.Sin(clock * 0.16f); q.Squat += 4 + 4 * w; q.A[1].X += 24 * w; q.A[3].X += 24 * w; return q; }
                var p = book["guard"].Copy();
                float b = MathF.Sin(clock * 0.09f);
                p.Squat += 3 + 3 * b; p.A[8].X += 1.5f * b; p.A[0].X += 4 * b; p.A[2].X -= 3 * b;
                return p;
            }
        }
    }

    /// Gog never takes the skis off, so running is gliding with a push from the poles.
    bool Glides => R.J[5].GetNodeOrNull("ski") != null;
    Pose Glide()
    {
        float s = MathF.Sin(F.Stride * MathF.Tau / 1.35f), k = F.State == State.Walk ? 0.6f : 1;
        var p = book["guard"].Copy();
        p.A[4] = new(14 + 16 * s * k, 0, 0); p.A[5] = new(-26, 0, 0); p.A[6] = new(14 - 16 * s * k, 0, 0); p.A[7] = new(-26, 0, 0);
        p.A[0] = new(30 - 46 * s * k, 14, 0); p.A[1] = new(46, 0, 0); p.A[2] = new(30 - 46 * s * k, -14, 0); p.A[3] = new(46, 0, 0);
        p.A[8] = new(-26 - 10 * k, 0, 0); p.A[9] = new(26, 0, 0); p.A[10] = p.A[11] = new(-50, 0, 0); p.Squat = 20;
        return p;
    }

    public void Tick(List<GameEvent> events)
    {
        clock++;
        last = cur; lastYaw = yaw; lastPos = pos; lastSquash = squash; lastTumble = tumbleSpin;
        pos = F.Pos;
        if (flash > 0) flash -= 0.14f; else if (F.Damage >= 100 && clock % 120 == 0 && F.State is not (State.Out or State.Respawn)) flash = 0.75f;      // in danger: a quick blink every two seconds
        foreach (var e in events)
        {
            if (e.Fighter != F.Id) continue;
            if (e.Type == Ev.Hit) { flash = 1; squash = 0.72f; }
            if (e.Type == Ev.Launched) squash = 1 + Math.Clamp(e.Value * 0.012f, 0.05f, 0.35f);
            if (e.Type == Ev.Swing) squash = F.Move?.Charge != null ? 1.16f : 1.07f;
            if (e.Type == Ev.Block) squash = 0.9f;
            if (e.Type == Ev.Item && e.Text == "bounce") squash = 1.4f;
            if (e.Type == Ev.DoubleJump) { djump = 14; squash = 1.18f; }
            if (e.Type == Ev.Jump) squash = 1.2f;
            if (e.Type == Ev.Land) squash = 0.8f;
            if (e.Type is Ev.Respawn or Ev.Ko) { lastPos = pos; }
        }
        if (F.Facing != lastFacing || F.State != lastState) { blendFrom = cur; blend = F.State is State.Attack or State.JumpSquat or State.Hitstun ? 2 : 4; }
        // The frame a hit lands still updates, so the freeze shows the full strike
        if (F.Hitstop == 0 || lastStop == 0)
        {
            if (djump > 0) djump--;
            if (F.State != State.Air) djump = 0;
            if (emote != null && (F.State != State.Idle || Won || Lost)) emote = null;
            var target = StatePose();
            cur = blend > 0 ? Pose.Lerp(blendFrom, target, blend > 4 ? (9 - blend) * 0.08f : 1f - (blend - 1) / 4f) : target;
            if (blend > 0) blend--;
            Loosen();
            if (F.Tumbling && F.State is State.Hitstun or State.Air && F.Tumbling)
            {
                float sp = MathF.Max(6, F.Launch.Length());
                tumbleSpin += (5 + sp * 0.28f) * (F.Launch.X * F.Facing > 0 ? -1 : 1);
            }
            else { tumbleSpin = 0; lastTumble = 0; }
        }
        lastState = F.State; lastFacing = F.Facing; lastStop = F.Hitstop;
        yaw = Mathf.MoveToward(yaw, F.Facing > 0 ? -28 : -152, 31);
        squash = Mathf.Lerp(squash, F.Grounded ? 1 : 1 + Math.Clamp(MathF.Abs(F.Vel.Y) * 0.004f, 0, 0.08f), 0.25f);
    }

    /// Weight and looseness on top of the poses: the body leans into speeding up and stopping, arms float on the way down, and the head follows the nearest opponent.
    void Loosen()
    {
        var push = F.Vel - velWas; velWas = F.Vel; bool own = F.State is State.Idle or State.Walk or State.Run or State.Dash or State.Air or State.Landing or State.Crouch;
        leanV += (Math.Clamp(push.X * F.Facing * 5, -16, 16) - leanX) * 0.10f - leanV * 0.24f; leanX += leanV;
        riseV += (Math.Clamp(-F.Vel.Y * 2.2f, -22, 38) * (F.Grounded ? 0 : 1) - rise) * 0.09f - riseV * 0.26f; rise += riseV;
        float want = 0;
        if (own && F.World.Fighters.Where(o => o != F && o.State is not (State.Dead or State.Out)).MinBy(o => (o.Pos - F.Pos).LengthSquared()) is { } foe)
            want = Math.Clamp(Mathf.RadToDeg(MathF.Atan2(foe.Pos.Y - F.Pos.Y, MathF.Abs(foe.Pos.X - F.Pos.X) + 1)) * 0.5f, -22, 30);
        lookUp = Mathf.Lerp(lookUp, want, 0.12f);
        float k = own ? 1 : F.State == State.Attack ? 0.35f : 0;
        if (k > 0)
        {
            cur = cur.Copy();
            cur.A[8].X -= leanX * k; cur.A[9].X += (leanX * 0.6f + lookUp) * k;
            if (F.State == State.Air) { cur.A[0].Y += MathF.Max(0, rise); cur.A[2].Y -= MathF.Max(0, rise); }
        }
        if (--nextBlink <= 0) nextBlink = 100 + (F.Id * 37 + clock * 13) % 130;
        R.Blink = nextBlink < 6 && F.State != State.Attack; R.Worn = F.Damage >= 100 && !Won;
    }

    // ---------------------------------------------------------------- drawing, k = how far between two fight frames

    public Vector3 Centre => Position + new Vector3(0, F.Def.Height / 2, 0);

    public void Draw(float k, float time)
    {
        float dt = Math.Clamp(time - lastTime, 0, 0.1f); lastTime = time;
        Visible = F.State is not (State.Dead or State.Out);
        shadow.Visible = Visible;
        swooshMesh.ClearSurfaces();
        if (!Visible) return;
        bool attack = F.State == State.Attack; var m = F.Move;
        var at = System.Numerics.Vector2.Lerp(lastPos, pos, k);
        float shake = F.Hitstop > 0 && F.State is State.Hitstun or State.Stunned && F.Hitstop > 0 ? (clock % 2 == 0 ? 0.07f : -0.07f) : 0;
        Position = new(at.X + shake, at.Y, 0);
        var p = k >= 1 ? cur : Pose.Lerp(last, cur, k);
        float sq = Mathf.Lerp(lastSquash, squash, k);
        if (attack && m!.Hits.Count > 0) TrailsOf(m);      // worked out once for each move, before the model is posed for real

        R.Show(p, (F.Grounded || F.State is State.LedgeClimb) && !(RollStyle == "jet" && RollAt < 0.8f)); R.Climb(Won);
        float roll = F.Tumbling ? Mathf.Lerp(lastTumble, tumbleSpin, k) : 0;
        // Lean about the feet's height, somersault about the middle
        float mid = F.Def.Height / 2 / R.Size;
        float a = Mathf.DegToRad(p.Root + p.Flip + roll);
        float pivot = RollStyle == "commando" ? 0.12f : p.Flip != 0 || roll != 0 ? mid - 1 : 0;
        R.Body.Rotation = new(0, 0, a);
        R.Body.Position += new Vector3(pivot * MathF.Sin(a), pivot * (1 - MathF.Cos(a)), 0);
        R.Turn.Rotation = new(0, Mathf.DegToRad(Mathf.Lerp(Mathf.Lerp(lastYaw, yaw, k), -86, p.Front) + p.Spin), 0);
        R.Turn.Scale = new Vector3(1 / MathF.Sqrt(sq), sq, 1 / MathF.Sqrt(sq)) * R.Size;
        if (R.Skis.Count > 0) KeepSkisUp(at);
        bool striking = attack && F.MoveFrame >= m!.Startup && F.MoveFrame <= m.Startup + m.Active + 1;
        // Blades and poles stretch a little on the strike, like a cartoon smear, so the reach is easy to read
        float blade = R.Stretch && striking && m!.Hits.Count > 0 && m.Swooshes.Count > 0 ? (m.Charge != null ? 1.75f : 1.45f) : 1;
        R.J[10].Scale = R.J[11].Scale = new(1 + (blade - 1) * 0.4f, blade, 1);
        foreach (var x in R.Extras) x(new(time, dt, new((F.Vel.X + F.Launch.X) * F.Facing, F.Vel.Y + F.Launch.Y), F.Grounded, striking, attack && F.MoveFrame < m!.Startup, attack ? m!.Id : "", F.State));

        bool dazzle = p.Face == "dazzle";
        sparkle.Visible = dazzle && attack;
        if (sparkle.Visible) { float t = F.MoveFrame - m!.Startup; sparkle.Scale = Vector3.One * Math.Clamp(2.2f - MathF.Abs(t - 3) * 0.16f, 0.05f, 2.2f); sparkle.RotationDegrees = new(0, 0, t * 6); }
        R.Turn.Visible = !(attack && m!.Hidden && F.MoveFrame >= m.SafeFrom && F.MoveFrame <= m.SafeTo);

        stars.Visible = F.State == State.Stunned;
        stars.Position = new(0, R.Stars, 0); stars.Rotation = new(0.25f, time * 5, 0);
        snareLoop.Visible = F.State == State.Tripped;
        snareLoop.Position = new(-0.5f * F.Facing, 0.28f, 0); snareLoop.RotationDegrees = new(0, 0, 80);
        bubble.Visible = F.Shielding;
        bool stunned = F.State == State.ShieldStun; if (stunned && !wasStunned) shieldHit = 1; wasStunned = stunned; shieldHit *= 0.88f; shieldUp = F.Shielding ? MathF.Min(1, shieldUp + 0.25f) : 0;
        if (F.Shielding)
        {
            // It never quite holds still, so it's plain that it's up; a hit shakes it harder
            float r = F.ShieldRadius, by = 0.012f + 0.05f * shieldHit; bubble.Position = new(by * MathF.Sin(time * 61), F.Def.Height / 2 + by * MathF.Sin(time * 47 + 1), 0); bubble.Scale = Vector3.One * r * (0.75f + 0.25f * shieldUp) * (1 + 0.06f * shieldHit);
            bubbleMat.SetShaderParameter("hit", shieldHit); bubbleMat.SetShaderParameter("up", shieldUp);
        }
        cloud.Visible = F.State == State.Respawn;

        DrawRope();
        DrawSwoosh(k);
        DrawWorn(time); DrawHeld(); DrawProp(striking, time);

        bool dodge = F.Dodging && F.Untouchable;
        bool hot = flash > 0.3f; float light = hot ? 0.13f : F.Charging ? 0.06f + (0.10f + 0.10f * MathF.Sin(time * 34)) * F.ChargeFrames / 60f : dodge ? 0.12f : F.Invincible > 0 && F.State is not State.Tech && clock % 8 < 4 ? 0.35f : 0;
        var tone = hot ? Overlay.Heat(F.Damage) : Colors.White; var tint = new Vector3(tone.R, tone.G, tone.B) * 1; foreach (var mat in R.Mats) { mat.SetShaderParameter("flash", light); mat.SetShaderParameter("flash_tint", tint); }

        // The shadow falls on whatever is below: a platform or the main floor
        float? floor = Floor(at);
        shadow.Visible = floor != null && R.Turn.Visible;
        shadow.Position = new(at.X, (floor ?? 0) + 0.014f, 0);
        shadow.Scale = Vector3.One * Math.Clamp(1.1f - (at.Y - (floor ?? 0)) * 0.07f, 0.35f, 1.1f) * (F.Def.Width / 0.42f);
    }

    /// Skis turn at the ankle to lie flat when they are near the ground, and the whole body rides up if any part of them would still go through it.
    void KeepSkisUp(System.Numerics.Vector2 at)
    {
        LowestSki = 9; if (Floor(at) is not { } floor || at.Y - floor > 2.5f) return;
        float ground = floor - at.Y, low = 9; var up = GlobalTransform.AffineInverse();
        foreach (var ski in R.Skis)
        {
            ski.Rotation = default; var t = up * ski.GlobalTransform; var x = t.Basis.X.Normalized();
            float near = Math.Clamp(1.25f - (t.Origin.Y - ground) * 1.6f, 0, 1), pitch = MathF.Atan2(x.Y, new Vector2(x.X, x.Z).Length());
            if (t.Basis.Y.Y > 0) ski.Rotation = new(0, 0, -pitch * near);
            t = up * ski.GlobalTransform;
            foreach (var p in SkiCorners) low = MathF.Min(low, (t * p).Y);
        }
        float lift = MathF.Max(0, ground + 0.01f - low); LowestSki = low + lift - ground;
        R.Body.Position += new Vector3(0, lift / R.Turn.Scale.Y, 0);
    }
    static readonly Vector3[] SkiCorners = [new(-0.675f, -0.053f, 0.075f), new(-0.675f, -0.053f, -0.075f), new(0.675f, -0.053f, 0.075f), new(0.675f, -0.053f, -0.075f), new(0.86f, 0.10f, 0.07f), new(0.86f, 0.10f, -0.07f), new(0, -0.053f, 0)];
    public float LowestSki = 9;      // above the ground, for the self-test

    float? Floor(System.Numerics.Vector2 at)
    {
        float? floor = null; var w = F.World;
        if (at.X >= w.Stage.Left && at.X <= w.Stage.Right && at.Y > w.Stage.Top - 0.1f) floor = w.Stage.Top;
        foreach (var pl in w.Platforms) if (w.Solid(pl) && at.X >= pl.Left && at.X <= pl.Right && at.Y > pl.Y - 0.15f && (floor == null || pl.Y > floor)) floor = pl.Y;
        return floor;
    }

    /// The far end of whichever hitboxes are out, which is where a prop rides.
    void DrawProp(bool striking, float time)
    {
        if (prop != null) prop.Visible = false;
        prop = null;
        if (looks.TryGetValue("special_up", out var up) && up.Prop == "flag" && (F.State == State.Helpless || F.State == State.Attack && F.Move!.Id == "special_up" && F.MoveFrame >= 4))
        {
            // She holds the corners all the way down
            if (!props.TryGetValue("flag", out prop)) { props["flag"] = prop = Props.Build("flag", R.Swoosh); AddChild(prop); }
            float open = F.State == State.Helpless ? 1 : Math.Clamp((F.MoveFrame - 3) / 7f, 0.15f, 1), flap = MathF.Sin(time * 17) * 0.05f; prop!.Visible = true;
            prop.Position = new(0.05f * F.Facing, F.Def.Height + 0.86f, 0); prop.Scale = new(0.3f + 0.7f * open, open * (1 + flap), 1); prop.RotationDegrees = new(0, F.Facing * 8, F.Vel.X * -1.5f); return;
        }
        if (strands != null) strands.Visible = false;
        if (F.State != State.Attack || F.Move is not { } m || !looks.TryGetValue(m.Id, out var look) || look.Prop == "") return;
        if (look.Prop.StartsWith("hair_")) { DrawHair(m, look.Prop[5..], time); return; }
        int f = F.MoveFrame - m.Startup;
        bool dunk = look.Prop == "ghost_hoop" && m.Id == "smash_up"; if (F.Grounded || !dunk) hoopFrom = F.Pos.Y;
        bool built = look.Prop is "gear_rocket" or "gear_rocket_up" or "gear_rockets"; if (f < (dunk ? -8 : built ? -9 : -3) || f > m.Active + (dunk ? 9 : 3)) return;
        if (!props.TryGetValue(look.Prop, out prop)) { props[look.Prop] = prop = Props.Build(look.Prop, R.Swoosh); if (prop != null) AddChild(prop); }
        if (prop == null) return;
        var h = m.Hits.Where(x => f <= x.To + 3 && f >= x.From - 3).OrderBy(x => Math.Abs(Math.Clamp(f, x.From, Math.Min(x.To, m.Active)) - f)).ThenByDescending(x => x.X2 ?? x.X).FirstOrDefault() ?? m.Hits.FirstOrDefault();
        Vector3 to; float size = 1;
        if (h != null) { float x = h.X2 ?? h.X, y = h.Y2 ?? h.Y; to = new(Mathf.Lerp(h.X, x, 0.75f) * F.Facing, Mathf.Lerp(h.Y, y, 0.75f), 0.5f); size = Math.Clamp(h.R / 0.42f, 0.7f, 1.6f); }
        else to = new(0.9f * F.Facing, F.Def.Height * 0.6f, 0.4f);
        if (h is { X: 0, Y: 0, X2: null }) to = new(0.85f * F.Facing, F.Def.Height * 0.75f, 0.5f);
        bool round = look.Prop is "brackets" or "duvet" or "cosy" or "planets" or "leaf_ring" or "rope_ring" or "pi_ring" or "blah_ring" or "slip_ring" or "board_ring"; if (round) to = new(0, F.Def.Height / 2, 0);
        float grow = f < 0 ? 0.3f + (f + 3) * 0.2f : f > m.Active ? 1 - (f - m.Active) * 0.28f : 1;
        prop.Visible = true; prop.Position = to; prop.Scale = Vector3.One * MathF.Max(0.05f, grow) * (round ? 1 : size);
        float dir = m.Id is "air_back" or "throw_back" ? -F.Facing : F.Facing;
        foreach (int s in Two) if (prop.FindChild(s > 0 ? "blade_a" : "blade_b", true, false) is Node3D blade) blade.RotationDegrees = new(0, 0, s * (look.Prop == "scissors_wide" ? Math.Clamp(8 + (f + 3) * 17, 8, 80) : 5 + 24 * MathF.Abs(MathF.Cos(f * 1.05f))));
        switch (look.Prop)
        {
            case "gear_rocket" or "gear_rocket_up" or "gear_rockets":
            {
                // While it charges only the gears turn in the air; then they snap together into the rocket, which shoots forward as it strikes
                float made = Math.Clamp((f + 4) / 4f, 0, 1), out1 = Math.Clamp((f + 1) / 2.5f, 0, 1), left = f > m.Active ? MathF.Max(0.05f, grow) : 1; int s = 0; foreach (var r in prop.GetChildren().OfType<Node3D>()) Props.Assemble(r, time, made, out1, left, s++);
                prop.Scale = Vector3.One; prop.Position = look.Prop == "gear_rocket" ? new(0.52f * F.Facing, 0.95f, 0.30f) : look.Prop == "gear_rocket_up" ? new(0, 2.08f, 0.1f) : new(0, 0.36f, 0.25f); break;
            }
            case "nose_cone": prop.Position = new(0.03f * F.Facing, 1.72f, 0.1f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); break;
            case "thruster": prop.Position = new(-0.42f * F.Facing, 1.03f, 0.1f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); foreach (var fire in prop.FindChildren("fire*", "MeshInstance3D", true, false)) ((Node3D)fire).Visible = f >= 0 && f <= m.Active + 1; break;
            case "thruster_down": prop.Position = new(0, 0.10f, 0.1f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); foreach (var fire in prop.FindChildren("fire*", "MeshInstance3D", true, false)) ((Node3D)fire).Visible = f >= 0 && f <= m.Active + 1; prop.RotationDegrees = Vector3.Zero; return;
            // Things he holds are placed by hand, so that they start where his hands are
            case "scissors": prop.Position += new Vector3(0.32f * F.Facing, 0, 0); break;
            case "scissors_up": prop.Scale = Vector3.One * MathF.Max(0.05f, grow); prop.Position = new(0.28f * F.Facing, 3.05f, 0.3f); break;
            case "scissors_wide": prop.Scale = Vector3.One * MathF.Max(0.05f, grow); prop.Position = new(0, 1.12f, 0.4f); break;
            case "knife_body":
                if (f < 0) { prop.Visible = false; break; } prop.Position = new(0.02f * F.Facing, 0, 0.12f); prop.Scale = new Vector3(1, Math.Clamp((f + 4) / 5f, 0.1f, 1), 1) * MathF.Max(0.05f, f > m.Active ? grow : 1);
                if (prop.FindChild("trail", true, false) is Node3D trail) { trail.Visible = f >= 1 && f <= m.Active && !F.Grounded; trail.Scale = new(1, Math.Clamp(f / 5f, 0.1f, 1) * (0.9f + 0.1f * MathF.Sin(f * 2.1f)), 1); }
                break;
            case "beer_spray":
                prop.Position = new(0.34f * F.Facing, F.Def.Height * 0.62f, 0.25f); float reach = Math.Clamp((f + 2) / 5f, 0.05f, 1) * (f > m.Active ? grow : 1); prop.Scale = new(MathF.Max(0.05f, reach), (0.9f + 0.12f * MathF.Sin(f * 2.3f)) * MathF.Max(0.1f, reach), 1); prop.Visible = f >= 0; break;
            case "muzzle": case "muzzle_big": prop.Visible = f >= 0 && f <= 7; prop.Scale = Vector3.One;
                if (held != null) { var tip = GlobalTransform.AffineInverse() * held.GlobalTransform; var way = tip.Basis.X.Normalized(); prop.Position = tip * new Vector3(1.06f, 0.078f, 0); float blast = (look.Prop == "muzzle_big" ? 1.9f : 1.0f) * MathF.Max(0.1f, 1 - f * 0.11f); prop.Basis = new Basis(new Quaternion(Vector3.Right, new Vector3(way.X, way.Y, 0).Normalized())).Scaled(Vector3.One * blast); return; }
                break;
            case "fizz": prop.Position = new(0.04f * F.Facing, to.Y, 0.15f); break;
            case "tow_rope": prop.Visible = f >= -3; prop.Position = new(0.52f * F.Facing, 0.62f, 0.12f); prop.Scale = Vector3.One; break;
            case "propeller": prop.Position = new(0.05f * F.Facing, 2.45f, 0.05f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); prop.RotationDegrees = new(4, time * 1500, 0); return;
            case "burnout": prop.Position = new(0, 0.38f, 0.15f); prop.Scale = new Vector3(MathF.Max(0.3f, grow), 1, 1); foreach (int s in Two) if (prop.GetNodeOrNull<Node3D>(s > 0 ? "tyre_a" : "tyre_b") is { } tyre) tyre.RotationDegrees = new(0, 0, -s * time * 1900); prop.RotationDegrees = Vector3.Zero; return;
            case "red_car" or "coupe": prop.Position = new(0.34f * F.Facing, 0.02f + 0.02f * MathF.Sin(time * 60), 0); prop.Scale = Vector3.One * (f < 0 ? 0.6f + (f + 3) * 0.14f : f > m.Active ? MathF.Max(0.05f, grow) : 1); foreach (var w in prop.FindChildren("wheel*", "Node3D", true, false)) ((Node3D)w).RotationDegrees = new(0, 0, -time * 1500); break;
            case "car_front": { float drive = f < 0 ? 0.25f * (f + 3) / 3f : f <= m.Active ? 1 : grow; prop.Scale = Vector3.One * (f < 0 ? 0.55f : MathF.Max(0.3f, drive)) * (m.Charge == null ? 0.72f : 1); prop.Position = new(to.X + (0.32f - 0.75f * (1 - drive)) * F.Facing, 0.02f, 0.1f); break; }
            case "sound": prop.Scale = Vector3.One * MathF.Max(0.05f, grow) * size * (1 + 0.10f * MathF.Sin(f * 2.4f)); break;
            case "cuckoo": prop.Position = new(0.15f * F.Facing, 2.18f, 0.15f); prop.Scale = Vector3.One; if (prop.GetNodeOrNull<Node3D>("bird") is { } bird) bird.Scale = new(1, f < 0 ? 0.15f : f <= m.Active ? 1 : MathF.Max(0.15f, grow), 1); break;
            case "crash_mat": prop.Position = new(0.72f * F.Facing, 0, 0.05f); prop.Scale = new Vector3(1, f < 0 ? 0.35f + 0.2f * (f + 3) : f > m.Active ? MathF.Max(0.1f, grow) : 1, 1); break;
            case "crampons": prop.Scale = Vector3.One; prop.Position = new(0.03f * F.Facing, 0.02f, 0.05f); break;
            // Words are as wide as the area they hit
            case var said when said.StartsWith("shout:") || said.StartsWith("slip:"):
            {
                // The far edge of the words is the far edge of the hit. Throws have no area of their own, so the word goes by his or her face
                bool area = h != null && (h.X != 0 || h.Y != 0); float x2 = area ? h!.X2 ?? h.X : 0, y2 = area ? h!.Y2 ?? h.Y : 0, span = area ? MathF.Abs(x2 - h!.X) + 1.3f * h.R : 1.0f, big = Math.Clamp(span / 1.95f, 0.52f, 1.30f), side = area && x2 < 0 && h!.X < 0 ? -1 : 1, half = 1.05f * big;
                prop.Position = !area ? new(1.05f * F.Facing, F.Def.Height * 1.08f, 0.55f) : MathF.Abs(x2 - h!.X) > 1.1f || MathF.Sign(x2) != MathF.Sign(h.X) || h.Y > 1.7f ? new((h.X + x2) / 2 * F.Facing, (h.Y + y2) / 2, 0.55f) : new(side * (MathF.Max(MathF.Abs(x2), MathF.Abs(h.X)) + h.R - half * 0.92f) * F.Facing, (h.Y + y2) / 2, 0.72f);
                prop.Scale = Vector3.One * MathF.Max(0.05f, grow) * big * (1 + 0.05f * MathF.Sin(f * 2.6f)); Fx.Speak(prop, side * F.Facing < 0); return;
            }
            case var both when both.StartsWith("shouts:"): prop.Position = new(0, 0.45f, 0.55f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow) * (1 + 0.05f * MathF.Sin(f * 2.6f)); prop.RotationDegrees = Vector3.Zero; return;
            case "chamber": { float wide_open = f < 0 ? 0.25f + 0.25f * (f + 3) : 1; prop.Position = new(0, 0.02f, 0); prop.Scale = Vector3.One * (f > m.Active ? MathF.Max(0.05f, grow) : wide_open); prop.RotationDegrees = Vector3.Zero; if (prop.GetNodeOrNull<Node3D>("slips") is { } seats) seats.RotationDegrees = new(0, time * 140, 0); return; }
            case "high_ground": prop.Position = new(0.18f * F.Facing, 0, -0.50f); prop.Scale = new Vector3(1, f < 0 ? 0.2f + 0.2f * (f + 3) : f > m.Active ? MathF.Max(0.1f, grow) : 1, 1); break;
            case "two_sides": prop.Position = new(0, 0.45f, 0.1f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); prop.RotationDegrees = Vector3.Zero; return;
            case "board_ride": prop.Position = new(0.02f * F.Facing, 0.01f, 0.02f); prop.Scale = Vector3.One * (f < 0 ? 1 : MathF.Max(0.05f, grow)); break;
            case "board_grind": prop.Position = new(0.02f * F.Facing, 0.01f, 0.02f); prop.Scale = Vector3.One * (f < 0 ? 1 : MathF.Max(0.05f, grow)); if (prop.GetNodeOrNull<Node3D>("rail") is { } rail) { rail.Visible = f >= 0; rail.Scale = new(Math.Clamp(f / 5f, 0.05f, 1), 1, 1); } break;
            case "board_flip": prop.Position = new((0.45f + 0.50f * Math.Clamp((f + 2) / 4f, 0, 1)) * F.Facing, 0.72f, 0.25f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow) * 1.15f; prop.RotationDegrees = new(-time * 1300, 0, 12 * F.Facing); return;
            case "board_low": prop.Position = new((0.55f + 0.06f * Math.Clamp(f, 0, 5)) * F.Facing, 0.03f, 0.25f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow) * 1.1f; prop.RotationDegrees = new(0, -time * 900 * F.Facing, 0); return;
            case "board_under": prop.Position = new(0, -0.05f, 0.02f); prop.Scale = Vector3.One * (f < 0 ? 1 : MathF.Max(0.05f, grow)); break;
            case "board_over": prop.Position = new(0.02f * F.Facing, 2.12f, 0.1f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); prop.RotationDegrees = new(-70, 0, 8 * MathF.Sin(f * 0.9f) * F.Facing); return;
            case "board_sweep": prop.Position = new(0, 0.08f, 0.1f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); prop.RotationDegrees = new(0, time * 800, 0); return;
            case "ball_finger": prop.Position = new(0.16f * F.Facing, 2.36f, 0.05f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); prop.RotationDegrees = new(0, time * 1100, 14); return;
            case "ghost_hoop":
                // The hoop hangs still over the place Alex jumped from, while Alex goes up to it
                prop.Position = dunk ? new(0.42f * F.Facing, 2.50f + hoopFrom - F.Pos.Y, 0.05f) : new(0.30f * F.Facing, 2.9f, -0.1f); prop.Scale = Vector3.One * (dunk ? Math.Clamp(f < 0 ? (f + 9) / 6f : (m.Active + 10 - f) / 5f, 0.05f, 1) : MathF.Max(0.05f, grow)); if (prop.GetNodeOrNull<Node3D>("ball") is { } shot) { shot.Visible = dunk && f >= 1 && f < 9; shot.Position = new(-0.05f, 0.14f - 0.16f * Math.Clamp(f - 1, 0, 9), 0); shot.RotationDegrees = new(0, 0, -time * 700); } break;
            case "seance": prop.Position = new(0, 0.02f, 0); prop.Scale = f > m.Active ? Vector3.One * MathF.Max(0.05f, grow) : new Vector3(1, f < 0 ? 0.15f : 0.85f + 0.15f * MathF.Sin(f * 2.2f), 1); prop.RotationDegrees = new(0, time * 40, 0); return;
            case "ghost_line": prop.Position = new(0.02f * F.Facing, F.Def.Height * 1.20f, 0); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); prop.RotationDegrees = new(0, 0, F.Vel.LengthSquared() > 1 ? Mathf.RadToDeg(MathF.Atan2(F.Vel.Y, F.Vel.X)) : 90); return;
            case "gavel": prop.Position = new(0.03f * F.Facing, -0.05f, 0.15f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); break;
            case "ink_trail": prop.Position = new(0, 0.9f, -0.1f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); prop.RotationDegrees = new(0, 0, Mathf.RadToDeg(MathF.Atan2(F.Vel.Y, F.Vel.X))); return;
            case "scream": prop.Position = new(0.05f * F.Facing, 0.25f, 0.2f); prop.Scale = new(1 + 0.10f * MathF.Sin(f * 2.9f), MathF.Max(0.05f, grow), 1); break;
            case "cookie_dunk" or "under_ball" or "fork_down": prop.Position = new(0.03f * F.Facing, 0.02f, 0.12f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); break;
            case "big_hand" or "armour": prop.Position = new(0.78f * F.Facing, 0, 0.1f); prop.Scale = new Vector3(1, 1, 1) * (f > m.Active ? MathF.Max(0.1f, grow) : Math.Clamp(0.4f + 0.2f * (f + 3), 0.3f, 1)); break;
            case "main_gun": prop.Position = new(0.62f * F.Facing - (f is >= 0 and < 4 ? 0.10f * (4 - f) / 4f * F.Facing : 0), 1.05f, 0.1f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); if (prop.GetNodeOrNull<Node3D>("blast") is { } bang) { bang.Visible = f >= 0 && f <= m.Active + 1; bang.Scale = Vector3.One * (f < 2 ? 1 : 1.15f); } break;
            case "goal_posts": prop.Position = new(0.08f * F.Facing, 0, -0.45f); prop.Scale = new Vector3(1, f < 0 ? 0.3f + 0.2f * (f + 3) : f > m.Active ? MathF.Max(0.1f, grow) : 1, 1); if (prop.GetNodeOrNull<Node3D>("ball") is { } kicked) kicked.Position = new(0, 1.9f + 1.15f * Math.Clamp((f + 2) / 5f, 0, 1), 0.3f); break;
            case "tracks": prop.Position = new(0, 0.38f, 0.15f); prop.Scale = new Vector3(MathF.Max(0.3f, grow), 1, 1); foreach (int s in Two) if (prop.GetNodeOrNull<Node3D>(s > 0 ? "track_a" : "track_b") is { } track) { int k = 0; foreach (var c in track.GetChildren().OfType<Node3D>().Where(c => c.Name.ToString().StartsWith("link"))) Props.Link(c, (k++ / 14f + s * time * 1.6f) % 1f); } prop.RotationDegrees = Vector3.Zero; return;
            case "loose_ball": prop.Position = new(0, 0.95f, -0.42f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); prop.RotationDegrees = new(0, 0, -time * 900 * F.Facing); return;
            case "up_ball": prop.Position = new(0.10f * F.Facing, 2.35f, 0); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); prop.RotationDegrees = new(0, time * 700, 68 * F.Facing); return;
            case "dan_tank": prop.Position = new(0.28f * F.Facing, 0.015f * MathF.Sin(time * 70), 0); prop.Scale = Vector3.One * (f < 0 ? 0.6f + (f + 3) * 0.14f : f > m.Active ? MathF.Max(0.05f, grow) : 1); break;
            case "low_ball": prop.Position = new((0.55f + 0.16f * Math.Clamp(f, 0, 6)) * F.Facing, 0.22f, 0.3f); prop.RotationDegrees = new(0, 0, -time * 800 * F.Facing); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); return;
            case "chomp": { float at = m.Id == "pummel" ? 0.95f : to.X * F.Facing; prop.Position = new(at * F.Facing, m.Id == "pummel" ? 1.25f : to.Y, 0.45f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow) * (m.Id == "pummel" ? 0.8f : size); foreach (int s in Two) if (prop.GetNodeOrNull<Node3D>(s > 0 ? "jaw_a" : "jaw_b") is { } jaw) jaw.RotationDegrees = new(0, 0, s * (f < 0 ? 46 : f < 2 ? 46 - 21 * f : 3)); break; }
            case "plus_minus" or "equals_wide": prop.Position = new(0, 0.48f, 0.3f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); prop.RotationDegrees = new(0, 0, 6 * MathF.Sin(f * 1.6f)); return;
            case "cubed" or "sq_root": prop.RotationDegrees = Vector3.Zero; if (look.Prop == "cubed") prop.Position = new(0.08f * F.Facing, 2.65f, 0.3f); return;
            case "curve": prop.Position = new(0, 0.1f, -0.1f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); break;
            case "muffin": prop.Position = new(0.80f * F.Facing, 1.22f, 0.35f); break;
            case "muffins_wide": prop.Position = new(0, 0.42f, 0.25f); prop.Scale = Vector3.One * MathF.Max(0.05f, grow); break;
            case "oven":
                // He runs behind it, then stops, the door drops and the batch flies out over the last part of the hit
                prop.Position = new(1.02f * F.Facing, 0.01f + 0.012f * MathF.Sin(time * 70), 0.05f); prop.Scale = Vector3.One * (f < 0 ? 0.6f + (f + 3) * 0.14f : f > m.Active ? MathF.Max(0.05f, grow) : 1); foreach (var w in prop.FindChildren("wheel*", "Node3D", true, false)) ((Node3D)w).RotationDegrees = new(0, 0, f < 20 ? -time * 1500 : 0);
                float open = Math.Clamp((f - 18) / 3f, 0, 1); if (prop.GetNodeOrNull<Node3D>("door") is { } door) door.RotationDegrees = new(0, 0, -96 * open);
                if (prop.GetNodeOrNull<Node3D>("batch") is { } batch) { batch.Visible = f >= 19; float u = Math.Clamp((f - 18) / 8f, 0, 1); for (int i = 0; i < batch.GetChildCount(); i++) { var b = (Node3D)batch.GetChild(i); float far = 0.45f + 0.16f * i; b.Position = new(0.35f + far * MathF.Sqrt(u), 0.50f + (0.10f + 0.13f * (i * 3 % 8)) * MathF.Sin(u * 2.0f), (i % 3 - 1) * 0.22f * u); b.RotationDegrees = new(0, 0, -(200 + 60 * i) * u); } }
                break;
        }
        if (look.Prop is "slick" or "beer_puddle" or "oil_slick") prop.Position = new(to.X, 0.05f, 0.1f);
        prop.RotationDegrees = new(0, dir > 0 ? 0 : 180, round ? 0 : m.Id is "smash_up" or "tilt_up" && look.Prop is "flame" ? 90 : 0);
        if (round) prop.RotationDegrees = new(8, time * (look.Prop is "blah_ring" or "pi_ring" or "slip_ring" ? 420 : 900), 0);
        if (look.Prop == "knife_body") prop.RotationDegrees = Vector3.Zero;
        if (look.Prop is "wrecking_ball" or "pint" or "pillow" or "bone") prop.RotationDegrees += new Vector3(0, 0, f < 0 ? 40 : -10 * Math.Min(f, 4));
    }

    /// Something on the body from the first frame of a move to the last, and for as long as it is still falling from it.
    void DrawWorn(float time)
    {
        if (worn != null) worn.Visible = false; worn = null; string move = F.State == State.Attack && F.Move != null ? F.Move.Id : F.State == State.Helpless ? "special_up" : "";
        if (move == "" || !looks.TryGetValue(move, out var look) || look.Worn == "") return;
        if (!worns.TryGetValue(look.Worn, out worn)) { worns[look.Worn] = worn = Props.Build(look.Worn, R.Swoosh); if (worn != null) R.Chest.AddChild(worn); }
        if (worn == null) return; worn.Visible = true; if (worn.FindChild("spinner", true, false) is Node3D blades) blades.RotationDegrees = new(time * (F.State == State.Helpless ? 500 : 1700), 0, 0);
    }
    Node3D? worn; readonly Dictionary<string, Node3D?> worns = [];

    /// Something kept in the right hand from the first frame of a move to the last. "a/b" swaps a for b when the move strikes.
    void DrawHeld()
    {
        if (held != null) held.Visible = false; held = null;
        string dancing = Won ? moves.Holds(won / 60f) : emote?.Holds(emoted / 60f) ?? "";
        if (dancing != "") { if (Hold(dancing) is { } toy) { if (toy.GetParent() != R.J[10]) toy.Reparent(R.J[10], false); toy.RotationDegrees = new(0, 0, -90); } return; }
        if (F.State != State.Attack || F.Move is not { } m || !looks.TryGetValue(m.Id, out var look) || look.Held == "") return;
        var ways = look.Held.Split('/'); string id = ways[F.MoveFrame < m.Startup ? 0 : ^1]; if (id == "" || Hold(id) == null) return; var hand = R.J[F.Facing < 0 && book.Move(m.Id)?.Left != null ? 11 : 10]; if (held!.GetParent() != hand) held.Reparent(hand, false);
        float tilt = m.Spawn != null && F.Def.Projectiles.TryGetValue(m.Spawn, out var shot) && F.MoveFrame <= m.Startup + 6 ? Math.Clamp(F.In.Y, -1, 1) * shot.Aim : 0; held!.RotationDegrees = new(0, 0, -90 + tilt);
    }
    Node3D? Hold(string id)
    {
        if (!helds.TryGetValue(id, out held)) { helds[id] = held = Props.Build(id, R.Swoosh); if (held != null) { R.J[10].AddChild(held); held.RotationDegrees = new(0, 0, -90); } }
        if (held != null) held.Visible = true; return held;
    }
    float hoopFrom; Node3D? held; readonly Dictionary<string, Node3D?> helds = [];

    Strands? strands;

    /// Hair that comes out of the fighter's own head, reaches the place the move hits, and goes back in.
    void DrawHair(MoveDef m, string kind, float time)
    {
        if (strands == null) AddChild(strands = new Strands(R));
        int f = F.MoveFrame, start = Math.Max(1, m.Startup), end = m.Startup + m.Active; float lead = MathF.Min(9, start * 0.8f), back = MathF.Min(14, m.Recovery * 0.7f);
        float grow = f <= start ? (f - (start - lead)) / lead : f <= end ? 1 : 1 - (f - end) / back;
        var h = m.Hits.FirstOrDefault(x => f - start <= x.To) ?? m.Hits.LastOrDefault(); bool thrown = m.Id.StartsWith("throw_") || m.Id == "pummel"; Vector3 to = new(0.9f * F.Facing, F.Def.Height * 0.6f, 0.1f);
        if (m.Id == "pummel") to = new(0.75f * F.Facing, 1.1f, 0.1f); else if (thrown) to = new((m.HoldX ?? 0.9f) * F.Facing, m.HoldY + 0.7f ?? 1.2f, 0.1f);
        else if (h != null) to = m.Id == "tilt_up" ? new(0.25f * F.Facing, F.Def.Height + 0.42f, 0.1f) : new(((h.X2 ?? h.X) + h.R * 0.55f * MathF.Sign(h.X2 ?? h.X)) * F.Facing, (h.Y2 ?? h.Y) + (m.Id.StartsWith("jab") ? 0.12f : 0), 0.1f);
        strands.Reach(kind, to, Math.Clamp(grow, 0, 1), time, F.Def.Height);
    }

    static readonly int[] Two = [-1, 1];
    public Look? LookNow => F.State == State.Attack && F.Move != null && looks.TryGetValue(F.Move.Id, out var l) ? l : null;

    void DrawRope()
    {
        bool on = F.State == State.Attack && F.Move!.Tether != null && F.MoveFrame > 3 && F.MoveFrame < F.Move.Startup + F.Move.Active;
        rope.Visible = loop.Visible = on;
        if (!on) return;
        var hand = ToLocal(R.J[1].ToGlobal(new(0, -R.Fore - 0.05f, 0)));
        Vector3 end;
        if (F.TetherTo is System.Numerics.Vector2 t)
        {
            float ex = t.X < 0 ? t.X + 0.45f : t.X - 0.45f;
            end = new(ex - F.Pos.X, t.Y + 1.2f - F.Pos.Y, 0);
        }
        else
        {
            float g = Math.Clamp((F.MoveFrame - 3) / 5f, 0, 1);
            end = hand.Lerp(new Vector3(1.1f * F.Facing, 3.1f, 0), g);
        }
        var d = end - hand; float l = MathF.Max(0.05f, d.Length());
        rope.Position = hand;
        rope.Quaternion = new Quaternion(Vector3.Up, d / l);
        rope.Scale = new(1, l, 1);
        loop.Position = end + new Vector3(0.1f * F.Facing, 0.15f, 0);
    }

    void DrawSwoosh(float k)
    {
        if (Strikes) DrawStrikes(k);
        DrawTrails(k);
    }
}
