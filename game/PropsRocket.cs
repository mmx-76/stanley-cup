using Godot;
using static StanleyCup.Rig;

namespace StanleyCup;

/// Luc's tools, his rockets made of gears, and the beer Cal slides on.
public static partial class Props
{
    static readonly Dictionary<string, ShaderMaterial> kit = [];
    static ShaderMaterial Kit(string id) => Shared.Get(kit, id, () => id switch
    {
        "red" => Real.Make("waxed", new("cf2f27"), 1.6f, 0.35f, new("7a1512"), 0.6f, 0.45f, 0.15f, grime: 0.25f), "white" => Real.Make("waxed", new("efe9dc"), 1.6f, 0.35f, new("a89f90"), 0.6f, 0.4f, 0.1f, grime: 0.3f),
        "brass" => Real.Make("steel", new("d9a441"), 2.2f, 0.5f, new("6b4316"), 0.7f, 0.5f, 0.75f, grime: 0.25f), "dark" => Real.Make("steel", new("4a4f5c"), 2.2f, 0.5f, new("1c1e26"), 0.7f, 0.4f, 0.6f),
        "glass" => Real.Make("waxed", new("58b7e8"), 1, 0.05f, new("1f5f94"), 0.3f, 0.9f, 0.2f), _ => Real.Make("steel", new("b9c1cb"), 2.2f, 0.5f, new("59616e"), 0.7f, 0.5f, 0.7f, grime: 0.15f)
    });

    static Shader? jet; static ArrayMesh? plume;
    /// A flame that burns down from the top, as long and as wide as asked.
    public static MeshInstance3D Flame(Node3D on, Vector3 at, float wide, float length, Vector3 turn = default)
    {
        jet ??= GD.Load<Shader>("res://shaders/jet.gdshader");
        if (plume == null) { var made = Real.Turned(on, new StandardMaterial3D(), default, [.. Enumerable.Range(0, 15).Select(i => { float v = i / 14f; return (MathF.Pow(1 - v, 0.55f) * (0.62f + 1.15f * v), -v); })]); plume = (ArrayMesh)made.Mesh; on.RemoveChild(made); made.Free(); }
        var n = new MeshInstance3D { Mesh = plume, MaterialOverride = new ShaderMaterial { Shader = jet }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = at, Scale = new(wide, length, wide), RotationDegrees = turn }; on.AddChild(n); return n;
    }

    /// A gear lying flat: its axle is the y axis.
    public static Node3D Gear(Node3D on, Material m, float r, float thick, int teeth, float hole = 0.45f)
    {
        var n = Rig.Group(on); int N = teeth * 8; float Out(float u) { float k = u * teeth % 1; float up = Math.Clamp(MathF.Min((k - 0.12f) / 0.12f, (0.76f - k) / 0.12f), 0, 1); return r * (0.84f + 0.16f * up); }
        // Round the section: inner edge, top face, rim, bottom face
        Real.Sheet(n, m, N, 5, (u, v) => { int k = (int)MathF.Round(v * 5); float a = -u * MathF.Tau, o = Out(u), h = thick / 2; var (q, y) = k switch { 0 => (r * hole, -h), 1 => (o * 0.97f, -h), 2 => (o, -h * 0.8f), 3 => (o, h * 0.8f), 4 => (o * 0.97f, h), _ => (r * hole, h) }; return new(MathF.Cos(a) * q, y, MathF.Sin(a) * q); });
        Real.Turned(n, m, default, (r * hole * 1.25f, -thick * 0.72f), (r * hole * 1.25f, thick * 0.72f), (r * hole * 0.9f, thick * 0.72f), (r * hole * 0.9f, -thick * 0.72f)); return n;
    }

    /// A rocket standing up, its nose at 1 and its nozzle at 0, held together by turning gears.
    public static Node3D GearRocket(Node3D on, float length, float r)
    {
        var n = Rig.Group(on); float L = length; Real.Turned(n, Kit("white"), default, (r * 0.78f, 0.13f * L), (r * 0.97f, 0.20f * L), (r, 0.34f * L), (r, 0.52f * L), (r * 0.97f, 0.66f * L));
        Real.Turned(n, Kit("red"), default, (r * 1.02f, 0.655f * L), (r * 1.0f, 0.70f * L), (r * 0.86f, 0.80f * L), (r * 0.60f, 0.90f * L), (r * 0.26f, 0.97f * L), (0.001f, L)); Real.Turned(n, Kit("dark"), default, (r * 0.45f, 0.13f * L), (r * 0.55f, 0.08f * L), (r * 0.80f, 0), (r * 0.70f, 0), (r * 0.40f, 0.09f * L));
        int g = 0; foreach (var (y, k, teeth) in new[] { (0.22f, 1.34f, 14), (0.40f, 1.22f, 12), (0.63f, 1.30f, 14) }) { var gear = Gear(n, Kit(g == 1 ? "steel" : "brass"), r * k, r * 0.20f, teeth, 0.72f); gear.Position = new(0, y * L, 0); gear.Name = "gear_" + g++; }
        for (int i = 0; i < 3; i++) { float a = (90 + i * 120) * MathF.PI / 180; var fin = Rig.Group(n); fin.Rotation = new(0, a, 0); Real.Sheet(fin, Kit("red"), 6, 8, (u, v) => { float x = r * (0.8f + 1.25f * u), y = L * (0.34f - 0.20f * u + (-0.42f + 0.10f * u) * v), z = 0.06f * r * (1 - u * 0.6f); return new(x, y, z); }); Real.Sheet(fin, Kit("red"), 6, 8, (u, v) => { float x = r * (0.8f + 1.25f * (1 - u)), y = L * (0.34f - 0.20f * (1 - u) + (-0.42f + 0.10f * (1 - u)) * v), z = -0.06f * r * (1 - (1 - u) * 0.6f); return new(x, y, z); }); }
        // A porthole on the side that is seen, either way round, and rivets
        foreach (int s in new[] { -1, 1 }) { var hole = Rig.Group(n, 0, 0.52f * L, 0.98f * r * s); hole.RotationDegrees = new(90 * s, 0, 0); Real.Turned(hole, Kit("brass"), default, (r * 0.40f, -0.02f), (r * 0.42f, r * 0.10f), (r * 0.30f, r * 0.12f), (r * 0.28f, 0)); Ball(hole, Kit("glass"), 0, r * 0.02f, 0, r * 0.29f, r * 0.10f, r * 0.29f); }
        for (int i = 0; i < 12; i++) { float a = i * MathF.Tau / 12; foreach (float y in new[] { 0.30f, 0.59f }) Ball(n, Kit("steel"), MathF.Cos(a) * r, y * L, MathF.Sin(a) * r, r * 0.05f, r * 0.05f, r * 0.05f); }
        return n;
    }

    /// made runs from loose gears (0) to a whole rocket (1), shot is how far it has leapt forward, and left shrinks it away at the end.
    public static void Assemble(Node3D rocket, float time, float made, float shot, float left, int n)
    {
        int i = 0; foreach (var c in rocket.GetChildren().OfType<Node3D>())
        {
            string id = c.Name.ToString(); if (id.StartsWith("gear"))
            {
                if (!c.HasMeta("home")) c.SetMeta("home", c.Position); var home = (Vector3)c.GetMeta("home"); float a = time * 3.2f + i * 2.1f + n, loose = 1 - made; int s = i++ % 2 == 0 ? 1 : -1;
                c.Position = home + new Vector3(0.42f * MathF.Cos(a), 0.12f * MathF.Sin(a * 1.3f), 0.42f * MathF.Sin(a)) * loose; c.Rotation = new(0.9f * loose * MathF.Sin(a), time * (made < 1 ? 7 : 16) * s, 0.9f * loose * MathF.Cos(a));
            }
            else if (id.StartsWith("fire")) c.Visible = shot > 0.1f && left > 0.6f; else { c.Visible = made > 0.3f; }
        }
        float kick = (shot - 1) * 0.35f; rocket.Scale = Vector3.One * left * (0.92f + 0.08f * shot); var up = rocket.Basis.Y.Normalized(); if (!rocket.HasMeta("home")) rocket.SetMeta("home", rocket.Position); rocket.Position = (Vector3)rocket.GetMeta("home") + up * kick;
    }

    static Node3D Lying(Node3D on, float x, float length, float r, int way, float flame)
    {
        var k = Rig.Group(on, x * way, 0, 0); var q = GearRocket(k, length, r); k.RotationDegrees = new(0, 0, -90 * way); Flame(q, new(0, 0.01f, 0), r * 0.75f, flame).Name = "fire"; return q;
    }

    /// A bell nozzle behind a turning gear, its flame going down.
    static void Nozzle(Node3D on, float r)
    {
        Real.Turned(on, Kit("dark"), default, (r * 0.42f, 0.55f * r), (r * 0.48f, 0.10f * r), (r * 0.62f, -0.35f * r), (r * 0.95f, -1.1f * r), (r * 0.86f, -1.1f * r), (r * 0.40f, 0)); var g = Gear(on, Kit("brass"), r, r * 0.22f, 12, 0.5f); g.Position = new(0, 0.28f * r, 0); Real.Turned(on, Kit("red"), default, (r * 0.44f, 0.5f * r), (r * 0.44f, 1.0f * r), (r * 0.30f, 1.15f * r), (0.001f, 1.15f * r));
    }

    /// Everything of Luc's that is built here. False if it is not one of his.
    static bool Rockets(Node3D n, string id)
    {
        switch (id)
        {
            case "wrench": Wrench(n); return true;
            case "gear_rocket": Lying(n, 0, 1.78f, 0.25f, 1, 0.60f); return true;
            case "gear_rocket_up": Flame(GearRocket(n, 1.74f, 0.27f), new(0, 0.01f, 0), 0.20f, 0.75f).Name = "fire"; return true;
            case "gear_rockets": foreach (int s in new[] { 1, -1 }) Lying(n, 0.78f, 1.42f, 0.19f, s, 0.45f); return true;
            case "thruster": { var k = Rig.Group(n); k.RotationDegrees = new(0, 0, 90); Nozzle(k, 0.24f); Flame(k, new(0, -0.24f, 0), 0.24f, 1.30f).Name = "fire"; return true; }
            case "thruster_down": Nozzle(n, 0.30f); Flame(n, new(0, -0.28f, 0), 0.30f, 0.62f).Name = "fire"; foreach (int s in new[] { 1, -1 }) Flame(n, new(0.18f * s, -0.24f, 0), 0.20f, 1.20f, new(0, 0, 78 * s)).Name = "fire" + s; return true;
            case "nose_cone": { var q = GearRocket(n, 0.90f, 0.20f); q.Position = new(0, 0, 0); Flame(q, default, 0.15f, 0.35f); return true; }
            case "bottle_rocket": { var k = Rig.Group(n, -0.32f, 0, 0); k.RotationDegrees = new(0, 0, -90); var q = GearRocket(k, 0.72f, 0.115f); Flame(q, new(0, 0, 0), 0.09f, 0.42f); return true; }
        }
        return false;
    }

    /// A big open-ended spanner, along +x from the hand.
    static void Wrench(Node3D n)
    {
        var m = Kit("steel"); Real.Block(n, m, new(0.28f, 0, 0), new(0.66f, 0.095f, 0.060f), 0.025f); Real.Block(n, Kit("red"), new(0.16f, 0, 0), new(0.36f, 0.115f, 0.085f), 0.035f);
        var ring = Rig.Group(n, -0.10f, 0, 0); ring.RotationDegrees = new(90, 0, 0); Real.Turned(ring, m, default, (0.10f, -0.035f), (0.10f, 0.035f), (0.055f, 0.035f), (0.055f, -0.035f), (0.10f, -0.035f));
        // The jaw: three quarters of a thick ring, open at the end
        var jaw = Rig.Group(n, 0.72f, 0, 0); jaw.RotationDegrees = new(0, 0, 14); Real.Sheet(jaw, m, 30, 8, (u, v) => { float a = Mathf.DegToRad(46 + u * 268), b = v * MathF.Tau, end = MathF.Min(1, MathF.Min(u, 1 - u) * 14 + 0.01f), w = (0.078f + 0.030f * MathF.Sin(u * MathF.PI)) * end, h = 0.042f * end, q = 0.150f + MathF.Cos(b) * w; float sq = MathF.Sign(MathF.Sin(b)) * MathF.Pow(MathF.Abs(MathF.Sin(b)), 0.35f); return new(MathF.Cos(a) * q, MathF.Sin(a) * q, sq * h); });
    }

    static StandardMaterial3D? beer, froth;
    /// A spill one metre long and lying flat, with froth along its edges. It is stretched to the length it needs.
    public static Node3D BeerSlick()
    {
        beer ??= new() { AlbedoColor = new(0.78f, 0.46f, 0.01f, 0.95f), EmissionEnabled = true, Emission = new(0.30f, 0.17f, 0.0f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.45f, MetallicSpecular = 0.12f, CullMode = BaseMaterial3D.CullModeEnum.Disabled }; froth ??= new() { AlbedoColor = new(1, 0.97f, 0.88f), Roughness = 0.9f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        var n = new Node3D(); float Half(float u, int s) => (0.26f + 0.34f * Terrain.Noise(u * 9 + 3, s * 5.1f, 4)) * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(MathF.Abs(u * 2 - 1), 7)));
        Real.Sheet(n, beer, 40, 4, (u, v) => new(u, 0, Mathf.Lerp(-Half(u, -1), Half(u, 1), v)), shadow: false);
        foreach (int s in new[] { -1, 1 }) Real.Sheet(n, froth, 90, 5, (u, v) => { float w = 0.004f + 0.12f * MathF.Max(0, Terrain.Noise(u * 17, s * 3.3f, 8) - 0.28f), b = v * MathF.PI; return new(u, MathF.Sin(b) * w * 0.55f, s * Half(u, s) - MathF.Cos(b) * w); }, shadow: false);
        var r = new Random(5); for (int i = 0; i < 26; i++) { float u = (float)r.NextDouble() * 0.94f + 0.03f, z = ((float)r.NextDouble() - 0.5f) * 0.7f, q = 0.012f + 0.03f * (float)r.NextDouble(); Ball(n, froth, u, 0.004f, z, q * 0.3f, q * 0.35f, q); } return n;
    }
}
