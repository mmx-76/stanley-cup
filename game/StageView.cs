using Godot;
using StanleyCup.Core;
using static StanleyCup.Rig;

namespace StanleyCup;

/// Scenery for each stage. Everything behind the fighting line is paler or darker than the fighters, so they stand out.
public sealed partial class StageView : Node3D
{
    readonly List<(Node3D node, int index)> platforms = [];
    readonly List<Action<float, float>> moving = [];
    readonly Random rng = new(7);
    public string Id = "";
    float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    static ShaderMaterial M(string c, float line = 0) => Mats.Make(new Color(c), line);

    public void Build(string id, StageDef s)
    {
        Id = id;
        switch (id)
        {
            case "snowy_mountain": Mountain(s); break;
            case "village_fete": Fete(s); break;
            case "night_dockyard": Dockyard(s); break;
            default: Yard(s); break;
        }
        for (int i = 0; i < s.Platforms.Count; i++) { var n = new Node3D(); AddChild(n); platforms.Add((n, i)); PlatformModel(n, s.Platforms[i], i); }
    }

    void Light(string sun, float energy, string ambient, float ambientEnergy, string top, string horizon, string ground, Vector3 angle, float sunSize = 0)
    {
        AddChild(new DirectionalLight3D { RotationDegrees = angle, LightEnergy = energy, LightColor = new(sun), ShadowEnabled = true, DirectionalShadowMaxDistance = 70 });
        var sky = new ProceduralSkyMaterial { SkyTopColor = new(top), SkyHorizonColor = new(horizon), GroundHorizonColor = new(horizon), GroundBottomColor = new(ground), SunAngleMax = sunSize };
        AddChild(new WorldEnvironment { Environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky },
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new(ambient), AmbientLightEnergy = ambientEnergy, TonemapMode = Godot.Environment.ToneMapper.Linear,
        } });
    }

    static void NoShadow(Node n) { if (n is GeometryInstance3D g) g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; foreach (var c in n.GetChildren()) NoShadow(c); }

    void Clouds(string colour, int n, float y, float z, float speed)
    {
        var m = Mats.Flat(new(colour));
        for (int i = 0; i < n; i++)
        {
            var c = Group(this, -70 + i * 150f / n, y + i * 5 % 9, z);
            for (int j = 0; j < 4; j++) Ball(c, m, j * 3.4f - 5, MathF.Sin(j * 2 + i) * 0.8f, 0, 3.6f, 2 + j % 2, 1);
            NoShadow(c);
            moving.Add((dt, _) => { c.Position += new Vector3(dt * speed, 0, 0); if (c.Position.X > 80) c.Position -= new Vector3(150, 0, 0); });
        }
    }

    // ---------------------------------------------------------------- platforms

    void PlatformModel(Node3D n, PlatformDef p, int index)
    {
        float w = p.Right - p.Left;
        // Set back so that nobody disappears behind a tablecloth or a container when they walk underneath
        n = Group(n, 0, 0, p.Model switch { "table" => -0.95f, "container" => -0.85f, "marquee" => -1.05f, "ledge" => -0.9f, _ => 0 });
        switch (p.Model)
        {
            case "ledge":
                Box(n, M("8593a8", 0.02f), 0, -0.24f, 0, w - 0.3f, 0.3f, 1.5f); Box(n, M("6f7d94"), 0, -0.46f, -0.2f, w - 1.2f, 0.3f, 1.0f); Box(n, M("ffffff", 0.02f), 0, -0.07f, 0, w, 0.14f, 1.9f);
                for (int i = 0; i < 8; i++) Cone(n, M("cfeaff"), -w / 2 + 0.25f + i * (w - 0.5f) / 7, -0.28f - 0.05f * (i % 3), 0.9f, 0.004f, 0.06f, 0.32f + 0.12f * (i % 3)); break;
            case "chair":
                Box(n, M("e2502f", 0.02f), 0, -0.08f, 0, w, 0.16f, 1.2f); for (int i = 0; i < 9; i++) Box(n, M("b83a1e"), -w / 2 + 0.2f + i * (w - 0.4f) / 8, 0.002f, 0, 0.03f, 0.012f, 1.2f);
                foreach (int s in new[] { -1, 1 }) { Tube(n, M("4b5566", 0.012f), (w / 2 - 0.05f) * s, 0.75f, -0.6f, 0.05f, 1.7f); Tube(n, M("4b5566", 0.012f), (w / 2 - 0.05f) * s / 2, 1.85f, -0.6f, 0.05f, 1.55f, 0, 0, 58 * s); }
                Box(n, M("e2502f", 0.02f), 0, 0.55f, -0.66f, w - 0.1f, 0.5f, 0.06f); Tube(n, M("4b5566", 0.012f), 0, 3.1f, -0.6f, 0.05f, 2f); Ball(n, M("ffd23f", 0.012f), 0, 4.1f, -0.6f, 0.17f, 0.17f, 0.17f); break;
            case "table":
                Box(n, M("ffffff", 0.02f), 0, -0.06f, 0, w, 0.12f, 1.9f); Box(n, Mats.Make(new("fff7ec"), 0.02f, new Color(index == 0 ? "7fb2e8" : "ef8f9c"), 4), 0, -0.24f, 0, w - 0.02f, 0.3f, 1.86f);
                foreach (int s in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Tube(n, M("a8733f", 0.012f), (w / 2 - 0.4f) * s, -1.0f, 0.6f * k, 0.06f, 1.8f);
                Cone(n, M("ffffff", 0.012f), -0.7f, 0.05f, -0.62f, 0.13f, 0.22f, 0.05f); Ball(n, M("f5b6c4", 0.012f), -0.7f, 0.16f, -0.62f, 0.17f, 0.13f, 0.17f); Ball(n, M("4aa8c9", 0.012f), 0.5f, 0.16f, -0.65f, 0.17f, 0.15f, 0.17f); Cone(n, M("ffffff", 0.012f), 0.95f, 0.07f, -0.6f, 0.06f, 0.09f, 0.12f); break;
            case "marquee":
                for (int i = 0; i < 8; i++) Box(n, M(i % 2 == 0 ? "ffffff" : "e8574f", 0), -w / 2 + (i + 0.5f) * w / 8, -0.08f, 0, w / 8, 0.16f, 2.2f);
                for (int i = 0; i < 8; i++) Ball(n, M(i % 2 == 0 ? "ffffff" : "e8574f"), -w / 2 + (i + 0.5f) * w / 8, -0.18f, 1.08f, w / 16, 0.17f, 0.04f);
                foreach (int s in new[] { -1, 1 }) Tube(n, M("d9a441", 0.012f), (w / 2 - 0.15f) * s, -1.5f, -0.9f, 0.06f, 2.8f);
                for (int i = 0; i < 6; i++) Box(n, M(i % 2 == 0 ? "f7efe4" : "f3b3ad"), -w / 2 + 0.3f + (i + 0.5f) * (w - 0.6f) / 6, -1.5f, -1.05f, (w - 0.6f) / 6, 2.7f, 0.05f); break;
            case "container":
                { var b = Group(n, 0, -0.42f, 0); Props.Container(b, index == 0 ? "e2703a" : index == 1 ? "2f9e8f" : "4a74c9", w, 0.84f, 1.6f); foreach (int s in new[] { -1, 1 }) { Box(n, M("e9edf5", 0), (w / 2 - 0.08f) * s, -0.42f, 0.02f, 0.14f, 0.88f, 1.62f); Tube(n, M("6d7b90"), w / 4 * s, 0.85f, -0.75f, 0.03f, 2.0f, 0, 0, 38 * s); } Box(n, M("ffd23f", 0), 0, -0.035f, 0.81f, w, 0.05f, 0.03f); Tube(n, M("6d7b90"), 0, 9f, -0.75f, 0.035f, 15f); Ball(n, M("ffd23f", 0.02f), 0, 1.65f, -0.75f, 0.16f, 0.2f, 0.12f); break; }
            default:
                Box(n, M("c58b4e"), 0, -0.1f, 0, w, 0.2f, 2.0f); Box(n, M("a56f3a"), 0, -0.26f, 0, w - 0.5f, 0.14f, 0.5f); break;
        }
    }

    public void Follow(World w, float k)
    {
        foreach (var (n, i) in platforms) { var p = w.Platforms[i]; n.Visible = w.Solid(p); var b = p.Move * (k - 1); n.Position = new((p.Left + p.Right) / 2 + b.X, p.Y + b.Y, 0); }
    }

    // ---------------------------------------------------------------- practice yard

    void Yard(StageDef s)
    {
        Light("fff4dc", 0.95f, "bcd8ee", 0.55f, "4aa3e8", "cdeefb", "8fd0ee", new(-52, -32, 0));
        float w = s.Right - s.Left, h = s.Top - s.Bottom, cx = (s.Left + s.Right) / 2;
        Ground(s, "63b843", "9a6a42", "c4ab8a");
        var chalk = Mats.Flat(new("f6fbe9"));
        for (int i = -1; i <= 1; i++) Box(this, chalk, cx + i * w / 4, s.Top + 0.005f, 0.6f, i == 0 ? 0.14f : 0.07f, 0.01f, 2.2f);
        for (int i = 0; i <= 12; i++) Box(this, M("a56f3a"), s.Left + 0.6f + i * (w - 1.2f) / 12, s.Top + 0.4f, -2.45f, 0.13f, 0.95f, 0.1f);
        foreach (float y in new[] { 0.38f, 0.7f }) Box(this, M("c58b4e"), cx, s.Top + y, -2.4f, w - 1.1f, 0.12f, 0.07f);
        Hills("8cc878", "a5d3a6", "b9dccb");
        // An oast house on the hill
        var brick = M("d99a7e"); var white = M("fbf7ee");
        Cone(this, brick, 17, -2.5f, -44, 2.2f, 2.2f, 6); Cone(this, brick, 17, 2.4f, -44, 2.3f, 0.5f, 4); Cone(this, white, 17, 5, -44, 0.6f, 0.25f, 1.6f); Box(this, white, 21.5f, -3, -44, 6, 5, 4);
        Clouds("ffffff", 6, 14, -100, 0.5f);
    }

    void Ground(StageDef s, string top, string soil, string stone)
    {
        float w = s.Right - s.Left, h = s.Top - s.Bottom, cx = (s.Left + s.Right) / 2;
        Box(this, M(soil), cx, s.Top - h / 2 - 0.15f, -0.4f, w - 0.3f, h - 0.3f, 4.4f); Box(this, M(top), cx, s.Top - 0.21f, -0.4f, w, 0.42f, 4.9f);
        for (int i = 0; i < 22; i++) Ball(this, M(top, 0.035f), s.Left + 0.4f + i * (w - 0.8f) / 21, s.Top - 0.44f, 2.02f, 0.42f, 0.2f + 0.09f * (i * 7 % 4), 0.1f);
        for (int i = 0; i < 9; i++) Ball(this, M(stone, 0.02f), s.Left + 1.2f + i * (w - 2.4f) / 8, s.Top - 1.2f - 0.37f * (i * 5 % 4), 1.75f, 0.32f, 0.2f, 0.14f, 0, 0, i * 37);
    }

    void Hills(string near, string mid, string far)
    {
        for (int i = 0; i < 7; i++) Ball(this, M(far), -90 + i * 30, -30, -120, 28, 34 + i * 5 % 11, 10);
        for (int i = 0; i < 6; i++) Ball(this, M(mid), -70 + i * 28, -26, -80, 24, 23 + i * 7 % 9, 9);
        for (int i = 0; i < 5; i++) Ball(this, M(near), -50 + i * 25, -24, -48, 20, 17 + i * 3 % 5, 8);
        for (int i = 0; i < 10; i++) { float x = -34 + i * 7.6f, y = -10.5f + 2.2f * MathF.Sin(i * 1.9f); Cone(this, M("a98d6e"), x, y + 1, -39, 0.35f, 0.25f, 4); Ball(this, Mats.Make(new Color(near).Darkened(0.08f), 0), x, y + 4.2f, -39, 1.9f, 2.3f + i % 3 * 0.4f, 1.8f); }
    }

    // ---------------------------------------------------------------- snowy mountain

    void Mountain(StageDef s)
    {
        Light("fff6e6", 0.85f, "c4dcf5", 0.62f, "3f8fdc", "d5ecfb", "b9d9f0", new(-48, -30, 0));
        float w = s.Right - s.Left, cx = (s.Left + s.Right) / 2;
        // Rock under a thick cap of snow
        for (int i = 0; i < 7; i++) { float x = s.Left + 1.2f + i * (w - 2.4f) / 6; Cone(this, M(i % 2 == 0 ? "7c8ba3" : "8c9bb2", 0.03f), x, s.Top - 2.0f - 0.25f * (i % 3), -0.3f, 0.9f - 0.05f * MathF.Abs(i - 3), 1.75f, 3.4f + 0.7f * (3 - MathF.Abs(i - 3)), 0, i * 25); }
        Box(this, M("7c8ba3"), cx, s.Top - 0.95f, -0.4f, w - 0.8f, 1.1f, 3.8f); Box(this, M("ffffff"), cx, s.Top - 0.25f, -0.4f, w, 0.5f, 4.9f);
        for (int i = 0; i < 20; i++) Ball(this, M("ffffff", 0.035f), s.Left + 0.45f + i * (w - 0.9f) / 19, s.Top - 0.5f, 2.0f, 0.5f, 0.24f + 0.1f * (i * 7 % 4), 0.12f);
        for (int i = 0; i < 5; i++) Ball(this, M("d8ebfa"), s.Left + 1.6f + i * 3.6f, s.Top + 0.0f, 0.9f - 0.5f * (i % 2), 1.1f, 0.012f, 0.35f);
        // Peaks behind
        for (int i = 0; i < 7; i++) { float x = -84 + i * 28, hh = 40 + i * 13 % 17; Cone(this, M("a9c0dc"), x, -26 + hh / 2, -115, 26, 0.5f, hh); Cone(this, M("f7fbff"), x, -26 + hh * 0.83f, -114.6f, 26 * 0.345f, 0.5f, hh * 0.345f); }
        for (int i = 0; i < 6; i++) { float x = -62 + i * 25, hh = 24 + i * 7 % 9; Cone(this, M("94aecd"), x, -22 + hh / 2, -72, 17, 0.4f, hh); Cone(this, M("ffffff"), x, -22 + hh * 0.8f, -71.6f, 17 * 0.41f, 0.4f, hh * 0.41f); }
        for (int i = 0; i < 5; i++) Ball(this, M("e4f0fb"), -48 + i * 24, -22, -46, 21, 14 + i * 3 % 4, 8);
        for (int i = 0; i < 16; i++) { float x = -40 + i * 5.2f + R(-1, 1), y = -11.5f + 2 * MathF.Sin(i * 1.7f), z = -38 + R(-3, 3); for (int k = 0; k < 3; k++) { Cone(this, M("5f9a86"), x, y + 2 + k * 1.35f, z, 1.6f - k * 0.4f, 0.05f, 2.0f); Cone(this, M("ffffff"), x, y + 2.55f + k * 1.35f, z + 0.05f, 0.75f - k * 0.18f, 0.04f, 0.95f); } }
        // A warm chalet
        var ch = Group(this, 19, -6.6f, -36); Box(ch, M("b87a4a"), 0, 0, 0, 6, 3.6f, 4); foreach (int k in new[] { -1, 1 }) Box(ch, M("ffffff"), 1.85f * k, 2.75f, 0, 4.7f, 0.5f, 5, 0, 0, -32 * k); for (int i = -1; i <= 1; i++) Box(ch, Mats.Flat(new("ffdf80")), i * 1.7f, 0.2f, 2.05f, 0.9f, 1, 0.1f);
        // Lift cable, pylons
        Tube(this, M("5b677a"), 0, 9.05f, -0.6f, 0.03f, 60, 0, 0, 88.7f); foreach (float x in new[] { -24f, 24f }) { Cone(this, M("8c9bb2"), x, 0, -1.4f, 0.5f, 0.3f, 22); Box(this, M("e2502f"), x, 9.8f, -1, 0.7f, 0.4f, 2.2f); }
        Clouds("ffffff", 6, 18, -105, 0.7f);
        // Falling snow
        var flake = Mats.Flat(new(1, 1, 1, 0.95f));
        for (int i = 0; i < 90; i++)
        {
            var f = Ball(this, flake, R(-22, 22), R(-8, 14), R(-9, 2.4f), 0.045f, 0.045f, 0.045f); NoShadow(f); float v = R(0.8f, 1.7f), ph = R(0, 6);
            moving.Add((dt, t) => { var p = f.Position + new Vector3(MathF.Sin(t + ph) * 0.4f - 0.5f, -v, 0) * dt; if (p.Y < -8) p.Y += 22; if (p.X < -22) p.X += 44; f.Position = p; });
        }
    }

    // ---------------------------------------------------------------- french village fête

    void Fete(StageDef s)
    {
        Light("fff0cf", 0.98f, "cfe0ee", 0.55f, "4fa9ea", "ffeccf", "cfe8d5", new(-50, -34, 0));
        float w = s.Right - s.Left, cx = (s.Left + s.Right) / 2;
        Ground(s, "7cc24e", "b98a5a", "e2cda8");
        for (int i = 0; i < 14; i++) Ball(this, M("ecdcb8"), s.Left + 0.8f + i * (w - 1.6f) / 13, s.Top + 0.0f, 0.3f + 0.6f * MathF.Sin(i * 2.1f), 0.62f, 0.012f, 0.36f);
        // Bunting strung over the green
        string[] flags = ["e8574f", "ffffff", "3f74c9", "ffd23f", "57b56a"];
        foreach (var (z, y0, sag, n) in new[] { (-2.6f, 6.6f, 1.2f, 26), (-3.6f, 8.0f, 1.6f, 26) })
        {
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f), x = -11 + 22 * t, y = y0 - sag * MathF.Abs(MathF.Sin(t * MathF.PI * 3)); var f = Group(this, x, y, z);
                Cone(f, M(flags[i % 5]), 0, -0.22f, 0, 0.01f, 0.24f, 0.46f).Scale = new(1, 1, 0.12f); float ph = i * 0.7f; moving.Add((_, tt) => f.RotationDegrees = new(MathF.Sin(tt * 2 + ph) * 14, 0, 0));
            }
            foreach (int k in new[] { -1, 1 }) Tube(this, M("fbf3df"), 11.2f * k, y0 / 2 - 2, z, 0.09f, y0 + 5);
        }
        // Village houses, a church and plane trees
        string[] walls = ["f3dfc0", "f7e9d4", "eccfae", "f5d9c4", "f0e4cc"], roofs = ["cf7f5c", "c4745a", "d98f68"], shutters = ["7fa8cf", "93b89a", "c99aa6"];
        for (int i = 0; i < 12; i++)
        {
            float x = -44 + i * 8, hh = 7 + i * 5 % 4, z = -32 - i % 2 * 3; var hs = Group(this, x, -9 + hh / 2, z);
            Box(hs, M(walls[i % 5]), 0, 0, 0, 6.6f, hh, 5); foreach (int k in new[] { -1, 1 }) Box(hs, M(roofs[i % 3]), 0, hh / 2 + 0.95f, 1.5f * k, 7.2f, 0.35f, 3.7f, 32 * k); Box(hs, M(walls[i % 5]), 0, hh / 2 + 0.6f, 0, 6.5f, 1.3f, 2.4f);
            for (int k = -1; k <= 1; k++) for (int j = 0; j < 2; j++) { Box(hs, M("8fb8cf"), k * 2, hh / 2 - 1.7f - j * 2.4f, 2.52f, 0.8f, 1.2f, 0.05f); foreach (int q in new[] { -1, 1 }) Box(hs, M(shutters[i % 3]), k * 2 + 0.6f * q, hh / 2 - 1.7f - j * 2.4f, 2.55f, 0.36f, 1.3f, 0.06f); }
        }
        var church = Group(this, 13, -3, -46); Box(church, M("ead9bd"), 0, 0, 0, 4.4f, 18, 4.4f); Cone(church, M("93a3b8"), 0, 12.5f, 0, 3.3f, 0.05f, 7); Ball(church, M("ffffff"), 0, 6, 2.3f, 1.2f, 1.2f, 0.1f); Box(church, M("4b3a30"), 0, 6.4f, 2.42f, 0.12f, 0.8f, 0.05f); Box(church, M("4b3a30"), 0.25f, 6, 2.42f, 0.6f, 0.12f, 0.05f);
        for (int i = 0; i < 7; i++) { float x = -30 + i * 10.5f; Cone(this, M("b79b7c"), x, -7, -25, 0.4f, 0.28f, 7); Ball(this, M("93c97a"), x, -2.2f, -25, 2.4f, 2.1f, 2); Ball(this, M("a5d489"), x + 1, -1.2f, -24.6f, 1.5f, 1.3f, 1.4f); }
        // Stalls beside the green
        foreach (int k in new[] { -1, 1 }) { var st = Group(this, 15.5f * k, -3.2f, -12); Box(st, M("c58b4e"), 0, 0, 0, 4.6f, 1.3f, 1.6f); for (int i = 0; i < 6; i++) Box(st, M(i % 2 == 0 ? "ffffff" : k > 0 ? "57b56a" : "3f74c9"), -2.1f + i * 0.84f, 3, 0.4f, 0.84f, 0.12f, 2.6f, 18); foreach (int q in new[] { -1, 1 }) Tube(st, M("fbf3df"), 2.3f * q, 1.4f, 0.6f, 0.07f, 3.4f); for (int i = 0; i < 6; i++) Ball(st, M(i % 3 == 0 ? "f5c542" : i % 3 == 1 ? "e2402f" : "d99a4e"), -1.8f + i * 0.7f, 0.85f, 0.2f, 0.28f, 0.22f, 0.28f); }
        Clouds("ffffff", 5, 17, -100, 0.45f);
    }

    // ---------------------------------------------------------------- night dockyard

    void Dockyard(StageDef s)
    {
        // Night sky, but floodlit so nobody is hard to see
        Light("e8f0ff", 1.0f, "a9b8e6", 0.62f, "101a3e", "3a4a86", "18234a", new(-55, -24, 0));
        float w = s.Right - s.Left, h = s.Top - s.Bottom, cx = (s.Left + s.Right) / 2;
        Box(this, M("6c7a92"), cx, s.Top - h / 2 - 0.1f, -0.4f, w - 0.2f, h - 0.2f, 4.4f); Box(this, M("97a4b8"), cx, s.Top - 0.16f, -0.4f, w, 0.32f, 4.9f);
        for (int i = 0; i < 20; i++) Box(this, M(i % 2 == 0 ? "ffd23f" : "2b3140"), s.Left + (i + 0.5f) * w / 20, s.Top - 0.16f, 2.07f, w / 20, 0.32f, 0.02f);
        for (int i = 0; i < 5; i++) { float x = s.Left + 1.4f + i * (w - 2.8f) / 4; Ring(this, M("2b3140", 0.02f), x, s.Top - 1.3f, 1.95f, 0.5f, 0.17f, 90); Tube(this, M("4b5566"), x, s.Top - 0.6f, 1.95f, 0.04f, 0.7f); }
        for (int i = 0; i < 6; i++) Box(this, M("8591a6"), s.Left + 1.6f + i * (w - 3.2f) / 5, s.Top + 0.004f, 0.3f, 0.05f, 0.01f, 4.2f);
        // Water
        Box(this, M("22356b"), 0, -9.5f, -40, 220, 0.2f, 100); for (int i = 0; i < 40; i++) { var g = Box(this, Mats.Flat(new("6f8ad0")), R(-40, 40), -9.35f, R(-60, -8), R(1, 4), 0.02f, 0.12f); float ph = R(0, 6); moving.Add((_, t) => g.Scale = new(0.5f + 0.5f * MathF.Abs(MathF.Sin(t * 0.8f + ph)), 1, 1)); }
        // Quay with stacked containers
        string[] boxes = ["8a4f43", "3f6b7d", "7d7446", "4f5c94", "5f7d5a"];
        for (int i = 0; i < 15; i++) for (int k = 0; k < 1 + i * 7 % 4; k++) { var c = Group(this, -42 + i * 6.1f, -7.2f + k * 2.5f, -30 - i % 3 * 2); Props.Container(c, boxes[(i * 3 + k) % 5], 5.6f, 2.4f, 2.6f); }
        // Cranes with red lamps
        for (int i = 0; i < 4; i++)
        {
            float x = -36 + i * 23; var c = Group(this, x, -8, -44); var st = M("4a5a92"); foreach (int k in new[] { -1, 1 }) Box(c, st, 3 * k, 10, 0, 0.8f, 20, 0.8f); Box(c, st, 0, 20, 0, 7.4f, 1.1f, 1.2f); Box(c, st, 5, 22, 0, 24, 0.9f, 0.9f); Box(c, st, 0, 25, 0, 0.7f, 6, 0.7f); Tube(c, st, 7.6f, 25, 0, 0.09f, 16.4f, 0, 0, 69);
            var lamp = Ball(c, Mats.Flat(new("ff6a55")), 0, 28.3f, 0, 0.4f, 0.4f, 0.4f); float ph = i; moving.Add((_, t) => lamp.Visible = MathF.Sin(t * 2.2f + ph) > -0.3f);
        }
        // Floodlights
        foreach (int k in new[] { -1, 1 })
        {
            var f = Group(this, 12.5f * k, 0, -5); Cone(f, M("55627c"), 0, 0, 0, 0.3f, 0.2f, 18); Box(f, M("55627c"), 0, 9, 0.2f, 2.2f, 1.1f, 0.4f); for (int i = 0; i < 6; i++) Ball(f, Mats.Flat(new("fffbe0")), -0.7f + i % 3 * 0.7f, 8.75f + i / 3 * 0.5f, 0.45f, 0.26f, 0.2f, 0.08f);
            var beam = Cone(f, Mats.Flat(new(1, 0.98f, 0.82f, 0.07f)), -4.0f * k, 4.6f, 0, 3.8f, 0.5f, 11, 0, 0, -42 * k); NoShadow(beam);
        }
        var star = Mats.Flat(new("dfe8ff")); for (int i = 0; i < 70; i++) { float z = R(0.1f, 0.32f); NoShadow(Ball(this, star, R(-90, 90), R(4, 60), -125, z, z, z)); } NoShadow(Ball(this, Mats.Flat(new("fff6d8")), -34, 30, -122, 5, 5, 1)); NoShadow(Ball(this, Mats.Flat(new("2a3870")), -31.6f, 31.5f, -120.8f, 4.4f, 4.4f, 1));
    }

    float time;
    public override void _Process(double delta) { time += (float)delta; foreach (var m in moving) m((float)delta, time); }
}
