using Godot;

namespace StanleyCup;

/// A small 3D scene with one fighter in it, drawn into a picture. Used for faces, panels and the results.
public sealed partial class Stand : SubViewport
{
    readonly Camera3D cam = new() { Fov = 24, Current = true };
    Rig? rig;
    PoseBook? book;
    Pose cur = new();
    public string Pose = "guard", Id = "";
    public int Skin = -1;
    float time;

    public Stand() : this(new(300, 340)) { }
    public Stand(Vector2I size)
    {
        Size = size; OwnWorld3D = true; TransparentBg = true; Msaa3D = Msaa.Msaa4X; RenderTargetUpdateMode = UpdateMode.Disabled;
        AddChild(cam);
        AddChild(new DirectionalLight3D { RotationDegrees = new(-42, -28, 0), LightEnergy = 1, LightColor = new("fff4dc") });
        cam.Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new(0, 0, 0, 0), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("c8d8f0"), AmbientLightEnergy = 0.6f };
    }

    public void Put(Main game, string id, int skin)
    {
        if (id == Id && skin == Skin) return;
        Id = id; Skin = skin; rig?.Turn.QueueFree();
        rig = Models.Build(id, skin); AddChild(rig.Turn); rig.Turn.Scale = Vector3.One * rig.Size; rig.Turn.RotationDegrees = new(0, -52, 0);
        book = game.Book(id); cur = book[Pose];
        float h = game.Data.Fighters[id].Height + (id is "gantry" or "james" ? 0.45f : 0.1f);
        float d = MathF.Max(h, 2.0f) * 2.75f; cam.Position = new(0, h * 0.62f, d); cam.LookAtFromPosition(cam.Position, new(0, h * 0.5f, 0));
    }

    Pose? lift; Node3D? cup; float baseY;

    /// The winner's pose with both arms up, holding a cup with their name on it.
    public void LiftCup(Main game, string name)
    {
        float h = game.Data.Fighters[Id].Height; lift = game.Book(Id)["win"].Copy();
        lift.A[0] = new(166, 14, 0); lift.A[1] = new(12, 0, 0); lift.A[2] = new(166, -14, 0); lift.A[3] = new(12, 0, 0); lift.Face = "shout";
        cup = Props.Build("cup", Colors.White)!; AddChild(cup); cup.Scale = Vector3.One * 1.15f; cup.Position = new(0, baseY = h + 0.42f, 0.1f);
        cup.AddChild(new Label3D { Text = name, FontSize = 96, PixelSize = Math.Min(0.0024f, 0.0155f / MathF.Max(4, name.Length)), Font = Overlay.Bold, Modulate = new("4a2a10"), OutlineSize = 0, Position = new(0, 0.04f, 0.48f), Shaded = false });
        rig!.Turn.RotationDegrees = new(0, -70, 0);
        float all = h + 1.95f; cam.Fov = 24; cam.LookAtFromPosition(new(0, all * 0.55f, all * 2.55f), new(0, all * 0.5f, 0));
    }

    /// A close view of the head and shoulders.
    public void Face(Main game)
    {
        float h = game.Data.Fighters[Id].Height, y = Id is "glug" or "kettle" ? h * 0.5f : Id == "gantry" ? h * 0.74f : h * 0.80f, d = Id is "glug" or "kettle" ? 4.2f : Id == "gantry" ? 4.2f : 3.1f;
        cam.Fov = 20; cam.LookAtFromPosition(new(0, y + 0.15f, d), new(0.02f, y, 0));
    }

    public void Draw(float dt)
    {
        if (rig == null || book == null) return;
        time += dt;
        var p = (lift ?? book[Pose]).Copy(); float b = MathF.Sin(time * 2.6f);
        p.Squat += 3 + 3 * b; p.A[0].X += 5 * b;
        if (Pose is "win" or "clap") p.Squat += 4 * MathF.Abs(b);
        if (lift != null) { p.Y += 0.12f * MathF.Abs(MathF.Sin(time * 4)); if (cup != null) { cup.Position = new(0, baseY + 0.12f * MathF.Abs(MathF.Sin(time * 4)), 0.1f); cup.RotationDegrees = new(0, 9 * MathF.Sin(time * 1.7f), 4 * MathF.Sin(time * 2.3f)); } }
        cur = StanleyCup.Pose.Lerp(cur, p, 0.2f);
        rig.Show(cur, true);
        foreach (var x in rig.Extras) x(new(time, dt, default, true, false, false, "", Core.State.Idle));
    }
}

/// Still pictures of every fighter and stage, made once and kept.
public sealed partial class Portraits : Node
{
    public Main Game = null!;
    readonly Dictionary<string, Texture2D?> done = [];
    readonly List<(string key, SubViewport view, int wait)> busy = [];

    public Texture2D? Face(string id, int skin)
    {
        string key = $"{id}/{skin}";
        if (done.TryGetValue(key, out var t)) return t;
        done[key] = null;
        var s = new Stand(new(256, 256)); AddChild(s);
        s.Put(Game, id, skin); s.Face(Game); for (int i = 0; i < 30; i++) s.Draw(0.02f);
        s.RenderTargetUpdateMode = SubViewport.UpdateMode.Always; busy.Add((key, s, 3));
        return null;
    }

    public Texture2D? Stage(string id)
    {
        if (done.TryGetValue(id, out var t)) return t;
        done[id] = null;
        var v = new SubViewport { Size = new(640, 360), OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa4X }; AddChild(v);
        var st = new StageView(); v.AddChild(st); st.Build(id, Game.Data.Stages[id]);
        st.Follow(new Core.World(Game.Data.Rules, Game.Feel, Game.Data.Stages[id]), 1);
        var c = new Camera3D { Fov = 36, Current = true }; v.AddChild(c); c.LookAtFromPosition(new(0, 2.6f, 24), new(0, 1.8f, 0));
        v.RenderTargetUpdateMode = SubViewport.UpdateMode.Always; busy.Add((id, v, 3));
        return null;
    }

    public override void _Process(double delta)
    {
        for (int i = busy.Count - 1; i >= 0; i--)
        {
            var (key, view, wait) = busy[i];
            if (wait > 0) { busy[i] = (key, view, wait - 1); continue; }
            done[key] = ImageTexture.CreateFromImage(view.GetTexture().GetImage());
            view.QueueFree(); busy.RemoveAt(i);
        }
    }
}
