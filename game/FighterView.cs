using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Perfect Tom's simple M1 model and the code that poses it from the fight state.
public sealed partial class FighterView : Node3D
{
    const float Thigh = 0.44f, Shin = 0.46f, UpperArm = 0.34f, Fore = 0.30f;
    public Fighter F = null!;
    PoseBook book = null!;
    Node3D turn = null!, body = null!, hips = null!, chest = null!, head = null!;
    readonly Node3D[] joints = new Node3D[Pose.Joints.Length];
    readonly List<ShaderMaterial> mats = [];
    Node3D eyes = null!, shut = null!, mouthOpen = null!, mouthGrin = null!, sparkle = null!, stars = null!, rope = null!, loop = null!, snareLoop = null!;
    Node3D browR = null!, browL = null!;
    MeshInstance3D shadow = null!;
    MeshInstance3D swoosh = null!;
    ImmediateMesh swooshMesh = null!;
    StandardMaterial3D swooshMat = null!;

    Pose cur = null!, last = null!, blendFrom = null!;
    int blend;
    State lastState;
    int lastFacing;
    float yaw, lastYaw, squash = 1, lastSquash = 1, runPhase, tumbleSpin, lastTumble, flash;
    System.Numerics.Vector2 pos, lastPos;
    int djump;
    int lastStop;
    int clock;

    public static readonly Color Skin = new("f2b98f"), Hair = new("ffd23f");

    public void Setup(Fighter f, PoseBook b, bool rival)
    {
        F = f; book = b;
        Build(rival);
        cur = last = blendFrom = book["guard"];
        yaw = lastYaw = f.Facing > 0 ? -28 : -152;
        lastFacing = f.Facing;
        pos = lastPos = f.Pos;
    }

    ShaderMaterial M(Color c, Color? second = null, float check = 0, float outline = 0.022f)
    {
        var m = Mats.Make(c, outline, second, check);
        mats.Add(m);
        return m;
    }

    void Build(bool rival)
    {
        var skin = M(Skin); var hair = M(Hair);
        var shirt = rival ? M(new("3f7fd0"), new("e9f1ff"), 9) : M(new("d8392f"), new("fff3e4"), 9);
        var gilet = M(rival ? new("6b4a7d") : new("5d6b2f"));
        var trousers = M(rival ? new("4a4a55") : new("6d5138"));
        var boot = M(new("4a2f1f")); var mud = M(new("8a6a3f"), null, 0, 0);
        var steel = M(new("9fb6cc")); var edge = M(new("ffffff"), null, 0, 0); var dark = M(new("3a2a22"), null, 0, 0.012f); var belt = M(new("3b2a1c"));
        var white = M(new("ffffff"), null, 0, 0); var blue = M(new("2f7fd6"), null, 0, 0); var black = M(new("1c1418"), null, 0, 0);
        var blush = M(new("f58a7c"), null, 0, 0); var mouthRed = M(new("8a2430"), null, 0, 0);

        turn = new Node3D(); AddChild(turn);
        body = new Node3D { Position = new(0, 1, 0) }; turn.AddChild(body);
        hips = new Node3D(); body.AddChild(hips);
        Mats.Ball(hips, trousers, new(0, 0.02f, 0), new(0.21f, 0.18f, 0.25f));
        Mats.Capsule(hips, belt, new(0, 0.13f, 0), 0.05f, 0.1f, default, new(4.1f, 0.9f, 4.7f));

        chest = new Node3D { Position = new(0, 0.12f, 0) }; hips.AddChild(chest);
        Mats.Ball(chest, shirt, new(0.02f, 0.18f, 0), new(0.20f, 0.24f, 0.25f));
        Mats.Ball(chest, shirt, new(0.03f, 0.40f, 0), new(0.235f, 0.25f, 0.36f));
        // Waxed gilet: two open halves, so the checked shirt shows down the front
        foreach (int s in new[] { -1, 1 })
        {
            Mats.Ball(chest, gilet, new(-0.015f, 0.36f, 0.17f * s), new(0.255f, 0.29f, 0.225f), new(0, 14 * s, 0));
            Mats.Ball(chest, gilet, new(-0.005f, 0.13f, 0.13f * s), new(0.225f, 0.20f, 0.175f), new(0, 14 * s, 0));
        }
        Mats.Capsule(chest, gilet, new(-0.02f, 0.62f, 0), 0.06f, 0.2f, new(90, 0, 0), new(2.0f, 1.25f, 1f));
        Mats.Capsule(chest, skin, new(0.02f, 0.66f, 0), 0.10f, 0.26f);

        head = new Node3D { Position = new(0.03f, 0.72f, 0) }; chest.AddChild(head);
        Mats.Ball(head, skin, new(0, 0.20f, 0), new(0.245f, 0.27f, 0.235f));
        Mats.Ball(head, skin, new(0.06f, 0.05f, 0), new(0.185f, 0.125f, 0.18f));     // heroic jaw
        Mats.Ball(head, skin, new(0.245f, 0.16f, 0), new(0.055f, 0.05f, 0.045f));     // nose
        foreach (int s in new[] { -1, 1 })
        {
            Mats.Ball(head, skin, new(-0.01f, 0.16f, 0.235f * s), new(0.04f, 0.065f, 0.035f));
            Mats.Ball(head, blush, new(0.185f, 0.105f, 0.135f * s), new(0.03f, 0.042f, 0.05f), new(0, -35 * s, 0));
        }
        eyes = new Node3D(); head.AddChild(eyes);
        shut = new Node3D { Visible = false }; head.AddChild(shut);
        foreach (int s in new[] { -1, 1 })
        {
            Mats.Ball(eyes, white, new(0.205f, 0.235f, 0.095f * s), new(0.035f, 0.062f, 0.05f), new(0, -20 * s, 0));
            Mats.Ball(eyes, blue, new(0.232f, 0.23f, 0.09f * s), new(0.017f, 0.036f, 0.028f));
            Mats.Ball(eyes, black, new(0.243f, 0.23f, 0.088f * s), new(0.012f, 0.02f, 0.016f));
            foreach (int k in new[] { -1, 1 }) Mats.Box(shut, black, new(0.238f, 0.235f, 0.095f * s), new(0.012f, 0.018f, 0.085f), new(40 * k, 0, 0));
        }
        var hairThin = M(new("d9a520"), null, 0, 0);
        browR = Mats.Box(head, hairThin, new(0.225f, 0.325f, 0.095f), new(0.04f, 0.032f, 0.11f));
        browL = Mats.Box(head, hairThin, new(0.225f, 0.325f, -0.095f), new(0.04f, 0.032f, 0.11f));
        mouthGrin = new Node3D(); head.AddChild(mouthGrin);
        Mats.Ball(mouthGrin, mouthRed, new(0.219f, 0.030f, 0), new(0.022f, 0.040f, 0.088f));
        Mats.Ball(mouthGrin, white, new(0.228f, 0.034f, 0), new(0.019f, 0.026f, 0.072f));
        mouthOpen = new Node3D { Visible = false }; head.AddChild(mouthOpen);
        Mats.Ball(mouthOpen, mouthRed, new(0.215f, 0.04f, 0), new(0.035f, 0.06f, 0.07f));
        Mats.Ball(mouthOpen, white, new(0.228f, 0.072f, 0), new(0.026f, 0.018f, 0.055f));
        // Immaculate hair: a big swept quiff
        Mats.Ball(head, hair, new(-0.055f, 0.285f, 0), new(0.225f, 0.215f, 0.25f));
        Mats.Ball(head, hair, new(0.06f, 0.46f, 0.02f), new(0.20f, 0.105f, 0.20f), new(0, 0, 14));
        Mats.Ball(head, hair, new(0.17f, 0.50f, 0.03f), new(0.12f, 0.09f, 0.16f), new(0, 0, 30));
        Mats.Ball(head, hair, new(-0.10f, 0.42f, -0.02f), new(0.17f, 0.10f, 0.19f), new(0, 0, -20));

        sparkle = new Node3D { Position = new(0.30f, 0.07f, 0.05f), Visible = false }; head.AddChild(sparkle);
        var shine = Mats.Flat(new("fff27a"), true);
        for (int i = 0; i < 4; i++) Mats.Ball(sparkle, shine, default, i < 2 ? new(0.02f, 0.42f, 0.02f) : new(0.016f, 0.22f, 0.016f), new(0, 0, i < 2 ? i * 90 : 45 + i * 90));

        for (int side = 0; side < 2; side++)
        {
            int s = side == 0 ? 1 : -1; int o = side * 2;
            var shoulder = joints[o] = new Node3D { Position = new(0, 0.50f, 0.37f * s) }; chest.AddChild(shoulder);
            Mats.Ball(shoulder, shirt, new(0, -0.02f, 0), new(0.125f, 0.13f, 0.12f));
            Mats.Capsule(shoulder, shirt, new(0, -UpperArm / 2, 0), 0.098f, UpperArm + 0.12f);
            var elbow = joints[o + 1] = new Node3D { Position = new(0, -UpperArm, 0) }; shoulder.AddChild(elbow);
            Mats.Capsule(elbow, shirt, new(0, -0.03f, 0), 0.05f, 0.1f, default, new(2.3f, 0.9f, 2.3f));   // rolled cuff
            Mats.Capsule(elbow, skin, new(0, -Fore / 2 - 0.02f, 0), 0.08f, Fore + 0.10f);
            Mats.Ball(elbow, skin, new(0, -Fore - 0.05f, 0), new(0.105f, 0.10f, 0.095f));
            var knife = joints[10 + side] = new Node3D { Position = new(0, -Fore - 0.05f, 0) }; elbow.AddChild(knife);
            Mats.Capsule(knife, dark, new(0, -0.02f, 0), 0.032f, 0.24f);
            Mats.Box(knife, M(new("c9a24a"), null, 0, 0.012f), new(0, -0.13f, 0), new(0.17f, 0.035f, 0.06f));
            Mats.Capsule(knife, steel, new(0.005f, -0.33f, 0), 0.055f, 0.42f, default, new(1, 1, 0.32f));
            Mats.Capsule(knife, edge, new(0.032f, -0.33f, 0), 0.022f, 0.34f, default, new(1, 1, 0.95f));

            var hip = joints[4 + o] = new Node3D { Position = new(0, 0, 0.125f * s) }; hips.AddChild(hip);
            Mats.Capsule(hip, trousers, new(0, -Thigh / 2, 0), 0.115f, Thigh + 0.16f);
            var knee = joints[5 + o] = new Node3D { Position = new(0, -Thigh, 0) }; hip.AddChild(knee);
            Mats.Capsule(knee, trousers, new(0, -Shin / 2 + 0.06f, 0), 0.10f, Shin - 0.02f);
            Mats.Capsule(knee, boot, new(0, -Shin + 0.13f, 0), 0.115f, 0.30f);
            Mats.Ball(knee, boot, new(0.07f, -Shin + 0.045f, 0), new(0.19f, 0.085f, 0.115f));
            Mats.Ball(knee, mud, new(0.09f, -Shin + 0.02f, 0), new(0.182f, 0.045f, 0.122f));
        }
        joints[8] = chest; joints[9] = head;

        stars = new Node3D { Visible = false }; AddChild(stars);
        for (int i = 0; i < 4; i++)
        {
            var st = new Node3D(); stars.AddChild(st);
            float a = i * MathF.Tau / 4;
            st.Position = new(MathF.Cos(a) * 0.45f, 0, MathF.Sin(a) * 0.45f);
            var y = Mats.Flat(new("ffe14d"));
            for (int k = 0; k < 3; k++) Mats.Ball(st, y, default, new(0.03f, 0.11f, 0.03f), new(0, 0, k * 60));
        }

        var ropeMat = M(new("d9b36a"), null, 0, 0.012f);
        rope = new Node3D { Visible = false }; AddChild(rope);
        Mats.Cone(rope, ropeMat, new(0, 0.5f, 0), 0.03f, 0.03f, 1);
        loop = Mats.Ring(this, ropeMat, default, 0.24f, 0.03f, new(90, 0, 0)); loop.Visible = false;
        snareLoop = Mats.Ring(this, ropeMat, new(0, 0.25f, 0), 0.30f, 0.04f); snareLoop.Visible = false;

        shadow = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 0.01f }, MaterialOverride = Mats.Flat(new(0, 0, 0, 0.2f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(shadow); shadow.TopLevel = true;

        swooshMesh = new ImmediateMesh();
        swooshMat = Mats.Flat(new(1, 1, 1, 0.9f)); swooshMat.VertexColorUseAsAlbedo = true;
        swoosh = new MeshInstance3D { Mesh = swooshMesh, MaterialOverride = swooshMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(swoosh);
    }

    // ---------------------------------------------------------------- one fight frame

    static float EaseOut(float t) => 1 - (1 - t) * (1 - t);

    Pose MovePose(MoveDef m)
    {
        var p = book.Move(m.Id);
        var guard = F.Grounded ? book["guard"] : book["fall"];
        if (p == null) return guard;
        int f = F.MoveFrame;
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
            // Two frames from wind-up to full strike, so the hit lands with the arm already out
            var s = Pose.Lerp(p.Windup, p.Strike, (f - strikeAt) / 3f);
            s.Spin = p.Strike.Spin * Math.Clamp((f - strikeAt) / (float)(end - strikeAt), 0, 1);
            return s;
        }
        float r = (f - end) / (float)Math.Max(1, m.Recovery);
        var done = p.Strike.Copy(); done.Spin = 0;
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
                float speed = MathF.Abs(F.Vel.X);
                runPhase += speed * 0.034f + 0.02f;
                float s = MathF.Sin(runPhase * MathF.Tau / 1.35f), c = MathF.Cos(runPhase * MathF.Tau / 1.35f);
                float k = F.State == State.Walk ? 0.5f : 1;
                var p = book["guard"].Copy();
                p.A[4] = new(8 + 52 * k * s, 0, 0); p.A[5] = new(-22 - 48 * k * MathF.Max(0, c), 0, 0);
                p.A[6] = new(8 - 52 * k * s, 0, 0); p.A[7] = new(-22 - 48 * k * MathF.Max(0, -c), 0, 0);
                p.A[0] = new(10 - 55 * k * s, 12, 0); p.A[1] = new(80, 0, 0);
                p.A[2] = new(10 + 55 * k * s, -12, 0); p.A[3] = new(80, 0, 0);
                p.A[8] = new(-10 - 16 * k, 0, 16 * k * s); p.A[9] = new(12 * k, 0, -12 * k * s);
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
                var p = book["roll"].Copy();
                p.Root = -360f * F.Frame / 24f * (F.Vel.X * F.Facing >= 0 ? 1 : -1);
                if (F.Frame > 22) p.Root = 0;
                p.Y = 0.0f;
                return p;
            }
            case State.Respawn: return book["guard"];
            default:
            {
                var p = book["guard"].Copy();
                float b = MathF.Sin(clock * 0.09f);
                p.Squat += 3 + 3 * b; p.A[8].X += 1.5f * b; p.A[0].X += 4 * b; p.A[2].X -= 3 * b;
                return p;
            }
        }
    }

    public void Tick(List<GameEvent> events)
    {
        clock++;
        last = cur; lastYaw = yaw; lastPos = pos; lastSquash = squash; lastTumble = tumbleSpin;
        pos = F.Pos;
        if (flash > 0) flash -= 0.2f;
        foreach (var e in events)
        {
            if (e.Fighter != F.Id) continue;
            if (e.Type == Ev.Hit) flash = 1;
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
            var target = StatePose();
            cur = blend > 0 ? Pose.Lerp(blendFrom, target, 1f - (blend - 1) / 4f) : target;
            if (blend > 0) blend--;
            if (F.Tumbling && F.State is State.Hitstun or State.Air && F.Tumbling)
            {
                float sp = F.Launch.Length();
                tumbleSpin += (5 + sp * 0.28f) * (F.Launch.X * F.Facing > 0 ? -1 : 1);
            }
            else { tumbleSpin = 0; lastTumble = 0; }
        }
        lastState = F.State; lastFacing = F.Facing; lastStop = F.Hitstop;
        yaw = Mathf.MoveToward(yaw, F.Facing > 0 ? -28 : -152, 31);
        squash = Mathf.Lerp(squash, F.Grounded ? 1 : 1 + Math.Clamp(MathF.Abs(F.Vel.Y) * 0.004f, 0, 0.08f), 0.25f);
    }

    // ---------------------------------------------------------------- drawing, k = how far between two fight frames

    static Quaternion Rot(Vector3 a) =>
        new Quaternion(Vector3.Back, Mathf.DegToRad(a.X)) * new Quaternion(Vector3.Right, Mathf.DegToRad(-a.Y)) * new Quaternion(Vector3.Up, Mathf.DegToRad(a.Z));

    public Vector3 Centre => Position + new Vector3(0, 1, 0);

    public void Draw(float k, float time)
    {
        Visible = F.State != State.Dead;
        shadow.Visible = Visible;
        var at = System.Numerics.Vector2.Lerp(lastPos, pos, k);
        float shake = F.Hitstop > 0 && F.State is State.Hitstun or State.Stunned && F.Hitstop > 0 ? (clock % 2 == 0 ? 0.07f : -0.07f) : 0;
        Position = new(at.X + shake, at.Y, 0);
        var p = k >= 1 ? cur : Pose.Lerp(last, cur, k);
        float sq = Mathf.Lerp(lastSquash, squash, k);

        for (int i = 0; i < joints.Length; i++) joints[i].Quaternion = Rot(p.A[i]);
        // Crouching bends both legs and lowers the hips by the right amount to keep the feet down
        float a = Mathf.DegToRad(p.Squat);
        foreach (int o in new[] { 4, 6 })
        {
            joints[o].Quaternion = Rot(p.A[o] + new Vector3(p.Squat, 0, 0));
            joints[o + 1].Quaternion = Rot(p.A[o + 1] - new Vector3(p.Squat * 2, 0, 0));
        }
        float legs = Thigh * MathF.Cos(a) + Shin * MathF.Cos(a);
        bool ground = F.Grounded;
        hips.Position = new(0, (ground ? legs : Thigh + Shin) - 1 + 0.04f, 0);
        body.Position = new(p.X, 1 + p.Y, 0);
        float roll = F.Tumbling ? Mathf.Lerp(lastTumble, tumbleSpin, k) : 0;
        body.Rotation = new(0, 0, Mathf.DegToRad(p.Root + roll));
        turn.Rotation = new(0, Mathf.DegToRad(Mathf.Lerp(lastYaw, yaw, k) + p.Spin), 0);
        const float Size = 0.88f;
        turn.Scale = new Vector3(1 / MathF.Sqrt(sq), sq, 1 / MathF.Sqrt(sq)) * Size;
        // Knives stretch a little on the strike, like a cartoon smear, so the reach is easy to read
        bool striking = F.State == State.Attack && F.Move!.Hits.Count > 0 && F.Move.Swooshes.Count > 0 && F.MoveFrame >= F.Move.Startup && F.MoveFrame <= F.Move.Startup + F.Move.Active + 1;
        float blade = striking ? (F.Move!.Charge != null ? 1.75f : 1.45f) : 1;
        joints[10].Scale = joints[11].Scale = new(1 + (blade - 1) * 0.4f, blade, 1);

        bool hurt = p.Face is "hurt" or "dizzy";
        bool dazzle = p.Face == "dazzle";
        shut.Visible = hurt; eyes.Visible = !hurt;
        mouthOpen.Visible = p.Face is "shout" or "hurt"; mouthGrin.Visible = !mouthOpen.Visible;
        mouthGrin.Scale = dazzle ? new(1.05f, 1.8f, 1.4f) : Vector3.One;
        float brow = p.Face is "shout" or "effort" ? 22 : hurt ? -20 : -6;
        browR.RotationDegrees = new(brow, 0, 0); browL.RotationDegrees = new(-brow, 0, 0);
        sparkle.Visible = dazzle && F.State == State.Attack;
        if (sparkle.Visible) { float t = F.MoveFrame - F.Move!.Startup; sparkle.Scale = Vector3.One * Math.Clamp(2.2f - MathF.Abs(t - 3) * 0.16f, 0.05f, 2.2f); sparkle.RotationDegrees = new(0, 0, t * 6); }

        stars.Visible = F.State == State.Stunned;
        stars.Position = new(0, 2.25f, 0); stars.Rotation = new(0.25f, time * 5, 0);
        snareLoop.Visible = F.State == State.Tripped;
        snareLoop.Position = new(-0.5f * F.Facing, 0.28f, 0); snareLoop.RotationDegrees = new(0, 0, 80);

        DrawRope();
        DrawSwoosh(k);

        float light = flash > 0.55f ? 0.8f : F.Charging ? 0.06f + (0.10f + 0.10f * MathF.Sin(time * 34)) * F.ChargeFrames / 60f : F.Invincible > 0 && F.State is not State.Tech && clock % 8 < 4 ? 0.35f : 0;
        foreach (var m in mats) m.SetShaderParameter("flash", light);

        float floor = 0; var st = F.Pos;
        shadow.Position = new(at.X, floor + 0.012f, 0);
        float height = MathF.Max(0, at.Y);
        shadow.Scale = Vector3.One * Math.Clamp(1.1f - height * 0.07f, 0.35f, 1.1f);
        shadow.Visible &= at.Y > -0.1f && MathF.Abs(at.X) < 8;
    }

    void DrawRope()
    {
        bool on = F.State == State.Attack && F.Move!.Tether != null && F.MoveFrame > 3 && F.MoveFrame < F.Move.Startup + F.Move.Active;
        rope.Visible = loop.Visible = on;
        if (!on) return;
        var hand = ToLocal(joints[1].ToGlobal(new(0, -Fore - 0.05f, 0)));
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
        swooshMesh.ClearSurfaces();
        if (F.State != State.Attack || F.Move is not { } m || m.Swooshes.Count == 0) return;
        float f = F.MoveFrame - m.Startup + (F.Hitstop > 0 ? 0 : k - 1);
        int length = Math.Max(3, m.Active);
        if (f <= 0 || f > length + 5) return;
        float grow = Math.Clamp((f + 1.2f) / 3, 0, 1);
        if (m.Active > 8) grow = Math.Clamp(f / m.Active, 0, 1);
        float fade = f <= length ? 1 : 1 - (f - length) / 5f;
        bool big = m.Charge != null;
        var tint = big ? new Color(1, 0.55f, 0.1f) : new Color(0.25f, 0.62f, 1);
        foreach (var s in m.Swooshes)
        {
            const int N = 26;
            swooshMesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
            float tail = f <= length ? 0 : (f - length) / 5f * 0.6f;
            for (int i = 0; i <= N; i++)
            {
                float u = i / (float)N;
                float ang = Mathf.DegToRad(Mathf.Lerp(s.FromAngle, s.ToAngle, Mathf.Lerp(tail, grow, u)));
                float w = MathF.Sin(MathF.PI * MathF.Pow(u, 1.7f)) * s.R * 0.36f + 0.01f;
                foreach (float r in new[] { s.R, s.R - w })
                {
                    // White at the cutting edge, strong colour on the inside
                    var c = r == s.R ? Colors.White : tint; c.A = MathF.Sqrt(u) * 0.95f * fade;
                    swooshMesh.SurfaceSetColor(c);
                    swooshMesh.SurfaceAddVertex(new((s.X + MathF.Cos(ang) * r) * F.Facing, s.Y + MathF.Sin(ang) * r, 0.45f));
                }
            }
            swooshMesh.SurfaceEnd();
        }
    }
}
