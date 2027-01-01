using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// What the moving extras (tails, bellies, ears) need to know each frame.
public readonly record struct Motion(float Time, float Dt, Vector2 Vel, bool Ground, bool Striking, bool Winding, string Move, State State);

/// A jointed toy: every fighter is built on this, so every fighter can use every pose.
public sealed partial class Rig
{
    public readonly Node3D Turn = new(), Body = new(), Hips = new(), Chest = new(), Head = new();
    public readonly Node3D[] J = new Node3D[Pose.Joints.Length];
    public float Thigh = 0.44f, Shin = 0.46f, Upper = 0.34f, Fore = 0.30f, Size = 0.88f, Stars = 2.25f;
    public readonly List<ShaderMaterial> Mats = [];
    public readonly List<Action<Motion>> Extras = [];
    public Node3D Eyes = new(), Shut = new(), MouthOpen = new(), MouthShut = new();
    public Node3D[] Brows = [];
    static readonly Dictionary<string, PackedScene> Heads = [];     // kept, so nothing is read from disk in a match
    public readonly List<Node3D> Skis = [];
    public Node3D? Perch; public const float PerchHeight = 0.30f;      // something to stand on after a win
    public void Climb(bool won) { if (Perch == null) return; Perch.Visible = won; if (won) Body.Position += new Vector3(0, PerchHeight, 0); }
    public Node3D? Hat;                  // from the Blender model, if it wears one
    public bool Yell, Blink, Worn;             // eyes shut for a moment; looking worried at high damage
    public float BrowRest = -6;
    public bool Stretch = true;          // hand props lengthen on a strike, like a cartoon smear
    public Color Swoosh = new(0.25f, 0.62f, 1);
    public int Skin;
    public Style Look = Style.Plain;     // how this fighter is drawn. Set it before making any materials.
    float pattern = 1;
    /// Materials made inside show less of the style's own texture: faces, for a start.
    public void Softly(float p, Action make) { pattern = p; make(); pattern = 1; }
    public ShaderMaterial Fur(string c, float length = 0.045f) => StanleyCup.Mats.Fur(new(c), length, Mats);
    public ShaderMaterial Metal(string c, bool cloth = false) { var m = StanleyCup.Mats.Styled(Style.Enamel, cloth ? Shift(new(c)) : new(c), 0, null, 0, 1, 1); Mats.Add(m); return m; }

    public float Legs => Thigh + Shin;

    /// Gives back a rig that was never put in a scene.
    public void Discard() => Turn.Free();
    public static PackedScene Packed(string path) => Shared.Get(Heads, path, () => GD.Load<PackedScene>(path));

    public Rig(int skin)
    {
        Skin = skin;
        Turn.AddChild(Body); Body.Position = new(0, 1, 0);
        Body.AddChild(Hips); Hips.AddChild(Chest); Chest.AddChild(Head);
        Head.AddChild(Eyes); Head.AddChild(Shut); Head.AddChild(MouthOpen); Head.AddChild(MouthShut);
        Shut.Visible = MouthOpen.Visible = false;
        for (int i = 0; i < J.Length; i++) if (i is not (8 or 9)) J[i] = new Node3D();
        J[8] = Chest; J[9] = Head;
    }

    // ---------------------------------------------------------------- materials

    public ShaderMaterial M(string c, float outline = 0.022f, string? second = null, float check = 0)
    {
        var m = StanleyCup.Mats.Styled(Look, new Color(c), outline, second == null ? null : new Color(second), check, pattern);
        Mats.Add(m); return m;
    }

    /// A colour that changes when two players pick the same fighter.
    public ShaderMaterial Cloth(string c, float outline = 0.022f, string? second = null, float check = 0)
    {
        var m = StanleyCup.Mats.Styled(Look, Shift(new(c)), outline, second == null ? null : new Color(second), check, pattern);
        Mats.Add(m); return m;
    }

    public Color Shift(Color c)
    {
        if (Skin == 0) return c;
        c.ToHsv(out float h, out float s, out float v);
        h = (h + Skin switch { 1 => 0.55f, 2 => 0.30f, _ => 0.80f }) % 1;
        if (s < 0.15f) { s = 0.35f; v = MathF.Min(1, v + 0.1f); }
        return Color.FromHsv(h, s, v);
    }

    // ---------------------------------------------------------------- shapes

    public static MeshInstance3D Ball(Node3D p, Material m, float x, float y, float z, float rx, float ry, float rz, float a = 0, float b = 0, float c = 0) => StanleyCup.Mats.Ball(p, m, new(x, y, z), new(rx, ry, rz), new(a, b, c));
    public static MeshInstance3D Tube(Node3D p, Material m, float x, float y, float z, float r, float h, float a = 0, float b = 0, float c = 0) => StanleyCup.Mats.Capsule(p, m, new(x, y, z), r, h, new(a, b, c));
    public static MeshInstance3D Cone(Node3D p, Material m, float x, float y, float z, float bottom, float top, float h, float a = 0, float b = 0, float c = 0) => StanleyCup.Mats.Cone(p, m, new(x, y, z), bottom, top, h, new(a, b, c));
    public static MeshInstance3D Box(Node3D p, Material m, float x, float y, float z, float sx, float sy, float sz, float a = 0, float b = 0, float c = 0) => StanleyCup.Mats.Box(p, m, new(x, y, z), new(sx, sy, sz), new(a, b, c));
    public static MeshInstance3D Ring(Node3D p, Material m, float x, float y, float z, float r, float thick, float a = 0, float b = 0, float c = 0) => StanleyCup.Mats.Ring(p, m, new(x, y, z), r, thick, new(a, b, c));
    public static Node3D Group(Node3D p, float x = 0, float y = 0, float z = 0) { var n = new Node3D { Position = new(x, y, z) }; p.AddChild(n); return n; }

    /// Places the joints. Shoulders and hips are given as height and half-width.
    public void Joints(float chestY, float headX, float headY, float shoulderY, float shoulderZ, float hipZ, float hipY = 0)
    {
        Chest.Position = new(0, chestY, 0); Head.Position = new(headX, headY, 0);
        for (int side = 0; side < 2; side++)
        {
            int s = side == 0 ? 1 : -1, o = side * 2;
            J[o].Position = new(0, shoulderY, shoulderZ * s); Chest.AddChild(J[o]);
            J[o + 1].Position = new(0, -Upper, 0); J[o].AddChild(J[o + 1]);
            J[10 + side].Position = new(0, -Fore - 0.05f, 0); J[o + 1].AddChild(J[10 + side]);
            J[4 + o].Position = new(0, hipY, hipZ * s); Hips.AddChild(J[4 + o]);
            J[5 + o].Position = new(0, -Thigh, 0); J[4 + o].AddChild(J[5 + o]);
        }
    }

    /// Both arms. sleeve ends at the given place (1 is the elbow, 2 the wrist); below it is skin, or whatever fore is.
    public void Arms(Material sleeve, Material fore, Material? hand, float r1, float r2, float rh, float brawn = 0.2f, float ends = 2, float loose = 0.014f, float folds = 0.010f)
    {
        for (int o = 0; o <= 2; o += 2)
        {
            if (ends < 1.95f) Limb(o, r1, r2, brawn, new(MathF.Max(0.3f, ends - 0.25f), 2.06f, fore), new(0, ends, sleeve, loose, folds)); else Limb(o, r1, r2, brawn, new(0, 1.97f, sleeve, loose, folds), new(1.85f, 2.08f, fore));
            if (hand != null) Fist(J[o + 1], hand, rh, o == 0 ? -1 : 1, -Fore - 0.05f);
        }
    }

    /// Both legs, with shoes. The cloth ends at the given place (2 is the ankle) and skin shows below it.
    public void LegPair(Material top, Material shin, Material? foot, float r1, float r2, float footLen, float footH = 0.085f, float footW = 0.115f, float brawn = 0.3f, float ends = 1.92f, float loose = 0.014f, float folds = 0.010f, Material? sole = null, float boot = 0)
    {
        for (int o = 4; o <= 6; o += 2)
        {
            if (ends < 1.85f) Limb(o, r1, r2, brawn, new Sleeve(MathF.Max(0.2f, ends - 0.3f), 1.95f, shin), new Sleeve(0, ends, top, loose, folds)); else Limb(o, r1, r2, brawn, new Sleeve(0, ends, top, loose, folds));
            if (foot != null) Shoe(J[o + 1], foot, sole, footLen, footH, footW, MathF.Max(0.05f, r2 * 0.86f), boot);
        }
    }

    /// Cartoon eyes that can shut, plus brows.
    public void EyePair(float x, float y, float z, float size, string iris, string? brow, float whiteH = 1.24f)
    {
        var white = M("ffffff", 0); var col = M(iris, 0); var black = M("1c1418", 0);
        foreach (int s in new[] { -1, 1 })
        {
            Ball(Eyes, white, x, y, z * s, size * 0.7f, size * whiteH, size, 0, -20 * s);
            Ball(Eyes, col, x + size * 0.54f, y - size * 0.1f, z * s * 0.95f, size * 0.34f, size * 0.72f, size * 0.56f);
            Ball(Eyes, black, x + size * 0.76f, y - size * 0.1f, z * s * 0.93f, size * 0.24f, size * 0.4f, size * 0.32f);
            foreach (int k in new[] { -1, 1 }) Box(Shut, black, x + size * 0.66f, y, z * s, 0.012f, size * 0.36f, size * 1.7f, 40 * k);
        }
        if (brow == null) return;
        var b = M(brow, 0);
        Brows = [Box(Head, b, x + size * 0.4f, y + size * 1.75f, z, 0.04f, size * 0.62f, size * 2.1f), Box(Head, b, x + size * 0.4f, y + size * 1.75f, -z, 0.04f, size * 0.62f, size * 2.1f)];
    }

    /// A head made in Blender (art/heads.py), in named pieces so that it can still blink, frown and shout.
    public void Sculpt(string id, float mouthY, float mouthW)
    {
        float was = pattern; pattern = Look == Style.Knitted ? 0 : Look == Style.Lifelike ? 0.15f : Look == Style.Enamel ? 0.45f : Look is Style.Comic or Style.Anime or Style.Oils or Style.Console or Style.Sticker ? 0.2f : 1;
        var line = M("ffffff", 0.013f); var plain = M("ffffff", 0); Brows = new Node3D[2]; BrowRest = 0; Head.Scale = Vector3.One * 1.2f;
        var scene = Packed($"res://models/{id}.glb").Instantiate();
        foreach (var piece in scene.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
        {
            string name = piece.Name; bool big = name.StartsWith("skin") || name.StartsWith("hair") || name.StartsWith("hat");
            var to = name.StartsWith("mouth") ? MouthShut : name.StartsWith("lids") ? Eyes : name.StartsWith("shut") ? Shut : Head;
            piece.GetParent().RemoveChild(piece); piece.Owner = null; to.AddChild(piece); piece.MaterialOverride = big ? line : plain;
            piece.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; if (name.StartsWith("hat")) Hat = piece;
            if (Look == Style.Poster && name.StartsWith("hat")) { var h = M("ffffff", 0.013f); h.SetShaderParameter("rim", 0.10f); piece.MaterialOverride = h; }      // a brim seen edge-on is all rim, and would turn a black hat white
            if (Look == Style.Enamel && name.StartsWith("hair")) { var h = StanleyCup.Mats.Styled(Style.Fur, Colors.White, 0.008f, null, 0, 0); h.SetShaderParameter("rim", 0.07f); Mats.Add(h); piece.MaterialOverride = h; }
            if (name.StartsWith("brow_r")) Brows[0] = piece; else if (name.StartsWith("brow_l")) Brows[1] = piece;
        }
        scene.Free(); if (mouthW > 0) Lips(id, Head, mouthY, mouthW); pattern = was;
        // Noses and fringes would throw blotchy shadows over the face, so a plain shape inside the head casts the shadow on the ground
        foreach (var (x, y, rx, ry, rz) in new[] { (-0.05f, 0.28f, 0.14f, 0.15f, 0.14f), (-0.03f, 0.12f, 0.08f, 0.14f, 0.075f) }) Ball(Head, plain, x, y, 0, rx, ry, rz).CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly;
    }

    /// Something that swings behind the movement: a tail, a belly, a hood.
    public void Springy(Node3D n, float stiff, float damp, Action<Node3D, float, float, Motion> set)
    {
        float x = 0, y = 0, vx = 0, vy = 0;
        Extras.Add(m =>
        {
            float dt = MathF.Min(m.Dt, 0.05f);
            float tx = Math.Clamp(-m.Vel.X * 0.05f, -1, 1), ty = Math.Clamp(-m.Vel.Y * 0.06f, -1, 1);
            vx += ((tx - x) * stiff - vx * damp) * dt; vy += ((ty - y) * stiff - vy * damp) * dt;
            x += vx * dt; y += vy * dt;
            set(n, x, y, m);
        });
    }

    /// A somersault about the middle of the body, after Show.
    public void Tip(float degrees, float middle)
    {
        float a = Mathf.DegToRad(degrees), pivot = degrees != 0 ? middle - 1 : 0; Body.Rotation = new(0, 0, a); Body.Position += new Vector3(pivot * MathF.Sin(a), pivot * (1 - MathF.Cos(a)), 0);
    }

    bool hipped;
    public void Show(Pose p, bool ground)
    {
        for (int i = 0; i < J.Length; i++) J[i].Quaternion = Rot(p.A[i]);
        // Crouching bends both legs and lowers the hips by the right amount to keep the feet down
        float a = Mathf.DegToRad(p.Squat);
        foreach (int o in new[] { 4, 6 })
        {
            J[o].Quaternion = Rot(p.A[o] + new Vector3(p.Squat, 0, 0));
            J[o + 1].Quaternion = Rot(p.A[o + 1] - new Vector3(p.Squat * 2, 0, 0));
        }
        float stand = ground ? Legs * MathF.Cos(a) : Legs;
        if (p.Hip != default)
        {
            var h = Rot(p.Hip); var undo = h.Inverse(); Hips.Quaternion = h; hipped = true;
            Chest.Quaternion = undo * Chest.Quaternion; J[4].Quaternion = undo * J[4].Quaternion; J[6].Quaternion = undo * J[6].Quaternion;
        }
        else if (hipped) { Hips.Quaternion = Quaternion.Identity; hipped = false; }
        if (p.Planted)
        {
            float low = 0; foreach (int o in new[] { 4, 6 }) { var up = Hips.Quaternion * J[o].Quaternion; low = MathF.Min(low, (Hips.Quaternion * J[o].Position + up * new Vector3(0, -Thigh, 0) + up * J[o + 1].Quaternion * new Vector3(0, -Shin, 0)).Y); }
            stand = Legs - Thigh - Shin - low;
            if (p.Lift > 0) stand += MathF.Max(0, Legs * p.Lift - stand - 0.05f);
        }
        BendSkins();
        Hips.Position = new(0, stand - 1 + 0.04f, p.Z);
        float k = Legs / 0.9f;
        Body.Position = new(p.X, 1 + (p.Y < 0 ? p.Y * k : p.Y), 0);
        bool hurt = p.Face is "hurt" or "dizzy", plain = p.Face == "";
        if (Faces.Count > 0) Express(p.Face, Blink, Yell, Worn);
        else {
        Shut.Visible = hurt || Blink || p.Face == "sleep"; Eyes.Visible = !Shut.Visible;
        MouthOpen.Visible = Yell || p.Face is "shout" or "hurt"; MouthShut.Visible = !MouthOpen.Visible; }
        float brow = p.Face is "shout" or "effort" ? 22 : hurt || plain && Worn ? -20 : BrowRest;
        if (Brows.Length == 2 && Faces.Count == 0) { Brows[0].RotationDegrees = new(-brow, 0, 0); Brows[1].RotationDegrees = new(brow, 0, 0); }
    }

    public static Quaternion Rot(Vector3 a) =>
        new Quaternion(Vector3.Back, Mathf.DegToRad(a.X)) * new Quaternion(Vector3.Right, Mathf.DegToRad(-a.Y)) * new Quaternion(Vector3.Up, Mathf.DegToRad(a.Z));
}
