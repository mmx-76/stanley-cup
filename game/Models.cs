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
        var r = new Rig(skin);
        var flesh = r.M("f2b98f"); var hair = r.M("ffd23f"); var shirt = r.Cloth("d8392f", 0.022f, "fff3e4", 9); var gilet = r.Cloth("5d6b2f"); var trousers = r.M("6d5138");
        var boot = r.M("4a2f1f"); var mud = r.M("8a6a3f", 0); var steel = r.M("9fb6cc"); var edge = r.M("ffffff", 0); var dark = r.M("3a2a22", 0.012f); var belt = r.M("3b2a1c"); var blush = r.M("f58a7c", 0);
        r.Joints(0.12f, 0.03f, 0.72f, 0.50f, 0.37f, 0.125f);
        Ball(r.Hips, trousers, 0, 0.02f, 0, 0.21f, 0.18f, 0.25f);
        Mats.Capsule(r.Hips, belt, new(0, 0.13f, 0), 0.05f, 0.1f, default, new(4.1f, 0.9f, 4.7f));
        Ball(r.Hips, r.M("e8c257", 0.01f), 0.205f, 0.13f, 0, 0.02f, 0.045f, 0.055f);
        Ball(r.Chest, shirt, 0.02f, 0.18f, 0, 0.20f, 0.24f, 0.25f); Ball(r.Chest, shirt, 0.03f, 0.40f, 0, 0.235f, 0.25f, 0.36f);
        // Waxed gilet: two open halves, so the checked shirt shows down the front
        foreach (int s in Both)
        {
            Ball(r.Chest, gilet, -0.015f, 0.36f, 0.17f * s, 0.255f, 0.29f, 0.225f, 0, 14 * s); Ball(r.Chest, gilet, -0.005f, 0.13f, 0.13f * s, 0.225f, 0.20f, 0.175f, 0, 14 * s);
            Box(r.Chest, belt, 0.19f, 0.16f, 0.16f * s, 0.03f, 0.09f, 0.11f, 0, -30 * s);
        }
        Mats.Capsule(r.Chest, gilet, new(-0.02f, 0.62f, 0), 0.06f, 0.2f, new(90, 0, 0), new(2.0f, 1.25f, 1f));
        Tube(r.Chest, flesh, 0.02f, 0.66f, 0, 0.10f, 0.26f);
        var h = r.Head;
        Ball(h, flesh, 0, 0.20f, 0, 0.245f, 0.27f, 0.235f); Ball(h, flesh, 0.06f, 0.05f, 0, 0.185f, 0.125f, 0.18f); Ball(h, flesh, 0.245f, 0.16f, 0, 0.055f, 0.05f, 0.045f);
        foreach (int s in Both) { Ball(h, flesh, -0.01f, 0.16f, 0.235f * s, 0.04f, 0.065f, 0.035f); Ball(h, blush, 0.185f, 0.105f, 0.135f * s, 0.03f, 0.042f, 0.05f, 0, -35 * s); }
        r.EyePair(0.205f, 0.235f, 0.095f, 0.05f, "2f7fd6", "d9a520"); r.Mouth(0.219f, 0.030f, 0.088f);
        // Immaculate hair: a big swept quiff
        Ball(h, hair, -0.055f, 0.285f, 0, 0.225f, 0.215f, 0.25f); Ball(h, hair, 0.06f, 0.46f, 0.02f, 0.20f, 0.105f, 0.20f, 0, 0, 14); Ball(h, hair, 0.17f, 0.50f, 0.03f, 0.12f, 0.09f, 0.16f, 0, 0, 30); Ball(h, hair, -0.10f, 0.42f, -0.02f, 0.17f, 0.10f, 0.19f, 0, 0, -20);
        r.Arms(shirt, flesh, flesh, 0.098f, 0.08f, 0.105f, true);
        foreach (int k in new[] { 10, 11 })
        {
            Tube(r.J[k], dark, 0, -0.02f, 0, 0.032f, 0.24f); Box(r.J[k], r.M("c9a24a", 0.012f), 0, -0.13f, 0, 0.17f, 0.035f, 0.06f);
            Mats.Capsule(r.J[k], steel, new(0.005f, -0.33f, 0), 0.055f, 0.42f, default, new(1, 1, 0.32f)); Mats.Capsule(r.J[k], edge, new(0.032f, -0.33f, 0), 0.022f, 0.34f, default, new(1, 1, 0.95f));
        }
        r.LegPair(trousers, trousers, boot, 0.115f, 0.10f, 0.19f);
        foreach (int k in new[] { 5, 7 }) { Tube(r.J[k], boot, 0, -r.Shin + 0.13f, 0, 0.115f, 0.30f); Ball(r.J[k], mud, 0.09f, -r.Shin + 0.02f, 0, 0.182f, 0.045f, 0.122f); }
        return r;
    }

    // ---------------------------------------------------------------- Cal (Bulk)

    static Rig Cal(int skin)
    {
        var r = new Rig(skin) { Thigh = 0.50f, Shin = 0.52f, Upper = 0.42f, Fore = 0.40f, Size = 0.92f, Stars = 2.5f, Swoosh = new(1, 0.72f, 0.2f), Stretch = false };
        var flesh = r.M("f0b08a"); var shirt = r.Cloth("2f8f5b"); var trim = r.M("f4efe2"); var jeans = r.M("3d5a8c"); var shoe = r.M("efe9dc"); var hair = r.M("7a4b2a"); var blush = r.M("ee7466", 0); var stub = r.M("cf9a7c", 0);
        r.Joints(0.10f, 0.02f, 0.86f, 0.66f, 0.29f, 0.12f);
        Ball(r.Hips, jeans, -0.02f, 0.0f, 0, 0.21f, 0.17f, 0.22f);
        Ball(r.Chest, shirt, -0.03f, 0.52f, 0, 0.19f, 0.27f, 0.28f);
        // The belly: bare skin peeking out under a shirt that gave up years ago
        var belly = Group(r.Chest, 0.10f, 0.20f, 0);
        Ball(belly, flesh, 0.10f, -0.03f, 0, 0.42f, 0.36f, 0.42f); Ball(belly, shirt, 0.085f, 0.075f, 0, 0.432f, 0.32f, 0.43f);
        Ball(belly, r.M("c9805f", 0), 0.505f, -0.20f, 0, 0.02f, 0.03f, 0.03f);
        Mats.Ring(belly, trim, new(0.10f, -0.09f, 0), 0.40f, 0.022f, new(0, 0, 4));
        Box(belly, trim, 0.48f, 0.13f, 0, 0.03f, 0.16f, 0.13f, 0, 0, 12); 
        r.Springy(belly, 210, 7, (n, x, y, m) =>
        {
            bool bump = m.Move is "special_neutral" or "smash_side" or "smash_up" or "dash_attack" or "special_down" or "air_neutral" or "jab1" or "jab2" or "jab3" or "throw_forward" or "ledge_attack";
            float big = bump && m.Striking ? 1.45f : bump && m.Winding ? 0.82f : 1;
            n.Scale = n.Scale.Lerp(new Vector3(big * (1 - y * 0.18f), big * (1 + y * 0.22f), big), 0.5f);
            n.Position = new(0.10f + x * 0.12f, 0.20f + y * 0.16f, 0); n.RotationDegrees = new(0, 0, x * 18);
        });
        Tube(r.Chest, flesh, 0, 0.80f, 0, 0.085f, 0.28f);
        var h = r.Head;
        Ball(h, flesh, 0, 0.19f, 0, 0.21f, 0.25f, 0.20f); Ball(h, flesh, 0.05f, 0.05f, 0, 0.18f, 0.14f, 0.18f); Ball(h, stub, 0.075f, 0.03f, 0, 0.165f, 0.115f, 0.165f); Ball(h, blush, 0.235f, 0.15f, 0, 0.075f, 0.065f, 0.062f);
        foreach (int s in Both) { Ball(h, flesh, -0.01f, 0.16f, 0.20f * s, 0.04f, 0.07f, 0.035f); Ball(h, blush, 0.165f, 0.11f, 0.12f * s, 0.03f, 0.045f, 0.05f, 0, -35 * s); }
        r.EyePair(0.175f, 0.235f, 0.08f, 0.045f, "6b8f3a", "6b4024", 1.0f); r.Mouth(0.225f, 0.035f, 0.075f);
        Ball(h, hair, -0.06f, 0.29f, 0, 0.18f, 0.18f, 0.205f); foreach (float z in new[] { -0.09f, 0, 0.09f }) Ball(h, hair, 0.04f, 0.42f, z, 0.11f, 0.05f, 0.05f, 0, 0, 24);
        r.Arms(shirt, flesh, flesh, 0.062f, 0.052f, 0.085f);
        // A pint in the right hand
        var pint = r.J[10]; var glass = r.M("d98e1f", 0.014f); var foam = r.M("fff8e6", 0.012f);
        Cone(pint, glass, 0.06f, 0.02f, 0, 0.075f, 0.10f, 0.26f); Cone(pint, foam, 0.06f, 0.17f, 0, 0.10f, 0.105f, 0.07f); Ball(pint, foam, 0.06f, 0.20f, 0, 0.095f, 0.05f, 0.095f); Ring(pint, r.M("e9f3f7", 0.01f), 0.17f, 0.03f, 0, 0.06f, 0.016f, 90);
        r.LegPair(jeans, jeans, shoe, 0.075f, 0.062f, 0.19f, 0.08f, 0.10f);
        return r;
    }

    // ---------------------------------------------------------------- Foxy

    static Rig Foxy(int skin)
    {
        var r = new Rig(skin) { Thigh = 0.34f, Shin = 0.34f, Upper = 0.28f, Fore = 0.26f, Size = 0.86f, Stars = 2.0f, Swoosh = new(1, 0.62f, 0.25f), Stretch = false };
        var black = r.M("33272a"); var tan = r.M("d98a3d"); var cream = r.M("f6d9a8"); var nose = r.M("1c1418", 0.01f); var collar = r.Cloth("e23b3b"); var tag = r.M("ffd23f", 0.01f); var pink = r.M("f29a92", 0);
        r.Joints(0.10f, 0.05f, 0.55f, 0.42f, 0.21f, 0.12f);
        Ball(r.Hips, black, -0.02f, 0.02f, 0, 0.21f, 0.19f, 0.215f); Ball(r.Hips, tan, 0.05f, -0.03f, 0, 0.17f, 0.15f, 0.18f);
        Ball(r.Chest, black, -0.045f, 0.23f, 0, 0.21f, 0.31f, 0.235f); Ball(r.Chest, tan, 0.045f, 0.21f, 0, 0.175f, 0.27f, 0.20f); Ball(r.Chest, cream, 0.105f, 0.30f, 0, 0.135f, 0.20f, 0.15f);
        Ring(r.Chest, collar, 0.02f, 0.50f, 0, 0.155f, 0.035f, 0, 0, -12); Ball(r.Chest, tag, 0.185f, 0.43f, 0, 0.03f, 0.05f, 0.045f);
        var h = r.Head;
        Ball(h, tan, 0, 0.24f, 0, 0.275f, 0.265f, 0.285f); Ball(h, black, -0.05f, 0.315f, 0, 0.25f, 0.215f, 0.262f); 
        foreach (int s in Both)
        {
            Ball(h, cream, 0.12f, 0.15f, 0.13f * s, 0.15f, 0.13f, 0.13f);
            Ball(h, cream, 0.225f, 0.375f, 0.10f * s, 0.03f, 0.028f, 0.038f);
            var ear = Group(h, -0.02f, 0.44f, 0.165f * s); ear.RotationDegrees = new(12 * s, 0, 4);
            Cone(ear, black, 0, 0.09f, 0, 0.115f, 0.012f, 0.27f); Cone(ear, pink, 0.045f, 0.075f, 0, 0.065f, 0.008f, 0.18f);
            r.Springy(ear, 160, 9, (n, x, y, _) => n.RotationDegrees = new(12 * s, 0, 4 + x * 26 + y * 12));
        }
        Ball(h, cream, 0.255f, 0.13f, 0, 0.15f, 0.095f, 0.115f); Ball(h, tan, 0.24f, 0.18f, 0, 0.135f, 0.06f, 0.085f); Ball(h, nose, 0.395f, 0.175f, 0, 0.042f, 0.036f, 0.048f);
        r.EyePair(0.215f, 0.275f, 0.115f, 0.047f, "5a3516", null, 1.1f);
        Ball(r.MouthShut, nose, 0.35f, 0.085f, 0, 0.03f, 0.012f, 0.07f);
        Ball(r.MouthOpen, r.M("8a2430", 0), 0.30f, 0.055f, 0, 0.10f, 0.06f, 0.075f); Ball(r.MouthOpen, r.M("ff8f9a", 0), 0.36f, 0.03f, 0, 0.08f, 0.02f, 0.045f);
        r.Arms(tan, tan, cream, 0.075f, 0.065f, 0.095f); foreach (int o in new[] { 0, 2 }) Ball(r.J[o], black, -0.03f, -0.04f, 0, 0.09f, 0.13f, 0.09f);
        r.LegPair(tan, tan, cream, 0.10f, 0.07f, 0.155f, 0.075f, 0.095f);
        // A tight curl over the back
        var tail = Group(r.Hips, -0.18f, 0.10f, 0);
        for (int i = 0; i < 11; i++)
        {
            float a = Mathf.DegToRad(200 - i * 30), rad = 0.20f - i * 0.009f; float w = 0.105f * MathF.Sin(MathF.PI * (0.18f + i * 0.072f));
            Ball(tail, i > 6 ? cream : i > 2 ? tan : black, -0.07f + MathF.Cos(a) * rad, 0.17f + MathF.Sin(a) * rad, 0, w, w, w * 0.9f);
        }
        r.Springy(tail, 120, 6, (n, x, y, m) => n.RotationDegrees = new(MathF.Sin(m.Time * (m.State == Core.State.Idle ? 9 : 5)) * 14, 0, x * 40 + y * 24 + (m.Move is "air_up" or "smash_down" && m.Striking ? -70 : 0)));
        return r;
    }

    // ---------------------------------------------------------------- Freddy

    static Rig Freddy(int skin)
    {
        var r = new Rig(skin) { Thigh = 0.54f, Shin = 0.54f, Upper = 0.40f, Fore = 0.38f, Size = 0.865f, Stars = 2.35f, Swoosh = new(0.35f, 0.8f, 1), Stretch = false };
        var flesh = r.M("eab28a"); var hair = r.M("6a4326"); var top = r.Cloth("1f6fd0"); var trim = r.M("ffffff"); var shorts = r.M("1d2748"); var pad = r.M("f3f3f3"); var sock = r.M("ffffff"); var shoe = r.Cloth("ff7a2f"); var blush = r.M("f0907c", 0);
        r.Joints(0.11f, 0.02f, 0.78f, 0.58f, 0.27f, 0.11f);
        Ball(r.Hips, shorts, 0, 0.0f, 0, 0.18f, 0.17f, 0.21f);
        Ball(r.Chest, top, 0, 0.18f, 0, 0.165f, 0.26f, 0.195f); Ball(r.Chest, top, 0.01f, 0.45f, 0, 0.19f, 0.22f, 0.265f);
        Box(r.Chest, trim, 0.185f, 0.40f, 0.04f, 0.02f, 0.17f, 0.05f, 0, 0, 0); Box(r.Chest, trim, 0.185f, 0.40f, -0.05f, 0.02f, 0.17f, 0.05f);
        Tube(r.Chest, flesh, 0.01f, 0.72f, 0, 0.082f, 0.30f);
        var h = r.Head;
        Ball(h, flesh, 0, 0.20f, 0, 0.205f, 0.25f, 0.20f); Ball(h, flesh, 0.045f, 0.07f, 0, 0.16f, 0.12f, 0.145f); Ball(h, flesh, 0.21f, 0.17f, 0, 0.05f, 0.045f, 0.038f);
        foreach (int s in Both) { Ball(h, flesh, -0.01f, 0.17f, 0.20f * s, 0.035f, 0.06f, 0.03f); Ball(h, blush, 0.155f, 0.12f, 0.115f * s, 0.025f, 0.035f, 0.045f, 0, -35 * s); }
        r.EyePair(0.17f, 0.235f, 0.08f, 0.045f, "4f7a3a", "5a381f"); r.Mouth(0.19f, 0.045f, 0.068f);
        Ball(h, hair, -0.035f, 0.285f, 0, 0.20f, 0.19f, 0.212f); Ball(h, hair, 0.05f, 0.40f, 0, 0.145f, 0.06f, 0.165f, 0, 0, 10);   // cropped close
        r.Arms(top, flesh, flesh, 0.066f, 0.058f, 0.09f);
        foreach (int o in new[] { 0, 2 }) { Tube(r.J[o], flesh, 0, -r.Upper / 2 - 0.05f, 0, 0.069f, r.Upper - 0.05f); Tube(r.J[o + 1], trim, 0, -r.Fore + 0.03f, 0, 0.066f, 0.14f); }
        r.LegPair(flesh, flesh, shoe, 0.082f, 0.066f, 0.19f, 0.08f, 0.10f);
        foreach (int o in new[] { 4, 6 }) { Tube(r.J[o], shorts, 0, -0.13f, 0, 0.115f, 0.34f); Ball(r.J[o + 1], pad, 0.03f, 0.0f, 0, 0.095f, 0.12f, 0.095f); Tube(r.J[o + 1], sock, 0, -r.Shin + 0.15f, 0, 0.074f, 0.24f); }
        return r;
    }

    // ---------------------------------------------------------------- Mr. Pog

    static Rig Pog(int skin)
    {
        var r = new Rig(skin) { Thigh = 0.40f, Shin = 0.42f, Upper = 0.38f, Fore = 0.36f, Size = 0.98f, Stars = 2.4f, Swoosh = new(0.72f, 0.45f, 1), Stretch = false };
        var fur = r.M("2f2b38"); var light = r.M("494357"); var mane = r.M("3d3749"); var knit = r.Cloth("9b59c9", 0.022f, "f0c84b", 14); var pink = r.M("e58f9c", 0); var claw = r.M("f7f2e4", 0.008f); var button = r.M("ffd86b", 0.008f);
        r.Joints(0.12f, 0.09f, 0.70f, 0.52f, 0.42f, 0.15f);
        Ball(r.Hips, fur, 0, 0.03f, 0, 0.23f, 0.19f, 0.25f);
        Ball(r.Chest, fur, 0, 0.17f, 0, 0.235f, 0.26f, 0.29f); Ball(r.Chest, fur, 0.02f, 0.44f, 0, 0.295f, 0.27f, 0.44f);
        // The waistcoat stops well short of meeting
        foreach (int s in Both)
        {
            Ball(r.Chest, knit, -0.005f, 0.36f, 0.22f * s, 0.295f, 0.22f, 0.225f, 0, 10 * s); Ball(r.Chest, light, 0.255f, 0.48f, 0.13f * s, 0.075f, 0.11f, 0.14f);
            Ball(r.Chest, button, 0.275f, 0.30f, 0.16f * s, 0.015f, 0.025f, 0.025f);
        }
        // Mane
        for (int i = 0; i < 12; i++) { float a = i * MathF.Tau / 12; Cone(r.Chest, i % 2 == 0 ? mane : fur, 0.03f + MathF.Cos(a) * 0.17f, 0.66f, MathF.Sin(a) * 0.24f, 0.12f, 0.02f, 0.34f, MathF.Sin(a) * 118, 0, -MathF.Cos(a) * 118); }
        Ball(r.Chest, mane, 0.12f, 0.58f, 0, 0.21f, 0.20f, 0.24f); Cone(r.Chest, light, 0.27f, 0.48f, 0, 0.12f, 0.01f, 0.24f, 180, 0, -14);
        var h = r.Head;
        Ball(h, fur, 0, 0.22f, 0, 0.26f, 0.25f, 0.27f);
        foreach (int s in Both)
        {
            Ball(h, light, 0.215f, 0.115f, 0.07f * s, 0.09f, 0.075f, 0.09f); Cone(h, mane, 0.03f, 0.12f, 0.27f * s, 0.12f, 0.01f, 0.27f, 125 * s, 0, 0);
            var ear = Group(h, -0.03f, 0.41f, 0.16f * s); ear.RotationDegrees = new(16 * s, 0, 6);
            Cone(ear, fur, 0, 0.07f, 0, 0.115f, 0.02f, 0.24f); Cone(ear, pink, 0.045f, 0.055f, 0, 0.065f, 0.01f, 0.16f); Cone(ear, light, 0, 0.24f, 0, 0.022f, 0.002f, 0.16f, 0, 0, 8);   // tufts
            foreach (int k in Both) Box(h, claw, 0.27f, 0.12f + 0.025f * k, 0.21f * s, 0.008f, 0.008f, 0.24f, 8 * k * s, -24 * s);
        }
        Ball(h, pink, 0.30f, 0.165f, 0, 0.03f, 0.025f, 0.035f);
        r.EyePair(0.205f, 0.27f, 0.11f, 0.058f, "b9e02f", "1c1824", 0.95f); r.BrowRest = 12; r.Mouth(0.275f, 0.055f, 0.055f);
        r.Arms(fur, fur, light, 0.135f, 0.125f, 0.14f); foreach (int o in new[] { 0, 2 }) Ball(r.J[o], light, 0.035f, -0.17f, 0, 0.115f, 0.13f, 0.12f);
        foreach (int k in new[] { 10, 11 }) for (int i = -1; i <= 1; i++) Cone(r.J[k], claw, 0.05f, -0.13f, i * 0.06f, 0.024f, 0.002f, 0.15f, 180, 0, 16);
        r.LegPair(fur, fur, light, 0.145f, 0.105f, 0.19f, 0.09f, 0.13f);
        var tail = Group(r.Hips, -0.18f, 0.02f, 0); var links = new Node3D[7]; Node3D at = tail;
        for (int i = 0; i < 7; i++) { links[i] = at = Group(at, i == 0 ? 0 : -0.13f, 0, 0); float w = 0.10f + 0.09f * MathF.Sin(MathF.PI * (i + 1) / 8f); Ball(at, i % 2 == 0 ? fur : mane, -0.06f, 0, 0, 0.13f, w, w); }
        r.Springy(tail, 90, 5, (_, x, y, m) =>
        {
            float whip = m.Move is "tilt_down" or "air_back" ? (m.Striking ? 1 : 0.4f) : 0;
            for (int i = 0; i < 7; i++) links[i].RotationDegrees = new(0, MathF.Sin(m.Time * 2.4f - i * 0.6f) * 10, whip > 0 ? (i == 0 ? 20 : -3) * whip : (i == 0 ? 10 : -13) + x * 6 + y * 5 + MathF.Sin(m.Time * 1.8f - i * 0.5f) * 5);
        });
        return r;
    }

    // ---------------------------------------------------------------- Gantry

    static Rig Gantry(int skin)
    {
        var r = new Rig(skin) { Thigh = 0.46f, Shin = 0.50f, Upper = 0.44f, Fore = 0.42f, Size = 1.08f, Stars = 2.75f, Swoosh = new(1, 0.8f, 0.15f), Stretch = false };
        var yellow = r.Cloth("f5b71e"); var steel = r.M("8a97a8"); var dark = r.M("3b4452"); var stripe = r.Cloth("f5b71e", 0.022f, "2a2a30", 5); var glass = r.M("bff1ff", 0.012f); var lamp = r.M("fff2a0", 0); var red = r.M("e2402f"); var cable = r.M("4c5564", 0.01f);
        r.Joints(0.14f, 0.05f, 0.66f, 0.46f, 0.46f, 0.20f);
        Box(r.Hips, dark, 0, 0.03f, 0, 0.38f, 0.22f, 0.52f); Cone(r.Hips, steel, 0, 0.15f, 0, 0.19f, 0.19f, 0.10f);
        Box(r.Chest, yellow, 0, 0.27f, 0, 0.46f, 0.46f, 0.68f); Box(r.Chest, stripe, 0.02f, 0.06f, 0, 0.47f, 0.12f, 0.69f); Box(r.Chest, dark, 0.235f, 0.33f, 0, 0.02f, 0.18f, 0.40f);
        for (int i = -1; i <= 1; i++) Box(r.Chest, steel, 0.25f, 0.33f + i * 0.05f, 0, 0.015f, 0.02f, 0.34f);
        Box(r.Chest, dark, -0.30f, 0.26f, 0, 0.18f, 0.36f, 0.50f);   // counterweight
        foreach (int s in Both) Ball(r.Chest, red, 0.20f, 0.52f, 0.28f * s, 0.045f, 0.045f, 0.045f);
        // The cab
        var h = r.Head;
        Box(h, yellow, 0, 0.17f, 0, 0.36f, 0.34f, 0.44f); Box(h, glass, 0.165f, 0.21f, 0, 0.05f, 0.19f, 0.37f); Box(h, dark, 0, 0.36f, 0, 0.42f, 0.05f, 0.50f);
        r.EyePair(0.185f, 0.215f, 0.09f, 0.055f, "24303f", "2a2a30", 1.0f);
        Box(r.MouthShut, dark, 0.185f, 0.055f, 0, 0.02f, 0.03f, 0.22f); Box(r.MouthOpen, dark, 0.185f, 0.05f, 0, 0.02f, 0.09f, 0.24f);
        var beacon = Ball(h, red, -0.06f, 0.44f, 0, 0.06f, 0.075f, 0.06f); r.Extras.Add(m => beacon.Scale = new Vector3(0.06f, 0.075f, 0.06f) * (m.Winding ? 1.25f + 0.25f * MathF.Sin(m.Time * 40) : 1));
        // A lattice mast over the back
        var mast = Group(h, -0.12f, 0.38f, 0); mast.RotationDegrees = new(0, 0, -34);
        foreach (int s in Both) Box(mast, yellow, 0, 0.32f, 0.07f * s, 0.045f, 0.66f, 0.04f); for (int i = 0; i < 5; i++) Box(mast, steel, 0, 0.08f + i * 0.13f, 0, 0.03f, 0.03f, 0.20f, i % 2 == 0 ? 38 : -38);
        // Left arm ends in a fist, the right in the hook
        foreach (int o in new[] { 0, 2 })
        {
            Ball(r.J[o], steel, 0, 0, 0, 0.145f, 0.145f, 0.13f); Box(r.J[o], yellow, 0, -r.Upper / 2, 0, 0.17f, r.Upper, 0.15f); Ball(r.J[o + 1], steel, 0, 0, 0, 0.105f, 0.105f, 0.12f); Box(r.J[o + 1], stripe, 0, -r.Fore / 2, 0, 0.19f, r.Fore, 0.17f);
        }
        Box(r.J[11], steel, 0.02f, -0.06f, 0, 0.24f, 0.22f, 0.24f); for (int i = -1; i <= 1; i++) Box(r.J[11], dark, 0.13f, -0.10f, i * 0.075f, 0.05f, 0.12f, 0.06f);
        Cone(r.J[10], cable, 0, -0.05f, 0, 0.03f, 0.03f, 0.18f); Ball(r.J[10], red, 0, -0.15f, 0, 0.085f, 0.085f, 0.085f);
        for (int i = 0; i < 8; i++) { float a = Mathf.DegToRad(100 - i * 36); Ball(r.J[10], steel, 0.02f + MathF.Cos(a) * 0.12f, -0.34f + MathF.Sin(a) * 0.12f, 0, 0.042f, 0.042f, 0.042f); }
        for (int o = 4; o <= 6; o += 2)
        {
            Box(r.J[o], steel, 0, -r.Thigh / 2, 0, 0.15f, r.Thigh, 0.13f); Ball(r.J[o + 1], dark, 0, 0, 0, 0.11f, 0.11f, 0.11f); Box(r.J[o + 1], yellow, 0, -r.Shin / 2 + 0.02f, 0, 0.19f, r.Shin - 0.14f, 0.17f);
            Box(r.J[o + 1], dark, 0.06f, -r.Shin + 0.05f, 0, 0.46f, 0.12f, 0.25f); for (int i = 0; i < 3; i++) Cone(r.J[o + 1], steel, -0.09f + i * 0.15f, -r.Shin + 0.05f, 0, 0.05f, 0.05f, 0.27f, 90);
        }
        Ball(r.Chest, lamp, 0.245f, 0.13f, 0.27f, 0.02f, 0.05f, 0.05f); Ball(r.Chest, lamp, 0.245f, 0.13f, -0.27f, 0.02f, 0.05f, 0.05f);
        return r;
    }

    // ---------------------------------------------------------------- Glug

    static Rig Glug(int skin)
    {
        var r = new Rig(skin) { Thigh = 0.20f, Shin = 0.20f, Upper = 0.24f, Fore = 0.24f, Size = 1.02f, Stars = 1.85f, Stretch = false };
        r.Swoosh = r.Shift(new("ff4f9a"));
        var tin = r.M("b9c4cf"); var rim = r.M("8d99a6"); var label = r.Cloth("ff4f9a"); var paint = r.Cloth("ff4f9a"); var paint2 = r.M("ffffff", 0); var boot = r.M("5a6470"); var arm = r.M("9aa6b2"); var glove = r.Cloth("ff4f9a"); var wood = r.M("c98a4b");
        r.Joints(0.06f, 0, 0.92f, 0.48f, 0.42f, 0.17f, 0.06f);
        var c = r.Chest;
        Cone(c, tin, 0, 0.45f, 0, 0.40f, 0.42f, 0.88f); Cone(c, label, 0, 0.40f, 0, 0.412f, 0.422f, 0.50f); foreach (float y in new[] { 0.03f, 0.88f }) Ring(c, rim, 0, y, 0, 0.415f, 0.03f);
        Ball(c, rim, -0.20f, 0.18f, 0.36f, 0.10f, 0.09f, 0.03f, 0, 25); Ball(c, rim, 0.10f, 0.72f, -0.40f, 0.12f, 0.08f, 0.03f);   // dents
        for (int i = 0; i < 9; i++) { float a = i * MathF.Tau / 9 + 0.3f, l = 0.10f + 0.12f * (i * 5 % 4) / 3f; Tube(c, paint, MathF.Cos(a) * 0.415f, 0.86f - l / 2, MathF.Sin(a) * 0.415f, 0.05f, l + 0.08f); }
        // Face sits on the label
        r.Head.RemoveChild(r.Eyes); r.Head.RemoveChild(r.Shut); r.Head.RemoveChild(r.MouthOpen); r.Head.RemoveChild(r.MouthShut); c.AddChild(r.Eyes); c.AddChild(r.Shut); c.AddChild(r.MouthOpen); c.AddChild(r.MouthShut);
        r.EyePair(0.395f, 0.52f, 0.125f, 0.088f, "2b2340", null); r.Mouth(0.42f, 0.27f, 0.10f, false);
        // The lid is a hat that lifts on a spurt of paint
        var lid = r.Head; Cone(lid, tin, 0, 0.02f, 0, 0.44f, 0.44f, 0.07f); Cone(lid, tin, 0, 0.07f, 0, 0.35f, 0.33f, 0.05f); Ring(lid, rim, 0, 0.0f, 0, 0.435f, 0.025f); Ball(lid, paint, 0.12f, 0.10f, 0.08f, 0.16f, 0.03f, 0.13f);
        var spurt = Tube(c, paint, 0, 0.92f, 0, 0.17f, 0.36f); spurt.Visible = false;
        r.Extras.Add(m => { bool up = m.Striking && m.Move is "tilt_up" or "air_up" && m.Striking || m.Striking && m.Move is "smash_up" or "special_up" && m.Striking; float k = up ? 0.42f : m.State == Core.State.Hitstun ? 0.18f : 0; lid.Position = lid.Position.Lerp(new(0, 0.92f + k, 0), 0.5f); spurt.Visible = lid.Position.Y > 1.02f; });
        var wire = Group(c, 0, 0.70f, 0); for (int i = 0; i <= 12; i++) { float a = Mathf.DegToRad(i * 15); Ball(wire, rim, -MathF.Sin(a) * 0.30f, -MathF.Sin(a) * 0.36f, MathF.Cos(a) * 0.44f, 0.022f, 0.022f, 0.05f); }
        r.Springy(wire, 130, 5, (n, x, y, _) => n.RotationDegrees = new(0, 0, x * 40 + y * 25));
        r.Arms(arm, arm, glove, 0.05f, 0.05f, 0.105f);
        // Blaster in one hand, roller in the other
        var b = r.J[10]; Tube(b, boot, 0, -0.14f, 0, 0.07f, 0.32f); Ball(b, paint, 0.10f, -0.10f, 0, 0.09f, 0.09f, 0.08f); Cone(b, rim, 0, -0.32f, 0, 0.055f, 0.075f, 0.10f);
        var o = r.J[11]; Tube(o, wood, 0, -0.10f, 0, 0.03f, 0.30f); Cone(o, paint, 0, -0.34f, 0, 0.075f, 0.075f, 0.34f, 90);
        r.LegPair(arm, arm, boot, 0.075f, 0.075f, 0.17f, 0.09f, 0.125f);
        return r;
    }

    // ---------------------------------------------------------------- Gog

    static Rig Gog(int skin)
    {
        var r = new Rig(skin) { Thigh = 0.42f, Shin = 0.44f, Upper = 0.33f, Fore = 0.31f, Size = 0.86f, Stars = 2.25f, Swoosh = new(0.55f, 0.88f, 1), Stretch = true };
        var flesh = r.M("f4c3a0"); var hair = r.M("f6cf52"); var jacket = r.Cloth("19a7a0"); var panel = r.Cloth("ff8a3d"); var salop = r.M("2c3350"); var boot = r.M("e9edf2"); var clip = r.Cloth("ff8a3d", 0.012f); var glove = r.M("2c3350"); var ski = r.Cloth("e83f6f"); var skiTop = r.M("ffffff", 0); var pole = r.M("5b6677", 0.012f); var frame = r.M("20242e", 0.008f); var lens = r.M("7fd8ff", 0.012f); var strap = r.Cloth("e83f6f"); var blush = r.M("f3897d", 0);
        r.Joints(0.12f, 0.03f, 0.74f, 0.52f, 0.36f, 0.14f);
        Ball(r.Hips, salop, 0, 0.0f, 0, 0.21f, 0.18f, 0.25f);
        // Baggy ski jacket
        Ball(r.Chest, jacket, 0, 0.12f, 0, 0.27f, 0.24f, 0.32f); Ball(r.Chest, jacket, 0.01f, 0.40f, 0, 0.255f, 0.26f, 0.355f); Ball(r.Chest, panel, 0.005f, 0.52f, 0, 0.245f, 0.15f, 0.345f);
        Box(r.Chest, salop, 0.262f, 0.28f, 0, 0.02f, 0.52f, 0.03f, 0, 0, 3); Mats.Capsule(r.Chest, jacket, new(0, 0.66f, 0), 0.07f, 0.2f, new(90, 0, 0), new(2.0f, 1.3f, 1.15f));
        Tube(r.Chest, flesh, 0.02f, 0.68f, 0, 0.09f, 0.24f);
        var h = r.Head;
        Ball(h, flesh, 0, 0.20f, 0, 0.23f, 0.255f, 0.225f); Ball(h, flesh, 0.05f, 0.06f, 0, 0.17f, 0.12f, 0.165f); Ball(h, flesh, 0.235f, 0.155f, 0, 0.05f, 0.045f, 0.042f);
        foreach (int s in Both) { Ball(h, blush, 0.18f, 0.11f, 0.13f * s, 0.028f, 0.04f, 0.05f, 0, -35 * s); Ring(h, frame, 0.252f, 0.225f, 0.095f * s, 0.075f, 0.011f, 0, -14 * s, 90); Box(h, frame, 0.12f, 0.235f, 0.222f * s, 0.26f, 0.018f, 0.012f); }
        Box(h, frame, 0.268f, 0.23f, 0, 0.014f, 0.016f, 0.05f);
        r.EyePair(0.19f, 0.225f, 0.09f, 0.045f, "3a7fc4", "d3a52e"); r.Mouth(0.208f, 0.04f, 0.08f);
        // Loose blond curls, no hat
        for (int i = 0; i < 26; i++)
        {
            float a = i * 2.4f, y = 1 - i / 26f * 1.25f, w = MathF.Sqrt(MathF.Max(0, 1 - y * y));
            float x = MathF.Cos(a) * w; if (x > 0.35f && y < 0.55f) continue;
            Ball(h, hair, -0.03f + x * 0.225f, 0.27f + y * 0.215f, MathF.Sin(a) * w * 0.235f, 0.088f, 0.082f, 0.088f);
        }
        // Goggles pushed up on top of the head
        Mats.Ring(h, strap, new(-0.01f, 0.40f, 0), 0.225f, 0.028f, new(0, 0, 22)); Ball(h, lens, 0.165f, 0.475f, 0, 0.055f, 0.085f, 0.185f, 0, 0, 28); Ball(h, frame, 0.150f, 0.470f, 0, 0.052f, 0.10f, 0.20f, 0, 0, 28);
        r.Arms(jacket, jacket, glove, 0.115f, 0.105f, 0.10f);
        foreach (int k in new[] { 10, 11 }) { Cone(r.J[k], pole, 0, -0.42f, 0, 0.014f, 0.018f, 1.0f); Cone(r.J[k], clip, 0, -0.80f, 0, 0.075f, 0.02f, 0.03f); Cone(r.J[k], pole, 0, -0.95f, 0, 0.002f, 0.014f, 0.08f); Tube(r.J[k], glove, 0, 0.05f, 0, 0.03f, 0.14f); }
        r.LegPair(salop, salop, boot, 0.13f, 0.12f, 0.17f, 0.10f, 0.12f);
        foreach (int k in new[] { 5, 7 })
        {
            Tube(r.J[k], boot, 0, -r.Shin + 0.16f, 0, 0.125f, 0.32f); Box(r.J[k], clip, 0.11f, -r.Shin + 0.17f, 0, 0.05f, 0.035f, 0.16f); Box(r.J[k], clip, 0.11f, -r.Shin + 0.25f, 0, 0.05f, 0.03f, 0.16f);
            Box(r.J[k], ski, 0.04f, -r.Shin - 0.015f, 0, 1.35f, 0.035f, 0.15f).Name = "ski"; Box(r.J[k], skiTop, 0.30f, -r.Shin + 0.006f, 0, 0.36f, 0.01f, 0.06f); Box(r.J[k], ski, 0.79f, -r.Shin + 0.055f, 0, 0.24f, 0.035f, 0.14f, 0, 0, 34); 
        }
        return r;
    }

    // ---------------------------------------------------------------- Arun

    static Rig Arun(int skin)
    {
        var r = new Rig(skin) { Thigh = 0.38f, Shin = 0.40f, Upper = 0.31f, Fore = 0.29f, Size = 0.82f, Stars = 2.15f, Swoosh = new(0.2f, 1, 0.75f), Stretch = false };
        var flesh = r.M("a5672f"); var hair = r.M("1d181c"); var hood = r.Cloth("5b55d6"); var tee = r.M("e8e8ee"); var jeans = r.M("39425a"); var shoe = r.M("f4f4f6"); var sole = r.Cloth("5b55d6", 0.012f); var pack = r.Cloth("2f9e6e"); var packD = r.M("26313a"); var metal = r.M("c3cad4", 0.014f); var screen = r.M("49f0c2", 0); var key = r.M("30343d", 0); var blush = r.M("c0663f", 0);
        r.Joints(0.11f, 0.03f, 0.70f, 0.49f, 0.31f, 0.12f);
        Ball(r.Hips, jeans, 0, 0, 0, 0.19f, 0.17f, 0.22f);
        Ball(r.Chest, hood, 0, 0.14f, 0, 0.215f, 0.22f, 0.255f); Ball(r.Chest, hood, 0.01f, 0.38f, 0, 0.215f, 0.24f, 0.30f); Ball(r.Chest, tee, 0.14f, 0.55f, 0, 0.09f, 0.08f, 0.10f);
        Box(r.Chest, hood, 0.205f, 0.13f, 0, 0.04f, 0.13f, 0.28f); foreach (int s in Both) Tube(r.Chest, tee, 0.225f, 0.42f, 0.055f * s, 0.011f, 0.20f);
        Mats.Capsule(r.Chest, hood, new(-0.08f, 0.60f, 0), 0.09f, 0.2f, new(90, 0, 0), new(1.5f, 1.0f, 1.2f));
        Tube(r.Chest, flesh, 0.02f, 0.63f, 0, 0.085f, 0.24f);
        // A bulging backpack with cables hanging out
        var bag = Group(r.Chest, -0.26f, 0.30f, 0); Ball(bag, pack, -0.06f, 0.0f, 0, 0.23f, 0.32f, 0.27f); Ball(bag, pack, -0.20f, -0.08f, 0, 0.12f, 0.16f, 0.20f); Box(bag, packD, -0.05f, 0.27f, 0, 0.16f, 0.05f, 0.22f); Box(bag, metal, -0.02f, 0.36f, 0.06f, 0.05f, 0.20f, 0.12f, 14); for (int i = 0; i < 4; i++) Tube(bag, i % 2 == 0 ? screen : packD, -0.12f, -0.22f - i * 0.03f, -0.12f + i * 0.08f, 0.015f, 0.26f, 0, 0, 12 - i * 6);
        foreach (int s in Both) Box(r.Chest, packD, 0.10f, 0.42f, 0.18f * s, 0.24f, 0.28f, 0.05f, 0, 0, -8);
        r.Springy(bag, 140, 8, (n, x, y, m) => { n.RotationDegrees = new(0, m.Move == "air_back" && m.Striking ? 40 : 0, x * 14 + y * 10); });
        var h = r.Head;
        Ball(h, flesh, 0, 0.20f, 0, 0.23f, 0.25f, 0.225f); Ball(h, flesh, 0.05f, 0.07f, 0, 0.165f, 0.12f, 0.16f); Ball(h, flesh, 0.235f, 0.16f, 0, 0.05f, 0.045f, 0.042f);
        foreach (int s in Both) { Ball(h, flesh, -0.01f, 0.17f, 0.225f * s, 0.035f, 0.06f, 0.03f); Ball(h, blush, 0.18f, 0.11f, 0.13f * s, 0.025f, 0.035f, 0.045f, 0, -35 * s); }
        r.EyePair(0.19f, 0.225f, 0.09f, 0.052f, "3a2413", "1d181c", 1.3f); r.Mouth(0.208f, 0.045f, 0.075f);
        // Wolf cut: choppy layers on top, longer at the neck
        Ball(h, hair, -0.05f, 0.30f, 0, 0.225f, 0.215f, 0.25f);
        for (int i = 0; i < 9; i++) { float z = -0.2f + i * 0.05f; Cone(h, hair, 0.13f + 0.02f * (i % 2), 0.41f, z, 0.062f, 0.004f, 0.24f, z * 60, 0, -128 - 9 * (i % 3)); }
        for (int i = 0; i < 9; i++) { float a = Mathf.DegToRad(100 + i * 20); Cone(h, hair, MathF.Cos(a) * 0.20f, 0.07f, MathF.Sin(a) * 0.225f, 0.088f, 0.006f, 0.42f, 180 + MathF.Sin(a) * 18, 0, -MathF.Cos(a) * 22); }
        for (int i = 0; i < 7; i++) { float a = i * MathF.Tau / 7; Cone(h, hair, -0.05f + MathF.Cos(a) * 0.09f, 0.48f, MathF.Sin(a) * 0.10f, 0.08f, 0.004f, 0.17f, MathF.Sin(a) * 60, 0, -MathF.Cos(a) * 60); }
        r.Arms(hood, hood, flesh, 0.088f, 0.080f, 0.085f);
        // The laptop, always open
        var lap = r.J[11]; Box(lap, metal, 0.03f, -0.10f, 0, 0.035f, 0.30f, 0.42f); Box(lap, key, 0.052f, -0.10f, 0, 0.006f, 0.22f, 0.36f); var lid = Group(lap, 0.03f, 0.05f, 0); lid.RotationDegrees = new(0, 0, -70); Box(lid, metal, 0, 0.15f, 0, 0.025f, 0.30f, 0.42f); var glow = Box(lid, screen, 0.016f, 0.15f, 0, 0.006f, 0.25f, 0.37f); glow.Name = "screen";
        Ball(r.J[10], screen, 0.03f, -0.09f, 0, 0.035f, 0.035f, 0.035f);
        r.LegPair(jeans, jeans, shoe, 0.095f, 0.082f, 0.18f, 0.085f, 0.11f); foreach (int k in new[] { 5, 7 }) Ball(r.J[k], sole, 0.065f, -r.Shin + 0.015f, 0, 0.185f, 0.03f, 0.115f);
        return r;
    }

    // ---------------------------------------------------------------- Luc

    static Rig Luc(int skin)
    {
        var r = new Rig(skin) { Thigh = 0.41f, Shin = 0.43f, Upper = 0.32f, Fore = 0.30f, Size = 0.84f, Stars = 2.25f, Swoosh = new(1, 0.5f, 0.15f), Stretch = false };
        var flesh = r.M("eeb48c"); var hair = r.M("4a2f20"); var coat = r.Cloth("dc2f2f"); var coat2 = r.Cloth("c42626"); var linen = r.M("5f8fd6"); var shoe = r.M("7a4d2c"); var cap = r.M("2456b8"); var peak = r.M("1b418c"); var glove = r.M("3b3f4a"); var metal = r.M("cfd6de"); var fire = r.M("ffb52e", 0); var badge = r.M("ffffff", 0); var blush = r.M("f0907c", 0);
        r.Joints(0.12f, 0.03f, 0.74f, 0.51f, 0.38f, 0.125f);
        Ball(r.Hips, linen, 0, 0, 0, 0.20f, 0.17f, 0.23f);
        // Puffy coat in fat quilted rings
        for (int i = 0; i < 4; i++) Ball(r.Chest, i % 2 == 0 ? coat : coat2, 0, 0.06f + i * 0.145f, 0, 0.285f - i * 0.012f, 0.115f, 0.35f - MathF.Abs(i - 1.5f) * 0.012f);
        Mats.Capsule(r.Chest, coat, new(0, 0.64f, 0), 0.09f, 0.2f, new(90, 0, 0), new(1.8f, 1.1f, 1.25f)); Box(r.Chest, glove, 0.275f, 0.30f, 0, 0.02f, 0.50f, 0.025f); Ball(r.Chest, badge, 0.26f, 0.44f, 0.15f, 0.02f, 0.05f, 0.05f);
        Tube(r.Chest, flesh, 0.02f, 0.68f, 0, 0.09f, 0.22f);
        // A small booster on the back
        var boost = Group(r.Chest, -0.31f, 0.28f, 0); Tube(boost, metal, 0, 0.06f, 0, 0.10f, 0.42f); Cone(boost, r.Cloth("dc2f2f"), 0, 0.32f, 0, 0.10f, 0.01f, 0.16f); Cone(boost, glove, 0, -0.19f, 0, 0.11f, 0.07f, 0.12f);
        var flame = Cone(boost, fire, 0, -0.42f, 0, 0.005f, 0.085f, 0.40f); r.Extras.Add(m => { flame.Visible = m.Striking && m.Move is "special_up" or "special_side" or "dash_attack" or "smash_side" && m.Striking; flame.Scale = new(1, 0.8f + 0.4f * MathF.Abs(MathF.Sin(m.Time * 50)), 1); });
        var h = r.Head;
        Ball(h, flesh, 0, 0.20f, 0, 0.23f, 0.25f, 0.225f); Ball(h, flesh, 0.05f, 0.06f, 0, 0.17f, 0.125f, 0.165f); Ball(h, flesh, 0.24f, 0.155f, 0, 0.055f, 0.05f, 0.045f);
        foreach (int s in Both) { Ball(h, flesh, -0.01f, 0.16f, 0.225f * s, 0.035f, 0.06f, 0.03f); Ball(h, blush, 0.18f, 0.11f, 0.13f * s, 0.025f, 0.035f, 0.045f, 0, -35 * s); Ball(h, hair, -0.05f, 0.21f, 0.19f * s, 0.12f, 0.13f, 0.06f); }
        r.EyePair(0.19f, 0.225f, 0.088f, 0.048f, "5a7d9a", "3f281b"); r.Mouth(0.21f, 0.04f, 0.08f); Ball(h, hair, -0.12f, 0.17f, 0, 0.14f, 0.15f, 0.19f);
        Ball(h, cap, -0.01f, 0.345f, 0, 0.25f, 0.17f, 0.25f); Ball(h, peak, 0.24f, 0.315f, 0, 0.17f, 0.025f, 0.17f, 0, 0, -8); Ball(h, badge, 0.205f, 0.41f, 0, 0.03f, 0.05f, 0.05f, 0, 0, 30); Ball(h, peak, -0.01f, 0.515f, 0, 0.03f, 0.02f, 0.03f);
        r.Arms(coat, coat2, glove, 0.128f, 0.112f, 0.105f);
        foreach (int k in new[] { 10, 11 }) { Ball(r.J[k], metal, 0.05f, -0.03f, 0, 0.06f, 0.06f, 0.085f); }
        r.LegPair(linen, linen, shoe, 0.115f, 0.108f, 0.18f, 0.085f, 0.11f);
        return r;
    }

    // ---------------------------------------------------------------- James

    static Rig James(int skin)
    {
        var r = new Rig(skin) { Thigh = 0.52f, Shin = 0.52f, Upper = 0.40f, Fore = 0.40f, Size = 0.80f, Stars = 2.6f, Swoosh = new(0.62f, 0.5f, 1), Stretch = false };
        var flesh = r.M("cfd6e6"); var py = r.Cloth("5d74c8", 0.022f, "f3f1ff", 7); var hair = r.M("211b2c"); var hat = r.M("2a2338"); var band = r.Cloth("a83a6a"); var wing = r.M("4a3a63"); var slip = r.Cloth("a83a6a"); var fang = r.M("ffffff", 0); var bag = r.M("9a9bc0", 0); var button = r.M("ffffff", 0);
        r.Joints(0.11f, 0.04f, 0.78f, 0.58f, 0.25f, 0.10f);
        Ball(r.Hips, py, 0, 0, 0, 0.165f, 0.16f, 0.19f);
        Ball(r.Chest, py, 0, 0.16f, 0, 0.165f, 0.27f, 0.20f); Ball(r.Chest, py, 0, 0.44f, 0, 0.175f, 0.22f, 0.245f); for (int i = 0; i < 3; i++) Ball(r.Chest, button, 0.175f, 0.18f + i * 0.15f, 0, 0.012f, 0.02f, 0.02f);
        foreach (int s in Both) Box(r.Chest, py, 0.13f, 0.58f, 0.075f * s, 0.06f, 0.10f, 0.13f, 24 * s, 0, 20); Tube(r.Chest, flesh, 0.01f, 0.72f, 0, 0.07f, 0.30f);
        var h = r.Head;
        Ball(h, flesh, 0, 0.21f, 0, 0.195f, 0.265f, 0.19f); Ball(h, flesh, 0.04f, 0.05f, 0, 0.14f, 0.12f, 0.12f); Ball(h, flesh, 0.205f, 0.17f, 0, 0.05f, 0.06f, 0.032f, 0, 0, 14);
        foreach (int s in Both) { Cone(h, flesh, -0.02f, 0.21f, 0.22f * s, 0.05f, 0.004f, 0.17f, 60 * s); Ball(h, bag, 0.165f, 0.165f, 0.08f * s, 0.02f, 0.022f, 0.045f); Cone(h, hair, 0.02f, 0.22f, 0.18f * s, 0.045f, 0.004f, 0.18f, 180); }
        r.EyePair(0.16f, 0.235f, 0.08f, 0.05f, "a8324a", "211b2c", 0.85f); r.BrowRest = -14;
        // Heavy eyelids
        foreach (int s in Both) Ball(r.Eyes, flesh, 0.17f, 0.268f, 0.08f * s, 0.047f, 0.036f, 0.056f, 0, -20 * s, -8);
        r.Mouth(0.172f, 0.045f, 0.05f, false); foreach (int s in Both) { Cone(r.MouthShut, fang, 0.188f, 0.022f, 0.03f * s, 0.012f, 0.001f, 0.045f, 180); Cone(r.MouthOpen, fang, 0.195f, 0.06f, 0.028f * s, 0.013f, 0.001f, 0.05f, 180); }
        Ball(h, hair, -0.045f, 0.32f, 0, 0.18f, 0.18f, 0.195f); Cone(h, hair, 0.12f, 0.40f, 0, 0.07f, 0.004f, 0.16f, 180, 0, 20);
        // Crooked top hat with bat wings
        var top = Group(h, -0.02f, 0.45f, 0); top.RotationDegrees = new(-12, 0, 12); Cone(top, hat, 0, 0, 0, 0.30f, 0.30f, 0.035f); Cone(top, hat, 0, 0.19f, 0, 0.185f, 0.215f, 0.36f); Cone(top, band, 0, 0.06f, 0, 0.192f, 0.196f, 0.08f);
        foreach (int s in Both)
        {
            var w = Group(top, 0, 0.17f, 0.18f * s);
            for (int i = 0; i < 3; i++) Cone(w, wing, 0, 0.05f - i * 0.05f, (0.08f + i * 0.085f) * s, 0.075f, 0.005f, 0.19f - i * 0.02f, (70 + i * 16) * s); Ball(w, wing, 0, 0.09f, 0.14f * s, 0.018f, 0.025f, 0.15f, -20 * s);
            r.Extras.Add(m => w.RotationDegrees = new((m.Move is "smash_up" or "air_up" or "special_up" && m.Striking ? -55 : MathF.Sin(m.Time * (m.Ground ? 3 : 16)) * (m.Ground ? 8 : 34)) * s, 0, 0));
        }
        r.Extras.Add(m => top.Visible = !(m.Move == "special_neutral" && m.Striking));
        r.Arms(py, py, flesh, 0.068f, 0.075f, 0.075f); foreach (int o in new[] { 1, 3 }) Cone(r.J[o], py, 0, -r.Fore + 0.02f, 0, 0.125f, 0.075f, 0.20f);   // long sleeves
        r.LegPair(py, py, slip, 0.08f, 0.078f, 0.19f, 0.08f, 0.10f); foreach (int k in new[] { 5, 7 }) foreach (int s in Both) Cone(r.J[k], slip, 0.16f, -r.Shin + 0.13f, 0.045f * s, 0.03f, 0.004f, 0.09f);
        return r;
    }

    // ---------------------------------------------------------------- Kettle

    static Rig Kettle(int skin)
    {
        var r = new Rig(skin) { Thigh = 0.19f, Shin = 0.20f, Upper = 0.24f, Fore = 0.24f, Size = 1.0f, Stars = 1.75f, Swoosh = new(0.85f, 0.95f, 1), Stretch = false };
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
        var spout = Group(c, 0.30f, 0.30f, 0.30f); spout.RotationDegrees = new(0, -28, 0); for (int i = 0; i < 7; i++) { float t = i / 6f; Ball(spout, pot, 0.08f + t * 0.30f, t * t * 0.36f, 0, 0.115f - t * 0.05f, 0.115f - t * 0.05f, 0.10f - t * 0.04f); } Ring(spout, brass, 0.39f, 0.39f, 0, 0.06f, 0.02f, 0, 0, -38);
        for (int i = 0; i <= 10; i++) { float a = Mathf.DegToRad(100 + i * 16); Ball(c, brass, -0.36f + MathF.Cos(a) * 0.27f, 0.42f + MathF.Sin(a) * 0.27f, 0, 0.045f, 0.045f, 0.05f); }
        // Lid, with a knob that rattles when it boils
        var lid = r.Head; Ball(lid, pot, 0, 0.02f, 0, 0.255f, 0.10f, 0.255f); Ring(lid, brass, 0, 0, 0, 0.25f, 0.02f); Ball(lid, brass, 0, 0.14f, 0, 0.06f, 0.06f, 0.06f);
        r.Extras.Add(m => { bool boil = m.Move is "smash_up" or "special_up" or "tilt_up" or "smash_side" or "special_side" or "air_up"; float k = boil && m.Striking ? 0.16f + 0.05f * MathF.Sin(m.Time * 60) : boil && m.Winding ? 0.03f * MathF.Abs(MathF.Sin(m.Time * 50)) : 0; lid.Position = lid.Position.Lerp(new(0, 0.80f + k, 0), 0.5f); });
        r.Arms(dark, dark, cream, 0.045f, 0.045f, 0.10f); foreach (int o in new[] { 1, 3 }) Ball(r.J[o], brass, 0, 0, 0, 0.065f, 0.065f, 0.065f);
        Tube(r.J[10], r.M("d6dde4", 0.012f), 0, -0.18f, 0, 0.018f, 0.34f); Ball(r.J[10], r.M("d6dde4", 0.012f), 0, -0.36f, 0, 0.05f, 0.08f, 0.02f);   // teaspoon
        r.LegPair(dark, dark, brass, 0.055f, 0.055f, 0.15f, 0.08f, 0.12f);
        return r;
    }
}
