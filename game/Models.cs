using Godot;
using static StanleyCup.Rig;

namespace StanleyCup;

/// The twelve fighters, built from simple shapes on the shared rig.
public static class Models
{
    public static Rig Build(string id, int skin) => id switch
    {
        "cal" => Cal(skin), "foxy" => Foxy(skin), "freddy" => Freddy(skin), "mr_pog" => Pog(skin), "gantry" => Gantry(skin), "glug" => Glug(skin),
        "gog" => Gog(skin), "arun" => Arun(skin), "luc" => Luc(skin), "james" => James(skin), "kettle" => Kettle(skin), _ => Tom(skin),
    };

    static readonly int[] Both = [-1, 1];

    // ---------------------------------------------------------------- Perfect Tom

    static Rig Tom(int skin)
    {
        var r = new Rig(skin) { Look = Style.Oils };
        var flesh = r.M("f3bd9b"); var hair = r.M("ffd23f"); var shirt = r.Cloth("f7f0d6", 0.022f, "7fa0d2", -10); var gilet = r.Cloth("5d6b2f"); var trousers = r.M("6d5138");
        var boot = r.M("4a2f1f"); var mud = r.M("8a6a3f", 0); var steel = r.M("9fb6cc"); var edge = r.M("ffffff", 0); var dark = r.M("3a2a22", 0.012f); var belt = r.M("3b2a1c"); var blush = r.M("f58a7c", 0);
        r.Joints(0.12f, 0.03f, 0.72f, 0.50f, 0.37f, 0.125f);
        Sculptor.Blob(r.Hips, trousers, 0.12f, 0.03f, Clay.Egg(-0.01f, 0.06f, 0, 0.19f, 0.14f, 0.235f), Clay.Egg(-0.04f, -0.03f, 0.10f, 0.165f, 0.14f, 0.14f), Clay.Egg(-0.04f, -0.03f, -0.10f, 0.165f, 0.14f, 0.14f));
        var body = new Tailor.Trunk([(0, 0.172f), (0.3f, 0.180f), (0.7f, 0.205f), (0.9f, 0.150f), (1, 0.095f)], [(0, 0.215f), (0.3f, 0.225f), (0.76f, 0.335f), (0.9f, 0.235f), (1, 0.105f)], -0.02f, 0.66f, 0.03f);
        Tailor.Wear(r, shirt, body);
        Tailor.Surface(r.Chest, belt, (a, v) => body.At(a, 0.02f, 0.022f) + new Vector3(0, v * 0.06f - 0.03f, 0), 0, 1, rows: 2); Sculptor.Blob(r.Chest, r.M("e8c257", 0.01f), 0.02f, 0.012f, Clay.Block(0.205f, -0.005f, 0, 0.012f, 0.036f, 0.044f, 0.01f));
        // Waxed gilet, open down the front so the checked shirt shows, with a cord collar and flap pockets
        float Open(float v) => 0.30f + 0.25f * MathF.Max(0, v - 0.5f);
        Tailor.Wear(r, gilet, body, 0.030f, -0.10f, 0.97f, Open, 0.008f);
        foreach (int s in Both)
        {
            Tailor.Surface(r.Chest, belt, (t, v) => body.At(s * (0.62f + 0.42f * t), v, 0.046f), 0.10f, 0.25f, 0, 1, 8, 4); Tailor.Surface(r.Chest, belt, (t, v) => body.At(s * (Open(v) + 0.07f * t), v, 0.040f), -0.10f, 0.96f, 0, 1, 3, 40);
        }
        Tailor.Surface(r.Chest, belt, (t, v) => { float a = Mathf.Lerp(0.6f, MathF.Tau - 0.6f, t); return new(MathF.Cos(a) * (0.135f + 0.03f * v), 0.58f + 0.10f * v, MathF.Sin(a) * (0.15f + 0.03f * v)); }, 0, 1, 0, 1, 40, 6);
        Tube(r.Chest, flesh, 0.02f, 0.66f, 0, 0.10f, 0.26f);
        r.Sculpt("perfect_tom", 0.19f, 0.045f, 0.075f);
        r.Arms(shirt, flesh, flesh, 0.094f, 0.080f, 0.125f, 0.45f, 1.18f, 0.014f, 0.010f);
        foreach (int k in new[] { 10, 11 })
        {
            Tube(r.J[k], dark, 0, -0.02f, 0, 0.032f, 0.24f); Box(r.J[k], r.M("c9a24a", 0.012f), 0, -0.13f, 0, 0.17f, 0.035f, 0.06f);
            Mats.Capsule(r.J[k], steel, new(0.005f, -0.33f, 0), 0.055f, 0.42f, default, new(1, 1, 0.32f)); Mats.Capsule(r.J[k], edge, new(0.032f, -0.33f, 0), 0.022f, 0.34f, default, new(1, 1, 0.95f));
        }
        r.LegPair(trousers, trousers, boot, 0.112f, 0.088f, 0.17f, 0.095f, 0.115f, 0.45f, 1.5f, 0.014f, 0.012f, mud, 0.20f);
        return r;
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
        Ball(belly, flesh, 0.10f, -0.03f, 0, 0.42f, 0.36f, 0.42f); Ball(belly, shirt, 0.085f, 0.075f, 0, 0.432f, 0.32f, 0.43f);
        Ball(belly, r.M("c9805f", 0), 0.505f, -0.20f, 0, 0.02f, 0.03f, 0.03f);
        Mats.Ring(belly, trim, new(0.10f, -0.09f, 0), 0.40f, 0.022f, new(0, 0, 4));
        r.Springy(belly, 210, 7, (n, x, y, m) =>
        {
            bool bump = m.Move is "special_neutral" or "smash_side" or "smash_up" or "dash_attack" or "special_down" or "air_neutral" or "jab1" or "jab2" or "jab3" or "throw_forward" or "ledge_attack";
            float big = bump && m.Striking ? 1.45f : bump && m.Winding ? 0.82f : 1;
            n.Scale = n.Scale.Lerp(new Vector3(big * (1 - y * 0.18f), big * (1 + y * 0.22f), big), 0.5f);
            n.Position = new(0.10f + x * 0.12f, 0.20f + y * 0.16f, 0); n.RotationDegrees = new(0, 0, x * 18);
        });
        Tube(r.Chest, flesh, 0, 0.80f, 0, 0.085f, 0.28f);
        r.Sculpt("cal", 0.19f, 0.045f, 0.075f);
        r.Arms(shirt, flesh, flesh, 0.058f, 0.050f, 0.105f, 0.05f, 0.62f, 0.022f, 0.012f);
        // A pint in the right hand
        var pint = Group(r.J[10]); r.Extras.Add(_ => { if (pint.IsInsideTree()) pint.GlobalBasis = r.Body.GlobalBasis; });      // he never spills a drop
        var glass = r.M("d98e1f", 0.014f); var foam = r.M("fff8e6", 0.012f);
        Cone(pint, glass, 0.06f, 0.02f, 0, 0.075f, 0.10f, 0.26f); Cone(pint, foam, 0.06f, 0.17f, 0, 0.10f, 0.105f, 0.07f); Ball(pint, foam, 0.06f, 0.20f, 0, 0.095f, 0.05f, 0.095f); Sculptor.Pipe(pint, r.M("e9f3f7", 0.01f), [new(0.13f, 0.10f, 0), new(0.21f, 0.10f, 0), new(0.235f, 0.03f, 0), new(0.20f, -0.05f, 0), new(0.12f, -0.06f, 0)], _ => 0.017f);
        r.LegPair(jeans, jeans, shoe, 0.074f, 0.060f, 0.165f, 0.085f, 0.10f, 0.1f, 1.95f, 0.016f, 0.013f, r.M("b9402f"));
        return r;
    }

    // ---------------------------------------------------------------- Foxy

    static Rig Foxy(int skin)
    {
        var r = new Rig(skin) { Look = Style.Watercolour, Thigh = 0.34f, Shin = 0.34f, Upper = 0.28f, Fore = 0.26f, Size = 0.86f, Stars = 2.0f, Swoosh = new(1, 0.62f, 0.25f), Stretch = false };
        var black = r.M("33272a"); var tan = r.M("d98a3d"); var cream = r.M("f6d9a8"); var nose = r.M("1c1418", 0.01f); var collar = r.Cloth("e23b3b"); var tag = r.M("ffd23f", 0.01f); var pink = r.M("f29a92", 0);
        r.Joints(0.10f, 0.05f, 0.55f, 0.42f, 0.21f, 0.12f);
        Color bl = new("33272a"), ta = new("d98a3d"), cr = new("f6d9a8"); var coat = r.M("ffffff");
        Sculptor.Blob(r.Hips, coat, 0.12f, 0.026f, Clay.Egg(-0.05f, 0.05f, 0, 0.17f, 0.17f, 0.19f, bl), Clay.Egg(0.05f, -0.01f, 0, 0.15f, 0.15f, 0.175f, ta), Clay.Egg(-0.03f, -0.05f, 0.10f, 0.13f, 0.13f, 0.11f, ta), Clay.Egg(-0.03f, -0.05f, -0.10f, 0.13f, 0.13f, 0.11f, ta));
        Sculptor.Blob(r.Chest, coat, 0.12f, 0.024f, Clay.Egg(-0.06f, 0.20f, 0, 0.18f, 0.30f, 0.215f, bl), Clay.Egg(0.05f, 0.14f, 0, 0.16f, 0.22f, 0.195f, ta), Clay.Egg(0.09f, 0.30f, 0, 0.14f, 0.19f, 0.155f, cr), Clay.Roll(new(-0.01f, 0.36f, -0.15f), new(-0.01f, 0.36f, 0.15f), 0.10f, 0.10f, bl), Clay.Roll(new(0, 0.42f, 0), new(0.02f, 0.58f, 0), 0.15f, 0.13f, ta));
        Ring(r.Chest, collar, 0.02f, 0.50f, 0, 0.155f, 0.035f, 0, 0, -12); Ball(r.Chest, tag, 0.185f, 0.43f, 0, 0.03f, 0.05f, 0.045f);
        var h = r.Head;
        Sculptor.Blob(h, coat, 0.08f, 0.022f, Clay.Egg(0, 0.23f, 0, 0.255f, 0.245f, 0.265f, ta), Clay.Egg(-0.06f, 0.31f, 0, 0.225f, 0.20f, 0.245f, bl), Clay.Egg(0.09f, 0.15f, 0.13f, 0.14f, 0.12f, 0.125f, cr), Clay.Egg(0.09f, 0.15f, -0.13f, 0.14f, 0.12f, 0.125f, cr),
            Clay.Roll(new(0.16f, 0.15f, 0), new(0.34f, 0.135f, 0), 0.115f, 0.075f, cr), Clay.Roll(new(0.18f, 0.215f, 0), new(0.35f, 0.18f, 0), 0.055f, 0.040f, ta), Clay.Egg(0.205f, 0.372f, 0.095f, 0.032f, 0.026f, 0.042f, cr), Clay.Egg(0.205f, 0.372f, -0.095f, 0.032f, 0.026f, 0.042f, cr));
        Sculptor.Blob(h, nose, 0.03f, 0.012f, Clay.Egg(0.400f, 0.190f, 0, 0.030f, 0.028f, 0.046f), Clay.Egg(0.405f, 0.168f, 0, 0.022f, 0.022f, 0.022f));
        foreach (int s in Both)
        {
            var ear = Group(h, -0.02f, 0.42f, 0.155f * s); ear.RotationDegrees = new(12 * s, 0, 4);
            Sculptor.Blob(ear, black, 0.05f, 0.02f, Clay.Roll(new(0, 0, -0.045f), new(0.01f, 0.20f, 0), 0.055f, 0.016f), Clay.Roll(new(0, 0, 0.045f), new(0.01f, 0.20f, 0), 0.055f, 0.016f), Clay.Roll(new(-0.03f, 0, 0), new(0, 0.12f, 0), 0.05f, 0.03f)); Sculptor.Blob(ear, pink, 0.03f, 0.014f, Clay.Roll(new(0.035f, 0.01f, 0), new(0.028f, 0.15f, 0), 0.042f, 0.010f));
            r.Springy(ear, 160, 9, (n, x, y, _) => n.RotationDegrees = new(12 * s, 0, 4 + x * 26 + y * 12));
        }
        r.EyePair(0.215f, 0.275f, 0.115f, 0.047f, "5a3516", null, 1.1f);
        Ball(r.MouthShut, nose, 0.35f, 0.085f, 0, 0.03f, 0.012f, 0.07f);
        Ball(r.MouthOpen, r.M("8a2430", 0), 0.30f, 0.055f, 0, 0.10f, 0.06f, 0.075f); Ball(r.MouthOpen, r.M("ff8f9a", 0), 0.36f, 0.03f, 0, 0.08f, 0.02f, 0.045f);
        for (int o = 0; o <= 2; o += 2) { r.Limb(o, 0.072f, 0.056f, 0.2f, new(0.35f, 1.98f, tan), new(0, 0.55f, black, 0.006f)); r.Fist(r.J[o + 1], cream, 0.108f, o == 0 ? -1 : 1, -r.Fore - 0.05f); }
        r.LegPair(tan, tan, cream, 0.092f, 0.062f, 0.135f, 0.085f, 0.095f, 0.5f, 1.95f, 0, 0);
        // A tight curl over the back
        var tail = Group(r.Hips, -0.18f, 0.10f, 0);
        Sculptor.Pipe(tail, coat, Enumerable.Range(0, 12).Select(i => { float a = Mathf.DegToRad(205 - i * 27), rad = 0.19f - i * 0.0095f; return new Vector3(-0.07f + MathF.Cos(a) * rad, 0.17f + MathF.Sin(a) * rad, 0); }).ToArray(), t => (0.052f + 0.034f * MathF.Sin(MathF.PI * MathF.Pow(t, 0.8f))) * Sculptor.Ends(t, 0, 0.14f), t => t > 0.62f ? cr : t > 0.22f ? ta : bl, 40);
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
        r.Sculpt("freddy", 0.19f, 0.045f, 0.07f);
        for (int o = 0; o <= 2; o += 2) { r.Limb(o, 0.068f, 0.057f, 0.45f, new(0, 2.06f, flesh), new(0, 0.20f, top, 0.012f), new(1.62f, 1.92f, trim, 0.010f)); r.Fist(r.J[o + 1], flesh, 0.108f, o == 0 ? -1 : 1, -r.Fore - 0.05f); }
        for (int o = 4; o <= 6; o += 2) { r.Limb(o, 0.088f, 0.066f, 0.65f, new(0.3f, 1.95f, flesh), new(0, 0.58f, shorts, 0.026f, 0.010f), new(0.84f, 1.14f, pad, 0.020f, 0.005f), new(1.45f, 1.95f, sock, 0.010f, 0.004f)); r.Shoe(r.J[o + 1], shoe, trim, 0.165f, 0.085f, 0.10f, 0.058f); }
        return r;
    }

    // ---------------------------------------------------------------- Mr. Pog

    static Rig Pog(int skin)
    {
        var r = new Rig(skin) { Look = Style.Lifelike, Thigh = 0.40f, Shin = 0.42f, Upper = 0.38f, Fore = 0.36f, Size = 0.98f, Stars = 2.4f, Swoosh = new(0.72f, 0.45f, 1), Stretch = false };
        var fur = r.Fur("393445"); var light = r.Fur("5b5470", 0.022f); var mane = r.Fur("4a4459", 0.075f); var pink = r.M("e58f9c", 0); var claw = r.M("f7f2e4", 0.008f);
        ShaderMaterial cloth = null!, dark = null!, shirt = null!; r.Softly(0.12f, () => { cloth = r.Cloth("23222b"); dark = r.M("08080c"); shirt = r.M("f6f1ea"); }); var lapel = r.M("2c2b36"); var gold = r.M("ffc936", 0.008f);
        r.Joints(0.12f, 0.09f, 0.70f, 0.52f, 0.42f, 0.15f);
        Sculptor.Blob(r.Hips, cloth, 0.12f, 0.03f, Clay.Egg(-0.01f, 0.06f, 0, 0.19f, 0.15f, 0.235f), Clay.Egg(-0.04f, -0.03f, 0.12f, 0.17f, 0.15f, 0.14f), Clay.Egg(-0.04f, -0.03f, -0.12f, 0.17f, 0.15f, 0.14f));
        Tailor.Suit(r, cloth, dark, lapel, shirt, gold, gold, fur, light);
        // Mane, sitting on the collar
        Sculptor.Blob(r.Chest, mane, 0.10f, 0.026f, Clay.Egg(0.03f, 0.67f, 0, 0.17f, 0.12f, 0.22f), Clay.Egg(-0.08f, 0.62f, 0, 0.15f, 0.13f, 0.23f), Clay.Egg(0.14f, 0.60f, 0, 0.07f, 0.08f, 0.10f));
        var h = r.Head; Color fu = new("ffffff"), li = new("c9c0d8");
        Sculptor.Blob(h, r.Fur("443e52", 0.014f), 0.09f, 0.022f, Clay.Egg(-0.01f, 0.23f, 0, 0.235f, 0.225f, 0.245f, fu), Clay.Egg(0.06f, 0.14f, 0.13f, 0.15f, 0.12f, 0.13f, fu), Clay.Egg(0.06f, 0.14f, -0.13f, 0.15f, 0.12f, 0.13f, fu), Clay.Egg(0.205f, 0.115f, 0.050f, 0.075f, 0.062f, 0.070f, li), Clay.Egg(0.205f, 0.115f, -0.050f, 0.075f, 0.062f, 0.070f, li), Clay.Roll(new(0.10f, 0.30f, 0), new(0.255f, 0.175f, 0), 0.075f, 0.035f, fu), Clay.Egg(0.16f, 0.045f, 0, 0.09f, 0.055f, 0.085f, li));
        foreach (int s in Both)
        {
            Sculptor.Blob(h, mane, 0.05f, 0.024f, Clay.Roll(new(0.0f, 0.16f, 0.20f * s), new(-0.06f, 0.03f, 0.31f * s), 0.085f, 0.025f), Clay.Roll(new(-0.02f, 0.22f, 0.20f * s), new(-0.09f, 0.16f, 0.33f * s), 0.075f, 0.020f));
            var ear = Group(h, -0.03f, 0.40f, 0.155f * s); ear.RotationDegrees = new(16 * s, 0, 6);
            Sculptor.Blob(ear, light, 0.05f, 0.018f, Clay.Roll(new(0, 0, -0.045f), new(0, 0.19f, 0), 0.050f, 0.014f), Clay.Roll(new(0, 0, 0.045f), new(0, 0.19f, 0), 0.050f, 0.014f), Clay.Roll(new(-0.03f, 0, 0), new(-0.01f, 0.11f, 0), 0.045f, 0.03f)); Sculptor.Blob(ear, pink, 0.03f, 0.012f, Clay.Roll(new(0.042f, 0.02f, 0), new(0.034f, 0.13f, 0), 0.034f, 0.008f)); Sculptor.Pipe(ear, light, [new(0, 0.17f, 0), new(-0.01f, 0.24f, 0), new(-0.035f, 0.31f, 0)], t => 0.012f * (1 - t) + 0.001f);
            foreach (int k in Both) Sculptor.Pipe(h, claw, [new(0.265f, 0.115f + 0.018f * k, 0.085f * s), new(0.285f, 0.122f + 0.034f * k, 0.20f * s), new(0.235f, 0.105f + 0.055f * k, 0.34f * s)], t => 0.0042f * (1 - t) + 0.0008f);
        }
        Sculptor.Blob(h, pink, 0.02f, 0.01f, Clay.Egg(0.298f, 0.178f, 0, 0.020f, 0.017f, 0.032f), Clay.Egg(0.300f, 0.162f, 0, 0.016f, 0.016f, 0.014f));
        r.EyePair(0.205f, 0.265f, 0.105f, 0.056f, "ffc400", "1c1824", 0.95f); for (int k = 0; k < 2; k++) { r.Brows[k].Position = new(0.222f, 0.340f, k == 0 ? 0.105f : -0.105f); r.Brows[k].Scale = new(0.03f / 0.04f, 0.7f, 0.9f); } r.BrowRest = 12; r.Mouth(0.275f, 0.050f, 0.050f);
        foreach (int k in new[] { 10, 11 }) for (int i = -1; i <= 1; i++) Cone(r.J[k], claw, 0.05f, -0.13f, i * 0.06f, 0.024f, 0.002f, 0.15f, 180, 0, 16);
        var tail = Group(r.Hips, -0.18f, 0.02f, 0); var links = new Node3D[7]; Node3D at = tail;
        for (int i = 0; i < 7; i++) { links[i] = at = Group(at, i == 0 ? 0 : -0.13f, 0, 0); }
        // One slim tail, drawn through the links every frame
        var skinned = new ArrayMesh(); r.Hips.AddChild(new MeshInstance3D { Mesh = skinned, MaterialOverride = r.Fur("443e52", 0.040f) }); var spine = new Vector3[9];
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

    // ---------------------------------------------------------------- Gantry

    static Rig Gantry(int skin)
    {
        var r = new Rig(skin) { Look = Style.Enamel, Thigh = 0.46f, Shin = 0.50f, Upper = 0.44f, Fore = 0.42f, Size = 1.08f, Stars = 2.75f, Swoosh = new(1, 0.8f, 0.15f), Stretch = false };
        var yellow = r.Metal("f5b71e", true); var steel = r.Metal("9aa7b6"); var dark = r.Metal("3b4452"); var stripe = r.Cloth("f5b71e", 0, "2a2a30", 5); var glass = r.M("bff1ff"); var lamp = r.M("fff2a0", 0); var red = r.M("e2402f"); var cable = r.Metal("4c5564");
        r.Joints(0.14f, 0.05f, 0.66f, 0.46f, 0.46f, 0.20f);
        // Pressed steel with rounded corners, the way real machines are made
        void Panel(Node3D on, Material m, float x, float y, float z, float sx, float sy, float sz, float round = 0.05f) => Sculptor.Blob(on, m, 0.02f, MathF.Min(0.03f, MathF.Min(sx, MathF.Min(sy, sz)) * 0.28f), Clay.Block(x, y, z, sx / 2, sy / 2, sz / 2, MathF.Min(round, MathF.Min(sx, MathF.Min(sy, sz)) * 0.45f)));
        void Pin(Node3D on, float x, float y, float rad, float wide) { Cone(on, steel, x, y, 0, rad, rad, wide, 90); foreach (int s in Both) Cone(on, dark, x, y, s * wide / 2, rad * 0.55f, rad * 0.55f, 0.03f, 90); }
        Panel(r.Hips, dark, 0, 0.03f, 0, 0.38f, 0.22f, 0.52f, 0.08f); Cone(r.Hips, steel, 0, 0.15f, 0, 0.19f, 0.19f, 0.10f);
        Sculptor.Blob(r.Chest, yellow, 0.08f, 0.03f, Clay.Block(0, 0.27f, 0, 0.22f, 0.22f, 0.32f, 0.09f), Clay.Block(0.02f, 0.38f, 0, 0.225f, 0.12f, 0.36f, 0.09f)); Panel(r.Chest, stripe, 0.015f, 0.06f, 0, 0.48f, 0.12f, 0.70f, 0.04f); Panel(r.Chest, dark, 0.235f, 0.33f, 0, 0.05f, 0.18f, 0.40f);
        for (int i = -1; i <= 1; i++) Panel(r.Chest, steel, 0.262f, 0.33f + i * 0.05f, 0, 0.02f, 0.022f, 0.34f);
        Panel(r.Chest, dark, -0.30f, 0.26f, 0, 0.20f, 0.36f, 0.50f, 0.07f);   // counterweight
        foreach (int s in Both) { Ball(r.Chest, red, 0.225f, 0.50f, 0.28f * s, 0.045f, 0.045f, 0.045f); Sculptor.Pipe(r.Chest, cable, [new(-0.18f, 0.20f, 0.33f * s), new(-0.10f, 0.02f, 0.40f * s), new(0.06f, 0.08f, 0.42f * s), new(0.06f, 0.36f, 0.42f * s)], _ => 0.022f); }
        for (int i = 0; i < 3; i++) Ring(r.Chest, i % 2 == 0 ? dark : steel, 0.02f, 0.53f + i * 0.055f, 0, 0.115f, 0.035f); Cone(r.Chest, dark, 0.02f, 0.60f, 0, 0.11f, 0.11f, 0.26f);
        // The cab
        var h = r.Head;
        Sculptor.Blob(h, yellow, 0.05f, 0.026f, Clay.Block(0, 0.15f, 0, 0.18f, 0.15f, 0.22f, 0.07f), Clay.Block(-0.03f, 0.27f, 0, 0.14f, 0.09f, 0.21f, 0.06f)); Panel(h, glass, 0.165f, 0.21f, 0, 0.06f, 0.19f, 0.37f, 0.03f); Panel(h, dark, 0, 0.36f, 0, 0.42f, 0.06f, 0.50f, 0.03f);
        r.EyePair(0.185f, 0.215f, 0.09f, 0.055f, "24303f", "2a2a30", 1.0f);
        Box(r.MouthShut, dark, 0.185f, 0.055f, 0, 0.02f, 0.03f, 0.22f); Box(r.MouthOpen, dark, 0.185f, 0.05f, 0, 0.02f, 0.09f, 0.24f);
        var beacon = Ball(h, red, -0.06f, 0.44f, 0, 0.06f, 0.075f, 0.06f); r.Extras.Add(m => beacon.Scale = new Vector3(0.06f, 0.075f, 0.06f) * (m.Winding ? 1.25f + 0.25f * MathF.Sin(m.Time * 40) : 1));
        // A lattice mast over the back
        var mast = Group(h, -0.12f, 0.38f, 0); mast.RotationDegrees = new(0, 0, -34);
        foreach (int s in Both) Sculptor.Pipe(mast, yellow, [new(0, 0, 0.07f * s), new(0, 0.33f, 0.06f * s), new(0.02f, 0.66f, 0.04f * s)], _ => 0.020f); Sculptor.Pipe(mast, steel, Enumerable.Range(0, 9).Select(i => new Vector3(0, 0.04f + i * 0.07f, i % 2 == 0 ? 0.065f : -0.065f)).ToArray(), _ => 0.010f, rings: 48);
        // Left arm ends in a fist, the right in the hook
        foreach (int o in new[] { 0, 2 })
        {
            Pin(r.J[o], 0, 0, 0.125f, 0.25f); Sculptor.Blob(r.J[o], yellow, 0.05f, 0.026f, Clay.Roll(new(0, -0.02f, 0), new(0, -r.Upper + 0.02f, 0), 0.105f, 0.075f), Clay.Egg(-0.03f, -r.Upper * 0.45f, 0, 0.09f, 0.15f, 0.09f)); Pin(r.J[o + 1], 0, 0, 0.085f, 0.22f);
            Sculptor.Blob(r.J[o + 1], stripe, 0.05f, 0.026f, Clay.Roll(new(0, -0.06f, 0), new(0, -r.Fore + 0.03f, 0), 0.070f, 0.100f)); Cone(r.J[o + 1], dark, 0, -r.Fore + 0.03f, 0, 0.108f, 0.112f, 0.07f); Sculptor.Pipe(r.J[o], cable, [new(-0.10f, -0.05f, 0.06f), new(-0.13f, -r.Upper * 0.6f, 0.06f), new(-0.06f, -r.Upper + 0.02f, 0.07f)], _ => 0.016f);
        }
        r.Fist(r.J[1 + 2], steel, 0.20f, 1, -r.Fore - 0.10f);
        Cone(r.J[10], cable, 0, -0.05f, 0, 0.03f, 0.03f, 0.18f); Ball(r.J[10], red, 0, -0.15f, 0, 0.085f, 0.085f, 0.085f);
        Sculptor.Pipe(r.J[10], steel, Enumerable.Range(0, 10).Select(i => { float a = Mathf.DegToRad(100 - i * 29); return new Vector3(0.02f + MathF.Cos(a) * 0.12f, -0.34f + MathF.Sin(a) * 0.12f, 0); }).ToArray(), t => 0.046f - 0.030f * t * t * t, rings: 40);
        for (int o = 4; o <= 6; o += 2)
        {
            Pin(r.J[o], 0, 0, 0.10f, 0.20f); Sculptor.Blob(r.J[o], steel, 0.05f, 0.026f, Clay.Roll(new(0, 0, 0), new(0, -r.Thigh, 0), 0.095f, 0.065f), Clay.Egg(0.02f, -r.Thigh * 0.4f, 0, 0.09f, 0.14f, 0.09f)); Pin(r.J[o + 1], 0, 0, 0.09f, 0.24f);
            Sculptor.Blob(r.J[o + 1], yellow, 0.05f, 0.026f, Clay.Roll(new(0, -0.08f, 0), new(0, -r.Shin + 0.14f, 0), 0.080f, 0.075f), Clay.Egg(-0.03f, -r.Shin * 0.35f, 0, 0.09f, 0.13f, 0.095f));
            Panel(r.J[o + 1], dark, 0.06f, -r.Shin + 0.055f, 0, 0.46f, 0.13f, 0.25f, 0.062f); for (int i = 0; i < 3; i++) Cone(r.J[o + 1], steel, -0.09f + i * 0.15f, -r.Shin + 0.055f, 0, 0.045f, 0.045f, 0.27f, 90);
        }
        Ball(r.Chest, lamp, 0.245f, 0.13f, 0.27f, 0.02f, 0.05f, 0.05f); Ball(r.Chest, lamp, 0.245f, 0.13f, -0.27f, 0.02f, 0.05f, 0.05f);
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
        r.EyePair(0.395f, 0.52f, 0.125f, 0.088f, "2b2340", null); r.Mouth(0.42f, 0.27f, 0.10f, false);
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
        var h = r.Head; r.Sculpt("gog", 0.19f, 0.045f, 0.075f);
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

    static Rig Arun(int skin)
    {
        var r = new Rig(skin) { Look = Style.Console, Thigh = 0.38f, Shin = 0.40f, Upper = 0.31f, Fore = 0.29f, Size = 0.82f, Stars = 2.15f, Swoosh = new(0.2f, 1, 0.75f), Stretch = false };
        var flesh = r.M("dfae84"); var hair = r.M("1d181c"); var hood = r.Cloth("26262e"); var tee = r.M("e8e8ee"); var jeans = r.M("1d2b52"); var shoe = r.M("2f7bea"); var sole = r.M("f4f4f6", 0.012f); var pack = r.Cloth("2f9e6e"); var packD = r.M("26313a"); var metal = r.M("c3cad4", 0.014f); var screen = r.M("49f0c2", 0); var key = r.M("30343d", 0); var blush = r.M("c0663f", 0);
        r.Joints(0.11f, 0.03f, 0.70f, 0.49f, 0.31f, 0.12f);
        Sculptor.Blob(r.Hips, jeans, 0.12f, 0.03f, Clay.Egg(-0.01f, 0.05f, 0, 0.18f, 0.14f, 0.21f), Clay.Egg(-0.04f, -0.03f, 0.09f, 0.15f, 0.14f, 0.13f), Clay.Egg(-0.04f, -0.03f, -0.09f, 0.15f, 0.14f, 0.13f));
        Tailor.Overcoat(r, hood, r.Cloth("1a1a20", 0.010f), tee, r.M("55555f", 0));
        Tube(r.Chest, flesh, 0.02f, 0.63f, 0, 0.085f, 0.24f);
        // A bulging backpack with cables hanging out
        var bag = Group(r.Chest, -0.26f, 0.30f, 0); Sculptor.Blob(bag, pack, 0.05f, 0.03f, Clay.Block(-0.06f, 0.0f, 0, 0.17f, 0.30f, 0.24f, 0.13f), Clay.Block(-0.22f, -0.10f, 0, 0.07f, 0.14f, 0.17f, 0.06f)); Box(bag, packD, -0.05f, 0.27f, 0, 0.16f, 0.05f, 0.22f); Box(bag, metal, -0.02f, 0.36f, 0.06f, 0.05f, 0.20f, 0.12f, 14); for (int i = 0; i < 4; i++) Tube(bag, i % 2 == 0 ? screen : packD, -0.12f, -0.22f - i * 0.03f, -0.12f + i * 0.08f, 0.015f, 0.26f, 0, 0, 12 - i * 6);
        foreach (int s in Both) Sculptor.Pipe(r.Chest, pack, [new(-0.20f, 0.56f, 0.15f * s), new(0.02f, 0.61f, 0.17f * s), new(0.21f, 0.48f, 0.19f * s), new(0.235f, 0.28f, 0.22f * s), new(0.10f, 0.13f, 0.29f * s), new(-0.18f, 0.08f, 0.22f * s)], _ => 0.026f);
        r.Springy(bag, 140, 8, (n, x, y, m) => { n.RotationDegrees = new(0, m.Move == "air_back" && m.Striking ? 40 : 0, x * 14 + y * 10); });
        r.Sculpt("arun", 0.19f, 0.045f, 0.075f);
        r.Arms(hood, hood, flesh, 0.080f, 0.066f, 0.105f, 0.1f, 1.95f, 0.018f, 0.010f);
        // The laptop, always open
        var lap = r.J[11]; Box(lap, metal, 0.03f, -0.10f, 0, 0.035f, 0.30f, 0.42f); Box(lap, key, 0.052f, -0.10f, 0, 0.006f, 0.22f, 0.36f); var lid = Group(lap, 0.03f, 0.05f, 0); lid.RotationDegrees = new(0, 0, -70); Box(lid, metal, 0, 0.15f, 0, 0.025f, 0.30f, 0.42f); var glow = Box(lid, screen, 0.016f, 0.15f, 0, 0.006f, 0.25f, 0.37f); glow.Name = "screen";
        Ball(r.J[10], screen, 0.03f, -0.09f, 0, 0.035f, 0.035f, 0.035f);
        r.LegPair(jeans, jeans, shoe, 0.090f, 0.070f, 0.155f, 0.090f, 0.108f, 0.2f, 1.93f, 0.014f, 0.011f, sole);
        return r;
    }

    // ---------------------------------------------------------------- Luc

    static Rig Luc(int skin)
    {
        var r = new Rig(skin) { Look = Style.Lifelike, Thigh = 0.41f, Shin = 0.43f, Upper = 0.32f, Fore = 0.30f, Size = 0.84f, Stars = 2.25f, Swoosh = new(1, 0.5f, 0.15f), Stretch = false };
        var flesh = r.M("f1bd9c"); var hair = r.M("4a2f20"); var coat = r.Cloth("dc2f2f"); var seam = r.Cloth("8e1719", 0); var yoke = r.M("23252d"); var trim = r.M("15161b", 0.01f); ShaderMaterial linen = null!; r.Softly(0.15f, () => linen = r.M("5f8fd6")); var shoe = r.M("7a4d2c"); var cap = r.M("2456b8"); var peak = r.M("1b418c"); var glove = r.M("3b3f4a"); var metal = r.M("cfd6de"); var fire = r.M("ffb52e", 0); var badge = r.M("ffffff", 0); var blush = r.M("f0907c", 0);
        r.Joints(0.12f, 0.03f, 0.74f, 0.51f, 0.38f, 0.125f);
        Sculptor.Blob(r.Hips, linen, 0.12f, 0.03f, Clay.Egg(-0.01f, 0.05f, 0, 0.19f, 0.14f, 0.22f), Clay.Egg(-0.04f, -0.03f, 0.09f, 0.165f, 0.14f, 0.14f), Clay.Egg(-0.04f, -0.03f, -0.09f, 0.165f, 0.14f, 0.14f));
        Tailor.Puffer(r, coat, yoke, seam, trim, r.M("3a3d48", 0), badge);
        Tube(r.Chest, flesh, 0.02f, 0.68f, 0, 0.09f, 0.22f);
        // A small booster on the back
        var boost = Group(r.Chest, -0.40f, 0.26f, 0); Tube(boost, metal, 0, 0.06f, 0, 0.10f, 0.42f); Cone(boost, r.Cloth("dc2f2f"), 0, 0.32f, 0, 0.10f, 0.01f, 0.16f); Cone(boost, glove, 0, -0.19f, 0, 0.11f, 0.07f, 0.12f);
        var flame = Cone(boost, fire, 0, -0.42f, 0, 0.005f, 0.085f, 0.40f); r.Extras.Add(m => { flame.Visible = m.Striking && m.Move is "special_up" or "special_side" or "dash_attack" or "smash_side" && m.Striking; flame.Scale = new(1, 0.8f + 0.4f * MathF.Abs(MathF.Sin(m.Time * 50)), 1); });
        r.Sculpt("luc", 0.19f, 0.04f, 0.075f);
        foreach (int o in new[] { 1, 3 }) r.Fist(r.J[o], glove, 0.125f, o == 1 ? -1 : 1, -r.Fore - 0.05f);
        foreach (int k in new[] { 10, 11 }) { Ball(r.J[k], metal, 0.05f, -0.03f, 0, 0.06f, 0.06f, 0.085f); }
        r.LegPair(linen, linen, shoe, 0.106f, 0.088f, 0.155f, 0.090f, 0.108f, 0.25f, 1.93f, 0.016f, 0.012f, r.M("3a2718"));
        return r;
    }

    // ---------------------------------------------------------------- James

    static Rig James(int skin)
    {
        var r = new Rig(skin) { Look = Style.Ink, Thigh = 0.52f, Shin = 0.52f, Upper = 0.40f, Fore = 0.40f, Size = 0.80f, Stars = 2.6f, Swoosh = new(0.62f, 0.5f, 1), Stretch = false };
        r.Joints(0.11f, 0.04f, 0.74f, 0.55f, 0.25f, 0.10f);
        var coat = r.Cloth("2a2358", 0.018f); var trousers = r.M("4f5f55"); Sculptor.Blob(r.Hips, trousers, 0.10f, 0.028f, Clay.Egg(0, 0.04f, 0, 0.145f, 0.12f, 0.175f), Clay.Egg(-0.02f, -0.03f, 0.075f, 0.12f, 0.13f, 0.105f), Clay.Egg(-0.02f, -0.03f, -0.075f, 0.12f, 0.13f, 0.105f)); Tube(r.Chest, r.M("dcaa7a"), 0.01f, 0.68f, 0, 0.066f, 0.28f);
        Tailor.Outlaw(r, coat, r.Cloth("1d1840", 0.010f), r.Cloth("5a0f5c", 0.012f), r.M("dba8ee", 0.008f), r.M("ffffff", 0), r.M("0f1022", 0.010f), r.M("ffb400", 0.008f), r.M("ffb400", 0.018f), r.M("26123a", 0), r.M("4d0f55", 0.016f), trousers, r.Cloth("241d4c", 0.018f), r.M("6e3509", 0.014f), r.M("c99657", 0.008f), r.M("12f0e6", 0));
        r.Sculpt("james", 0.165f, 0.045f, 0.055f);
        r.Extras.Add(m => r.Hat!.Visible = !(m.Move == "special_neutral" && m.Striking));
        return r;
    }

    // ---------------------------------------------------------------- Kettle

    static Rig Kettle(int skin)
    {
        var r = new Rig(skin) { Look = Style.Enamel, Thigh = 0.19f, Shin = 0.20f, Upper = 0.24f, Fore = 0.24f, Size = 1.0f, Stars = 1.75f, Swoosh = new(0.85f, 0.95f, 1), Stretch = false };
        var pot = r.Cloth("4aa8c9"); var cream = r.M("fbf3df"); var brass = r.M("d9a441"); var dark = r.M("36424d"); var face = r.M("22303a", 0.012f); var glow = r.M("8ff5e2", 0); var flower = r.M("e8605a", 0); var leaf = r.M("5aa562", 0);
        r.Joints(0.04f, 0, 0.80f, 0.40f, 0.44f, 0.18f, 0.06f);
        var c = r.Chest;
        Ball(c, pot, 0, 0.40f, 0, 0.46f, 0.43f, 0.46f); Ball(c, cream, 0, 0.36f, 0, 0.467f, 0.15f, 0.467f); Cone(c, brass, 0, 0.01f, 0, 0.26f, 0.30f, 0.09f); Cone(c, brass, 0, 0.78f, 0, 0.27f, 0.24f, 0.06f);
        for (int i = 0; i < 7; i++) { float a = 0.75f + i * 0.80f; Ball(c, flower, MathF.Cos(a) * 0.462f, 0.36f, MathF.Sin(a) * 0.462f, 0.035f, 0.045f, 0.035f); Ball(c, leaf, MathF.Cos(a + 0.12f) * 0.462f, 0.33f, MathF.Sin(a + 0.12f) * 0.462f, 0.02f, 0.03f, 0.03f); }
        // Screen face
        r.Head.RemoveChild(r.Eyes); r.Head.RemoveChild(r.Shut); r.Head.RemoveChild(r.MouthOpen); r.Head.RemoveChild(r.MouthShut); c.AddChild(r.Eyes); c.AddChild(r.Shut); c.AddChild(r.MouthOpen); c.AddChild(r.MouthShut);
        Ball(c, face, 0.385f, 0.47f, 0.0f, 0.09f, 0.17f, 0.25f);
        foreach (int s in Both) { Ball(r.Eyes, glow, 0.465f, 0.50f, 0.09f * s, 0.02f, 0.06f, 0.035f); foreach (int k in Both) Box(r.Shut, glow, 0.47f, 0.50f, 0.09f * s, 0.012f, 0.02f, 0.09f, 40 * k); }
        Ball(r.MouthShut, glow, 0.472f, 0.40f, 0, 0.014f, 0.012f, 0.05f); Ball(r.MouthOpen, glow, 0.468f, 0.39f, 0, 0.016f, 0.035f, 0.045f);
        // Spout to the front and side, handle behind
        var spout = Group(c, 0.30f, 0.30f, 0.30f); spout.RotationDegrees = new(0, -28, 0); Sculptor.Pipe(spout, pot, [new(-0.04f, -0.03f, 0), new(0.12f, 0.03f, 0), new(0.24f, 0.13f, 0), new(0.33f, 0.28f, 0), new(0.42f, 0.38f, 0)], t => 0.125f - 0.068f * MathF.Sqrt(t)); Ring(spout, brass, 0.42f, 0.38f, 0, 0.058f, 0.018f, 0, 0, -45);
        Sculptor.Pipe(c, brass, Enumerable.Range(0, 11).Select(i => { float a = Mathf.DegToRad(95 + i * 17); return new Vector3(-0.36f + MathF.Cos(a) * 0.27f, 0.42f + MathF.Sin(a) * 0.27f, 0); }).ToArray(), t => 0.034f + 0.016f * MathF.Sin(MathF.PI * t), rings: 40);
        // Lid, with a knob that rattles when it boils
        var lid = r.Head; Ball(lid, pot, 0, 0.02f, 0, 0.255f, 0.10f, 0.255f); Ring(lid, brass, 0, 0, 0, 0.25f, 0.02f); Ball(lid, brass, 0, 0.14f, 0, 0.06f, 0.06f, 0.06f);
        r.Extras.Add(m => { bool boil = m.Move is "smash_up" or "special_up" or "tilt_up" or "smash_side" or "special_side" or "air_up"; float k = boil && m.Striking ? 0.16f + 0.05f * MathF.Sin(m.Time * 60) : boil && m.Winding ? 0.03f * MathF.Abs(MathF.Sin(m.Time * 50)) : 0; lid.Position = lid.Position.Lerp(new(0, 0.80f + k, 0), 0.5f); });
        r.Arms(dark, dark, cream, 0.046f, 0.040f, 0.130f, 0, 2, 0, 0);
        Tube(r.J[10], r.M("d6dde4", 0.012f), 0, -0.18f, 0, 0.018f, 0.34f); Ball(r.J[10], r.M("d6dde4", 0.012f), 0, -0.36f, 0, 0.05f, 0.08f, 0.02f);   // teaspoon
        r.LegPair(dark, dark, brass, 0.052f, 0.048f, 0.135f, 0.09f, 0.115f, 0, 1.95f, 0, 0);
        return r;
    }
}
