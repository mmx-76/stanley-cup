using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// The plain M1 practice yard: a grassy block in the Kent hills.
public sealed partial class StageView : Node3D
{
    readonly List<Node3D> platforms = [];
    readonly List<Node3D> clouds = [];

    public void Build(StageDef s)
    {
        var sun = new DirectionalLight3D { RotationDegrees = new(-52, -32, 0), LightEnergy = 0.95f, LightColor = new("fff4dc"), ShadowEnabled = true, DirectionalShadowMaxDistance = 70 };
        AddChild(sun);
        var sky = new ProceduralSkyMaterial { SkyTopColor = new("4aa3e8"), SkyHorizonColor = new("cdeefb"), GroundHorizonColor = new("cdeefb"), GroundBottomColor = new("8fd0ee"), SunAngleMax = 0 };
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky },
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("bcd8ee"), AmbientLightEnergy = 0.55f,
                TonemapMode = Godot.Environment.ToneMapper.Linear,
            }
        });

        float w = s.Right - s.Left, h = s.Top - s.Bottom, cx = (s.Left + s.Right) / 2;
        var grass = Mats.Make(new("63b843"), 0.035f); var grassFlat = Mats.Make(new("63b843"), 0); var soilFlat = Mats.Make(new("9a6a42"), 0); var soil = Mats.Make(new("9a6a42"), 0.035f); var stone = Mats.Make(new("c4ab8a"), 0.02f);
        Mats.Box(this, soilFlat, new(cx, s.Top - h / 2 - 0.15f, -0.4f), new(w - 0.3f, h - 0.3f, 4.4f));
        Mats.Box(this, grassFlat, new(cx, s.Top - 0.21f, -0.4f), new(w, 0.42f, 4.9f));
        for (int i = 0; i < 22; i++) Mats.Ball(this, grass, new(s.Left + 0.4f + i * (w - 0.8f) / 21, s.Top - 0.44f, 2.02f), new(0.42f, 0.2f + 0.09f * (i * 7 % 4), 0.1f));
        for (int i = 0; i < 9; i++) Mats.Ball(this, stone, new(s.Left + 1.2f + i * 1.75f, s.Top - 1.2f - 0.37f * (i * 5 % 4), 1.75f), new(0.32f, 0.2f, 0.14f), new(0, 0, i * 37));
        // Centre and quarter marks help you judge spacing
        var chalk = Mats.Flat(new("f6fbe9"));
        for (int i = -1; i <= 1; i++) Mats.Box(this, chalk, new(cx + i * w / 4, s.Top + 0.005f, 0.6f), new(i == 0 ? 0.14f : 0.07f, 0.01f, 2.2f));

        var wood = Mats.Make(new("c58b4e"), 0); var post = Mats.Make(new("a56f3a"), 0);
        foreach (var p in s.Platforms)
        {
            var n = new Node3D { Visible = false }; AddChild(n); platforms.Add(n);
            Mats.Box(n, wood, new((p.Left + p.Right) / 2, p.Y - 0.1f, 0), new(p.Right - p.Left, 0.2f, 2.0f));
            Mats.Box(n, post, new((p.Left + p.Right) / 2, p.Y - 0.26f, 0), new(p.Right - p.Left - 0.5f, 0.14f, 0.5f));
        }
        for (int i = 0; i <= 12; i++) Mats.Box(this, post, new(s.Left + 0.6f + i * (w - 1.2f) / 12, s.Top + 0.4f, -2.45f), new(0.13f, 0.95f, 0.1f));
        foreach (float y in new[] { 0.38f, 0.7f }) Mats.Box(this, wood, new(cx, s.Top + y, -2.4f), new(w - 1.1f, 0.12f, 0.07f));

        // Far scenery, kept pale so fighters stand out
        var h1 = Mats.Make(new("8cc878"), 0); var h2 = Mats.Make(new("a5d3a6"), 0); var h3 = Mats.Make(new("b9dccb"), 0);
        for (int i = 0; i < 7; i++) Mats.Ball(this, h3, new(-90 + i * 30, -30, -120), new(28, 34 + i * 5 % 11, 10));
        for (int i = 0; i < 6; i++) Mats.Ball(this, h2, new(-70 + i * 28, -26, -80), new(24, 23 + i * 7 % 9, 9));
        for (int i = 0; i < 5; i++) Mats.Ball(this, h1, new(-50 + i * 25, -24, -48), new(20, 17 + i * 3 % 5, 8));
        var leaf = Mats.Make(new("7fbf72"), 0); var trunk = Mats.Make(new("a98d6e"), 0);
        for (int i = 0; i < 10; i++)
        {
            float x = -34 + i * 7.6f, y = -10.5f + 2.2f * MathF.Sin(i * 1.9f);
            Mats.Cone(this, trunk, new(x, y + 1, -39), 0.35f, 0.25f, 4);
            Mats.Ball(this, leaf, new(x, y + 4.2f, -39), new(1.9f, 2.3f + i % 3 * 0.4f, 1.8f));
        }
        // An oast house on the hill
        var brick = Mats.Make(new("d99a7e"), 0); var white = Mats.Make(new("fbf7ee"), 0);
        Mats.Cone(this, brick, new(17, -2.5f, -44), 2.2f, 2.2f, 6); Mats.Cone(this, brick, new(17, 2.4f, -44), 2.3f, 0.5f, 4); Mats.Cone(this, white, new(17, 5, -44), 0.6f, 0.25f, 1.6f);
        Mats.Box(this, white, new(21.5f, -3, -44), new(6, 5, 4));
        var cloud = Mats.Flat(new("ffffff"));
        for (int i = 0; i < 6; i++)
        {
            var n = new Node3D { Position = new(-60 + i * 24, 14 + i * 5 % 9, -100) }; AddChild(n); clouds.Add(n);
            for (int j = 0; j < 4; j++) { var b = Mats.Ball(n, cloud, new(j * 3.4f - 5, MathF.Sin(j * 2) * 0.8f, 0), new(3.6f, 2 + j % 2, 1)); b.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
        }
    }

    public void ShowPlatforms(bool on) { foreach (var p in platforms) p.Visible = on; }

    public override void _Process(double delta)
    {
        foreach (var c in clouds) { c.Position += new Vector3((float)delta * 0.5f, 0, 0); if (c.Position.X > 80) c.Position -= new Vector3(150, 0, 0); }
    }
}
