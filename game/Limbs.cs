using Godot;

namespace StanleyCup;

/// A stretch of an arm or leg in one material. 0 is the shoulder or hip, 1 the elbow or knee, 2 the wrist or ankle.
public readonly record struct Sleeve(float From, float To, Material Mat, float Loose = 0, float Folds = 0, float A0 = -MathF.PI, float A1 = MathF.PI);

/// Arms and legs that are one skin from shoulder to wrist. The shader bends them at the elbow and knee, so there is no ball in the joint.
public sealed partial class Rig
{
    static readonly StringName BendName = "bend", HingeName = "hinge";
    readonly List<(MeshInstance3D mesh, int joint)> skins = [];

    /// Marks a surface that hangs from an upper joint but covers the lower one too.
    public MeshInstance3D Bends(MeshInstance3D m, int upper, float zone = 0.10f)
    {
        m.ExtraCullMargin = 1; m.SetInstanceShaderParameter(HingeName, new Vector2(-(upper < 4 ? Upper : Thigh), zone)); m.SetInstanceShaderParameter(BendName, new Vector4(0, 0, 0, 1)); skins.Add((m, upper + 1)); return m;
    }

    void BendSkins() { foreach (var (m, j) in skins) { var q = J[j].Quaternion.Normalized(); if (q.W < 0) q = -q; m.SetInstanceShaderParameter(BendName, new Vector4(q.X, q.Y, q.Z, q.W)); } }

    static float Hill(float x, float at, float wide) { float d = (x - at) / wide; return MathF.Exp(-d * d); }
    static float Facing(float a, float at, float wide) { float d = MathF.IEEERemainder(a - at, MathF.Tau) / wide; return MathF.Exp(-d * d); }

    /// How thick an arm is. brawn is 0 for slender, 1 for a weightlifter. a = 0 is the front.
    static float ArmShape(float u, float a, float outside, float top, float low, float brawn)
    {
        float r = Tailor.Curve(u, (-0.2f, top * 1.12f), (0.15f, top * 1.16f), (0.55f, top), (0.92f, Mathf.Lerp(top, low, 0.6f) * 0.95f), (1.05f, low * 1.06f), (1.28f, low * 1.16f), (1.7f, low * 0.86f), (1.95f, low * 0.72f), (2.1f, low * 0.74f));
        r += top * (0.10f + 0.30f * brawn) * Hill(u, 0.18f, 0.22f) * Facing(a, outside, 1.1f) + top * (0.08f + 0.34f * brawn) * Hill(u, 0.56f, 0.20f) * Facing(a, 0, 0.8f) + top * (0.05f + 0.22f * brawn) * Hill(u, 0.48f, 0.24f) * Facing(a, MathF.PI, 0.8f);
        r += low * 0.24f * Hill(u, 1.0f, 0.10f) * Facing(a, MathF.PI, 0.55f);                       // the point of the elbow
        r += low * (0.10f + 0.24f * brawn) * Hill(u, 1.27f, 0.18f) * Facing(a, outside, 0.9f) - low * 0.10f * Hill(u, 1.0f, 0.12f) * Facing(a, 0, 0.8f);
        return r * (1 + 0.10f * Mathf.SmoothStep(1.6f, 2, u) * MathF.Cos(2 * a));                       // wrists are wider than they are deep
    }

    static float LegShape(float u, float a, float outside, float top, float low, float brawn)
    {
        float r = Tailor.Curve(u, (-0.2f, top * 1.10f), (0.12f, top * 1.20f), (0.5f, top * 1.02f), (0.88f, Mathf.Lerp(top, low, 0.65f)), (1.06f, low * 1.02f), (1.3f, low * 1.08f), (1.72f, low * 0.78f), (1.92f, low * 0.70f), (2.1f, low * 0.76f));
        r += top * (0.10f + 0.20f * brawn) * Hill(u, 0.45f, 0.28f) * Facing(a, 0.25f * MathF.Sign(outside), 0.9f) + top * (0.04f + 0.12f * brawn) * Hill(u, 0.5f, 0.25f) * Facing(a, MathF.PI, 0.9f);
        r += low * 0.20f * Hill(u, 1.0f, 0.10f) * Facing(a, 0, 0.6f);                                 // kneecap
        r += low * (0.26f + 0.24f * brawn) * Hill(u, 1.30f, 0.20f) * Facing(a, MathF.PI, 0.85f) - low * 0.06f * Hill(u, 1.35f, 0.3f) * Facing(a, 0, 0.6f);     // calf and shin
        return r;
    }

    public void Limb(int o, float top, float low, float brawn, params Sleeve[] parts)
    {
        bool leg = o >= 4; float up = leg ? Thigh : Upper, down = leg ? Shin : Fore, outside = o % 4 == 0 ? MathF.PI / 2 : -MathF.PI / 2;
        foreach (var s in parts)
        {
            float cap = top * (leg ? 0.75f : 1.0f); int rows = Math.Max(4, (int)((s.To - s.From) * 24)); float seed = o * 1.7f;
            Vector3 At(float a, float v)
            {
                // The first and last steps turn the edge of the cloth inwards, so it has a thickness
                float t = Math.Clamp((v - 0.02f) / 0.96f, 0, 1), u = Mathf.Lerp(s.From, s.To, t), y = u <= 1 ? -u * up : -up - (u - 1) * down; bool open = s.From <= 0;
                if (open) { float q = t * (s.To - s.From) * up; y = cap - q * (cap + (s.To <= 1 ? s.To * up : up + (s.To - 1) * down)) / ((s.To - s.From) * up); u = y > -up ? -y / up : 1 + (-y - up) / down; }
                float r = leg ? LegShape(u, a, outside, top, low, brawn) : ArmShape(u, a, outside, top, low, brawn);
                if (y > 0) r *= MathF.Sqrt(MathF.Max(0, 1 - y * y / (cap * cap * 1.001f)));
                if (s.Loose > 0)
                {
                    // Cloth hangs off the limb, bunches at the joint and creases where it bends
                    float bunch = Hill(u, 1, 0.20f) + 0.55f * Mathf.SmoothStep(s.To - 0.35f, s.To, u) + 0.35f * Hill(u, 0.05f, 0.2f);
                    r += s.Loose * (0.7f + 0.5f * Mathf.SmoothStep(s.To - 0.5f, s.To, u)) + s.Folds * bunch * (0.6f * MathF.Sin(u * 34 + 1.8f * MathF.Sin(a * 2 + seed) + seed) + 0.4f * MathF.Sin(u * 21 - a * 2 + seed * 2));
                }
                if (s.A1 - s.A0 > 6 && (v > 0.985f || !open && v < 0.015f)) r *= 0.80f;
                return new(MathF.Cos(a) * r, y, MathF.Sin(a) * r);
            }
            Bends(Tailor.Surface(J[o], s.Mat, At, 0, 1, s.A0, s.A1, round: s.A1 - s.A0 > 6 ? 30 : 6, rows: rows, lid: false), o, MathF.Max(0.075f, low * 1.05f));
        }
    }

    // ---------------------------------------------------------------- hands and feet

    /// A closed hand with fingers and a thumb. side is 1 or -1.
    public void Fist(Node3D low, Material m, float size, int side, float y)
    {
        var c = new List<Clay> { Clay.Block(0, -0.10f, 0, 0.42f, 0.50f, 0.62f, 0.26f), Clay.Roll(new(0, 0.62f, 0), new(0, 0.1f, 0), 0.40f, 0.44f) };
        for (int i = 0; i < 4; i++) { float z = -0.48f + i * 0.32f, l = 0.10f * MathF.Abs(i - 1.4f); c.Add(Clay.Roll(new(-0.18f, -0.52f + l * 0.6f, z), new(0.36f, -0.64f + l, z), 0.20f, 0.19f)); c.Add(Clay.Roll(new(0.40f, -0.60f + l, z), new(0.52f, -0.14f + l * 0.4f, z), 0.185f, 0.165f)); }
        c.Add(Clay.Roll(new(0.10f, 0.22f, 0.50f * side), new(0.52f, -0.06f, 0.42f * side), 0.22f, 0.19f)); c.Add(Clay.Roll(new(0.54f, -0.08f, 0.40f * side), new(0.68f, -0.24f, 0.10f * side), 0.18f, 0.14f));
        var n = Sculptor.Blob(low, m, 0.12f, 0.085f, [.. c]); n.Position = new(0, y, 0); n.Scale = Vector3.One * size;
    }

    /// A shoe, boot or paw, with its sole flat on the ground.
    public void Shoe(Node3D low, Material m, Material? sole, float len, float high, float wide, float ankle, float legUp = 0)
    {
        float f = -Shin; var at = Sculptor.Blob(low, m, 0.075f, 0.021f,
            Clay.Egg(-len * 0.34f, f + high * 0.62f, 0, len * 0.46f, high * 0.98f, wide * 0.80f), Clay.Egg(len * 0.30f, f + high * 0.52f, 0, len * 0.62f, high * 0.72f, wide * 0.90f), Clay.Egg(len * 0.86f, f + high * 0.44f, 0, len * 0.46f, high * 0.56f, wide * 0.95f),
            Clay.Roll(new(0, f + high * 0.9f, 0), new(-0.01f, f + high * 1.55f + legUp, 0), ankle * 1.12f, ankle * (legUp > 0 ? 1.22f : 1.0f)), Clay.Block(len * 0.30f, f + high * 0.16f, 0, len * 0.95f, high * 0.18f, wide * 0.80f, high * 0.16f));
        if (sole != null) Sculptor.Blob(low, sole, 0.05f, 0.021f, Clay.Block(len * 0.02f, f + high * 0.10f, 0, len * 0.72f, high * 0.17f, wide * 0.84f, high * 0.15f), Clay.Egg(len * 0.82f, f + high * 0.10f, 0, len * 0.56f, high * 0.17f, wide * 1.0f));
    }

    /// A tall wheat-coloured work boot: padded collar, a chunky ridged sole, and laces up the front.
    public void WorkBoot(Node3D low, Material hide, Material sole, Material collar, Material lace, Material eye)
    {
        float f = -Shin; const float len = 0.185f, wide = 0.128f;
        // The shaft and the round toe
        Sculptor.Blob(low, hide, 0.06f, 0.019f, Clay.Egg(-0.045f, f + 0.085f, 0, 0.098f, 0.085f, 0.098f), Clay.Egg(0.075f, f + 0.085f, 0, 0.125f, 0.072f, 0.104f), Clay.Egg(0.170f, f + 0.080f, 0, 0.088f, 0.066f, 0.108f), Clay.Roll(new(-0.012f, f + 0.12f, 0), new(-0.022f, f + 0.250f, 0), 0.098f, 0.104f));
        Sculptor.Blob(low, collar, 0.05f, 0.017f, Clay.Egg(-0.022f, f + 0.268f, 0, 0.120f, 0.034f, 0.120f));
        Sculptor.Blob(low, sole, 0.03f, 0.017f, Clay.Block(-0.035f, f + 0.026f, 0, 0.120f, 0.030f, 0.100f, 0.028f), Clay.Block(0.140f, f + 0.024f, 0, 0.128f, 0.028f, 0.115f, 0.028f));
        for (int i = 0; i < 9; i++) foreach (int s in new[] { -1, 1 }) Box(low, collar, -0.12f + i * 0.043f, f + 0.014f, (i < 3 ? 0.098f : 0.112f) * s, 0.014f, 0.022f, 0.012f);
        // Laces: crossed between two rows of eyelets, tied in a bow at the top
        Vector3 At(int i, float z) { float t = i / 4f; return new(Mathf.Lerp(0.110f, 0.083f, MathF.Sqrt(t)) + 0.006f - z * z * 3.0f, f + 0.150f + t * 0.095f, z); }
        for (int i = 0; i < 5; i++) foreach (int s in new[] { -1, 1 }) { var a = At(i, 0.036f * s); Ball(low, eye, a.X, a.Y, a.Z, 0.009f, 0.009f, 0.009f); if (i < 4) Sculptor.Pipe(low, lace, [a, At(i, 0) + new Vector3(0.008f, 0.012f, 0), At(i + 1, -0.036f * s)], _ => 0.0075f, rings: 8); }
        foreach (int s in new[] { -1, 1 }) { var k = At(4, 0) + new Vector3(0.010f, 0.004f, 0); Sculptor.Pipe(low, lace, [k, k + new Vector3(0.022f, 0.016f, 0.034f * s), k + new Vector3(0.026f, -0.012f, 0.056f * s), k], _ => 0.0075f, rings: 14); Sculptor.Pipe(low, lace, [k, k + new Vector3(0.020f, -0.030f, 0.022f * s), k + new Vector3(0.030f, -0.062f, 0.030f * s)], _ => 0.0065f, rings: 8); }
        Ball(low, hide, len - 0.03f, f + 0.112f, 0, 0.05f, 0.03f, wide * 0.5f);
    }

    /// A slim, low, old-fashioned running shoe, with a pattern of red and blue stripes of our own.
    public void Runner(Node3D low, Material upper, Material sole, Material red, Material blue)
    {
        float f = -Shin; Sculptor.Blob(low, upper, 0.05f, 0.016f, Clay.Egg(-0.056f, f + 0.050f, 0, 0.076f, 0.078f, 0.070f), Clay.Egg(0.050f, f + 0.046f, 0, 0.102f, 0.062f, 0.078f), Clay.Egg(0.142f, f + 0.040f, 0, 0.080f, 0.046f, 0.084f), Clay.Roll(new(-0.02f, f + 0.08f, 0), new(-0.035f, f + 0.115f, 0), 0.066f, 0.062f)); Sculptor.Blob(low, sole, 0.03f, 0.016f, Clay.Block(-0.02f, f + 0.014f, 0, 0.105f, 0.018f, 0.074f, 0.017f), Clay.Block(0.13f, f + 0.014f, 0, 0.125f, 0.018f, 0.090f, 0.017f));
        // The stripes are painted on by asking the shoe itself where its side is
        var shoe = new[] { Clay.Egg(-0.056f, f + 0.050f, 0, 0.076f, 0.078f, 0.070f), Clay.Egg(0.050f, f + 0.046f, 0, 0.102f, 0.062f, 0.078f), Clay.Egg(0.142f, f + 0.040f, 0, 0.080f, 0.046f, 0.084f) };
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 On(float x, float y) { float z = 0.14f; for (int i = 0; i < 40 && shoe.Min(c => c.Far(new(x, f + y, z))) > 0.006f; i++) z -= 0.003f; return new(x, f + y, z * s); }
            // Three slanting stripes side by side, blue, red, blue, and a red tab on the heel
            for (int i = 0; i < 3; i++) { float x = -0.012f + i * 0.040f; Sculptor.Pipe(low, i == 1 ? red : blue, [On(x + 0.022f, 0.026f), On(x + 0.010f, 0.050f), On(x - 0.006f, 0.076f - i * 0.006f)], _ => 0.0095f, rings: 12); }
        }
        Ball(low, red, -0.128f, f + 0.085f, 0, 0.014f, 0.034f, 0.026f); Ball(low, blue, 0.215f, f + 0.034f, 0, 0.012f, 0.014f, 0.040f);
        for (int i = 0; i < 4; i++) Sculptor.Pipe(low, sole, [new(0.070f + i * 0.026f, f + 0.092f - i * 0.006f, -0.034f), new(0.074f + i * 0.026f, f + 0.108f - i * 0.0085f, 0), new(0.070f + i * 0.026f, f + 0.092f - i * 0.006f, 0.034f)], _ => 0.006f, rings: 8);
    }
}
