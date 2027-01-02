using Godot;
using StanleyCup.Core;
using static StanleyCup.Rig;

namespace StanleyCup;

/// Scenery and light for each stage. Everything behind the fighting line is hazier than the fighters, and they are lit from behind as well, so they stand out.
public sealed partial class StageView : Node3D
{
    readonly List<(Node3D node, int index)> platforms = [];
    readonly List<Action<float, float>> moving = [];
    readonly Random rng = new(7);
    public string Id = "";
    float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    static ShaderMaterial M(string c, float line = 0) => Mats.Make(new Color(c), line, null, 0, 0.32f, 0.07f, 2.4f);
    /// Things with a shine: steel, wet paint, glass.
    static ShaderMaterial Metal(string c, float line = 0) => Mats.Make(new Color(c), line, null, 0, 0.16f, 0.75f, 1.6f);
    /// Stages that have been rebuilt with real surfaces use them. Off shows the older look, for comparing.
    public static bool Studio = OS.GetCmdlineUserArgs().Contains("--new-look");
    public StageDef Def = null!;
    /// Behind the home screen, which keeps the dockyard it has always had.
    public bool Home;
    float wide = 1;      // how much wider this is than the two-player stage
    Godot.Environment air = null!; readonly CameraAttributesPractical lens = new() { DofBlurFarEnabled = true, DofBlurFarTransition = 38, DofBlurAmount = 0.045f };

    /// What took the time while building, for the self-tests.
    public static string Spent = ""; static System.Diagnostics.Stopwatch since = new();
    static void Done(string what) { Spent += $"{what} {since.ElapsedMilliseconds}, "; since.Restart(); }

    public void Build(string id, StageDef s)
    {
        Id = id; Def = s; wide = MathF.Max(1, s.Right / 8.6f); Spent = ""; since.Restart();
        switch (id)
        {
            case "snowy_mountain": if (Studio) SnowNew(s); else Mountain(s); break;
            case "sky_ruins": SkyRuins(s); break;
            case "village_fete": if (Studio) FeteNew(s); else Fete(s); break;
            case "night_dockyard": if (Studio && !Home) DockNew(s); else Dockyard(s); break;
            default: Yard(s); break;
        }
        for (int i = 0; i < s.Platforms.Count; i++) { var n = new Node3D(); AddChild(n); platforms.Add((n, i)); PlatformModel(n, s.Platforms[i], i); }
        Done("platforms");
    }

    sealed record SkyColours(string Top, string Middle, string Horizon, string Below, string Glow, Vector3 GlowFrom, float GlowSize, string CloudLit, string CloudDark, float Cover, float Stars = 0, float Disc = 0);

    /// front lights the fighters' faces and throws the shadows; back shines from behind the scenery and gives everybody a bright edge.
    void Light(SkyColours sky, string front, float frontPower, Vector3 frontAngle, string back, float backPower, Vector3 backAngle, string shade, float shadePower, float hazeFrom, float hazeTo, float haze, float glow = 0.55f, float exposure = 1)
    {
        RenderingServer.GlobalShaderParameterSet("painted_light", 1f);
        AddChild(new DirectionalLight3D { RotationDegrees = frontAngle, LightEnergy = frontPower, LightColor = new(front), ShadowEnabled = true, DirectionalShadowMaxDistance = 90, ShadowBlur = 1.6f, LightAngularDistance = 0.6f });
        AddChild(new DirectionalLight3D { RotationDegrees = backAngle, LightEnergy = backPower, LightColor = new(back), LightSpecular = 0.15f });
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sky.gdshader") };
        foreach (var (k, v) in new[] { ("top", sky.Top), ("middle", sky.Middle), ("horizon", sky.Horizon), ("below", sky.Below), ("glow", sky.Glow), ("cloud_lit", sky.CloudLit), ("cloud_dark", sky.CloudDark) }) m.SetShaderParameter(k, new Color(v));
        m.SetShaderParameter("glow_dir", sky.GlowFrom); m.SetShaderParameter("glow_size", sky.GlowSize); m.SetShaderParameter("cover", sky.Cover); m.SetShaderParameter("stars", sky.Stars); m.SetShaderParameter("disc", sky.Disc);
        air = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = m, RadianceSize = Sky.RadianceSizeEnum.Size128 },
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new(shade), AmbientLightEnergy = shadePower, AmbientLightSkyContribution = 0.4f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic, TonemapWhite = 3.2f, TonemapExposure = exposure,
            FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Depth, FogLightColor = new Color(sky.Horizon).Lerp(new(sky.Middle), 0.55f), FogDensity = haze, FogDepthBegin = hazeFrom, FogDepthEnd = hazeTo, FogDepthCurve = 0.8f, FogSkyAffect = 0,
            GlowIntensity = glow, GlowBloom = 0.03f, GlowHdrThreshold = 1.0f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Screen,
            SsaoRadius = 1.1f, SsaoIntensity = 2.4f, SsaoPower = 1.4f, AdjustmentEnabled = true, AdjustmentContrast = 1.06f, AdjustmentSaturation = 1.08f,
        };
        AddChild(new WorldEnvironment { Environment = air, CameraAttributes = lens });
    }

    public void Quality(bool full) { air.SsaoEnabled = full; air.SsilEnabled = full && studio; if (!full) air.SsrEnabled = false; air.GlowEnabled = full; lens.DofBlurFarEnabled = full; foreach (var l in lamps) l.Visible = full; }
    /// Everything well behind the fight goes softly out of focus, wherever the camera is.
    public void Focus(float camera) => lens.DofBlurFarDistance = camera + 13;

    readonly List<Light3D> lamps = [];
    void Lamp(Vector3 at, string c, float power, float reach, float glint = 0.5f) { var l = new OmniLight3D { Position = at, LightColor = new(c), LightEnergy = power, OmniRange = reach, OmniAttenuation = 1.3f, LightSpecular = glint }; AddChild(l); lamps.Add(l); }

    static void NoShadow(Node n) { if (n is GeometryInstance3D g) g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; foreach (var c in n.GetChildren()) NoShadow(c); }

    // ---------------------------------------------------------------- platforms

    void PlatformModel(Node3D n, PlatformDef p, int index)
    {
        float w = p.Right - p.Left;
        if (studio && p.Model == "table") { FeteTable(Group(n, 0, 0, -0.95f), w, index); return; }
        if (studio && p.Model == "balloon") { FeteBalloon(Group(n, 0, 0, -0.5f), w); return; }
        if (studio && p.Model == "marquee") { FeteTent(Group(n, 0, 0, -1.05f), w); return; }
        if (studio && p.Model == "ledge") { SnowDeck(Group(n, 0, 0, -0.9f), w, p.Y, index); return; }
        if (studio && p.Model == "chair") { SnowChair(n, w); return; }
        if (p.Model == "slab") { SkySlab(Group(n, 0, 0, -0.85f), w, index); return; }
        if (studio && p.Model == "container") { DockContainer(n, w, index); return; }
        // Set back so that nobody disappears behind a tablecloth or a container when they walk underneath
        n = Group(n, 0, 0, p.Model switch { "table" => -0.95f, "container" => -0.85f, "marquee" => -1.05f, "balloon" => -0.5f, "ledge" => -0.9f, _ => 0 });
        switch (p.Model)
        {
            case "ledge":
                Box(n, M("5f6675", 0.02f), 0, -0.24f, 0, w - 0.3f, 0.3f, 1.5f); Box(n, M("4c5362"), 0, -0.46f, -0.2f, w - 1.2f, 0.3f, 1.0f); Box(n, Mats.Make(new("f3f7fd"), 0.012f, null, 0, 0.12f, 0.35f, 2.4f), 0, -0.07f, 0, w, 0.14f, 1.9f);
                for (int i = 0; i < 8; i++) Cone(n, Metal("cfeaff"), -w / 2 + 0.25f + i * (w - 0.5f) / 7, -0.28f - 0.05f * (i % 3), 0.9f, 0.004f, 0.06f, 0.32f + 0.12f * (i % 3)); break;
            case "chair":
                Box(n, Metal("c23c20", 0.02f), 0, -0.08f, 0, w, 0.16f, 1.2f); for (int i = 0; i < 9; i++) Box(n, Metal("8e2a14"), -w / 2 + 0.2f + i * (w - 0.4f) / 8, 0.002f, 0, 0.03f, 0.012f, 1.2f);
                foreach (int s in new[] { -1, 1 }) { Tube(n, Metal("3f4856", 0.012f), (w / 2 - 0.05f) * s, 0.75f, -0.6f, 0.05f, 1.7f); Tube(n, Metal("3f4856", 0.012f), (w / 2 - 0.05f) * s / 2, 1.85f, -0.6f, 0.05f, 1.55f, 0, 0, 58 * s); }
                Box(n, Metal("c23c20", 0.02f), 0, 0.55f, -0.66f, w - 0.1f, 0.5f, 0.06f); Tube(n, Metal("3f4856", 0.012f), 0, 3.1f, -0.6f, 0.05f, 2f); Ball(n, M("ffd23f", 0.012f), 0, 4.1f, -0.6f, 0.17f, 0.17f, 0.17f); break;
            case "table":
                Box(n, M("ffffff", 0.02f), 0, -0.06f, 0, w, 0.12f, 1.9f); Box(n, Mats.Make(new("f4ead8"), 0.02f, new Color(index == 0 ? "4f83bd" : "c65a68"), 4), 0, -0.24f, 0, w - 0.02f, 0.3f, 1.86f);
                foreach (int s in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Tube(n, M("7c5232", 0.012f), (w / 2 - 0.4f) * s, -1.0f, 0.6f * k, 0.06f, 1.8f);
                Cone(n, M("ffffff", 0.012f), -0.7f, 0.05f, -0.62f, 0.13f, 0.22f, 0.05f); Ball(n, M("f5b6c4", 0.012f), -0.7f, 0.16f, -0.62f, 0.17f, 0.13f, 0.17f); Ball(n, M("4aa8c9", 0.012f), 0.5f, 0.16f, -0.65f, 0.17f, 0.15f, 0.17f); Cone(n, M("ffffff", 0.012f), 0.95f, 0.07f, -0.6f, 0.06f, 0.09f, 0.12f); break;
            case "marquee":
                for (int i = 0; i < 8; i++) Box(n, M(i % 2 == 0 ? "f0e8d8" : "b8362e", 0), -w / 2 + (i + 0.5f) * w / 8, -0.08f, 0, w / 8, 0.16f, 2.2f);
                for (int i = 0; i < 8; i++) Ball(n, M(i % 2 == 0 ? "f0e8d8" : "b8362e"), -w / 2 + (i + 0.5f) * w / 8, -0.18f, 1.08f, w / 16, 0.17f, 0.04f);
                foreach (int s in new[] { -1, 1 }) Tube(n, M("d9a441", 0.012f), (w / 2 - 0.15f) * s, -1.5f, -0.9f, 0.06f, 2.8f);
                for (int i = 0; i < 6; i++) Box(n, M(i % 2 == 0 ? "cfc2ae" : "a8605a"), -w / 2 + 0.3f + (i + 0.5f) * (w - 0.6f) / 6, -1.5f, -1.05f, (w - 0.6f) / 6, 2.7f, 0.05f); break;
            case "balloon":
                // A wicker basket under a balloon that is set well back, so nobody hides behind it
                for (int i = 0; i < 4; i++) Box(n, M(i % 2 == 0 ? "8a5f34" : "a07444", 0.012f), 0, -0.14f - i * 0.17f, 0, w - 0.1f - i * 0.12f, 0.17f, 1.7f - i * 0.08f); Box(n, M("5e3c20", 0.012f), 0, -0.03f, 0, w, 0.08f, 1.85f);
                for (int i = 0; i < 8; i++) { var gore = Mats.Make(new Color(i % 2 == 0 ? "b8362e" : "e6d6b4"), 0, null, 0, 0.12f, 0.2f, 1.5f); for (int k = 0; k < 9; k++) { float a = (i + 0.5f) * MathF.PI / 8, v = k / 8f, r = 2.1f * MathF.Sin(MathF.PI * MathF.Pow(1 - v, 0.72f) * 0.94f + 0.12f); Ball(n, gore, MathF.Cos(a) * r * 0.92f, 3.6f + v * 4.0f, -3.4f + MathF.Sin(a) * r * 0.5f, r * 0.24f + 0.05f, 0.36f, 0.3f); } }
                foreach (int k in new[] { -1, 1 }) { Tube(n, M("4a3626"), (w / 2 - 0.25f) * k, 1.75f, -1.9f, 0.025f, 4.4f, -42, 0, 6 * k); Tube(n, M("4a3626"), (w / 2 + 0.5f) * k, -3.4f, -1.4f, 0.025f, 6.4f, 0, 0, 10 * k); } break;
            case "container":
                { var b = Group(n, 0, -0.42f, 0); Props.Container(b, index == 0 ? "b8502a" : index == 1 ? "237a70" : index == 2 ? "35589c" : "a07c22", w, 0.84f, 1.6f); foreach (int s in new[] { -1, 1 }) { Box(n, M("e9edf5", 0), (w / 2 - 0.08f) * s, -0.42f, 0.02f, 0.14f, 0.88f, 1.62f); Tube(n, Metal("4c5666"), w / 4 * s, 0.85f, -0.75f, 0.03f, 2.0f, 0, 0, 38 * s); } Box(n, M("ffd23f", 0), 0, -0.035f, 0.81f, w, 0.05f, 0.03f); Tube(n, Metal("4c5666"), 0, 9f, -0.75f, 0.035f, 15f); Ball(n, M("ffd23f", 0.02f), 0, 1.65f, -0.75f, 0.16f, 0.2f, 0.12f); break; }
            default:
                Box(n, M("c58b4e"), 0, -0.1f, 0, w, 0.2f, 2.0f); Box(n, M("a56f3a"), 0, -0.26f, 0, w - 0.5f, 0.14f, 0.5f); break;
        }
    }

    public void Follow(World w, float k)
    {
        foreach (var (n, i) in platforms) { var p = w.Platforms[i]; n.Visible = w.Solid(p); var b = p.Move * (k - 1); n.Position = new((p.Left + p.Right) / 2 + b.X, p.Y + b.Y, 0); }
    }

    // ---------------------------------------------------------------- pieces shared by the stages

    /// Turf on broken earth: the practice yard and the fête green.
    void Green(StageDef s, string low, string high, string soil, string rock)
    {
        float w = s.Right - s.Left, cx = (s.Left + s.Right) / 2; Color g0 = new(low), g1 = new(high), e = new(soil), r = new(rock);
        Terrain.Cliff(this, s.Left, s.Right, s.Top - 0.02f, s.Top - s.Bottom + 1.6f, -3.0f, 2.05f, 0.34f, 3, (x, down, t) =>
        {
            float ragged = 0.30f + 0.38f * Terrain.Noise(x * 1.9f, 3, 4); if (down < ragged) return g0.Lerp(g1, 0.3f);
            float n = Terrain.Layers(x * 0.7f, down * 2.2f, 8); return e.Lerp(r, Mathf.SmoothStep(0.4f, 0.62f, n)).Darkened(0.28f * t);
        });
        Box(this, Mats.Make(g0.Lerp(g1, 0.45f), 0, null, 0, 0.45f, 0.03f, 1.7f), cx, s.Top - 0.06f, -0.45f, w - 0.02f, 0.12f, 4.9f);
        // Long grass hanging over the front lip and along the back, short grass where people stand
        Terrain.Grass(this, (int)(w * 75), q => (new(s.Left + 0.05f + (float)q.NextDouble() * (w - 0.1f), s.Top - 0.09f, 1.86f + 0.18f * (float)q.NextDouble()), 0.10f + 0.16f * (float)q.NextDouble()), g0.Darkened(0.1f), g1, 5);
        Terrain.Grass(this, (int)(w * 70), q => (new(s.Left + 0.1f + (float)q.NextDouble() * (w - 0.2f), s.Top - 0.02f, -2.9f + 1.5f * (float)q.NextDouble()), 0.18f + 0.30f * (float)q.NextDouble()), g0, g1, 6);
        Terrain.Grass(this, (int)(w * 60), q => (new(s.Left + 0.1f + (float)q.NextDouble() * (w - 0.2f), s.Top - 0.01f, -1.3f + 3.1f * (float)q.NextDouble()), 0.05f + 0.07f * (float)q.NextDouble()), g0, g1, 7);
    }

    /// Rolling fields that run back to the horizon.
    void Fields(string near, string far, string dark, float y, float swell, int seed)
    {
        Color a = new(near), b = new(far), d = new(dark);
        Terrain.Land(this, -150, 150, -190, -14, 150, 80, (x, z) => y + swell * (Terrain.Layers(x * 0.022f + 9, z * 0.03f + 9, seed, 4) - 0.45f) * (0.35f + (-z) / 70f) - 0.0006f * MathF.Max(0, -z - 90) * MathF.Max(0, -z - 90), (x, z, h, n) =>
        {
            float field = Terrain.Noise(MathF.Floor(x / 17 + 0.4f * MathF.Sin(z * 0.05f)) * 3.7f, MathF.Floor(z / 14) * 5.1f, seed + 5); return a.Lerp(b, Mathf.Clamp(-z / 150, 0, 1)).Lerp(d, 0.45f * Mathf.SmoothStep(0.45f, 0.75f, field) + 0.2f * Terrain.Noise(x * 0.3f, z * 0.3f, seed + 6));
        }, 0.35f, 0.4f);
    }

    /// A tree with a clump of leaves.
    void Tree(float x, float y, float z, float size, string leaf, int seed)
    {
        var t = Group(this, x, y, z); Cone(t, M("6a4e38"), 0, size * 0.9f, 0, size * 0.17f, size * 0.09f, size * 1.9f, 0, 0, seed % 3 * 3 - 3); var c = new Color(leaf);
        for (int i = 0; i < 6; i++) { float a = i * 2.4f + seed, q = i == 0 ? 0 : size * 0.72f; var m = Mats.Make(c.Lightened(0.05f * (i % 3)).Darkened(i > 3 ? 0.14f : 0), 0, null, 0, 0.9f, 0.04f, 3.2f / size); Terrain.Lump(t, m, new(MathF.Cos(a) * q, size * (2.35f + 0.26f * (i % 3) + (i == 0 ? 0.5f : 0)), MathF.Sin(a) * q * 0.7f), Vector3.One * size * (0.92f - 0.07f * (i % 3)), seed + i, 0.5f); }
    }

    void Fir(float x, float y, float z, float size, bool snow, int seed)
    {
        var t = Group(this, x, y, z); Cone(t, M("4b3a2e"), 0, size * 0.3f, 0, size * 0.12f, size * 0.1f, size * 0.8f);
        for (int k = 0; k < 5; k++)
        {
            float r = size * (0.95f - k * 0.17f), yy = size * (0.85f + k * 0.52f), a = seed * 31 + k * 40; Cone(t, Mats.Make(new Color("24463f").Lightened(0.02f * k), 0, null, 0, 0.9f, 0.03f, 2.6f), 0, yy, 0, r, r * 0.10f, size * 0.85f, 4 * MathF.Sin(a), a, 4 * MathF.Cos(a));
            if (snow) Cone(t, M("dfeaf6"), 0, yy + size * 0.10f, 0, r * 0.80f, r * 0.06f, size * 0.70f, 5 * MathF.Sin(a) - 3, a, 5 * MathF.Cos(a));
        }
    }

    // ---------------------------------------------------------------- practice yard

    void Yard(StageDef s)
    {
        Light(new("2f6fb4", "7db4dc", "e9e3cf", "a9b79a", "ffd9a0", new(-0.55f, 0.22f, -1), 0.30f, "fffaf0", "8fa6c4", 0.50f), "fff1d6", 1.12f, new(-42, -36, 0), "ffe2b0", 1.0f, new(-14, 150, 0), "9fb6dc", 0.46f, 48, 190, 0.85f);
        float w = s.Right - s.Left, cx = (s.Left + s.Right) / 2;
        Green(s, "33681f", "78a93e", "6b4a30", "8d7a64");
        var chalk = Mats.Flat(new("e6ead8"));
        for (int i = -1; i <= 1; i++) Box(this, chalk, cx + i * w / 4, s.Top + 0.005f, 0.6f, i == 0 ? 0.14f : 0.07f, 0.01f, 2.2f);
        for (int i = 0; i <= 12; i++) Box(this, M("7c5836", 0.012f), s.Left + 0.6f + i * (w - 1.2f) / 12, s.Top + 0.4f, -2.45f, 0.13f, 0.95f + 0.06f * (i % 3), 0.1f, 0, 0, i * 5 % 4 - 2);
        foreach (float y in new[] { 0.38f, 0.7f }) Box(this, M("94704a", 0.012f), cx, s.Top + y, -2.4f, w - 1.1f, 0.12f, 0.07f);
        Fields("6f9a48", "9ab07c", "3f6a3a", -10, 14, 21);
        for (int i = 0; i < 26; i++) Tree(-62 + i * 5 + R(-1.5f, 1.5f), -9.5f + R(-1, 0.5f), -40 - i * 7 % 22, R(1.7f, 2.7f), i % 3 == 0 ? "6d9440" : "4f7c38", i);
        // An oast house on the hill
        var brick = M("a8604a"); var tile = M("8a4636"); var white = M("efe9dc");
        Cone(this, brick, 17, -4.5f, -44, 2.2f, 2.2f, 8); Cone(this, tile, 17, 1.9f, -44, 2.4f, 0.4f, 5); Cone(this, white, 17, 5, -44, 0.5f, 0.2f, 1.8f); Box(this, brick, 21.8f, -5, -44, 7, 6, 4.5f); foreach (int k in new[] { -1, 1 }) Box(this, tile, 21.8f, -1.2f, -44 + 1.3f * k, 7.4f, 0.3f, 3.4f, 38 * k);
    }

    // ---------------------------------------------------------------- snowy mountain, just after sunrise

    void Mountain(StageDef s)
    {
        Light(new("23457f", "6f8fc4", "f6cdb4", "b9c6de", "ff9c5e", new(0.62f, 0.10f, -1), 0.42f, "ffe3cf", "7f86ae", 0.46f), "ffe6d4", 1.05f, new(-34, -44, 0), "ff9a5c", 1.35f, new(-9, -148, 0), "8aa6e4", 0.44f, 44, 260, 0.62f, 0.5f);
        float w = s.Right - s.Left, cx = (s.Left + s.Right) / 2; Color snow = new("dfe8f5"), shade = new("a9bfe2"), rock = new("59606f"), pale = new("8d8f9b");
        // Rock under a thick cap of snow
        Terrain.Cliff(this, s.Left, s.Right, s.Top - 0.02f, s.Top - s.Bottom + 3.0f, -3.0f, 2.1f, 0.42f, 12, (x, down, t) =>
        {
            float ragged = 0.42f + 0.55f * Terrain.Layers(x * 0.9f + 5, 2, 6, 3); if (down < ragged) return snow.Lerp(shade, down / ragged * 0.6f);
            float n = Terrain.Layers(x * 0.55f, down * 2.6f, 15); return n > 0.60f && t < 0.7f ? shade : rock.Lerp(pale, Mathf.SmoothStep(0.32f, 0.6f, n)).Darkened(0.3f * t);
        }, 0.8f);
        Box(this, Mats.Make(snow, 0, null, 0, 0.14f, 0.35f, 2.2f), cx, s.Top - 0.08f, -0.45f, w - 0.02f, 0.16f, 4.95f);
        var drift = Mats.Make(snow, 0, null, 0, 0.12f, 0.3f, 2.4f);
        for (int i = 0; i < (int)(w * 1.5f); i++) Terrain.Lump(this, drift, new(s.Left + 0.35f + i * (w - 0.7f) / ((int)(w * 1.5f) - 1), s.Top - 0.16f - 0.05f * (i * 7 % 3), 1.92f), new(0.52f, 0.17f + 0.05f * (i * 5 % 4), 0.22f), i, 0.3f);
        for (int i = 0; i < 7; i++) Terrain.Lump(this, drift, new(s.Left + 0.9f + i * (w - 1.8f) / 6, s.Top - 0.02f, -2.45f), new(1.1f, 0.22f + 0.1f * (i * 3 % 4), 0.5f), i + 2, 0.4f);
        // Two ranges, with snow lying wherever it isn't too steep
        MeshInstance3D Range(float z0, float z1, float baseY, float tall, float scale, int seed, float line, Color stone) => Terrain.Land(this, -190, 190, z0, z1, 230, 46, (x, z) =>
        {
            float t = (z - z0) / (z1 - z0), hump = MathF.Max(0, MathF.Sin(MathF.PI * MathF.Min(1, t * 0.95f + 0.05f))); return baseY + tall * MathF.Pow(hump, 0.9f) * (0.25f + 1.15f * Terrain.Crests(x * scale + seed, z * scale * 1.1f, seed, 6)) * (0.62f + 0.6f * Terrain.Noise(x * 0.018f + seed * 3, 1, seed));
        }, (x, z, h, n) => stone.Lerp(snow, Mathf.SmoothStep(0.0f, 0.22f, n - 0.46f + (h - line) * 0.012f + 0.22f * (Terrain.Noise(x * 0.5f, z * 0.5f, seed) - 0.5f))), 0.5f, 0.25f);
        Range(-175, -95, -34, 88, 0.024f, 31, 6, new("5c6684")); Range(-92, -50, -26, 38, 0.045f, 17, -8, new("4f5870"));
        Terrain.Land(this, -120, 120, -56, -12, 90, 30, (x, z) => -15 + 7 * Terrain.Layers(x * 0.05f, z * 0.06f, 44, 4) + MathF.Max(0, -z - 34) * 0.22f, (x, z, h, n) => snow.Lerp(shade, 0.4f * Terrain.Noise(x * 0.2f, z * 0.2f, 4)), 0.12f, 0.6f);
        for (int i = 0; i < 46; i++) { float x = -62 + i * 2.75f + R(-1.2f, 1.2f), z = -26 - R(0, 22); Fir(x, -15 + 7 * Terrain.Layers(x * 0.05f, z * 0.06f, 44, 4) + MathF.Max(0, -z - 34) * 0.22f - 0.3f, z, R(1.5f, 2.7f), i % 4 != 0, i); }
        // A warm chalet, with smoke from its chimney
        var ch = Group(this, 17.5f, -8.2f, -30); Box(ch, M("6b452b"), 0, 0, 0, 6, 3.6f, 4); Box(ch, M("8d867e"), 0, -2.2f, 0, 6.3f, 1.4f, 4.2f); foreach (int k in new[] { -1, 1 }) Box(ch, M("eef4fb"), 1.85f * k, 2.75f, 0, 4.7f, 0.45f, 5, 0, 0, -32 * k); Box(ch, M("6f6a68"), 1.6f, 3.6f, -0.6f, 0.8f, 2.2f, 0.8f); for (int i = -1; i <= 1; i++) { Box(ch, Mats.Lamp("ffb95a", 2.6f), i * 1.7f, 0.2f, 2.05f, 0.9f, 1, 0.1f); Box(ch, M("3f281a"), i * 1.7f, 0.2f, 2.1f, 0.07f, 1, 0.1f); }
        Lamp(new(17.5f, -7.6f, -26.5f), "ffa650", 5, 9);
        for (int i = 0; i < 12; i++)
        {
            var b = Fx.Billow(this); float ph = i / 12f, seed = i * 0.618f % 1; b.SetInstanceShaderParameter(Fx.Tint, new Color(0.86f, 0.80f, 0.86f, 0.55f));
            moving.Add((_, t) => { float u = (t * 0.06f + ph) % 1; b.Position = new(19.1f + u * 6 + 0.5f * MathF.Sin(u * 7 + seed * 6), -3.4f + u * 9, -30.6f); b.Scale = Vector3.One * (0.7f + 2.6f * u); b.SetInstanceShaderParameter(Fx.Stage, new Vector4(0.25f + 0.75f * u, seed, 0, 0)); });
        }
        // Lift cable, pylons
        float far = MathF.Max(24, s.BlastRight + 3); float cable = s.Platforms.Where(p => p.Model == "chair").Select(p => p.Y + 4.05f).DefaultIfEmpty(9.05f).First();
        Tube(this, Metal("3a4250"), 0, cable, -0.6f, 0.03f, far * 2.6f, 0, 0, 88.7f); foreach (float x in new[] { -far, far }) { Cone(this, Metal("5c6675"), x, cable - 9, -1.4f, 0.5f, 0.3f, 22); Box(this, Metal("b23a22"), x, cable + 0.75f, -1, 0.7f, 0.4f, 2.2f); }
        // Falling snow, and low sun slanting through it
        var flake = Mats.Flat(new(1, 1, 1, 0.9f)); float sw = 22 * wide;
        for (int i = 0; i < 130; i++)
        {
            float z = R(-10, 3.4f), size = R(0.022f, 0.05f); var f = Ball(this, flake, R(-sw, sw), R(-8, 15), z, size, size, size); NoShadow(f); float v = R(0.8f, 1.7f), ph = R(0, 6);
            moving.Add((dt, t) => { var p = f.Position + new Vector3(MathF.Sin(t + ph) * 0.4f - 0.7f, -v, 0) * dt; if (p.Y < -8) p.Y += 23; if (p.X < -sw) p.X += sw * 2; f.Position = p; });
        }
        for (int i = 0; i < 4; i++) Mats.Beam(this, "ffb27c", 0.055f, new(34 - i * 6, 24, -8 - i * 2), new(-4 - i * 9, -8, -8 - i * 2), 9, 0.5f);
    }

    // ---------------------------------------------------------------- French village fête, early evening

    void Fete(StageDef s)
    {
        Light(new("33508f", "8a93bd", "ffcf96", "a08f78", "ff8f3e", new(-0.50f, 0.09f, -1), 0.46f, "ffd2a6", "8a7598", 0.44f), "ffe0b8", 1.05f, new(-36, -38, 0), "ff9040", 1.35f, new(-9, 152, 0), "8f98d6", 0.44f, 46, 220, 0.62f, 0.6f);
        float w = s.Right - s.Left, cx = (s.Left + s.Right) / 2;
        Green(s, "35621f", "7ba03a", "6b4a2e", "927a5c");
        for (int i = 0; i < (int)(w * 0.85f); i++) Terrain.Lump(this, M(i % 3 == 0 ? "c9b48e" : "b8a27e"), new(s.Left + 0.7f + i * (w - 1.4f) / ((int)(w * 0.85f) - 1), s.Top - 0.075f, 0.25f + 0.5f * MathF.Sin(i * 2.1f)), new(0.55f, 0.09f, 0.34f), i, 0.3f);
        // Bunting and lit bulbs strung over the green
        string[] flags = ["c8443c", "f2e9d8", "35609f", "e0b030", "4b9a5a"]; float span = 11.2f * wide;
        foreach (var (z, y0, sag, n) in new[] { (-2.6f, 6.9f, 1.1f, (int)(26 * wide)), (-3.8f, 8.5f, 1.5f, (int)(26 * wide)) })
        {
            float yy = y0 + (wide > 1.2f ? 1.3f : 0);
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f), x = -span + 2 * span * t, y = yy - sag * MathF.Abs(MathF.Sin(t * MathF.PI * 3)); var f = Group(this, x, y, z);
                Cone(f, Mats.Make(new Color(flags[i % 5]), 0, null, 0, 0.1f, 0.1f), 0, -0.22f, 0, 0.01f, 0.24f, 0.46f).Scale = new(1, 1, 0.12f); float ph = i * 0.7f; moving.Add((_, tt) => f.RotationDegrees = new(MathF.Sin(tt * 2 + ph) * 14, 0, 0));
                if (i % 2 == 1) NoShadow(Ball(this, Mats.Lamp(i % 4 == 1 ? "ffc46a" : "ffe0a0", 3.4f), x, y - 0.06f, z + 0.5f, 0.075f, 0.09f, 0.075f));
            }
            foreach (int k in new[] { -1, 1 }) Tube(this, M("d8c8a4", 0.01f), span * k, yy / 2 - 2, z, 0.09f, yy + 5);
        }
        foreach (float x in new[] { -0.75f, -0.25f, 0.25f, 0.75f }) Lamp(new(x * span, 4.6f, -1.6f), "ffb660", 2.2f, 7);
        // Village houses with lamps in some of the windows, a church and plane trees
        Fields("6d8a42", "a39a6a", "49652f", -10.5f, 9, 52);
        string[] walls = ["d9bf98", "e4d0b0", "cbb088", "dcb99c", "d3c3a2"], roofs = ["8f4a34", "7c4030", "a05a3e"], shutters = ["53789c", "5f8468", "935f6e"]; var pane = Metal("5d7688"); var lit = Mats.Lamp("ffb552", 2.2f);
        for (int i = 0; i < 15; i++)
        {
            float x = -56 + i * 8, hh = 7 + i * 5 % 4, z = -32 - i % 2 * 3; var hs = Group(this, x, -9.6f + hh / 2, z); var wall = M(walls[i % 5]); var roof = Mats.Make(new Color(roofs[i % 3]), 0, new Color(roofs[i % 3]).Darkened(0.25f), 0, 0.7f, 0.05f, 3.5f);
            Box(hs, wall, 0, 0, 0, 6.6f, hh, 5); foreach (int k in new[] { -1, 1 }) Box(hs, roof, 0, hh / 2 + 0.95f, 1.5f * k, 7.2f, 0.35f, 3.7f, 32 * k); Box(hs, wall, 0, hh / 2 + 0.6f, 0, 6.5f, 1.3f, 2.4f); Box(hs, M("9a6a54"), 2.1f - i % 2 * 4.2f, hh / 2 + 2.3f, -0.4f, 0.8f, 1.9f, 0.8f);
            Box(hs, M("8f8068"), 0, -hh / 2 + 0.5f, 0.05f, 6.7f, 1, 5.1f);
            for (int k = -1; k <= 1; k++) for (int j = 0; j < 2; j++) { Box(hs, (i * 7 + k * 3 + j * 5 + 9) % 4 == 0 ? lit : pane, k * 2, hh / 2 - 1.7f - j * 2.4f, 2.52f, 0.8f, 1.2f, 0.05f); Box(hs, M("efe4cc"), k * 2, hh / 2 - 2.36f - j * 2.4f, 2.6f, 1, 0.12f, 0.2f); foreach (int q in new[] { -1, 1 }) Box(hs, M(shutters[i % 3]), k * 2 + 0.6f * q, hh / 2 - 1.7f - j * 2.4f, 2.55f, 0.36f, 1.3f, 0.06f); }
        }
        var church = Group(this, 13, -3, -46); Box(church, M("c4ac88"), 0, 0, 0, 4.4f, 18, 4.4f); foreach (float y in new[] { 3.4f, 8.8f }) Box(church, M("a8916e"), 0, y, 0, 4.8f, 0.35f, 4.8f); Cone(church, M("4d5a6e"), 0, 12.6f, 0, 3.2f, 0.05f, 7.4f); Ball(church, Mats.Lamp("ffe6b0", 1.3f), 0, 6, 2.3f, 1.2f, 1.2f, 0.1f); Box(church, M("3b2d25"), 0, 6.4f, 2.42f, 0.12f, 0.8f, 0.05f); Box(church, M("3b2d25"), 0.25f, 6, 2.42f, 0.6f, 0.12f, 0.05f);
        for (int i = 0; i < 11; i++) Tree(-46 + i * 9.4f, -9.6f, -25 - i % 2 * 2, 1.9f + 0.25f * (i % 3), i % 3 == 0 ? "8c9440" : "5f7f38", i * 3 + 1);
        for (int i = 0; i < 22; i++) Tree(-90 + i * 8.6f, -9, -58 - i * 7 % 26, 2.6f, "55703a", i);
        // Stalls beside the green
        foreach (int k in new[] { -1, 1 })
        {
            var st = Group(this, (s.Right + 7.2f) * k, -3.2f, -12); Box(st, M("8a5f38", 0.012f), 0, 0, 0, 4.6f, 1.3f, 1.6f); for (int i = 0; i < 6; i++) Box(st, M(i % 2 == 0 ? "efe6d4" : k > 0 ? "3f8a52" : "35609f"), -2.1f + i * 0.84f, 3, 0.4f, 0.84f, 0.12f, 2.6f, 18); foreach (int q in new[] { -1, 1 }) Tube(st, M("d8c8a4"), 2.3f * q, 1.4f, 0.6f, 0.07f, 3.4f);
            for (int i = 0; i < 9; i++) Ball(st, Mats.Make(new Color(i % 3 == 0 ? "d23c30" : i % 3 == 1 ? "e39a2c" : "7fae3c"), 0, null, 0, 0.1f, 0.5f), -1.9f + i * 0.47f, 0.82f, 0.2f + 0.2f * (i % 2), 0.22f, 0.2f, 0.22f); NoShadow(Ball(st, Mats.Lamp("ffc46a", 4), 0, 2.4f, 0.6f, 0.14f, 0.16f, 0.14f)); Lamp(new((s.Right + 7.2f) * k, -1.2f, -10.8f), "ffb055", 3.5f, 6); for (int i = 0; i < 4; i++) Box(st, M("7a5636"), -1.8f + i * 1.2f, -3.6f, 0, 0.3f, 6, 0.3f);
        }
        for (int i = 0; i < 4; i++) Mats.Beam(this, "ffa24a", 0.06f, new(-32 + i * 6, 22, -9 - i * 2), new(4 + i * 8, -9, -9 - i * 2), 9, 0.5f);
        // Dust and seeds floating in the low sun
        for (int i = 0; i < 40; i++) { var f = Ball(this, Mats.Lamp("ffd890", 1.6f), R(-14, 14) * wide, R(-1, 8), R(-5, 2.5f), 0.018f, 0.018f, 0.018f); NoShadow(f); float ph = R(0, 6), v = R(0.1f, 0.35f); var home = f.Position; moving.Add((_, t) => f.Position = home + new Vector3(MathF.Sin(t * v + ph) * 1.4f, MathF.Sin(t * v * 1.7f + ph) * 0.8f, 0)); }
    }

    // ---------------------------------------------------------------- night dockyard, under the floodlights

    void Dockyard(StageDef s)
    {
        // Night sky, but floodlit so nobody is hard to see
        Light(new("04060f", "0b1228", "223056", "060a16", "2c3f86", new(-0.30f, 0.27f, -1), 0.10f, "2c3860", "080c1e", 0.42f, 0.9f), "ffecc8", 1.12f, new(-46, -30, 0), "5f9cff", 1.7f, new(-14, 158, 0), "6f83cc", 0.42f, 50, 220, 0.55f, 0.7f);
        float w = s.Right - s.Left, h = s.Top - s.Bottom, cx = (s.Left + s.Right) / 2;
        // A concrete pier with a steel edge, on piles
        Box(this, Mats.Make(new("3e4452"), 0, null, 0, 0.35f, 0.10f, 0.9f), cx, s.Top - h / 2 - 0.1f, -0.4f, w - 0.2f, h - 0.2f, 4.4f); Box(this, Mats.Make(new("59616f"), 0, null, 0, 0.22f, 0.6f, 0.8f), cx, s.Top - 0.16f, -0.4f, w, 0.32f, 4.9f);
        for (int i = 0; i < (int)(w * 1.25f); i++) { float n = (int)(w * 1.25f); Box(this, Metal(i % 2 == 0 ? "e0b020" : "1c2028"), s.Left + (i + 0.5f) * w / n, s.Top - 0.16f, 2.07f, w / n, 0.32f, 0.02f); }
        int tyres = (int)(w / 3.2f); for (int i = 0; i < tyres; i++) { float x = s.Left + 1.4f + i * (w - 2.8f) / (tyres - 1); Ring(this, Mats.Make(new("16181e"), 0.012f, null, 0, 0.3f, 0.25f, 5), x, s.Top - 1.3f, 1.95f, 0.5f, 0.17f, 90); Tube(this, Metal("5a6474"), x, s.Top - 0.6f, 1.95f, 0.04f, 0.7f); }
        for (int i = 0; i < 6; i++) Box(this, M("565f70"), s.Left + 1.6f + i * (w - 3.2f) / 5, s.Top + 0.004f, 0.3f, 0.05f, 0.01f, 4.2f);
        for (int i = 0; i < tyres; i++) foreach (float z in new[] { 1.1f, -1.9f }) Cone(this, M("3a404c"), s.Left + 1.2f + i * (w - 2.4f) / (tyres - 1), s.Bottom - 3.4f, z, 0.42f, 0.42f, 7);
        for (int i = 0; i < 3; i++) { float x = s.Left + 0.9f + i * (w - 1.8f) / 2; Cone(this, Metal("30363f", 0.012f), x, s.Top + 0.2f, -2.4f, 0.2f, 0.16f, 0.42f); Ball(this, Metal("30363f", 0.012f), x, s.Top + 0.46f, -2.4f, 0.27f, 0.1f, 0.27f); }
        // Water that picks up every lamp
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(420, 220) }, Position = new(0, -8.2f, -80), MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water.gdshader") }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // The far quay, stacked with containers
        Box(this, M("2c3240"), 0, -7.8f, -36, 260, 2.4f, 14);
        string[] boxes = ["8a3f30", "2c5a72", "8a7430", "35487e", "4a6e48", "8c5a2a"];
        for (int i = 0; i < 22; i++) for (int k = 0; k < 1 + i * 7 % 4; k++) { var c = Group(this, -64 + i * 6.1f, -5.4f + k * 2.5f, -31.5f - i % 3 * 2.2f); Props.Container(c, boxes[(i * 3 + k) % 6], 5.6f, 2.4f, 2.6f); }
        for (int i = 0; i < 9; i++) { float x = -56 + i * 14; Cone(this, Metal("39414f"), x, -1.6f, -28.6f, 0.13f, 0.09f, 10); NoShadow(Ball(this, Mats.Lamp(i % 3 == 0 ? "bfe0ff" : "ffae4a", 7), x, 3.5f, -28.4f, 0.34f, 0.2f, 0.3f)); Lamp(new(x, 2.4f, -26.6f), i % 3 == 0 ? "a8ccff" : "ff9c3e", 7, 14); Mats.Beam(this, i % 3 == 0 ? "a8ccff" : "ff9c3e", 0.16f, new(x, 3.5f, -28), new(x, -6.5f, -28), 7, 0.06f); Mats.Beam(this, i % 3 == 0 ? "7fa8ee" : "ff8c34", 0.22f, new(x, -7.9f, -26), new(x, -17, -26), 1.4f, 0.8f); }
        // Cranes with red lamps
        for (int i = 0; i < 5; i++)
        {
            float x = -50 + i * 24; var c = Group(this, x, -8, -46); var st = Metal(i % 2 == 0 ? "34467c" : "7c4a34"); foreach (int k in new[] { -1, 1 }) { Box(c, st, 3 * k, 10, 0, 0.8f, 20, 0.8f); for (int q = 0; q < 4; q++) Box(c, st, 0, 3.5f + q * 5, 0, 0.3f, 7.4f, 0.3f, 0, 0, 52 * k); } Box(c, st, 0, 20, 0, 7.4f, 1.1f, 1.2f); Box(c, st, 5, 22, 0, 24, 0.9f, 0.9f); Box(c, st, 0, 25, 0, 0.7f, 6, 0.7f); Tube(c, st, 7.6f, 25, 0, 0.09f, 16.4f, 0, 0, 69); Box(c, Mats.Lamp("ffd890", 2.5f), 2.4f, 21, 0.75f, 1.6f, 0.7f, 0.1f);
            var lamp = Ball(c, Mats.Lamp("ff3a24", 7), 0, 28.3f, 0, 0.4f, 0.4f, 0.4f); NoShadow(lamp); float ph = i; moving.Add((_, t) => lamp.Visible = MathF.Sin(t * 2.2f + ph) > -0.3f);
        }
        // A ship at anchor
        var ship = Group(this, -30, -6.4f, -64); Box(ship, Metal("5a2a26"), 0, 0, 0, 46, 5, 8); Box(ship, Metal("20242e"), 0, 3.2f, 0, 47, 2, 8.4f); Box(ship, M("a8adb8"), 16, 8, 0, 8, 8, 6); for (int i = 0; i < 12; i++) Box(ship, Mats.Lamp("ffd890", 2.6f), 13.2f + i % 4 * 1.9f, 6.2f + i / 4 * 2, 3.05f, 0.7f, 0.6f, 0.1f); moving.Add((_, t) => ship.RotationDegrees = new(0, 0, 0.6f * MathF.Sin(t * 0.5f)));
        // Floodlights
        foreach (int k in new[] { -1, 1 })
        {
            float x = (s.Right + 4.5f) * k; var f = Group(this, x, 0, -5); Cone(f, Metal("3a4354"), 0, 0, 0, 0.3f, 0.2f, 18); Box(f, Metal("3a4354"), 0, 9, 0.2f, 2.2f, 1.1f, 0.4f); for (int i = 0; i < 6; i++) NoShadow(Ball(f, Mats.Lamp("fff2cc", 9), -0.7f + i % 3 * 0.7f, 8.75f + i / 3 * 0.5f, 0.45f, 0.26f, 0.2f, 0.08f));
            Mats.Beam(this, "ffeec4", 0.20f, new(x, 9, -4.4f), new(x - 11.5f * k, -1.2f, -4.4f), 8.5f, 0.16f); Lamp(new(x - 1.5f * k, 6, -1), "ffe9bc", 5, 12);
        }
        // Mist lying on the water
        var mist = Mats.Flat(new(0.42f, 0.52f, 0.82f, 0.05f)); for (int i = 0; i < 10; i++) { var b = Ball(this, mist, R(-50, 50), -7.6f, R(-26, -9), R(10, 18), R(0.8f, 1.7f), 3); NoShadow(b); float ph = R(0, 6); var home = b.Position; moving.Add((_, t) => b.Position = home + new Vector3(MathF.Sin(t * 0.09f + ph) * 7, 0, 0)); }
        NoShadow(Ball(this, Mats.Lamp("dfe8ff", 2.2f), -45, 40, -150, 4.6f, 4.6f, 1));
    }

    float time;
    public override void _Process(double delta) { time += (float)delta; foreach (var m in moving) m((float)delta, time); }
}
