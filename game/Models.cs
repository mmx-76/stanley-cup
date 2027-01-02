using Godot;
using StanleyCup.Core;
using static StanleyCup.Rig;

namespace StanleyCup;

/// The twenty fighters, built from simple shapes on the shared rig.
public static class Models
{
    public static Rig Build(string id, int skin) => id switch
    {
        "cal" => StageView.Studio ? CalReal(skin) : Cal(skin), "foxy" => Foxy(skin), "freddy" => Freddy(skin), "mr_pog" => Pog(skin), "bonk" => skin >= Other ? Bonk(skin - Other) : Eksart(skin), "glug" => Glug(skin),
        "gog" => Gog(skin), "arun" => StageView.Studio ? ArunReal(skin) : Arun(skin), "luc" => StageView.Studio ? LucReal(skin) : Luc(skin), "james" => James(skin), "ajay" => StageView.Studio ? AjayReal(skin) : Ajay(skin), "zogggy" => Zogggy(skin), "marcus" => StageView.Studio ? MarcusReal(skin) : Marcus(skin), "ethan" => StageView.Studio ? EthanReal(skin) : Ethan(skin), "hannah" => StageView.Studio ? HannahReal(skin) : Hannah(skin), "dan" => StageView.Studio ? DanReal(skin) : Dan(skin), "amelia" => StageView.Studio ? AmeliaReal(skin) : Amelia(skin), "alex" => StageView.Studio ? AlexReal(skin) : Alex(skin), "kieran" => StageView.Studio ? KieranReal(skin) : Kieran(skin), _ => StageView.Studio ? TomReal(skin) : Tom(skin),
    };

    // ---------------------------------------------------------------- ready before they are asked for

    static System.Threading.Thread? helper; static volatile bool enough; public static volatile int Warmed;
    /// Builds every fighter once on a spare thread while the menu is up, and throws it away. What takes the time (sculpted shapes, files from the disk) is kept, so the first look at a fighter does not stop the picture.
    public static void WarmUp(IEnumerable<string> ids)
    {
        if (helper != null) return; var list = ids.Distinct().ToArray();
        helper = new(() => { foreach (string id in list) { if (enough) return; try { var r = Build(id, 0); r.Discard(); } catch (Exception e) { GD.PrintErr($"Could not get {id} ready: {e.Message}"); } Warmed++; } }) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal }; helper.Start();
    }
    /// Before the game closes: waits for the one being built, and answers it meanwhile, since it may be waiting for the drawing side.
    public static void StopWarming() { enough = true; if (helper == null) return; for (int i = 0; i < 300 && !helper.Join(10); i++) RenderingServer.ForceSync(); }

    static readonly int[] Both = [-1, 1];
    /// Bonk has two looks: the wooden bat man by Eks.Art, and our own birch stump. This much is added to the skin number for the stump.
    public const int Other = 100;
    public static bool HasOther(string id) => id == "bonk";

    // ---------------------------------------------------------------- Perfect Tom

    static Rig Tom(int skin)
    {
        var r = new Rig(skin) { Look = Style.Oils };
        var flesh = r.M("f3bd9b"); var hair = r.M("ffd23f"); var shirt = r.Cloth("d8322a", 0.022f, "2a1416", 7); var trousers = r.M("6d5138");
        var boot = r.M("c98d43"); var mud = r.M("e2cfa0", 0.012f); var steel = r.M("9fb6cc"); var edge = r.M("ffffff", 0); var dark = r.M("3a2a22", 0.012f); var belt = r.M("3b2a1c"); var blush = r.M("f58a7c", 0);
        r.Joints(0.12f, 0.03f, 0.72f, 0.50f, 0.37f, 0.125f);
        Sculptor.Blob(r.Hips, trousers, 0.12f, 0.03f, Clay.Egg(-0.01f, 0.06f, 0, 0.19f, 0.14f, 0.235f), Clay.Egg(-0.04f, -0.03f, 0.10f, 0.165f, 0.14f, 0.14f), Clay.Egg(-0.04f, -0.03f, -0.10f, 0.165f, 0.14f, 0.14f));
        var body = new Tailor.Trunk([(0, 0.172f), (0.3f, 0.180f), (0.7f, 0.205f), (0.9f, 0.150f), (1, 0.095f)], [(0, 0.215f), (0.3f, 0.225f), (0.76f, 0.335f), (0.9f, 0.235f), (1, 0.105f)], -0.02f, 0.66f, 0.03f);
        Tailor.Wear(r, shirt, body);
        Tailor.Surface(r.Chest, belt, (a, v) => body.At(a, 0.02f, 0.022f) + new Vector3(0, v * 0.06f - 0.03f, 0), 0, 1, rows: 2); Sculptor.Blob(r.Chest, r.M("e8c257", 0.01f), 0.02f, 0.012f, Clay.Block(0.205f, -0.005f, 0, 0.012f, 0.036f, 0.044f, 0.01f));
        // A lumberjack shirt: a button strip down the front and a soft collar lying open
        Tailor.Surface(r.Chest, shirt, (t, v) => body.At(0.13f * (t * 2 - 1), v, 0.016f), 0.04f, 0.93f, 0, 1, 4, 30); for (int i = 0; i < 4; i++) { var at = body.At(0, 0.16f + i * 0.2f, 0.022f); Mats.Ball(r.Chest, belt, at, Vector3.One * 0.018f); }
        Tailor.Surface(r.Chest, shirt, (t, v) => { float a = Mathf.Lerp(0.45f, MathF.Tau - 0.45f, t); return new(MathF.Cos(a) * (0.135f + 0.045f * v), 0.69f - 0.09f * v, MathF.Sin(a) * (0.15f + 0.05f * v)); }, 0, 1, 0, 1, 40, 6);
        Tube(r.Chest, flesh, 0.02f, 0.66f, 0, 0.10f, 0.26f);
        r.Sculpt("perfect_tom", 0.045f, 0.075f);
        r.Arms(shirt, flesh, flesh, 0.094f, 0.080f, 0.125f, 0.45f, 1.18f, 0.014f, 0.010f);
        foreach (int k in new[] { 10, 11 })
        {
            Tube(r.J[k], dark, 0, -0.02f, 0, 0.032f, 0.24f); Box(r.J[k], r.M("c9a24a", 0.012f), 0, -0.13f, 0, 0.17f, 0.035f, 0.06f);
            Mats.Capsule(r.J[k], steel, new(0.005f, -0.33f, 0), 0.055f, 0.42f, default, new(1, 1, 0.32f)); Mats.Capsule(r.J[k], edge, new(0.032f, -0.33f, 0), 0.022f, 0.34f, default, new(1, 1, 0.95f));
        }
        r.LegPair(trousers, trousers, null, 0.112f, 0.088f, 0.185f, 0.112f, 0.128f, 0.45f, 1.62f, 0.016f, 0.014f);
        foreach (int o in new[] { 5, 7 }) r.WorkBoot(r.J[o], boot, mud, r.M("6b3f22", 0.010f), r.M("f0dfb4", 0), r.M("8d8f8c", 0));
        return r;
    }

    /// The rebuilt look: a grown man's proportions, sculpted and painted by art/bodies.py.
    static Rig TomReal(int skin)
    {
        var r = new Rig(skin) { Look = Style.Oils, Upper = 0.37f, Fore = 0.33f, Thigh = 0.53f, Shin = 0.53f, Size = 0.86f, Swoosh = new(0.75f, 0.90f, 1) };
        r.Joints(0.12f, 0.022f, 0.745f, 0.53f, 0.245f, 0.10f); r.Painted("perfect_tom", 0.74f, 0.040f, 0.052f, new("ffb066")); return r;
    }

    /// Cal at the wheel: the pint is put away before he drives, and his legs are down inside the car.
    static void Drives(Rig r, Node3D pint) => r.Extras.Add(m => { bool car = m.Move == "special_side"; pint.Visible = !car; r.J[4].Visible = r.J[6].Visible = !(car && m.Striking); });

    static Rig CalReal(int skin)
    {
        var r = new Rig(skin) { Look = Style.Comic, Thigh = 0.40f, Shin = 0.43f, Upper = 0.43f, Fore = 0.42f, Size = 0.99f, Stars = 2.5f, Swoosh = new(1, 0.72f, 0.2f), Stretch = false };
        r.Joints(0.10f, 0.085f, 0.930f, 0.690f, 0.330f, 0.155f); var belly = r.Parts["belly"] = Group(r.Chest, 0.10f, 0.20f, 0); Wobble(r, belly, 1.55f);
        var pint = r.Parts["pint"] = Group(r.J[10]); r.Extras.Add(_ => { if (pint.IsInsideTree()) pint.GlobalBasis = r.Body.GlobalBasis; }); Drives(r, pint);      // he never spills a drop
        r.Painted("cal", 0.80f, 0.040f, 0.052f, new("ffb66b"), 1.5f); return r;
    }

    // ---------------------------------------------------------------- Cal (Bulk)

    static Rig Cal(int skin)
    {
        var r = new Rig(skin) { Look = Style.Comic, Thigh = 0.50f, Shin = 0.52f, Upper = 0.42f, Fore = 0.40f, Size = 0.92f, Stars = 2.5f, Swoosh = new(1, 0.72f, 0.2f), Stretch = false };
        var flesh = r.M("f0b797"); var shirt = r.Cloth("2f8f5b"); var trim = r.M("f4efe2"); var jeans = r.M("3d5a8c"); var shoe = r.M("efe9dc"); var hair = r.M("7a4b2a"); var blush = r.M("ee7466", 0); var stub = r.M("cf9a7c", 0);
        r.Joints(0.10f, 0.02f, 0.86f, 0.66f, 0.29f, 0.12f);
        Sculptor.Blob(r.Hips, jeans, 0.12f, 0.03f, Clay.Egg(-0.02f, 0.04f, 0, 0.18f, 0.14f, 0.20f), Clay.Egg(-0.05f, -0.03f, 0.08f, 0.13f, 0.13f, 0.12f), Clay.Egg(-0.05f, -0.03f, -0.08f, 0.13f, 0.13f, 0.12f));
        var body = new Tailor.Trunk([(0, 0.160f), (0.3f, 0.165f), (0.75f, 0.160f), (0.92f, 0.120f), (1, 0.085f)], [(0, 0.195f), (0.4f, 0.215f), (0.8f, 0.265f), (0.92f, 0.185f), (1, 0.090f)], -0.02f, 0.80f, 0.01f); Tailor.Wear(r, shirt, body, folds: 0.008f);
        // The belly: bare skin peeking out under a shirt that gave up years ago
        var belly = Group(r.Chest, 0.10f, 0.20f, 0);
        Sculptor.Blob(belly, r.M("ffffff"), 0.05f, 0.015f, Clay.Egg(0.10f, -0.03f, 0, 0.42f, 0.36f, 0.42f, new("f0b797")), Clay.Dent(0.492f, -0.185f, 0, 0.085f, 0.036f, 0.030f, new("b06f55"))); Ball(belly, shirt, 0.085f, 0.075f, 0, 0.432f, 0.32f, 0.43f);
        Mats.Ring(belly, trim, new(0.10f, -0.09f, 0), 0.40f, 0.022f, new(0, 0, 4));
        Wobble(r, belly, 1.45f);
        Tube(r.Chest, flesh, 0, 0.80f, 0, 0.085f, 0.28f);
        r.Sculpt("cal", 0.045f, 0.075f);
        r.Arms(shirt, flesh, flesh, 0.058f, 0.050f, 0.105f, 0.05f, 0.62f, 0.022f, 0.012f);
        // A pint in the right hand
        var pint = Group(r.J[10]); r.Extras.Add(_ => { if (pint.IsInsideTree()) pint.GlobalBasis = r.Body.GlobalBasis; }); Drives(r, pint);      // he never spills a drop
        var glass = r.M("d98e1f", 0.014f); var foam = r.M("fff8e6", 0.012f);
        Cone(pint, glass, 0.06f, 0.02f, 0, 0.075f, 0.10f, 0.26f); Cone(pint, foam, 0.06f, 0.17f, 0, 0.10f, 0.105f, 0.07f); Ball(pint, foam, 0.06f, 0.20f, 0, 0.095f, 0.05f, 0.095f); Sculptor.Pipe(pint, r.M("e9f3f7", 0.01f), [new(0.13f, 0.10f, 0), new(0.21f, 0.10f, 0), new(0.235f, 0.03f, 0), new(0.20f, -0.05f, 0), new(0.12f, -0.06f, 0)], _ => 0.017f);
        r.LegPair(jeans, jeans, shoe, 0.074f, 0.060f, 0.165f, 0.085f, 0.10f, 0.1f, 1.95f, 0.016f, 0.013f, r.M("b9402f"));
        return r;
    }

    /// The belly swings behind him, and swells to the size of the hit when he bumps somebody with it.
    static void Wobble(Rig r, Node3D belly, float swell) => r.Springy(belly, 210, 7, (n, x, y, m) =>
    {
        bool bump = m.Move is "special_neutral" or "smash_side" or "smash_up" or "dash_attack" or "special_down" or "air_neutral" or "jab1" or "jab2" or "jab3" or "throw_forward" or "ledge_attack";
        float big = bump && m.Striking ? swell : bump && m.Winding ? 0.82f : 1;
        n.Scale = n.Scale.Lerp(new Vector3(big * (1 - y * 0.18f), big * (1 + y * 0.22f), big), 0.5f);
        n.Position = new(0.10f + x * 0.12f, 0.20f + y * 0.16f, 0); n.RotationDegrees = new(0, 0, x * 18);
    });

    // ---------------------------------------------------------------- Foxy

    static Rig Foxy(int skin)
    {
        var r = new Rig(skin) { Look = Style.Watercolour, Thigh = 0.34f, Shin = 0.34f, Upper = 0.28f, Fore = 0.26f, Size = 0.86f, Stars = 2.0f, Swoosh = new(1, 0.62f, 0.25f), Stretch = false };
        var black = r.M("3a302e"); var tan = r.M("c98d52"); var cream = r.M("efe3d2"); var nose = r.M("17131a", 0.01f); var collar = r.Cloth("c4566f"); var tag = r.M("c9a869", 0.01f); var pink = r.M("c99a8a", 0);
        r.Joints(0.10f, 0.05f, 0.55f, 0.42f, 0.21f, 0.12f);
        Color bl = new("3a302e"), sa = new("74553c"), ta = new("c98d52"), cr = new("efe3d2"), wh = new("fbf7f0"); var coat = r.M("ffffff");
        Sculptor.Blob(r.Hips, coat, 0.12f, 0.026f, Clay.Egg(-0.05f, 0.05f, 0, 0.17f, 0.17f, 0.19f, bl), Clay.Egg(0.05f, -0.01f, 0, 0.15f, 0.15f, 0.165f, ta), Clay.Egg(-0.03f, -0.05f, 0.10f, 0.13f, 0.13f, 0.11f, sa), Clay.Egg(-0.03f, -0.05f, -0.10f, 0.13f, 0.13f, 0.11f, sa));
        // Dark along the back, tan underneath, and a white blaze on the chest
        Sculptor.Blob(r.Chest, coat, 0.12f, 0.022f, Clay.Egg(-0.07f, 0.20f, 0, 0.17f, 0.30f, 0.205f, bl), Clay.Egg(0.01f, 0.16f, 0, 0.17f, 0.24f, 0.205f, sa), Clay.Egg(0.07f, 0.20f, 0, 0.155f, 0.25f, 0.17f, ta), Clay.Egg(0.145f, 0.24f, 0, 0.095f, 0.16f, 0.075f, wh), Clay.Roll(new(-0.01f, 0.36f, -0.15f), new(-0.01f, 0.36f, 0.15f), 0.10f, 0.10f, sa), Clay.Roll(new(-0.03f, 0.42f, 0), new(-0.01f, 0.58f, 0), 0.145f, 0.125f, bl), Clay.Roll(new(0.03f, 0.42f, 0), new(0.05f, 0.58f, 0), 0.135f, 0.115f, ta));
        Ring(r.Chest, collar, 0.02f, 0.50f, 0, 0.160f, 0.032f, 0, 0, -12); Box(r.Chest, black, 0.06f, 0.495f, 0.158f, 0.10f, 0.055f, 0.04f, 0, 20, -12); Cone(r.Chest, tag, 0.205f, 0.40f, 0, 0.042f, 0.042f, 0.014f, 0, 0, 90);      // a plain tag, nothing written on it
        // Dark cap and bridge, tan brows and cheeks, white round the muzzle and chin
        var h = r.Head;
        Sculptor.Blob(h, coat, 0.075f, 0.020f, Clay.Egg(-0.02f, 0.24f, 0, 0.225f, 0.215f, 0.240f, bl), Clay.Egg(0.03f, 0.31f, 0, 0.175f, 0.145f, 0.185f, bl), Clay.Egg(0.045f, 0.15f, 0.125f, 0.145f, 0.125f, 0.115f, ta), Clay.Egg(0.045f, 0.15f, -0.125f, 0.145f, 0.125f, 0.115f, ta), Clay.Egg(-0.01f, 0.06f, 0, 0.15f, 0.10f, 0.14f, ta),
            Clay.Roll(new(0.15f, 0.125f, 0.030f), new(0.365f, 0.115f, 0.018f), 0.085f, 0.050f, wh), Clay.Roll(new(0.15f, 0.125f, -0.030f), new(0.365f, 0.115f, -0.018f), 0.085f, 0.050f, wh), Clay.Roll(new(0.15f, 0.225f, 0), new(0.385f, 0.158f, 0), 0.062f, 0.036f, bl), Clay.Egg(0.150f, 0.375f, 0.090f, 0.040f, 0.034f, 0.038f, ta), Clay.Egg(0.150f, 0.375f, -0.090f, 0.040f, 0.034f, 0.038f, ta));
        Sculptor.Blob(h, nose, 0.03f, 0.012f, Clay.Egg(0.428f, 0.158f, 0, 0.034f, 0.032f, 0.050f), Clay.Egg(0.432f, 0.134f, 0, 0.022f, 0.022f, 0.022f));
        foreach (int s in Both)
        {
            // Big ears that stick out sideways, black round the edge
            var ear = Group(h, -0.03f, 0.37f, 0.155f * s); ear.RotationDegrees = new(27 * s, 0, 4);
            Sculptor.Blob(ear, black, 0.05f, 0.018f, Clay.Roll(new(0, 0, -0.065f), new(0.01f, 0.29f, 0.01f * s), 0.050f, 0.013f), Clay.Roll(new(0, 0, 0.065f), new(0.01f, 0.29f, 0.01f * s), 0.050f, 0.013f), Clay.Roll(new(-0.02f, 0, 0), new(0, 0.18f, 0), 0.06f, 0.03f)); Sculptor.Blob(ear, pink, 0.03f, 0.014f, Clay.Roll(new(0.040f, 0.02f, 0), new(0.026f, 0.225f, 0), 0.052f, 0.010f));
            r.Springy(ear, 160, 9, (n, x, y, _) => n.RotationDegrees = new(27 * s, 0, 4 + x * 26 + y * 12));
        }
        r.EyePair(0.178f, 0.285f, 0.105f, 0.045f, "6b3f1c", null, 1.05f);
        r.Lips("foxy", h, 0.088f, 0.050f, 0.004f, true);
        for (int o = 0; o <= 2; o += 2) { r.Limb(o, 0.072f, 0.056f, 0.2f, new(0.35f, 1.98f, tan), new(0, 0.55f, black, 0.006f)); r.Fist(r.J[o + 1], cream, 0.108f, o == 0 ? -1 : 1, -r.Fore - 0.05f); }
        r.LegPair(tan, tan, cream, 0.092f, 0.062f, 0.135f, 0.085f, 0.095f, 0.5f, 1.95f, 0, 0);
        // A tight curl over the back
        var tail = Group(r.Hips, -0.18f, 0.10f, 0);
        Sculptor.Pipe(tail, coat, Enumerable.Range(0, 12).Select(i => { float a = Mathf.DegToRad(205 - i * 27), rad = 0.19f - i * 0.0095f; return new Vector3(-0.07f + MathF.Cos(a) * rad, 0.17f + MathF.Sin(a) * rad, 0); }).ToArray(), t => (0.056f + 0.046f * MathF.Sin(MathF.PI * MathF.Pow(t, 0.8f))) * Sculptor.Ends(t, 0, 0.14f), t => t > 0.86f ? bl : t > 0.30f ? new Color("d9b27c") : bl, 40);
        r.Springy(tail, 120, 6, (n, x, y, m) => n.RotationDegrees = new(MathF.Sin(m.Time * (m.State == Core.State.Idle ? 9 : 5)) * 14, 0, x * 40 + y * 24 + (m.Move is "air_up" or "smash_down" && m.Striking ? -70 : 0)));
        return r;
    }

    // ---------------------------------------------------------------- Freddy

    static Rig Freddy(int skin)
    {
        var r = new Rig(skin) { Look = Style.Anime, Thigh = 0.54f, Shin = 0.54f, Upper = 0.40f, Fore = 0.38f, Size = 0.865f, Stars = 2.35f, Swoosh = new(0.35f, 0.8f, 1), Stretch = false };
        var flesh = r.M("f2be9c"); var hair = r.M("6a4326"); var top = r.Cloth("1f6fd0"); var trim = r.M("ffffff"); var shorts = r.M("1d2748"); var pad = r.M("f3f3f3"); var sock = r.M("ffffff"); var shoe = r.Cloth("ff7a2f"); var blush = r.M("f0907c", 0);
        r.Joints(0.11f, 0.02f, 0.78f, 0.58f, 0.27f, 0.11f);
        Sculptor.Blob(r.Hips, shorts, 0.12f, 0.03f, Clay.Egg(-0.01f, 0.04f, 0, 0.165f, 0.13f, 0.195f), Clay.Egg(-0.04f, -0.03f, 0.085f, 0.145f, 0.14f, 0.125f), Clay.Egg(-0.04f, -0.03f, -0.085f, 0.145f, 0.14f, 0.125f));
        // An athlete's build: narrow waist, wide shoulders, sleeveless shirt with side stripes and a number
        var body = new Tailor.Trunk([(0, 0.140f), (0.25f, 0.137f), (0.7f, 0.170f), (0.9f, 0.125f), (1, 0.080f)], [(0, 0.175f), (0.25f, 0.170f), (0.76f, 0.262f), (0.9f, 0.185f), (1, 0.085f)], -0.04f, 0.74f, 0.030f);
        Tailor.Wear(r, top, body, 0.006f, 0, 0.985f); foreach (int s in Both) Tailor.Surface(r.Chest, trim, (t, v) => body.At(s * (1.42f + 0.30f * t), v, 0.013f), 0.0f, 0.62f, 0, 1, 6, 30);
        foreach (var (a0, a1, v0, v1) in new[] { (-0.10f, 0.00f, 0.42f, 0.70f), (0.10f, 0.46f, 0.42f, 0.47f), (0.10f, 0.46f, 0.65f, 0.70f), (0.36f, 0.46f, 0.42f, 0.70f), (0.10f, 0.20f, 0.55f, 0.70f), (0.10f, 0.46f, 0.55f, 0.59f) }) Tailor.Surface(r.Chest, trim, (t, v) => body.At(-Mathf.Lerp(a0, a1, t) + 0.18f, v, 0.014f), v0, v1, 0, 1, 6, 8);
        Tube(r.Chest, flesh, 0.01f, 0.72f, 0, 0.082f, 0.30f);
        r.Sculpt("freddy", 0.045f, 0.07f);
        for (int o = 0; o <= 2; o += 2) { r.Limb(o, 0.068f, 0.057f, 0.45f, new(0, 2.06f, flesh), new(0, 0.20f, top, 0.012f), new(1.62f, 1.92f, trim, 0.010f)); r.Fist(r.J[o + 1], flesh, 0.108f, o == 0 ? -1 : 1, -r.Fore - 0.05f); }
        for (int o = 4; o <= 6; o += 2) { r.Limb(o, 0.088f, 0.066f, 0.65f, new(0.3f, 1.95f, flesh), new(0, 0.58f, shorts, 0.026f, 0.010f), new(0.84f, 1.14f, pad, 0.020f, 0.005f), new(1.45f, 1.95f, sock, 0.010f, 0.004f)); r.Shoe(r.J[o + 1], shoe, trim, 0.165f, 0.085f, 0.10f, 0.058f); }
        return r;
    }

    // ---------------------------------------------------------------- Mr. Pog

    static Rig Pog(int skin)
    {
        var r = new Rig(skin) { Look = Style.Lifelike, Thigh = 0.40f, Shin = 0.42f, Upper = 0.38f, Fore = 0.36f, Size = 0.98f, Stars = 2.4f, Swoosh = new(0.72f, 0.45f, 1), Stretch = false };
        var fur = r.Fur("25242d"); var light = r.Fur("37353f", 0.026f); var mane = r.Fur("2c2a35", 0.080f); var pink = r.M("e58f9c", 0); var claw = r.M("f7f2e4", 0.008f);
        ShaderMaterial cloth = null!, dark = null!, shirt = null!; r.Softly(0.12f, () => { cloth = r.Cloth("23222b"); dark = r.M("08080c"); shirt = r.M("f6f1ea"); }); var lapel = r.M("2c2b36"); var gold = r.M("ffc936", 0.008f);
        if (StageView.Studio) { cloth = Wool("403e4c"); dark = Wool("1b1a22"); lapel = Wool("55526a"); shirt = Real.Make("cotton", new("e9e3d8"), 5, 0.5f, new Color("8f8a92"), 0.55f, -0.2f).With("spark", 0.15f); r.Mats.Add(shirt); }
        ShaderMaterial Wool(string c) { var m = Real.Make("twill", new(c), 4.5f, 0.6f, new Color(c).Darkened(0.5f), 0.7f, -0.25f).With("spark", 0.12f).With("edge", new Color(1, 0.75f, 0.5f, 0.30f)).With("edge_cool", new Color(0.55f, 0.74f, 1, 0.25f)); r.Mats.Add(m); return m; }
        r.Joints(0.12f, 0.09f, 0.70f, 0.52f, 0.42f, 0.15f);
        Sculptor.Blob(r.Hips, cloth, 0.12f, 0.03f, Clay.Egg(-0.01f, 0.06f, 0, 0.19f, 0.15f, 0.235f), Clay.Egg(-0.04f, -0.03f, 0.12f, 0.17f, 0.15f, 0.14f), Clay.Egg(-0.04f, -0.03f, -0.12f, 0.17f, 0.15f, 0.14f));
        Tailor.Suit(r, cloth, dark, lapel, shirt, gold, gold, fur, light);
        // Mane, sitting on the collar
        Sculptor.Blob(r.Chest, mane, 0.10f, 0.026f, Clay.Egg(0.03f, 0.67f, 0, 0.17f, 0.12f, 0.22f), Clay.Egg(-0.08f, 0.62f, 0, 0.15f, 0.13f, 0.23f), Clay.Egg(0.14f, 0.60f, 0, 0.07f, 0.08f, 0.10f));
        var h = r.Head; Color fu = new("ffffff"), li = new("c9c0d8");
        Sculptor.Blob(h, r.Fur("2a2832", 0.022f), 0.09f, 0.022f, Clay.Egg(-0.01f, 0.23f, 0, 0.235f, 0.225f, 0.245f, fu), Clay.Egg(0.06f, 0.14f, 0.13f, 0.15f, 0.12f, 0.13f, fu), Clay.Egg(0.06f, 0.14f, -0.13f, 0.15f, 0.12f, 0.13f, fu), Clay.Egg(0.205f, 0.115f, 0.050f, 0.075f, 0.062f, 0.070f, li), Clay.Egg(0.205f, 0.115f, -0.050f, 0.075f, 0.062f, 0.070f, li), Clay.Roll(new(0.10f, 0.30f, 0), new(0.255f, 0.175f, 0), 0.075f, 0.035f, fu), Clay.Egg(0.16f, 0.045f, 0, 0.09f, 0.055f, 0.085f, li));
        foreach (int s in Both)
        {
            Sculptor.Blob(h, mane, 0.05f, 0.024f, Clay.Roll(new(0.0f, 0.16f, 0.20f * s), new(-0.06f, 0.03f, 0.31f * s), 0.085f, 0.025f), Clay.Roll(new(-0.02f, 0.22f, 0.20f * s), new(-0.09f, 0.16f, 0.33f * s), 0.075f, 0.020f));
            var ear = Group(h, -0.03f, 0.40f, 0.155f * s); ear.RotationDegrees = new(16 * s, 0, 6);
            Sculptor.Blob(ear, light, 0.05f, 0.018f, Clay.Roll(new(0, 0, -0.045f), new(0, 0.19f, 0), 0.050f, 0.014f), Clay.Roll(new(0, 0, 0.045f), new(0, 0.19f, 0), 0.050f, 0.014f), Clay.Roll(new(-0.03f, 0, 0), new(-0.01f, 0.11f, 0), 0.045f, 0.03f)); Sculptor.Blob(ear, pink, 0.03f, 0.012f, Clay.Roll(new(0.042f, 0.02f, 0), new(0.034f, 0.13f, 0), 0.034f, 0.008f)); Sculptor.Pipe(ear, light, [new(0, 0.17f, 0), new(-0.01f, 0.24f, 0), new(-0.035f, 0.31f, 0)], t => 0.012f * (1 - t) + 0.001f);
            foreach (int k in Both) Sculptor.Pipe(h, claw, [new(0.265f, 0.115f + 0.018f * k, 0.085f * s), new(0.285f, 0.122f + 0.034f * k, 0.20f * s), new(0.235f, 0.105f + 0.055f * k, 0.34f * s)], t => 0.0042f * (1 - t) + 0.0008f);
        }
        Sculptor.Blob(h, pink, 0.02f, 0.01f, Clay.Egg(0.298f, 0.178f, 0, 0.020f, 0.017f, 0.032f), Clay.Egg(0.300f, 0.162f, 0, 0.016f, 0.016f, 0.014f));
        r.EyePair(0.205f, 0.265f, 0.105f, 0.056f, "ffc400", "1c1824", 0.95f); for (int k = 0; k < 2; k++) { r.Brows[k].Position = new(0.222f, 0.340f, k == 0 ? 0.105f : -0.105f); r.Brows[k].Scale = new(0.03f / 0.04f, 0.7f, 0.9f); } r.BrowRest = 12; r.Lips("mr_pog", h, 0.075f, 0.055f, 0.016f, true);
        foreach (int k in new[] { 10, 11 }) for (int i = -1; i <= 1; i++) Cone(r.J[k], claw, 0.05f, -0.13f, i * 0.06f, 0.024f, 0.002f, 0.15f, 180, 0, 16);
        var tail = Group(r.Hips, -0.18f, 0.02f, 0); var links = new Node3D[7]; Node3D at = tail;
        for (int i = 0; i < 7; i++) { links[i] = at = Group(at, i == 0 ? 0 : -0.13f, 0, 0); }
        // One slim tail, drawn through the links every frame
        var skinned = new ArrayMesh(); r.Hips.AddChild(new MeshInstance3D { Mesh = skinned, MaterialOverride = r.Fur("25242d", 0.045f) }); var spine = new Vector3[9];
        void Bend() { var t = tail.Transform; spine[0] = t * new Vector3(0.08f, 0, 0); for (int i = 0; i < 7; i++) { t *= links[i].Transform; spine[i + 1] = t.Origin; } spine[8] = t * new Vector3(-0.13f, 0, 0); Sculptor.Pipe(skinned, spine, t => (0.046f + 0.014f * MathF.Sin(MathF.PI * t)) * Sculptor.Ends(t, 0, 0.12f), rings: 36, round: 14); }
        Bend();
        r.Springy(tail, 90, 5, (_, x, y, m) =>
        {
            float whip = m.Move is "tilt_down" or "air_back" ? (m.Striking ? 1 : 0.4f) : 0;
            for (int i = 0; i < 7; i++) links[i].RotationDegrees = new(0, MathF.Sin(m.Time * 2.4f - i * 0.6f) * 10, whip > 0 ? (i == 0 ? 20 : -3) * whip : (i == 0 ? 10 : -13) + x * 6 + y * 5 + MathF.Sin(m.Time * 1.8f - i * 0.5f) * 5);
            Bend();
        });
        return r;
    }

    // ---------------------------------------------------------------- Bonk

    /// The model "Tung Tung Tung Sahur" by Eks.Art (CC Attribution), cut into limbs by art/eksart.py. Credited on the Credits page.
    static Rig Eksart(int skin)
    {
        var r = new Rig(skin) { Look = Style.Plain, Thigh = 0.40f, Shin = 0.40f, Upper = 0.44f, Fore = 0.42f, Size = 1.0f, Stars = 2.45f, Swoosh = new(1, 0.62f, 0.2f), Stretch = false };
        r.Joints(0.04f, 0, 0.90f, 0.62f, 0.325f, 0.185f, 0.03f); foreach (int o in new[] { 0, 2 }) r.J[o].Position += new Vector3(-0.065f, 0, 0);
        var c = r.Chest; var body = r.M("ffffff"); var lid = r.M("8a5a34", 0.008f); var lash = r.M("20140e", 0); var wood = r.M("7a4c2a"); var grip = r.Cloth("c23b2e");
        var scene = Packed("res://models/eksart.glb").Instantiate();
        foreach (var piece in scene.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
        {
            string name = piece.Name; int o = name.StartsWith("arm_r") ? 0 : name.StartsWith("arm_l") ? 2 : name.StartsWith("leg_r") ? 4 : name.StartsWith("leg_l") ? 6 : -1;
            piece.GetParent().RemoveChild(piece); piece.Owner = null; piece.MaterialOverride = body;
            if (o >= 0) { r.J[o].AddChild(piece); r.Bends(piece, o, 0.11f); } else (name.StartsWith("bat") ? r.J[10] : c).AddChild(piece);
        }
        scene.Free();
        // Eyelids for blinking and for being hit
        r.Head.RemoveChild(r.Eyes); r.Head.RemoveChild(r.Shut); c.AddChild(r.Eyes); c.AddChild(r.Shut);
        foreach (int s in Both) { Ball(r.Shut, lid, 0.262f, 1.005f, 0.168f * s, 0.062f, 0.066f, 0.082f); Sculptor.Pipe(r.Shut, lash, [new(0.300f, 1.000f, 0.10f * s), new(0.322f, 0.985f, 0.168f * s), new(0.300f, 1.000f, 0.235f * s)], t => 0.010f * Sculptor.Ends(t, 0.2f, 0.2f)); }
        // A strip of cloth round the handle, in the player's own colour
        Sculptor.Pipe(r.J[10], wood, [new(0, 0.12f, 0), new(0, -0.05f, 0), new(0, -0.24f, 0)], _ => 0.042f); Ball(r.J[10], wood, 0, 0.125f, 0, 0.062f, 0.035f, 0.062f); Sculptor.Pipe(r.J[10], grip, [new(0, -0.09f, 0), new(0, -0.16f, 0), new(0, -0.27f, 0)], t => 0.052f + 0.016f * t);
        return r;
    }

    static Rig Bonk(int skin)
    {
        // A squat old birch stump that has had enough: knotted bark, a great bush of autumn leaves, a mossy beard, and a bat far too big for him
        var r = new Rig(skin) { Look = Style.Plain, Thigh = 0.36f, Shin = 0.38f, Upper = 0.44f, Fore = 0.42f, Size = 1.08f, Stars = 2.75f, Swoosh = new(1, 0.62f, 0.2f), Stretch = false };
        var bark = r.M("ddd3c2"); var scar = r.M("332a26", 0); var wood = r.M("6f4d36"); var pale = r.M("e3b67c"); var moss = r.M("76933a"); var moss2 = r.M("93ad4c", 0); var bat = r.M("d99a52"); var grip = r.Cloth("c23b2e"); var knob = r.M("8a4f28");
        r.Joints(0.04f, 0, 0.92f, 0.46f, 0.52f, 0.20f, 0.02f);
        var c = r.Chest;
        // Wide at the waist, pinched at the top, with ridges that run down into roots all round the hem
        float Fat(float v, float a) { float ridge = MathF.Pow(0.5f + 0.5f * MathF.Cos(a * 7 + MathF.Sin(v * 4)), 3); return Tailor.Curve(v, (0, 0.50f), (0.16f, 0.45f), (0.42f, 0.485f), (0.72f, 0.43f), (0.9f, 0.37f), (1, 0.39f)) + 0.13f * ridge * MathF.Pow(1 - v, 4) + 0.018f * ridge + 0.014f * MathF.Sin(a * 3 + v * 11); }
        Vector3 Trunk(float a, float v, float off = 0) { float f = Fat(v, a) + off, hem = 0.13f * MathF.Pow(MathF.Max(0, MathF.Cos(a * 7)), 2) * MathF.Pow(1 - v, 6); return new(MathF.Cos(a) * f * 0.94f + 0.05f * MathF.Sin(v * 3 - 0.6f), -0.12f - hem + v * 1.05f, MathF.Sin(a) * f * 1.06f); }
        Tailor.Surface(c, bark, (a, v) => Trunk(a, v), 0, 1, round: 96, rows: 40, lid: true);
        var rng = new Random(7);
        for (int i = 0; i < 54; i++)
        {
            // Birch scars: dark dashes that wrap round, thick and thin. None on the face
            float a = (float)rng.NextDouble() * MathF.Tau, v = 0.04f + (float)rng.NextDouble() * 0.92f, w = 0.07f + (float)rng.NextDouble() * 0.20f, fat = 0.010f + (float)rng.NextDouble() * 0.016f; if (MathF.Cos(a) > 0.40f && v > 0.34f && v < 0.98f) continue;
            Sculptor.Pipe(c, scar, Enumerable.Range(0, 5).Select(k => Trunk(a - w + k * w / 2, v + 0.006f * (k % 2), 0.001f)).ToArray(), t => fat * MathF.Sin(MathF.PI * Math.Clamp(t, 0.03f, 0.97f)), rings: 14);
        }
        // Moss down one side, a hollow in the other, and a sawn-off branch
        Sculptor.Blob(c, moss, 0.05f, 0.022f, Enumerable.Range(0, 9).Select(i => { var p = Trunk(2.5f + 0.28f * MathF.Sin(i * 2.1f), 0.12f + i * 0.055f, -0.01f); return Clay.Egg(p.X, p.Y, p.Z, 0.06f, 0.055f, 0.07f); }).ToArray());
        Sculptor.Pipe(c, wood, [Trunk(-2.2f, 0.62f, -0.05f), Trunk(-2.2f, 0.72f, 0.12f), Trunk(-2.15f, 0.86f, 0.19f)], t => 0.070f - 0.02f * t); var cut = Trunk(-2.15f, 0.863f, 0.19f); Ball(c, pale, cut.X, cut.Y, cut.Z, 0.050f, 0.018f, 0.050f);
        // The bush: leaves in every direction round a round heart, bouncing as he moves
        var h = r.Head; var mop = Group(h, -0.03f, 0.02f, 0); string[] autumn = ["ef6a22", "ffb03a", "b5361c", "d9822b", "e8481f"]; var leaf = autumn.Select(x => r.M(x, 0.010f)).ToArray();
        Sculptor.Blob(mop, r.M("8f3a18"), 0.12f, 0.035f, Clay.Egg(0, 0.20f, 0, 0.36f, 0.27f, 0.40f), Clay.Egg(-0.10f, 0.32f, 0.12f, 0.24f, 0.20f, 0.24f), Clay.Egg(0.08f, 0.33f, -0.12f, 0.22f, 0.19f, 0.22f));
        for (int i = 0; i < 120; i++)
        {
            float y = 1 - (i + 0.5f) / 120 * 1.45f, rad = MathF.Sqrt(MathF.Max(0, 1 - y * y)), a = i * 2.399f; var dir = new Vector3(MathF.Cos(a) * rad, y, MathF.Sin(a) * rad); var at = new Vector3(dir.X * 0.37f, 0.22f + dir.Y * 0.32f, dir.Z * 0.42f);
            var side = dir.Cross(Vector3.Up); side = side.Length() < 0.1f ? Vector3.Right : side.Normalized(); var down = side.Cross(dir).Normalized() * (i % 2 == 0 ? 1 : 0.8f); var along = (dir * 0.75f - down * 0.65f + side * 0.35f * MathF.Sin(i * 1.7f)).Normalized(); var flat = along.Cross(side).Normalized();
            var piv = new Node3D { Position = at, Basis = new Basis(along, flat, along.Cross(flat).Normalized()) }; mop.AddChild(piv); float big = 0.9f + 0.35f * MathF.Sin(i * 5.3f);
            Sculptor.Blob(piv, leaf[i % 5], 0.03f, 0.020f, Clay.Egg(0.06f, 0, 0, 0.115f, 0.017f, 0.066f), Clay.Egg(0.15f, 0.006f, 0, 0.06f, 0.013f, 0.026f)).Scale = Vector3.One * big;
        }
        r.Springy(mop, 130, 6, (n, x, y, _) => { n.RotationDegrees = new(0, 0, x * 22); n.Scale = new(1 - y * 0.08f, 1 + y * 0.18f, 1 - y * 0.08f); });
        // The face: heavy brows, a snapped twig of a nose and a beard of moss
        r.Head.RemoveChild(r.Eyes); r.Head.RemoveChild(r.Shut); r.Head.RemoveChild(r.MouthOpen); r.Head.RemoveChild(r.MouthShut); c.AddChild(r.Eyes); c.AddChild(r.Shut); c.AddChild(r.MouthOpen); c.AddChild(r.MouthShut);
        r.EyePair(0.395f, 0.665f, 0.135f, 0.075f, "4c7a34", null, 1.0f);
        foreach (int s in Both) Sculptor.Pipe(c, wood, [new(0.485f, 0.725f, 0.035f * s), new(0.475f, 0.765f, 0.13f * s), new(0.40f, 0.815f, 0.25f * s)], t => 0.044f * Sculptor.Ends(t, 0.2f, 0.4f));
        Sculptor.Pipe(c, wood, [new(0.42f, 0.575f, 0.01f), new(0.56f, 0.55f, -0.01f), new(0.64f, 0.60f, -0.02f)], t => 0.062f - 0.018f * t); Ball(c, pale, 0.643f, 0.604f, -0.02f, 0.014f, 0.038f, 0.038f);
        r.Lips("bonk", c, 0.44f, 0.120f, 0.012f, true);
        var beard = Group(c, 0.40f, 0.36f, 0); Sculptor.Blob(beard, moss, 0.06f, 0.022f, Enumerable.Range(0, 7).Select(i => { float z = (i - 3) * 0.085f, l = 0.17f - 0.022f * MathF.Abs(i - 3) * MathF.Abs(i - 3) * 0.55f; return Clay.Roll(new(0.055f - z * z * 0.9f, -0.01f + z * z * 1.3f, z), new(0.09f - z * z * 0.9f, -l, z * 0.75f), 0.062f, 0.022f); }).ToArray());
        for (int i = 0; i < 9; i++) Ball(beard, moss2, 0.115f - 0.05f * MathF.Abs(MathF.Sin(i * 2.4f)), -0.02f - 0.10f * (i % 3) / 2f, (i - 4) * 0.042f, 0.018f, 0.020f, 0.018f);
        r.Springy(beard, 150, 8, (n, x, y, _) => n.RotationDegrees = new(0, 0, x * 18 + y * 10));
        // Knotty arms and legs
        for (int o = 0; o <= 2; o += 2)
        {
            Sculptor.Blob(r.J[o], wood, 0.05f, 0.024f, Clay.Roll(new(0, 0.02f, 0), new(0, -r.Upper, 0), 0.082f, 0.062f), Clay.Egg(-0.03f, -r.Upper * 0.55f, 0, 0.075f, 0.07f, 0.075f)); Sculptor.Blob(r.J[o + 1], wood, 0.05f, 0.024f, Clay.Roll(new(0, 0, 0), new(0, -r.Fore, 0), 0.066f, 0.084f), Clay.Egg(0.03f, -r.Fore * 0.5f, 0.02f, 0.07f, 0.06f, 0.07f));
            Sculptor.Pipe(r.J[o], wood, [new(-0.05f, -0.14f, 0), new(-0.15f, -0.12f, 0.02f), new(-0.20f, -0.05f, 0.02f)], t => 0.028f - 0.014f * t); Ball(r.J[o], leaf[o / 2], -0.23f, -0.02f, 0.02f, 0.07f, 0.018f, 0.045f, 0, 0, 40); r.Fist(r.J[o + 1], wood, 0.150f, o == 0 ? -1 : 1, -r.Fore - 0.07f);
        }
        for (int o = 4; o <= 6; o += 2)
        {
            Sculptor.Blob(r.J[o], bark, 0.05f, 0.026f, Clay.Roll(new(0, 0.05f, 0), new(0, -r.Thigh, 0), 0.135f, 0.105f)); Sculptor.Blob(r.J[o + 1], bark, 0.06f, 0.026f, Clay.Roll(new(0, 0, 0), new(0, -r.Shin + 0.08f, 0), 0.108f, 0.120f));
            Sculptor.Blob(r.J[o + 1], wood, 0.07f, 0.024f, Clay.Egg(0.03f, -r.Shin + 0.055f, 0, 0.17f, 0.06f, 0.14f), Clay.Roll(new(0.10f, -r.Shin + 0.05f, 0.05f), new(0.27f, -r.Shin + 0.035f, 0.10f), 0.05f, 0.030f), Clay.Roll(new(0.10f, -r.Shin + 0.05f, -0.05f), new(0.27f, -r.Shin + 0.035f, -0.10f), 0.05f, 0.030f), Clay.Roll(new(0.10f, -r.Shin + 0.05f, 0), new(0.30f, -r.Shin + 0.035f, 0), 0.05f, 0.030f));
            for (int i = 0; i < 2; i++) Sculptor.Pipe(r.J[o + i], scar, [new(0.113f, -0.16f - i * 0.02f, -0.05f), new(0.123f, -0.155f - i * 0.02f, 0), new(0.113f, -0.16f - i * 0.02f, 0.05f)], t => 0.013f * MathF.Sin(MathF.PI * Math.Clamp(t, 0.03f, 0.97f)), rings: 8);
        }
        // The bat carries straight on from the forearm, so every arm swing is a bat swing
        var held = Group(r.J[10]); Sculptor.Pipe(held, bat, [new(0, 0.10f, 0), new(0, -0.20f, 0), new(0, -0.62f, 0), new(0, -1.05f, 0), new(0, -1.22f, 0)], t => (t < 0.35f ? 0.042f : Mathf.Lerp(0.042f, 0.135f, Mathf.SmoothStep(0.35f, 0.85f, t))) * Sculptor.Ends(t, 0, 0.09f), rings: 44);
        Sculptor.Pipe(held, grip, [new(0, 0.10f, 0), new(0, -0.05f, 0), new(0, -0.22f, 0)], _ => 0.050f); Ball(held, knob, 0, 0.12f, 0, 0.075f, 0.04f, 0.075f); foreach (float y in new[] { -0.98f, -1.03f }) Ring(held, knob, 0, y, 0, y < -1 ? 0.127f : 0.119f, 0.009f);
        return r;
    }

    // ---------------------------------------------------------------- Glug

    static Rig Glug(int skin)
    {
        var r = new Rig(skin) { Look = Style.Clay, Thigh = 0.20f, Shin = 0.20f, Upper = 0.24f, Fore = 0.24f, Size = 1.02f, Stars = 1.85f, Stretch = false };
        r.Swoosh = r.Shift(new("ff4f9a"));
        var tin = r.M("b9c4cf"); var rim = r.M("8d99a6"); var label = r.Cloth("ff4f9a"); var paint = r.Cloth("ff4f9a"); var paint2 = r.M("ffffff", 0); var boot = r.M("5a6470"); var arm = r.M("9aa6b2"); var glove = r.Cloth("ff4f9a"); var wood = r.M("c98a4b");
        r.Joints(0.06f, 0, 0.92f, 0.48f, 0.42f, 0.17f, 0.06f);
        var c = r.Chest;
        Cone(c, tin, 0, 0.45f, 0, 0.40f, 0.42f, 0.88f); Cone(c, label, 0, 0.40f, 0, 0.412f, 0.422f, 0.50f); foreach (float y in new[] { 0.03f, 0.88f }) Ring(c, rim, 0, y, 0, 0.415f, 0.03f);
        Ball(c, rim, -0.20f, 0.18f, 0.36f, 0.10f, 0.09f, 0.03f, 0, 25); Ball(c, rim, 0.10f, 0.72f, -0.40f, 0.12f, 0.08f, 0.03f);   // dents
        // Paint running down from the rim, in one skirt with long and short drips
        Tailor.Surface(c, paint, (a, v) => { float n = 0.5f + 0.5f * MathF.Sin(a * 9 + 1.2f * MathF.Sin(a * 2)), l = 0.05f + 0.20f * MathF.Pow(n, 2.5f) * (0.55f + 0.45f * MathF.Sin(a * 4 + 1)), rad = 0.418f + 0.030f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(2 * v - 1, 4))) * (0.6f + 0.8f * v * n); return new(MathF.Cos(a) * rad, 0.90f - v * l, MathF.Sin(a) * rad); }, 0, 1, round: 160, rows: 14);
        // Face sits on the label
        r.Head.RemoveChild(r.Eyes); r.Head.RemoveChild(r.Shut); r.Head.RemoveChild(r.MouthOpen); r.Head.RemoveChild(r.MouthShut); c.AddChild(r.Eyes); c.AddChild(r.Shut); c.AddChild(r.MouthOpen); c.AddChild(r.MouthShut);
        r.EyePair(0.395f, 0.52f, 0.125f, 0.088f, "2b2340", null); r.Lips("glug", c, 0.29f, 0.095f, 0.006f, true, false);
        // The lid is a hat that lifts on a spurt of paint
        var lid = r.Head; Cone(lid, tin, 0, 0.02f, 0, 0.44f, 0.44f, 0.07f); Cone(lid, tin, 0, 0.07f, 0, 0.35f, 0.33f, 0.05f); Ring(lid, rim, 0, 0.0f, 0, 0.435f, 0.025f); Ball(lid, paint, 0.12f, 0.10f, 0.08f, 0.16f, 0.03f, 0.13f);
        var spurt = Tube(c, paint, 0, 0.92f, 0, 0.17f, 0.36f); spurt.Visible = false;
        r.Extras.Add(m => { bool up = m.Striking && m.Move is "tilt_up" or "air_up" && m.Striking || m.Striking && m.Move is "smash_up" or "special_up" && m.Striking; float k = up ? 0.42f : m.State == Core.State.Hitstun ? 0.18f : 0; lid.Position = lid.Position.Lerp(new(0, 0.92f + k, 0), 0.5f); spurt.Visible = lid.Position.Y > 1.02f; });
        var wire = Group(c, 0, 0.70f, 0); Sculptor.Pipe(wire, rim, Enumerable.Range(0, 13).Select(i => { float a = Mathf.DegToRad(i * 15); return new Vector3(-MathF.Sin(a) * 0.30f, -MathF.Sin(a) * 0.36f, MathF.Cos(a) * 0.44f); }).ToArray(), _ => 0.018f, rings: 40);
        r.Springy(wire, 130, 5, (n, x, y, _) => n.RotationDegrees = new(0, 0, x * 40 + y * 25));
        r.Arms(arm, arm, glove, 0.052f, 0.046f, 0.135f, 0, 2, 0, 0);
        // Blaster in one hand, roller in the other
        var b = r.J[10]; Tube(b, boot, 0, -0.14f, 0, 0.07f, 0.32f); Ball(b, paint, 0.10f, -0.10f, 0, 0.09f, 0.09f, 0.08f); Cone(b, rim, 0, -0.32f, 0, 0.055f, 0.075f, 0.10f);
        var o = r.J[11]; Tube(o, wood, 0, -0.10f, 0, 0.03f, 0.30f); Cone(o, paint, 0, -0.34f, 0, 0.075f, 0.075f, 0.34f, 90);
        r.LegPair(arm, arm, boot, 0.070f, 0.066f, 0.15f, 0.10f, 0.12f, 0, 1.95f, 0, 0);
        return r;
    }

    // ---------------------------------------------------------------- Gog

    static Rig Gog(int skin)
    {
        var r = new Rig(skin) { Look = Style.Knitted, Thigh = 0.42f, Shin = 0.44f, Upper = 0.33f, Fore = 0.31f, Size = 0.86f, Stars = 2.25f, Swoosh = new(0.55f, 0.88f, 1), Stretch = true };
        var flesh = r.M("f3bfa0"); var hair = r.M("f6cf52"); var jacket = r.Cloth("19a7a0"); var panel = r.Cloth("ff8a3d"); var salop = r.M("2c3350"); var boot = r.M("e9edf2"); var clip = r.Cloth("ff8a3d", 0.012f); var glove = r.M("2c3350"); ShaderMaterial ski = null!, skiTop = null!, pole = null!, frame = null!, lens = null!; r.Softly(0, () => { ski = r.Cloth("e83f6f"); skiTop = r.M("ffffff"); pole = r.M("5b6677"); frame = r.M("20242e"); lens = r.M("7fd8ff"); }); var strap = r.Cloth("e83f6f"); var blush = r.M("f3897d", 0);
        r.Joints(0.12f, 0.03f, 0.74f, 0.52f, 0.36f, 0.14f);
        Sculptor.Blob(r.Hips, salop, 0.12f, 0.03f, Clay.Egg(-0.01f, 0.05f, 0, 0.20f, 0.14f, 0.24f), Clay.Egg(-0.03f, -0.03f, 0.10f, 0.18f, 0.15f, 0.15f), Clay.Egg(-0.03f, -0.03f, -0.10f, 0.18f, 0.15f, 0.15f));
        // Baggy ski jacket, with a zip and an orange yoke
        var body = new Tailor.Trunk([(0, 0.225f), (0.25f, 0.240f), (0.7f, 0.232f), (0.9f, 0.165f), (1, 0.115f)], [(0, 0.275f), (0.25f, 0.292f), (0.76f, 0.335f), (0.9f, 0.235f), (1, 0.125f)], -0.10f, 0.74f, 0.01f);
        Tailor.Wear(r, jacket, body, 0, 0, 0.66f, folds: 0.010f); Tailor.Wear(r, panel, body, 0.004f, 0.655f, 0.985f, folds: 0.008f); Tailor.Surface(r.Chest, salop, (a, v) => body.At(a, 0.02f, 0.010f) + new Vector3(0, v * 0.05f - 0.03f, 0), 0, 1, rows: 3); Tailor.Surface(r.Chest, salop, (a, v) => body.At(a, v, 0.016f), 0.03f, 0.97f, -0.05f, 0.05f, 3, 40);
        Tailor.Surface(r.Chest, jacket, (a, v) => new(MathF.Cos(a) * (0.135f + 0.018f * MathF.Sin(MathF.PI * v)), 0.60f + 0.10f * v, MathF.Sin(a) * (0.145f + 0.018f * MathF.Sin(MathF.PI * v))), 0, 1, rows: 8);
        Tube(r.Chest, flesh, 0.02f, 0.68f, 0, 0.09f, 0.24f);
        var h = r.Head; r.Sculpt("gog", 0.045f, 0.075f);
        // Goggles pushed up on top of the head
        Mats.Ring(h, strap, new(-0.02f, 0.395f, 0), 0.232f, 0.026f, new(0, 0, 24)); Ball(h, lens, 0.188f, 0.515f, 0, 0.058f, 0.078f, 0.160f, 0, 0, 34); Ball(h, frame, 0.165f, 0.502f, 0, 0.060f, 0.095f, 0.18f, 0, 0, 34);
        r.Arms(jacket, jacket, glove, 0.098f, 0.084f, 0.125f, 0.1f, 1.95f, 0.022f, 0.012f);
        foreach (int k in new[] { 10, 11 }) { Cone(r.J[k], pole, 0, -0.42f, 0, 0.014f, 0.018f, 1.0f); Cone(r.J[k], clip, 0, -0.80f, 0, 0.075f, 0.02f, 0.03f); Cone(r.J[k], pole, 0, -0.95f, 0, 0.002f, 0.014f, 0.08f); Tube(r.J[k], glove, 0, 0.05f, 0, 0.03f, 0.14f); }
        r.LegPair(salop, salop, boot, 0.112f, 0.092f, 0.15f, 0.11f, 0.12f, 0.2f, 1.55f, 0.020f, 0.012f, null, 0.22f);
        foreach (int k in new[] { 5, 7 })
        {
            Box(r.J[k], clip, 0.11f, -r.Shin + 0.17f, 0, 0.05f, 0.035f, 0.16f); Box(r.J[k], clip, 0.11f, -r.Shin + 0.25f, 0, 0.05f, 0.03f, 0.16f);
            // Each ski hinges at the ankle, so FighterView can keep it flat and out of the floor
            var foot = Group(r.J[k], 0.04f, -r.Shin + 0.02f, 0); foot.Name = "ski"; r.Skis.Add(foot);
            Box(foot, ski, 0, -0.035f, 0, 1.35f, 0.035f, 0.15f); Box(foot, skiTop, 0.26f, -0.014f, 0, 0.36f, 0.01f, 0.06f); Box(foot, ski, 0.75f, 0.035f, 0, 0.24f, 0.035f, 0.14f, 0, 0, 34);
        }
        return r;
    }

    // ---------------------------------------------------------------- Arun

    static Rig ArunReal(int skin)
    {
        var r = new Rig(skin) { Look = Style.Lifelike, Thigh = 0.38f, Shin = 0.40f, Upper = 0.31f, Fore = 0.29f, Size = 0.91f, Stars = 2.15f, Swoosh = new(0.2f, 1, 0.75f), Stretch = false };
        r.Joints(0.11f, 0.03f, 0.68f, 0.435f, 0.255f, 0.11f);
        var bag = r.Parts["bag"] = Group(r.Chest, -0.23f, 0.28f, 0); r.Springy(bag, 140, 8, (n, x, y, m) => { n.RotationDegrees = new(0, m.Move == "air_back" && m.Striking ? 40 : 0, x * 14 + y * 10); });
        // The coat below the waist streams out behind him and lifts when he falls
        var tail = r.Parts["tail"] = Group(r.Chest, 0, 0.02f, 0); r.Springy(tail, 90, 7, (n, x, y, _) => { n.RotationDegrees = new(0, 0, x * 20); n.Scale = new(1 + MathF.Max(0, y) * 0.22f, 1 - MathF.Max(0, y) * 0.18f, 1 + MathF.Max(0, y) * 0.22f); });
        // His hair moves a little on its own. It casts no shadow, or the strands would draw stripes across his face
        var turn = Group(r.Head, 0, 0.22f, 0); r.Parts["hair"] = Group(turn, 0, -0.22f, 0); r.Springy(turn, 150, 9, (n, x, y, _) => n.RotationDegrees = new(0, 0, x * -6));
        r.Painted("arun", 0.80f, 0.040f, 0.056f, new("9affe0")); foreach (var h in r.Parts["hair"].GetChildren().OfType<MeshInstance3D>()) h.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; return r;
    }

    static Rig Arun(int skin)
    {
        var r = new Rig(skin) { Look = Style.Console, Thigh = 0.38f, Shin = 0.40f, Upper = 0.31f, Fore = 0.29f, Size = 0.82f, Stars = 2.15f, Swoosh = new(0.2f, 1, 0.75f), Stretch = false };
        var flesh = r.M("a9713f"); var hair = r.M("1d181c"); var hood = r.Cloth("26262e"); var tee = r.M("e8e8ee"); var jeans = r.M("1d2b52"); var shoe = r.M("2f7bea"); var sole = r.M("f4f4f6", 0.012f); var pack = r.Cloth("2f9e6e"); var packD = r.M("26313a"); var metal = r.M("c3cad4", 0.014f); var screen = r.M("49f0c2", 0); var key = r.M("30343d", 0); var blush = r.M("c0663f", 0);
        r.Joints(0.11f, 0.03f, 0.70f, 0.49f, 0.31f, 0.12f);
        Sculptor.Blob(r.Hips, jeans, 0.12f, 0.03f, Clay.Egg(-0.01f, 0.05f, 0, 0.18f, 0.14f, 0.21f), Clay.Egg(-0.04f, -0.03f, 0.09f, 0.15f, 0.14f, 0.13f), Clay.Egg(-0.04f, -0.03f, -0.09f, 0.15f, 0.14f, 0.13f));
        Tailor.Overcoat(r, hood, r.Cloth("1a1a20", 0.010f), tee, r.M("55555f", 0));
        Tube(r.Chest, flesh, 0.02f, 0.63f, 0, 0.085f, 0.24f);
        // A bulging backpack with cables hanging out
        var bag = Group(r.Chest, -0.26f, 0.30f, 0); Sculptor.Blob(bag, pack, 0.05f, 0.03f, Clay.Block(-0.06f, 0.0f, 0, 0.17f, 0.30f, 0.24f, 0.13f), Clay.Block(-0.22f, -0.10f, 0, 0.07f, 0.14f, 0.17f, 0.06f)); Box(bag, packD, -0.05f, 0.27f, 0, 0.16f, 0.05f, 0.22f); Box(bag, metal, -0.02f, 0.36f, 0.06f, 0.05f, 0.20f, 0.12f, 14); for (int i = 0; i < 4; i++) Tube(bag, i % 2 == 0 ? screen : packD, -0.12f, -0.22f - i * 0.03f, -0.12f + i * 0.08f, 0.015f, 0.26f, 0, 0, 12 - i * 6);
        foreach (int s in Both) Sculptor.Pipe(r.Chest, pack, [new(-0.20f, 0.56f, 0.15f * s), new(0.02f, 0.61f, 0.17f * s), new(0.21f, 0.48f, 0.19f * s), new(0.235f, 0.28f, 0.22f * s), new(0.10f, 0.13f, 0.29f * s), new(-0.18f, 0.08f, 0.22f * s)], _ => 0.026f);
        r.Springy(bag, 140, 8, (n, x, y, m) => { n.RotationDegrees = new(0, m.Move == "air_back" && m.Striking ? 40 : 0, x * 14 + y * 10); });
        r.Sculpt("arun", 0.045f, 0.075f);
        r.Arms(hood, hood, flesh, 0.080f, 0.066f, 0.105f, 0.1f, 1.95f, 0.018f, 0.010f);
        // The laptop, always open
        var lap = r.J[11]; Box(lap, metal, 0.03f, -0.10f, 0, 0.035f, 0.30f, 0.42f); Box(lap, key, 0.052f, -0.10f, 0, 0.006f, 0.22f, 0.36f); var lid = Group(lap, 0.03f, 0.05f, 0); lid.RotationDegrees = new(0, 0, -70); Box(lid, metal, 0, 0.15f, 0, 0.025f, 0.30f, 0.42f); var glow = Box(lid, screen, 0.016f, 0.15f, 0, 0.006f, 0.25f, 0.37f); glow.Name = "screen";
        Ball(r.J[10], screen, 0.03f, -0.09f, 0, 0.035f, 0.035f, 0.035f);
        r.LegPair(jeans, jeans, shoe, 0.090f, 0.070f, 0.155f, 0.090f, 0.108f, 0.2f, 1.93f, 0.014f, 0.011f, sole);
        return r;
    }

    // ---------------------------------------------------------------- Luc

    static Rig LucReal(int skin)
    {
        var r = new Rig(skin) { Look = Style.Lifelike, Thigh = 0.41f, Shin = 0.43f, Upper = 0.32f, Fore = 0.30f, Size = 0.92f, Stars = 2.25f, Swoosh = new(1, 0.5f, 0.15f), Stretch = false };
        r.Joints(0.12f, 0.03f, 0.70f, 0.445f, 0.275f, 0.115f); Jet(r, -0.345f, 0.24f, r.M("ffb52e", 0)); r.Painted("luc", 0.78f, 0.038f, 0.052f, new("ffb06a")); return r;
    }

    /// The rocket on his back, with a flame that only shows while it pushes him.
    static Node3D Jet(Rig r, float x, float y, Material fire)
    {
        var boost = Group(r.Chest, x, y, 0); var flame = Props.Flame(boost, new(0, -0.20f, 0), 0.10f, 0.75f);
        r.Extras.Add(m => { bool dodge = m.State is State.Roll or State.GetupRoll or State.TechRoll && MathF.Abs(m.Vel.X) > 4; flame.Visible = dodge || m.Striking && m.Move is "special_up" or "dash_attack" or "smash_side" && m.Striking; flame.Scale = new(0.10f, (dodge ? 0.95f : 0.75f) * (0.85f + 0.25f * MathF.Abs(MathF.Sin(m.Time * 50))), 0.10f); }); return boost;
    }

    static Rig Luc(int skin)
    {
        var r = new Rig(skin) { Look = Style.Lifelike, Thigh = 0.41f, Shin = 0.43f, Upper = 0.32f, Fore = 0.30f, Size = 0.84f, Stars = 2.25f, Swoosh = new(1, 0.5f, 0.15f), Stretch = false };
        var flesh = r.M("f1bd9c"); var hair = r.M("4a2f20"); var coat = r.Cloth("dc2f2f"); var seam = r.Cloth("8e1719", 0); var yoke = r.M("23252d"); var trim = r.M("15161b", 0.01f); ShaderMaterial linen = null!; r.Softly(0.15f, () => linen = r.M("5f8fd6")); var shoe = r.M("f6f3ea"); var cap = r.M("2456b8"); var peak = r.M("1b418c"); var glove = r.M("3b3f4a"); var metal = r.M("cfd6de"); var fire = r.M("ffb52e", 0); var badge = r.M("ffffff", 0); var blush = r.M("f0907c", 0);
        r.Joints(0.12f, 0.03f, 0.74f, 0.51f, 0.38f, 0.125f);
        Sculptor.Blob(r.Hips, linen, 0.12f, 0.03f, Clay.Egg(-0.01f, 0.05f, 0, 0.19f, 0.14f, 0.22f), Clay.Egg(-0.04f, -0.03f, 0.09f, 0.165f, 0.14f, 0.14f), Clay.Egg(-0.04f, -0.03f, -0.09f, 0.165f, 0.14f, 0.14f));
        Tailor.Puffer(r, coat, yoke, seam, trim, r.M("3a3d48", 0), badge);
        Tube(r.Chest, flesh, 0.02f, 0.68f, 0, 0.09f, 0.22f);
        // A small booster on the back
        var boost = Jet(r, -0.40f, 0.26f, fire); Tube(boost, metal, 0, 0.06f, 0, 0.10f, 0.42f); Cone(boost, r.Cloth("dc2f2f"), 0, 0.32f, 0, 0.10f, 0.01f, 0.16f); Cone(boost, glove, 0, -0.19f, 0, 0.11f, 0.07f, 0.12f);
        r.Sculpt("luc", 0.04f, 0.075f);
        foreach (int o in new[] { 1, 3 }) r.Fist(r.J[o], glove, 0.125f, o == 1 ? -1 : 1, -r.Fore - 0.05f);
        foreach (int k in new[] { 10, 11 }) { Ball(r.J[k], metal, 0.05f, -0.03f, 0, 0.06f, 0.06f, 0.085f); }
        r.LegPair(linen, linen, null, 0.106f, 0.088f, 0.165f, 0.080f, 0.100f, 0.25f, 1.80f, 0.016f, 0.012f);
        foreach (int o in new[] { 5, 7 }) r.Runner(r.J[o], shoe, r.M("ffffff", 0.010f), r.M("d8232a", 0), r.M("1f4fa8", 0));
        return r;
    }

    // ---------------------------------------------------------------- James

    static Rig James(int skin)
    {
        var r = new Rig(skin) { Look = Style.Ink, Thigh = 0.52f, Shin = 0.52f, Upper = 0.40f, Fore = 0.40f, Size = 0.80f, Stars = 2.6f, Swoosh = new(0.62f, 0.5f, 1), Stretch = false };
        r.Joints(0.11f, 0.04f, 0.74f, 0.55f, 0.25f, 0.10f);
        var coat = r.Cloth("2a2358", 0.018f); var trousers = r.M("4f5f55"); Sculptor.Blob(r.Hips, trousers, 0.10f, 0.028f, Clay.Egg(0, 0.04f, 0, 0.145f, 0.12f, 0.175f), Clay.Egg(-0.02f, -0.03f, 0.075f, 0.12f, 0.13f, 0.105f), Clay.Egg(-0.02f, -0.03f, -0.075f, 0.12f, 0.13f, 0.105f)); Tube(r.Chest, r.M("dcaa7a"), 0.01f, 0.68f, 0, 0.066f, 0.28f);
        Tailor.Outlaw(r, coat, r.Cloth("1d1840", 0.010f), r.Cloth("5a0f5c", 0.012f), r.M("dba8ee", 0.008f), r.M("ffffff", 0), r.M("0f1022", 0.010f), r.M("ffb400", 0.008f), r.M("ffb400", 0.018f), r.M("26123a", 0), r.M("4d0f55", 0.016f), trousers, r.Cloth("241d4c", 0.018f), r.M("6e3509", 0.014f), r.M("c99657", 0.008f), r.M("12f0e6", 0));
        r.Sculpt("james", 0.045f, 0.055f);
        r.Extras.Add(m => r.Hat!.Visible = !(m.Move == "special_neutral" && m.Striking));
        return r;
    }

    // ---------------------------------------------------------------- Ajay

    static Rig AjayReal(int skin)
    {
        var r = new Rig(skin) { Look = Style.Lifelike, Thigh = 0.39f, Shin = 0.41f, Upper = 0.32f, Fore = 0.30f, Size = 0.92f, Stars = 2.35f, Swoosh = new(1, 0.45f, 0.55f), Stretch = false };
        r.Joints(0.11f, 0.035f, 0.665f, 0.420f, 0.228f, 0.115f);
        // The curls turn about the middle of the head, a beat behind it
        var turn = Group(r.Head, 0, 0.22f, 0); r.Parts["hair"] = Group(turn, 0, -0.22f, 0); r.Springy(turn, 120, 7, (n, x, y, _) => { n.RotationDegrees = new(0, 0, x * -9); n.Scale = new(1, 1 + y * 0.10f, 1); });
        r.Painted("ajay", 0.80f, 0.040f, 0.052f, new("ff9a7a")); foreach (var h in r.Parts["hair"].GetChildren().OfType<MeshInstance3D>()) { h.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; ((ShaderMaterial)h.MaterialOverride).With("colour", new Color(1.9f, 1.75f, 1.7f)).With("shine", -0.25f).With("spark", 0.22f).With("edge", new Color(1, 0.7f, 0.55f, 0.14f)).With("edge_cool", new Color(0.55f, 0.74f, 1, 0.06f)); }      // or his face would always be dark
        return r;
    }

    static Rig Ajay(int skin)
    {
        // Arun's brother, shiny as a shop-window toy. The hair is the star: it swings when he moves, and Strands grows out of it to fight
        var r = new Rig(skin) { Look = Style.Enamel, Thigh = 0.39f, Shin = 0.41f, Upper = 0.32f, Fore = 0.30f, Size = 0.84f, Stars = 2.35f, Swoosh = new(1, 0.45f, 0.55f), Stretch = false };
        var flesh = r.M("a9713f"); ShaderMaterial tee = null!, jeans = null!; r.Softly(0.05f, () => { tee = r.M("0b0a0c"); jeans = r.M("18213f"); }); var red = r.Cloth("d8232f", 0.008f); var stitch = r.M("c08a4a", 0); var white = r.M("ffffff", 0); var shoe = r.M("f3f1ec"); var sole = r.M("c9c6bf", 0.012f);
        r.Joints(0.11f, 0.03f, 0.72f, 0.50f, 0.305f, 0.12f);
        Sculptor.Blob(r.Hips, jeans, 0.12f, 0.03f, Clay.Egg(-0.01f, 0.05f, 0, 0.175f, 0.14f, 0.21f), Clay.Egg(-0.04f, -0.03f, 0.09f, 0.15f, 0.14f, 0.13f), Clay.Egg(-0.04f, -0.03f, -0.09f, 0.15f, 0.14f, 0.13f));
        // A fitted T-shirt with a red rim at the neck
        var body = new Tailor.Trunk([(0, 0.158f), (0.3f, 0.156f), (0.7f, 0.180f), (0.9f, 0.132f), (1, 0.088f)], [(0, 0.200f), (0.3f, 0.196f), (0.76f, 0.285f), (0.9f, 0.205f), (1, 0.098f)], -0.05f, 0.70f, 0.034f);
        Tailor.Wear(r, tee, body, 0.004f); Tube(r.Chest, flesh, 0.02f, 0.65f, 0, 0.088f, 0.26f);
        Tailor.Surface(r.Chest, red, (a, v) => body.At(a, 0.965f + 0.045f * v, 0.014f), 0, 1, rows: 3);
        // The badge: a white pony rearing up on a red square
        const float mid = 0.60f, half = 0.095f; Vector3 On(float x, float y, float off) => body.At(-x / 0.215f, mid + y / 0.70f, off);
        Tailor.Surface(r.Chest, red, (t, v) => On((t * 2 - 1) * half, (v * 2 - 1) * half, 0.011f), 0, 1, 0, 1, 14, 14);
        void Part(float w0, float w1, params (float x, float y)[] line) => Sculptor.Pipe(r.Chest, white, line.Select(p => On(p.x * half, p.y * half, 0.012f)).ToArray(), t => half * Mathf.Lerp(w0, w1, t), rings: 18);
        Part(0.20f, 0.17f, (-0.34f, -0.20f), (-0.10f, -0.04f), (0.16f, 0.16f)); Part(0.17f, 0.10f, (0.10f, 0.10f), (0.24f, 0.36f), (0.34f, 0.60f)); Part(0.11f, 0.06f, (0.30f, 0.62f), (0.46f, 0.52f), (0.60f, 0.38f)); Part(0.045f, 0.02f, (0.26f, 0.66f), (0.24f, 0.78f), (0.25f, 0.86f));
        Part(0.10f, 0.045f, (-0.36f, -0.20f), (-0.26f, -0.50f), (-0.42f, -0.80f)); Part(0.10f, 0.045f, (-0.24f, -0.20f), (-0.04f, -0.46f), (-0.12f, -0.80f)); Part(0.075f, 0.04f, (0.16f, 0.12f), (0.46f, 0.10f), (0.44f, -0.16f)); Part(0.075f, 0.04f, (0.12f, 0.04f), (0.36f, -0.10f), (0.28f, -0.34f));
        Part(0.05f, 0.09f, (-0.40f, -0.10f), (-0.64f, 0.10f), (-0.76f, -0.18f), (-0.70f, -0.46f)); Part(0.07f, 0.05f, (0.18f, 0.66f), (0.04f, 0.46f), (-0.06f, 0.20f));
        r.Sculpt("ajay", 0.045f, 0.075f);
        for (int o = 0; o <= 2; o += 2) { r.Limb(o, 0.080f, 0.064f, 0.35f, new(0.3f, 2.06f, flesh), new(0, 0.66f, tee, 0.012f, 0.005f), new(0.60f, 0.70f, red, 0.017f)); r.Fist(r.J[o + 1], flesh, 0.110f, o == 0 ? -1 : 1, -r.Fore - 0.05f); }
        r.LegPair(jeans, jeans, shoe, 0.094f, 0.074f, 0.155f, 0.088f, 0.106f, 0.25f, 1.92f, 0.008f, 0.008f, sole);
        foreach (int o in new[] { 4, 6 }) r.Bends(Sculptor.Pipe(r.J[o], stitch, Enumerable.Range(0, 9).Select(i => new Vector3(-0.012f, -0.06f - i * 0.082f, (o == 4 ? 1 : -1) * Mathf.Lerp(0.118f, 0.084f, i / 8f))).ToArray(), _ => 0.004f), o);
        return r;
    }

    // ---------------------------------------------------------------- Zogggy

    static Rig Zogggy(int skin)
    {
        // The smallest fighter: a T-shirt several sizes too big, joggers bunched at the ankles, and a rifle nearly as long as she is tall
        var r = new Rig(skin) { Look = Style.Sticker, Thigh = 0.24f, Shin = 0.25f, Upper = 0.25f, Fore = 0.23f, Size = 0.86f, Stars = 1.95f, Swoosh = new(1, 0.80f, 0.25f), Stretch = false };
        var flesh = r.M("f6cbb0"); var tee = r.Cloth("262a58"); var white = r.M("ffffff", 0); var jogger = r.M("9d989a"); var cuff = r.M("7f7a80", 0.012f); var shoe = r.M("4a78c8"); var sole = r.M("f4f4f6", 0.012f);
        r.Joints(0.09f, 0.02f, 0.56f, 0.40f, 0.235f, 0.105f);
        Sculptor.Blob(r.Hips, jogger, 0.10f, 0.026f, Clay.Egg(-0.01f, 0.04f, 0, 0.165f, 0.13f, 0.195f), Clay.Egg(0, -0.05f, 0.09f, 0.13f, 0.12f, 0.11f), Clay.Egg(0, -0.05f, -0.09f, 0.13f, 0.12f, 0.11f));
        var body = new Tailor.Trunk([(0, 0.232f), (0.25f, 0.212f), (0.65f, 0.178f), (0.88f, 0.135f), (1, 0.086f)], [(0, 0.285f), (0.25f, 0.262f), (0.70f, 0.248f), (0.88f, 0.200f), (1, 0.096f)], -0.22f, 0.74f, 0.012f);
        Tailor.Wear(r, tee, body, 0.004f, folds: 0.010f); Tube(r.Chest, flesh, 0.02f, 0.52f, 0, 0.074f, 0.22f);
        Tailor.Surface(r.Chest, tee, (a, v) => body.At(a, 0.965f + 0.045f * v, 0.014f), 0, 1, rows: 3);
        // A plain white shape on the front
        Sculptor.Pipe(r.Chest, white, Enumerable.Range(0, 33).Select(i => { float a = i * MathF.Tau / 32, c = MathF.Cos(a), s = MathF.Sin(a); float q = MathF.Pow(MathF.Pow(MathF.Abs(c), 4) + MathF.Pow(MathF.Abs(s), 4), -0.25f); return body.At(-c * q * 0.40f, 0.56f + s * q * 0.135f, 0.010f); }).ToArray(), _ => 0.021f, rings: 72);
        r.Sculpt("zogggy", 0.045f, 0.085f);
        for (int o = 0; o <= 2; o += 2) { r.Limb(o, 0.066f, 0.052f, 0.15f, new(0.4f, 2.06f, flesh), new(0, 1.02f, tee, 0.034f, 0.010f)); r.Fist(r.J[o + 1], flesh, 0.098f, o == 0 ? -1 : 1, -r.Fore - 0.05f); }
        r.LegPair(jogger, cuff, shoe, 0.092f, 0.076f, 0.150f, 0.088f, 0.104f, 0.12f, 1.82f, 0.016f, 0.012f, sole);
        // The rifle rides on her back until it is needed
        var sling = Group(r.Chest, -0.245f, 0.26f, 0); sling.RotationDegrees = new(38, 0, 90); var gun = Props.Build("rifle", Colors.White)!; gun.Scale = Vector3.One * 0.74f; gun.Position = new(-0.20f, 0, 0); sling.AddChild(gun);
        Sculptor.Pipe(r.Chest, r.M("6b4a2c", 0.010f), [new(-0.20f, 0.44f, 0.17f), new(0.02f, 0.475f, 0.150f), new(0.165f, 0.34f, 0.08f), new(0.205f, 0.12f, -0.08f), new(0.14f, 0.0f, -0.24f), new(-0.16f, -0.02f, -0.20f)], _ => 0.018f);
        // She stands on her ammunition box to win
        r.Perch = Group(r.Turn); r.Perch.Visible = false; var tan = r.M("b58a5c"); Box(r.Perch, tan, 0, 0.13f, 0, 0.62f, 0.26f, 0.80f); Box(r.Perch, r.M("a07848"), 0, 0.285f, 0, 0.66f, 0.05f, 0.84f); Box(r.Perch, r.M("7c5a34", 0.008f), 0.325f, 0.24f, 0, 0.03f, 0.09f, 0.16f);
        // Cheeks that fill up with beer, and skis for being towed on
        var puffed = Group(r.Head); foreach (int s in Both) Ball(puffed, flesh, 0.120f, 0.075f, 0.082f * s, 0.062f, 0.058f, 0.060f); puffed.Visible = false;
        var skis = new List<Node3D>(); foreach (int o in new[] { 5, 7 }) { var k = Group(r.J[o], 0.10f, -r.Shin - 0.115f, 0); Sculptor.Pipe(k, r.M("ff8a2a"), [new(-0.46f, 0, 0), new(0.30f, 0, 0), new(0.52f, 0.05f, 0), new(0.62f, 0.17f, 0)], t => 0.060f * Sculptor.Ends(t, 0.05f, 0.1f)).Scale = new(1, 0.42f, 1); k.Visible = false; skis.Add(k); }
        r.Extras.Add(m =>
        {
            bool fight = m.State == StanleyCup.Core.State.Attack; sling.Visible = !(fight && Props.Rifled.Contains(m.Move)); foreach (var k in skis) k.Visible = fight && m.Move == "dash_attack";
            puffed.Visible = fight && m.Move == "special_side" && m.Winding; if (puffed.Visible) puffed.Scale = Vector3.One * (1.08f + 0.06f * MathF.Sin(m.Time * 40));
        });
        return r;
    }

    // ---------------------------------------------------------------- Marcus

    static Node3D Caped(Rig r, float x, float y)
    {
        var cape = Group(r.Chest, x, y, 0); r.Springy(cape, 80, 7, (n, a, b, m) => { n.RotationDegrees = new(0, 0, -MathF.Max(-0.25f, a * 0.9f + MathF.Max(0, b) * 1.1f) * 34); n.Scale = new(1, 1, 1 + MathF.Max(0, b) * 0.20f); }); return cape;
    }

    static Rig MarcusReal(int skin)
    {
        var r = new Rig(skin) { Look = Style.Lifelike, Thigh = 0.41f, Shin = 0.42f, Upper = 0.32f, Fore = 0.30f, Size = 0.90f, Stars = 2.35f, Swoosh = new(1, 0.76f, 0.28f), Stretch = false };
        r.Joints(0.12f, 0.03f, 0.70f, 0.432f, 0.250f, 0.108f); r.Parts["cape"] = Caped(r, 0, 0.44f); r.Painted("marcus", 0.79f, 0.038f, 0.050f, new("ffcf7a")); return r;
    }

    static Rig Marcus(int skin)
    {
        // Black shirt and cape under the widest hat in the game, and a climbing harness that never comes off
        var r = new Rig(skin) { Look = Style.Poster, Thigh = 0.41f, Shin = 0.42f, Upper = 0.32f, Fore = 0.30f, Size = 0.82f, Stars = 2.35f, Swoosh = new(1, 0.76f, 0.28f), Stretch = false };
        var flesh = r.M("f2c4a6"); var shirt = r.M("2e2c36"); var collar = r.M("45424f"); var cape = r.M("2a2732", 0); var red = r.Cloth("b3242c", 0); var web = r.Cloth("d0353a"); var trousers = r.M("3a3d4a"); var boot = r.M("8a5a34"); var sole = r.M("26222a", 0.012f); var steel = r.M("d5dde6", 0.010f); var chalk = r.M("ffffff", 0.010f);
        r.Joints(0.12f, 0.03f, 0.73f, 0.49f, 0.31f, 0.12f);
        Sculptor.Blob(r.Hips, trousers, 0.12f, 0.03f, Clay.Egg(-0.01f, 0.05f, 0, 0.17f, 0.14f, 0.20f), Clay.Egg(-0.03f, -0.03f, 0.09f, 0.15f, 0.14f, 0.13f), Clay.Egg(-0.03f, -0.03f, -0.09f, 0.15f, 0.14f, 0.13f));
        var body = new Tailor.Trunk([(0, 0.165f), (0.3f, 0.165f), (0.65f, 0.190f), (0.88f, 0.150f), (1, 0.090f)], [(0, 0.205f), (0.3f, 0.215f), (0.70f, 0.285f), (0.88f, 0.235f), (1, 0.100f)], -0.10f, 0.72f, 0.012f);
        Tailor.Wear(r, shirt, body, 0.004f, folds: 0.008f); Tube(r.Chest, flesh, 0.02f, 0.66f, 0, 0.080f, 0.24f);
        for (int i = 0; i < 5; i++) { var q = body.At(0, 0.80f - i * 0.155f, 0.012f); Ball(r.Chest, steel, q.X, q.Y, q.Z, 0.008f, 0.014f, 0.014f); }
        foreach (int s in Both) Sculptor.Blob(r.Chest, collar, 0.03f, 0.016f, Clay.Roll(new(0.09f, 0.62f, 0.07f * s), new(0.185f, 0.50f, 0.115f * s), 0.050f, 0.020f), Clay.Roll(new(0.09f, 0.62f, 0.07f * s), new(-0.06f, 0.66f, 0.09f * s), 0.046f, 0.040f));
        Sculptor.Pipe(r.Chest, steel, Enumerable.Range(0, 25).Select(i => { float a = (i / 12f - 1) * 1.05f; return body.At(a, 0.90f - 0.26f * MathF.Pow(MathF.Cos(a * 1.45f) * 0.5f + 0.5f, 1.2f), 0.024f); }).ToArray(), _ => 0.012f, rings: 60);
        // The cape: a gathered yoke, and a long back that swings, red inside
        Tailor.Surface(r.Chest, cape, (a, v) => { float c = MathF.Cos(a), s = MathF.Sin(a), k = MathF.Pow(v, 0.9f), pleat = 0.012f * k * MathF.Sin(a * 17); return new((0.105f + 0.115f * k + pleat) * c - 0.02f, 0.655f - 0.03f * v - k * (0.17f + 0.07f * MathF.Abs(s)) * (0.25f + 0.75f * v), (0.110f + 0.275f * MathF.Pow(v, 0.62f) + pleat) * s); }, 0, 1, 0.70f, MathF.Tau - 0.70f, round: 90, rows: 16);
        var back = Caped(r, -0.02f, 0.50f); foreach (var (mat, inn) in new[] { (cape, 0f), (red, 0.014f) }) Tailor.Surface(back, mat, (a, v) => { float u = (a - 1.75f) / (MathF.Tau - 3.5f), pleat = (0.004f + 0.026f * v) * MathF.Sin(u * 40), wide = 0.31f * (1 + 0.40f * v); return new(-0.19f - 0.10f * v - 0.05f * MathF.Sin(MathF.PI * u) + pleat + inn, 0.02f - 0.86f * v - 0.012f * MathF.Sin(u * 21) * v, wide * MathF.Cos(MathF.PI * u) * (1 - inn)); }, 0, 1, 1.75f, MathF.Tau - 1.75f, round: 80, rows: 22);
        // Harness, clips and chalk bag
        Sculptor.Pipe(r.Hips, web, Enumerable.Range(0, 33).Select(i => { float a = i * MathF.Tau / 32; return new Vector3(MathF.Cos(a) * 0.180f - 0.01f, 0.09f, MathF.Sin(a) * 0.212f); }).ToArray(), _ => 0.030f, rings: 48); Box(r.Hips, steel, 0.185f, 0.09f, 0, 0.03f, 0.055f, 0.065f); int clip = 0; foreach (var hue in new[] { "3f7fd0", "e0a02e", "3aa06a", "d5dde6" }) { int s = clip % 2 == 0 ? 1 : -1; Ring(r.Hips, r.M(hue, 0.010f), clip < 2 ? 0.06f : -0.03f, 0.015f, 0.225f * s, 0.042f, 0.012f, 80, 0, 0); clip++; }
        Cone(r.Hips, r.M("2f6f9e"), -0.235f, 0, 0, 0.060f, 0.070f, 0.15f); Ring(r.Hips, chalk, -0.235f, 0.080f, 0, 0.058f, 0.018f);
        r.Sculpt("marcus", 0.045f, 0.066f);
        r.Arms(shirt, collar, flesh, 0.074f, 0.060f, 0.105f, 0.1f, 1.92f, 0.014f, 0.010f);
        r.LegPair(trousers, trousers, boot, 0.092f, 0.072f, 0.160f, 0.095f, 0.108f, 0.15f, 1.93f, 0.010f, 0.011f, sole); foreach (int o in new[] { 4, 6 }) Ring(r.J[o], web, 0, -0.10f, 0, 0.112f, 0.024f, 0, 0, 10);
        foreach (int o in new[] { 5, 7 }) for (int i = 0; i < 3; i++) Box(r.J[o], web, 0.085f + i * 0.035f, -r.Shin + 0.125f - i * 0.018f, 0, 0.014f, 0.014f, 0.085f, 0, 0, -24);
        return r;
    }

    // ---------------------------------------------------------------- Ethan

    static Rig EthanReal(int skin)
    {
        var r = new Rig(skin) { Look = Style.Lifelike, Thigh = 0.38f, Shin = 0.40f, Upper = 0.32f, Fore = 0.30f, Size = 0.92f, Stars = 2.20f, Swoosh = new(1, 0.25f, 0.22f), Stretch = false };
        r.Joints(0.12f, 0.03f, 0.69f, 0.430f, 0.272f, 0.118f); r.Painted("ethan", 0.81f, 0.040f, 0.050f, new("ff9a8a")); return r;
    }

    static Rig Ethan(int skin)
    {
        // A black fleece onesie with a big white belly, unzipped at the neck, and red driving shoes
        var r = new Rig(skin) { Look = Style.Kit, Thigh = 0.38f, Shin = 0.40f, Upper = 0.32f, Fore = 0.30f, Size = 0.84f, Stars = 2.20f, Swoosh = new(1, 0.25f, 0.22f), Stretch = false };
        var flesh = r.M("f4c6aa"); var fleece = r.M("2f2f3a"); var cuff = r.M("1f1f27", 0.012f); var white = r.M("f2f0ea"); var tee = r.M("ffffff"); var zip = r.M("c3cad4", 0.008f); var shoe = r.Cloth("d01c26"); var sole = r.M("f6f3ea", 0.012f);
        r.Joints(0.12f, 0.03f, 0.72f, 0.49f, 0.33f, 0.125f);
        Sculptor.Blob(r.Hips, fleece, 0.12f, 0.03f, Clay.Egg(0, 0.05f, 0, 0.200f, 0.16f, 0.235f), Clay.Egg(-0.03f, -0.04f, 0.09f, 0.170f, 0.15f, 0.145f), Clay.Egg(-0.03f, -0.04f, -0.09f, 0.170f, 0.15f, 0.145f));
        var body = new Tailor.Trunk([(0, 0.215f), (0.3f, 0.228f), (0.65f, 0.215f), (0.88f, 0.155f), (1, 0.092f)], [(0, 0.245f), (0.3f, 0.262f), (0.70f, 0.300f), (0.88f, 0.245f), (1, 0.105f)], -0.12f, 0.74f, 0.012f);
        Tailor.Wear(r, fleece, body, 0.006f, folds: 0.012f); Tube(r.Chest, flesh, 0.02f, 0.65f, 0, 0.088f, 0.24f);
        // The belly, and the shirt showing in the open neck
        Tailor.Surface(r.Chest, white, (a, v) => { float t = v * 0.98f, g = a; return body.At(MathF.Sin(g) * t * 0.72f, 0.36f + MathF.Cos(g) * t * 0.33f, 0.016f); }, 0.001f, 1, round: 48, rows: 14);
        Tailor.Surface(r.Chest, tee, (a, v) => body.At(a * 0.46f * v, 0.70f + 0.29f * v, 0.017f), 0.001f, 1, -1, 1, round: 14, rows: 12); foreach (int s in Both) Sculptor.Pipe(r.Chest, zip, Enumerable.Range(0, 9).Select(i => body.At(0.47f * s * i / 8f, 0.695f + 0.295f * i / 8f, 0.022f)).ToArray(), _ => 0.010f); Sculptor.Pipe(r.Chest, zip, Enumerable.Range(0, 9).Select(i => body.At(0, 0.03f + 0.665f * i / 8f, 0.022f)).ToArray(), _ => 0.009f); var pull = body.At(0, 0.655f, 0.030f); Ball(r.Chest, zip, pull.X, pull.Y, 0, 0.010f, 0.036f, 0.014f);
        Sculptor.Blob(r.Chest, fleece, 0.07f, 0.024f, Clay.Roll(new(0.10f, 0.545f, 0.115f), new(-0.10f, 0.63f, 0.150f), 0.050f, 0.072f), Clay.Roll(new(0.10f, 0.545f, -0.115f), new(-0.10f, 0.63f, -0.150f), 0.050f, 0.072f), Clay.Roll(new(-0.13f, 0.63f, 0.12f), new(-0.13f, 0.63f, -0.12f), 0.085f, 0.085f), Clay.Egg(-0.21f, 0.52f, 0, 0.09f, 0.13f, 0.14f));
        r.Sculpt("ethan", 0.047f, 0.064f);
        r.Arms(fleece, cuff, flesh, 0.088f, 0.072f, 0.110f, 0.1f, 1.90f, 0.022f, 0.013f);
        r.LegPair(fleece, cuff, shoe, 0.112f, 0.090f, 0.165f, 0.095f, 0.112f, 0.15f, 1.85f, 0.022f, 0.014f, sole);
        return r;
    }

    // ---------------------------------------------------------------- Hannah

    static Rig HannahReal(int skin)
    {
        var r = new Rig(skin) { Look = Style.Lifelike, Thigh = 0.37f, Shin = 0.38f, Upper = 0.29f, Fore = 0.27f, Size = 0.90f, Stars = 2.15f, Swoosh = new(1, 0.35f, 0.66f), Stretch = false };
        r.Joints(0.11f, 0.028f, 0.595f, 0.400f, 0.198f, 0.092f); r.Parts["skirt"] = Hung(r, 0.20f, 0.16f); r.Painted("hannah", 0.78f, 0.040f, 0.052f, new("ff8ac4")); NoHairShadow(r); return r;
    }

    /// Long hair close to a forehead would leave it blotchy with its own shadow
    static void NoHairShadow(Rig r) { foreach (var h in r.Head.GetChildren().OfType<MeshInstance3D>()) if (((string)h.Name).Contains("__hair__")) h.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }

    /// Cloth hung from the hips that is pushed out by whichever leg is under it. deep is how far it falls, wide how far the hem stands out at rest.
    static Node3D Hung(Rig r, float deep, float wide)
    {
        var cloth = Group(r.Hips); float ahead = 0, behind = 0;
        r.Extras.Add(_ =>
        {
            float f = 0, b = 0; foreach (int o in new[] { 4, 6 }) { var thigh = r.J[o].Transform.Basis.Orthonormalized(); var knee = thigh * new Vector3(0, -r.Thigh, 0); var foot = knee + thigh * (r.J[o + 1].Transform.Basis.Orthonormalized() * new Vector3(0, -r.Shin, 0)); float x = deep <= r.Thigh || knee.Y > -0.05f ? knee.X * deep / MathF.Max(0.12f, MathF.Min(r.Thigh, -knee.Y)) : Mathf.Lerp(knee.X, foot.X, Math.Clamp((-deep - knee.Y) / MathF.Min(-0.05f, foot.Y - knee.Y), 0, 1)); f = MathF.Max(f, x + 0.13f); b = MathF.Max(b, 0.13f - x); if (deep > r.Thigh) { f = MathF.Max(f, (knee.X + 0.13f) * 1.25f); b = MathF.Max(b, 0.13f - foot.X); } }
            f = Math.Clamp(f - wide, 0, 0.42f); b = Math.Clamp(b - wide, 0, 0.42f); ahead += (f - ahead) * (f > ahead ? 1 : 0.25f); behind += (b - behind) * (b > behind ? 1 : 0.25f);
            cloth.Basis = new(new Vector3(1 + (ahead + behind) * 0.5f / wide, 0, 0), new Vector3(-(ahead - behind) * 0.5f / deep, 1, 0), new Vector3(0, 0, 1));
        }); return cloth;
    }

    /// A skirt hung from the hips: how wide at the top and the hem, and how far it falls.
    static void Skirt(Rig r, Material m, float top, float low, float x0, float z0, float x1, float z1, int pleats, float deep) => Tailor.Surface(Hung(r, -low, x1), m, (a, v) => { float k = MathF.Pow(v, 0.8f), p = 1 + deep * k * MathF.Sin(a * pleats); return new((x0 + (x1 - x0) * k) * p * MathF.Cos(a) - 0.008f, top + (low - top) * v, (z0 + (z1 - z0) * k) * p * MathF.Sin(a)); }, 0, 1, round: 90, rows: 14);

    static Rig Hannah(int skin)
    {
        // A black sequin tunic, leggings, big boots, and hair down past her elbows
        var r = new Rig(skin) { Look = Style.Tabloid, Thigh = 0.34f, Shin = 0.35f, Upper = 0.28f, Fore = 0.26f, Size = 0.84f, Stars = 2.15f, Swoosh = new(1, 0.35f, 0.66f), Stretch = false };
        var flesh = r.M("f6cdb6"); var top = r.Cloth("2a2538"); var legs = r.M("2b2934"); var boot = r.M("26232e"); var sole = r.M("121117", 0.012f); var spark = r.M("d9d2ff", 0); var tie = r.M("141219", 0.010f);
        r.Joints(0.11f, 0.03f, 0.64f, 0.43f, 0.245f, 0.10f);
        Sculptor.Blob(r.Hips, legs, 0.10f, 0.026f, Clay.Egg(-0.01f, 0.04f, 0, 0.140f, 0.12f, 0.170f), Clay.Egg(-0.01f, -0.04f, 0.08f, 0.120f, 0.12f, 0.100f), Clay.Egg(-0.01f, -0.04f, -0.08f, 0.120f, 0.12f, 0.100f));
        var body = new Tailor.Trunk([(0, 0.150f), (0.28f, 0.130f), (0.62f, 0.158f), (0.86f, 0.122f), (1, 0.078f)], [(0, 0.190f), (0.28f, 0.166f), (0.66f, 0.218f), (0.86f, 0.190f), (1, 0.088f)], -0.10f, 0.64f, 0.012f); Tailor.Wear(r, top, body, 0.004f, folds: 0.004f); Skirt(r, top, 0.06f, -0.20f, 0.145f, 0.185f, 0.205f, 0.250f, 13, 0.05f); Tube(r.Chest, flesh, 0.02f, 0.58f, 0, 0.066f, 0.20f);
        for (int i = 0; i < 90; i++) { float a = i * 2.39996f, t = 0.05f + 0.86f * (i * 0.7548777f % 1); var q = body.At(MathF.IEEERemainder(a, MathF.Tau), t, 0.010f); Ball(r.Chest, spark, q.X, q.Y, q.Z, 0.010f, 0.010f, 0.010f); }
        r.Sculpt("hannah", 0.046f, 0.066f); r.Arms(top, top, flesh, 0.064f, 0.050f, 0.094f, 0.05f, 1.94f, 0.014f, 0.008f); Ring(r.J[1], tie, 0, -r.Fore + 0.02f, 0, 0.056f, 0.014f);
        r.LegPair(legs, boot, boot, 0.080f, 0.070f, 0.158f, 0.092f, 0.108f, 0.12f, 1.93f, 0.006f, 0.008f, sole); return r;
    }

    // ---------------------------------------------------------------- Dan

    static Rig DanReal(int skin)
    {
        var r = new Rig(skin) { Look = Style.Lifelike, Thigh = 0.41f, Shin = 0.42f, Upper = 0.34f, Fore = 0.32f, Size = 0.92f, Stars = 2.35f, Swoosh = new(0.86f, 0.90f, 0.55f), Stretch = false };
        r.Joints(0.12f, 0.03f, 0.70f, 0.446f, 0.290f, 0.118f); r.Parts["cape"] = Caped(r, 0, 0.44f); r.Painted("dan", 0.80f, 0.040f, 0.052f, new("c9d27a")); return r;
    }

    static Rig Dan(int skin)
    {
        // The widest shoulders in the game under a ribbed jumper, a chain, and a black cloak
        var r = new Rig(skin) { Look = Style.Armour, Thigh = 0.39f, Shin = 0.40f, Upper = 0.33f, Fore = 0.31f, Size = 0.87f, Stars = 2.35f, Swoosh = new(0.86f, 0.90f, 0.55f), Stretch = false };
        var flesh = r.M("f2c0a2"); var wool = r.M("3c4150"); var rib = r.M("2f333f", 0.010f); var tee = r.M("f4f2ec"); var chain = r.M("dfe4e8", 0.008f); var cloak = r.Cloth("131218", 0); var inside = r.M("2a2634", 0); var trousers = r.M("2b2e3a"); var shoe = r.M("24232b"); var sole = r.M("e9e5da", 0.012f);
        r.Joints(0.12f, 0.03f, 0.74f, 0.50f, 0.36f, 0.13f);
        Sculptor.Blob(r.Hips, trousers, 0.12f, 0.03f, Clay.Egg(0, 0.05f, 0, 0.195f, 0.15f, 0.235f), Clay.Egg(-0.02f, -0.03f, 0.10f, 0.165f, 0.15f, 0.140f), Clay.Egg(-0.02f, -0.03f, -0.10f, 0.165f, 0.15f, 0.140f));
        var body = new Tailor.Trunk([(0, 0.200f), (0.3f, 0.205f), (0.65f, 0.235f), (0.88f, 0.175f), (1, 0.100f)], [(0, 0.240f), (0.3f, 0.255f), (0.70f, 0.345f), (0.88f, 0.290f), (1, 0.115f)], -0.10f, 0.74f, 0.012f); Tailor.Wear(r, wool, body, 0.006f, folds: 0.008f); Tube(r.Chest, flesh, 0.02f, 0.67f, 0, 0.096f, 0.24f);
        for (int i = 0; i < 26; i++) { float a = MathF.Tau * (i + 0.5f) / 26; Sculptor.Pipe(r.Chest, rib, Enumerable.Range(0, 9).Select(k => body.At(MathF.IEEERemainder(a, MathF.Tau), 0.02f + 0.10f * k, 0.006f)).ToArray(), _ => 0.006f, rings: 12); }
        Tailor.Surface(r.Chest, tee, (a, v) => body.At(a, 0.955f + 0.040f * v, 0.014f), 0, 1, rows: 4);
        Sculptor.Pipe(r.Chest, chain, Enumerable.Range(0, 25).Select(i => { float a = (i / 12f - 1) * 1.15f; return body.At(a, 0.95f - 0.17f * MathF.Pow(MathF.Cos(a * 1.3f) * 0.5f + 0.5f, 1.2f), 0.026f); }).ToArray(), _ => 0.016f, rings: 60);
        Tailor.Surface(r.Chest, cloak, (a, v) => { float c = MathF.Cos(a), s = MathF.Sin(a), k = MathF.Pow(v, 0.9f), pleat = 0.012f * k * MathF.Sin(a * 15); return new((0.120f + 0.130f * k + pleat) * c - 0.02f, 0.675f - 0.03f * v - k * (0.15f + 0.07f * MathF.Abs(s)) * (0.25f + 0.75f * v), (0.125f + 0.325f * MathF.Pow(v, 0.62f) + pleat) * s); }, 0, 1, 0.86f, MathF.Tau - 0.86f, round: 90, rows: 16);
        Sculptor.Blob(r.Chest, cloak, 0.07f, 0.026f, Clay.Roll(new(0.08f, 0.600f, 0.135f), new(-0.12f, 0.665f, 0.160f), 0.046f, 0.070f), Clay.Roll(new(0.08f, 0.600f, -0.135f), new(-0.12f, 0.665f, -0.160f), 0.046f, 0.070f), Clay.Roll(new(-0.15f, 0.655f, 0.13f), new(-0.15f, 0.655f, -0.13f), 0.085f, 0.085f), Clay.Egg(-0.24f, 0.53f, 0, 0.08f, 0.14f, 0.15f));
        var back = Caped(r, -0.02f, 0.50f); foreach (var (mat, inn) in new[] { (cloak, 0f), (inside, 0.014f) }) Tailor.Surface(back, mat, (a, v) => { float u = (a - 1.75f) / (MathF.Tau - 3.5f), pleat = (0.004f + 0.026f * v) * MathF.Sin(u * 36), wide = 0.36f * (1 + 0.32f * v); return new(-0.23f - 0.10f * v - 0.05f * MathF.Sin(MathF.PI * u) + pleat + inn, 0.02f - 0.90f * v, wide * MathF.Cos(MathF.PI * u) * (1 - inn)); }, 0, 1, 1.75f, MathF.Tau - 1.75f, round: 80, rows: 22);
        r.Sculpt("dan", 0.046f, 0.070f); r.Arms(wool, rib, flesh, 0.098f, 0.080f, 0.122f, 0.15f, 1.92f, 0.018f, 0.012f); r.LegPair(trousers, trousers, shoe, 0.116f, 0.092f, 0.176f, 0.098f, 0.120f, 0.18f, 1.93f, 0.012f, 0.012f, sole); return r;
    }

    // ---------------------------------------------------------------- Amelia

    static Rig AmeliaReal(int skin)
    {
        var r = new Rig(skin) { Look = Style.Lifelike, Thigh = 0.38f, Shin = 0.39f, Upper = 0.29f, Fore = 0.27f, Size = 0.90f, Stars = 2.20f, Swoosh = new(0.56f, 1, 0.70f), Stretch = false };
        r.Joints(0.11f, 0.028f, 0.595f, 0.400f, 0.200f, 0.094f); r.Parts["skirt"] = Hung(r, 0.27f, 0.20f); r.Painted("amelia", 0.78f, 0.040f, 0.056f, new("ff9aa8")); NoHairShadow(r); return r;
    }

    static Rig Amelia(int skin)
    {
        // A burgundy velvet dress, a paper crown out of a cracker, a gold flower, and a cream bag with a fork in it
        var r = new Rig(skin) { Look = Style.Graph, Thigh = 0.35f, Shin = 0.36f, Upper = 0.28f, Fore = 0.26f, Size = 0.84f, Stars = 2.20f, Swoosh = new(0.56f, 1, 0.70f), Stretch = false };
        var flesh = r.M("f3c5a6"); var velvet = r.Cloth("8c1a3a"); var deep = r.M("a82a4c"); var tights = r.M("2d2b36"); var boot = r.M("4a2a2c"); var sole = r.M("1c1416", 0.012f); var gold = r.M("f0c04e", 0.008f); var cream = r.M("f2e6cc"); var tan = r.M("dcc9a4"); var paper = r.M("e02434", 0.003f);
        r.Joints(0.11f, 0.03f, 0.64f, 0.43f, 0.245f, 0.10f);
        Sculptor.Blob(r.Hips, tights, 0.10f, 0.026f, Clay.Egg(-0.01f, 0.04f, 0, 0.140f, 0.12f, 0.170f), Clay.Egg(-0.01f, -0.04f, 0.08f, 0.120f, 0.12f, 0.100f), Clay.Egg(-0.01f, -0.04f, -0.08f, 0.120f, 0.12f, 0.100f));
        var body = new Tailor.Trunk([(0, 0.150f), (0.28f, 0.130f), (0.62f, 0.158f), (0.86f, 0.122f), (1, 0.078f)], [(0, 0.190f), (0.28f, 0.166f), (0.66f, 0.218f), (0.86f, 0.190f), (1, 0.088f)], -0.10f, 0.64f, 0.012f); Tailor.Wear(r, velvet, body, 0.004f, to: 0.95f, folds: 0.008f); Skirt(r, velvet, 0.06f, -0.27f, 0.145f, 0.185f, 0.245f, 0.290f, 11, 0.09f); Tube(r.Chest, flesh, 0.02f, 0.58f, 0, 0.066f, 0.20f);
        Tailor.Surface(r.Chest, deep, (a, v) => { var q = body.At(a, 0.93f - 0.15f * v, 0.014f + 0.030f * MathF.Pow(v, 0.7f)); return new(q.X, q.Y - 0.012f * MathF.Cos(a), q.Z); }, 0, 1, round: 60, rows: 8);
        Sculptor.Pipe(r.Chest, gold, Enumerable.Range(0, 25).Select(i => { float a = (i / 12f - 1) * 1.2f; return body.At(a, 0.95f - 0.34f * MathF.Pow(MathF.Cos(a * 1.25f) * 0.5f + 0.5f, 1.2f), 0.046f - 0.014f * MathF.Abs(a)); }).ToArray(), _ => 0.006f, rings: 60); var drop = body.At(0, 0.585f, 0.052f); for (int i = 0; i < 6; i++) { float a = i * MathF.Tau / 6; Ball(r.Chest, gold, drop.X, drop.Y + 0.026f * MathF.Sin(a), 0.026f * MathF.Cos(a), 0.010f, 0.017f, 0.017f); } Ball(r.Chest, r.M("fff6d8", 0), drop.X + 0.008f, drop.Y, 0, 0.010f, 0.014f, 0.014f);
        foreach (int s in Both) Sculptor.Pipe(r.Chest, cream, [new(-0.02f, 0.55f, 0.135f), new((s > 0 ? 0.125f : -0.145f), 0.45f, 0.090f), new(0.182f * s, 0.28f, 0.0f), new(0.160f * s, 0.10f, -0.115f), new(0.07f * s, -0.02f, -0.235f), new(0, -0.05f, -0.255f)], _ => 0.014f, rings: 40);
        Sculptor.Blob(r.Chest, cream, 0.03f, 0.018f, Clay.Block(0.005f, -0.125f, -0.275f, 0.100f, 0.070f, 0.040f, 0.03f)); Sculptor.Blob(r.Chest, tan, 0.03f, 0.018f, Clay.Block(0.005f, -0.090f, -0.279f, 0.104f, 0.036f, 0.044f, 0.02f)); Ball(r.Chest, gold, 0.005f, -0.122f, -0.325f, 0.014f, 0.014f, 0.010f);
        r.Sculpt("amelia", 0.046f, 0.070f);
        Tailor.Surface(r.Head, paper, (a, v) => { float u = a / MathF.Tau + 0.5f, t = MathF.Abs(u * 7 % 1 * 2 - 1), h = v * (0.060f + 0.075f * t), k = 1 + 0.10f * v, x = 0.190f * k * MathF.Cos(a), z = 0.182f * k * MathF.Sin(a); return new(x * 0.990f - h * 0.139f - 0.030f, 0.372f + x * 0.139f + h * 0.990f, z); }, 0, 1, round: 112, rows: 5);
        r.Arms(velvet, velvet, flesh, 0.066f, 0.052f, 0.094f, 0.05f, 1.94f, 0.014f, 0.010f); r.LegPair(tights, boot, boot, 0.080f, 0.070f, 0.156f, 0.090f, 0.106f, 0.12f, 1.93f, 0.006f, 0.008f, sole); return r;
    }

    // ---------------------------------------------------------------- Alex

    static Rig AlexReal(int skin)
    {
        var r = new Rig(skin) { Look = Style.Lifelike, Thigh = 0.40f, Shin = 0.41f, Upper = 0.32f, Fore = 0.30f, Size = 0.895f, Stars = 2.25f, Swoosh = new(0.36f, 0.95f, 0.77f), Stretch = false };
        r.Joints(0.12f, 0.03f, 0.69f, 0.425f, 0.262f, 0.115f); r.Painted("alex", 0.80f, 0.040f, 0.055f, new("7ff5d2")); return r;
    }

    static Rig Alex(int skin)
    {
        // A lilac T-shirt two sizes too big, its pocket coming off, a silver chain and watch, black trousers and skate shoes
        var r = new Rig(skin) { Look = Style.Noir, Thigh = 0.38f, Shin = 0.39f, Upper = 0.31f, Fore = 0.29f, Size = 0.835f, Stars = 2.25f, Swoosh = new(0.36f, 0.95f, 0.77f), Stretch = false };
        var flesh = r.M("eebb95"); var tee = r.Cloth("cdb9e0"); var seam = r.M("9c87b5", 0.008f); var trousers = r.M("2a2b34"); var shoe = r.M("1f7a6c"); var sole = r.M("f1e8d4", 0.012f); var silver = r.M("e3e8ee", 0.008f); var dial = r.M("1a2230", 0); var thread = r.M("c22b33", 0);
        r.Joints(0.12f, 0.03f, 0.72f, 0.48f, 0.300f, 0.115f); Sculptor.Blob(r.Hips, trousers, 0.12f, 0.03f, Clay.Egg(0, 0.05f, 0, 0.158f, 0.13f, 0.192f), Clay.Egg(-0.02f, -0.03f, 0.09f, 0.138f, 0.13f, 0.122f), Clay.Egg(-0.02f, -0.03f, -0.09f, 0.138f, 0.13f, 0.122f));
        var body = new Tailor.Trunk([(0, 0.212f), (0.3f, 0.200f), (0.65f, 0.200f), (0.88f, 0.150f), (1, 0.090f)], [(0, 0.262f), (0.3f, 0.250f), (0.72f, 0.285f), (0.88f, 0.238f), (1, 0.100f)], -0.17f, 0.71f, 0.014f); Tailor.Wear(r, tee, body, 0.006f, folds: 0.014f); Tube(r.Chest, flesh, 0.02f, 0.65f, 0, 0.082f, 0.24f);
        Vector3[] loop(float v, float fat) => Enumerable.Range(0, 41).Select(i => body.At(MathF.IEEERemainder(i * MathF.Tau / 40, MathF.Tau), v, fat)).ToArray(); Sculptor.Pipe(r.Chest, seam, loop(0.965f, 0.014f), _ => 0.020f, rings: 64); Sculptor.Pipe(r.Chest, seam, loop(0.012f, 0.010f), _ => 0.012f, rings: 64);
        Tailor.Surface(r.Chest, seam, (a, v) => body.At(-(0.62f + 0.26f * a), 0.46f + 0.19f * v - 0.05f * v * MathF.Max(0, a), 0.022f + 0.030f * v * MathF.Max(0, a)), 0, 1, -1, 1, 12, 10);
        for (int i = 0; i < 30; i++) { float a = (i + 0.5f) * MathF.Tau / 30; var q = new Vector3(0.015f + 0.108f * MathF.Cos(a), 0.610f - 0.026f * MathF.Cos(a), 0.108f * MathF.Sin(a)); Ball(r.Chest, silver, q.X, q.Y, q.Z, 0.013f, 0.012f, 0.017f, 0, -Mathf.RadToDeg(a), 20); }
        r.Sculpt("alex", 0.047f, 0.066f); r.Arms(tee, flesh, flesh, 0.072f, 0.064f, 0.108f, 0.25f, 0.96f, 0.052f, 0.014f); r.LegPair(trousers, trousers, shoe, 0.100f, 0.082f, 0.166f, 0.088f, 0.116f, 0.15f, 1.92f, 0.014f, 0.012f, sole);
        var wrist = r.J[3]; for (int i = 0; i < 14; i++) { float a = i * MathF.Tau / 14; Ball(wrist, silver, 0.072f * MathF.Cos(a), -r.Fore + 0.045f, 0.072f * MathF.Sin(a), 0.016f, 0.019f, 0.016f); } Ball(wrist, silver, 0, -r.Fore + 0.045f, -0.080f, 0.036f, 0.036f, 0.014f); Ball(wrist, dial, 0, -r.Fore + 0.045f, -0.088f, 0.026f, 0.026f, 0.010f); Ring(wrist, thread, 0, -r.Fore + 0.085f, 0, 0.070f, 0.006f); return r;
    }

    // ---------------------------------------------------------------- Kieran

    static Rig KieranReal(int skin)
    {
        var r = new Rig(skin) { Look = Style.Lifelike, Thigh = 0.40f, Shin = 0.41f, Upper = 0.32f, Fore = 0.30f, Size = 0.90f, Stars = 2.25f, Swoosh = new(0.65f, 0.48f, 1), Stretch = false };
        r.Joints(0.12f, 0.03f, 0.69f, 0.430f, 0.256f, 0.110f); r.Parts["skirt"] = Hung(r, 0.56f, 0.23f); r.Painted("kieran", 0.80f, 0.040f, 0.060f, new("b48cff")); return r;
    }

    static Rig Kieran(int skin)
    {
        // A brown hooded robe tied with rope, a black T-shirt under it, and trainers under that
        var r = new Rig(skin) { Look = Style.Brush, Thigh = 0.38f, Shin = 0.39f, Upper = 0.31f, Fore = 0.29f, Size = 0.84f, Stars = 2.25f, Swoosh = new(0.65f, 0.48f, 1), Stretch = false };
        var flesh = r.M("f2c0a4"); var robe = r.Cloth("7d4d33"); var dark = r.M("5f3926"); var tee = r.M("201d28"); var rope = r.M("d9bd84", 0.010f); var trousers = r.M("2c2935"); var shoe = r.M("211f29"); var sole = r.M("ece7db", 0.012f);
        r.Joints(0.12f, 0.03f, 0.72f, 0.48f, 0.305f, 0.115f); Sculptor.Blob(r.Hips, trousers, 0.12f, 0.03f, Clay.Egg(0, 0.05f, 0, 0.160f, 0.13f, 0.195f), Clay.Egg(-0.02f, -0.03f, 0.09f, 0.135f, 0.13f, 0.120f), Clay.Egg(-0.02f, -0.03f, -0.09f, 0.135f, 0.13f, 0.120f));
        var body = new Tailor.Trunk([(0, 0.195f), (0.3f, 0.185f), (0.65f, 0.200f), (0.88f, 0.155f), (1, 0.092f)], [(0, 0.230f), (0.3f, 0.225f), (0.70f, 0.285f), (0.88f, 0.240f), (1, 0.102f)], -0.10f, 0.72f, 0.012f); Tailor.Wear(r, robe, body, 0.006f, folds: 0.012f); Skirt(r, robe, 0.07f, -0.52f, 0.185f, 0.225f, 0.275f, 0.315f, 9, 0.08f); Tube(r.Chest, flesh, 0.02f, 0.65f, 0, 0.084f, 0.24f);
        Tailor.Surface(r.Chest, tee, (a, v) => body.At(a * 0.50f * v, 0.72f + 0.27f * v, 0.016f), 0.001f, 1, -1, 1, round: 14, rows: 12);
        Sculptor.Blob(r.Chest, robe, 0.06f, 0.024f, Clay.Roll(new(0.17f, 0.46f, 0.06f), new(0.06f, 0.60f, 0.150f), 0.044f, 0.066f), Clay.Roll(new(0.17f, 0.46f, -0.06f), new(0.06f, 0.60f, -0.150f), 0.044f, 0.066f), Clay.Roll(new(0.06f, 0.60f, 0.150f), new(-0.13f, 0.66f, 0.140f), 0.066f, 0.085f), Clay.Roll(new(0.06f, 0.60f, -0.150f), new(-0.13f, 0.66f, -0.140f), 0.066f, 0.085f), Clay.Roll(new(-0.15f, 0.66f, 0.13f), new(-0.15f, 0.66f, -0.13f), 0.090f, 0.090f), Clay.Egg(-0.23f, 0.52f, 0, 0.09f, 0.16f, 0.15f));
        foreach (float y in new[] { 0.030f, 0.055f }) Sculptor.Pipe(r.Chest, rope, Enumerable.Range(0, 33).Select(i => body.At(MathF.IEEERemainder(i * MathF.Tau / 32, MathF.Tau), y, 0.022f)).ToArray(), _ => 0.017f, rings: 64); var knot = body.At(0.2f, 0.04f, 0.035f); Ball(r.Chest, rope, knot.X, knot.Y, knot.Z, 0.030f, 0.030f, 0.030f); foreach (float z in new[] { 0.02f, 0.06f }) { Sculptor.Pipe(r.Chest, rope, [knot, new(0.255f, -0.16f, z), new(0.262f, -0.30f + z, z)], _ => 0.015f); Ball(r.Chest, rope, 0.262f, -0.31f + z, z, 0.024f, 0.034f, 0.024f); }
        r.Sculpt("kieran", 0.047f, 0.082f); r.Arms(robe, robe, flesh, 0.088f, 0.090f, 0.108f, 0.1f, 1.90f, 0.026f, 0.014f); r.LegPair(trousers, trousers, shoe, 0.096f, 0.078f, 0.164f, 0.094f, 0.110f, 0.15f, 1.92f, 0.010f, 0.010f, sole); return r;
    }
}
