using Godot;

namespace StanleyCup;

/// Thick ropes of hair that grow out of a fighter's own hair and fight for him: they punch, grab, whirl round him or spin like a rotor.
public sealed partial class Strands : Node3D
{
    const int Count = 6;
    readonly ArrayMesh[] ropes = new ArrayMesh[Count];
    readonly Node3D fist = new();
    readonly Rig rig;

    public Strands(Rig r)
    {
        rig = r; var hair = r.M("231714", 0.014f);
        if (StageView.Studio) { hair = Real.Make("hair", new("3a241b"), 2.2f, 0.4f, new Color("140c0a"), 0.8f, -0.40f).With("spark", 0.10f).With("edge", new Color(1, 0.55f, 0.4f, 0.22f)).With("edge_cool", new Color(0.55f, 0.74f, 1, 0.12f)); hair.NextPass = StanleyCup.Mats.Ink(0.0042f, new("1a0f12")); r.Mats.Add(hair); }
        for (int i = 0; i < Count; i++) AddChild(new MeshInstance3D { Mesh = ropes[i] = new ArrayMesh(), MaterialOverride = hair, ExtraCullMargin = 3 });
        AddChild(fist); r.Fist(fist, hair, 0.165f, 1, 0);
    }

    /// kind: punch, grab, whirl or rotor. grow: 0 is still in the hair, 1 is all the way out.
    public void Reach(string kind, Vector3 target, float grow, float time, float height)
    {
        Visible = grow > 0.02f; fist.Visible = kind == "punch" && Visible; if (!Visible) return;
        var crown = ToLocal(rig.Head.ToGlobal(new(-0.04f, 0.34f, 0))); float ease = 1 - (1 - grow) * (1 - grow);
        for (int i = 0; i < Count; i++)
        {
            float a = i * MathF.Tau / Count, wave = MathF.Sin(time * 14 + i * 1.9f); var root = ToLocal(rig.Head.ToGlobal(new(-0.05f + 0.13f * MathF.Cos(a), 0.36f, 0.14f * MathF.Sin(a)))); Vector3[] path; Func<float, float> thick;
            if (kind is "whirl" or "rotor")
            {
                // Out from the head, trailing behind the turn
                float spin = time * (kind == "rotor" ? 26 : 20) + a, far = (kind == "rotor" ? 1.05f : 1.0f) * ease, y = kind == "rotor" ? height + 0.32f : height * 0.52f;
                Vector3 On(float ang, float r, float up) => new(MathF.Cos(ang) * r, up, MathF.Sin(ang) * r * 0.75f);
                path = [root, On(spin + 0.35f, far * 0.45f, Mathf.Lerp(root.Y, y, 0.35f) + 0.16f), On(spin, far * 0.80f, y + 0.05f * wave), On(spin - 0.45f, far, y - 0.04f)];
                thick = t => 0.062f * Sculptor.Ends(t, 0.02f, 0.30f);
            }
            else
            {
                var tip = (root + new Vector3(0, 0.12f, 0)).Lerp(target, ease); var way = (tip - crown).Normalized(); var side = way.Cross(Vector3.Back).Normalized(); if (side.Y < 0) side = -side;
                // They leave the head in a fan, arch over and plait together behind the fist
                float reach = (tip - crown).Length(), arch = 0.20f + 0.34f * Math.Clamp(1.4f - reach, 0, 1); var fan = side * (0.10f * MathF.Cos(a) + arch) + new Vector3(0, arch * 0.6f, 0) + new Vector3(0, 0, 0.20f * MathF.Sin(a)); float slack = (1 - 0.5f * ease) + 0.12f * wave;
                var close = side * (0.055f * MathF.Cos(a + ease * 5)) + new Vector3(0, 0, 0.055f * MathF.Sin(a + ease * 5));
                if (kind == "punch") path = [root, root.Lerp(tip, 0.28f) + fan * slack * 1.3f, root.Lerp(tip, 0.65f) + fan * 0.55f * slack, tip - way * 0.08f + close];
                else { var open = side * (0.30f * MathF.Cos(a)) + new Vector3(0, 0, 0.30f * MathF.Sin(a)); path = [root, root.Lerp(tip, 0.45f) + fan * slack, tip - way * 0.10f + open, tip + way * 0.16f + open * 0.9f, tip + way * 0.22f + open * 0.25f]; }
                thick = kind == "punch" ? t => 0.070f - 0.012f * t : t => 0.060f * Sculptor.Ends(t, 0.02f, 0.25f);
            }
            Sculptor.Pipe(ropes[i], path, thick, null, 26, 10);
            if (kind != "punch" || i > 0) continue;
            // The fist points the way the punch is going
            var d = (target - crown).Normalized(); var up = d.Cross(Vector3.Back).Normalized(); fist.Position = path[^1] + d * 0.05f; fist.Basis = new Basis(up, -d, up.Cross(-d)); fist.Scale = Vector3.One * (0.6f + 0.4f * ease);
        }
    }
}
