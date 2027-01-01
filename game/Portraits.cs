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
    float time, steps;
    Dance? dance;

    public Stand() : this(new(700, 460)) { }
    public Stand(Vector2I size)
    {
        Size = size; OwnWorld3D = true; TransparentBg = true; Msaa3D = Msaa.Msaa4X; RenderTargetUpdateMode = UpdateMode.Disabled;
        AddChild(cam);
        // Lit like a portrait: a warm main light, a cool one filling the shadows and a bright edge from behind
        AddChild(new DirectionalLight3D { RotationDegrees = new(-38, -42, 0), LightEnergy = 1.35f, LightColor = new("fff0d8"), ShadowEnabled = true, DirectionalShadowMaxDistance = 20 });
        AddChild(new DirectionalLight3D { RotationDegrees = new(-24, 152, 0), LightEnergy = 1.5f, LightColor = new("9ecbff") }); AddChild(new DirectionalLight3D { RotationDegrees = new(-15, -150, 0), LightEnergy = 0.7f, LightColor = new("ffb27a") });
        cam.Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new(0, 0, 0, 0), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("aebfe6"), AmbientLightEnergy = 0.42f, TonemapMode = Godot.Environment.ToneMapper.Filmic, TonemapWhite = 3 };
    }

    public void Put(Main game, string id, int skin)
    {
        if (id == Id && skin == Skin) return;
        Id = id; Skin = skin; rig?.Turn.QueueFree();
        rig = Models.Build(id, skin); AddChild(rig.Turn); rig.Turn.Scale = Vector3.One * rig.Size; rig.Turn.RotationDegrees = new(0, -52, 0);
        book = game.Book(id); dance = game.Dance(id); cur = book[Pose == "dance" ? "win" : Pose]; steps = 0;
        float h = game.Data.Fighters[id].Height + (id is "bonk" or "james" ? 0.45f : 0.1f);
        tall = h; Frame(1); show = 999;
    }

    /// The whole fighter at 1, closing in on the face towards 0.
    void Frame(float k)
    {
        float d = MathF.Max(tall, 2.0f) * 2.75f, y = Id == "glug" ? tall * 0.5f : Id == "zogggy" ? tall * 0.66f : tall * 0.78f; var near = new Vector3(0.35f, y + 0.1f, 3.0f);
        float low = Id == "bonk" ? 0.44f : 0;     // Bonk stands higher in the picture, so the bat at his side shows above his tags
        cam.LookAtFromPosition(near.Lerp(new(0, tall * 0.62f - low, d), k), new Vector3(0, y, 0).Lerp(new(0, tall * 0.5f - low, 0), k));
    }

    /// Picked: the camera starts on their face and pulls back while they spin, strike and settle into their winning pose.
    public void Flourish() => show = 0;
    int show = 999; float tall = 2;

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
        float h = game.Data.Fighters[Id].Height, y = Id == "glug" ? h * 0.5f : Id == "bonk" ? h * 0.60f : Id == "zogggy" ? h * 0.68f : h * 0.80f, d = Id == "glug" ? 4.2f : Id == "bonk" ? 5.0f : 3.1f;
        // Bonk holds the bat low, so it does not hide his face
        if (Id == "bonk") { lift = game.Book(Id)["guard"].Copy(); lift.A[0] = new(0, 30, 0); lift.A[1] = new(10, 0, 0); }
        cam.Fov = 20; cam.LookAtFromPosition(new(0, y + 0.15f, d), new(0.02f, y, 0));
    }

    bool hero;
    /// In the middle of their strongest blow, seen from close by and a little below.
    public void Hero(Main game, float aspect)
    {
        hero = true; var m = book!.Move("smash_side"); bool calm = Id is "cal" or "mr_pog" or "bonk";      // their strongest blow hides their faces
        lift = (calm ? book["guard"] : m?.Strike ?? book["win"]).Copy(); if (calm) lift.Face = "shout"; lift.X = 0; cur = lift.Copy(); rig!.Turn.RotationDegrees = new(0, Id is "bonk" or "james" ? -88 : -66, 0);
        // Hats and big hair stand above the fighter's height, and arms, blades and bats reach out to the sides: both stay in the picture
        float above = Id switch { "james" => 0.09f, "gog" => 0.12f, "arun" or "ajay" => 0.07f, "luc" or "kieran" or "alex" or "amelia" => 0.05f, _ => 0.02f }, across = Id switch { "gog" => 1.95f, "bonk" => 1.85f, "cal" or "perfect_tom" => 1.75f, "glug" or "mr_pog" => 1.7f, _ => 1.48f };
        float h = game.Data.Fighters[Id].Height, tallView = MathF.Max(h * (1.16f + above + (Id switch { "glug" => 0.22f, "gog" => 0.14f, "bonk" => 0.12f, _ => 0 })), across / aspect), y = h * (0.92f + above) - 0.235f * tallView; cam.Fov = 34; float d = tallView / (2 * MathF.Tan(Mathf.DegToRad(17))); cam.LookAtFromPosition(new(0.15f, y - 0.30f, d), new(0.10f, y + 0.02f, 0));
    }

    public void Draw(float dt)
    {
        if (rig == null || book == null) return;
        time += dt;
        bool dances = dance != null && Pose == "dance"; if (dances) steps += dt; else steps = 0;
        var p = dances ? dance!.At(steps) : (lift ?? book[Pose == "dance" ? "win" : Pose]).Copy(); float b = MathF.Sin(time * 2.6f);
        if (!dances) { p.Squat += 3 + 3 * b; p.A[0].X += 5 * b; }
        if (Pose is "win" or "clap") p.Squat += 4 * MathF.Abs(b);
        if (lift != null) { p.Y += 0.12f * MathF.Abs(MathF.Sin(time * 4)); if (cup != null) { cup.Position = new(0, baseY + 0.12f * MathF.Abs(MathF.Sin(time * 4)), 0.1f); cup.RotationDegrees = new(0, 9 * MathF.Sin(time * 1.7f), 4 * MathF.Sin(time * 2.3f)); } }
        if (Id == "bonk" && !dances && lift == null) { p.A[0].Y += 14; p.A[10].X -= Pose == "win" ? 16 : 4; }      // held out a little, where it can be seen
        bool wind = show < 14, hit = show is >= 14 and < 40;
        if (show < 999)
        {
            var m = book.Move("smash_side"); if (m != null && (wind || hit)) { p = (wind ? m.Windup : m.Strike).Copy(); p.X = 0; }
            float back = Math.Clamp((show - 8) / 16f, 0, 1); back = 1 + 2.2f * MathF.Pow(back - 1, 3) + 1.2f * MathF.Pow(back - 1, 2); Frame(show < 8 ? 0.02f * show : back); float turn = Math.Clamp((show - 6) / 22f, 0, 1); rig.Turn.RotationDegrees = new(0, -52 - 360 * (1 - MathF.Pow(1 - turn, 3)), 0); if (++show > 70) { show = 999; Frame(1); rig.Turn.RotationDegrees = new(0, -52, 0); }
        }
        cur = dances && steps > 0.3f ? p : StanleyCup.Pose.Lerp(cur, p, hit ? 0.5f : 0.2f);
        rig.Show(cur, true);
        if (dances) { rig.Turn.RotationDegrees = new(0, -78 + cur.Spin, 0); rig.Tip(cur.Flip, tall / 2 / rig.Size); }
        foreach (var x in rig.Extras) x(new(time, dt, default, true, hit || hero, wind, wind || hit || hero ? "smash_side" : "", Core.State.Idle));
    }
}

/// Still pictures of every fighter and stage, made once and kept.
public sealed partial class Portraits : Node
{
    public Main Game = null!;
    readonly Dictionary<string, Texture2D?> done = [];
    readonly List<(string key, SubViewport view, int wait)> busy = [];

    /// Faces drawn when the game was built (scripts/faces.ps1), so that Champion Selection opens at once. A face that is missing is drawn on the spot.
    /// The stages' pictures are kept the same way.
    public static string Kept(string id) => $"res://faces/{(StageView.Studio ? "new" : "old")}/{id}.png";
    /// Draws every face again instead of using the kept ones.
    public bool Fresh;

    public Texture2D? Face(string id, int skin)
    {
        string key = $"{id}/{skin}";
        if (done.TryGetValue(key, out var t)) return t;
        if (skin == 0 && !Fresh && ResourceLoader.Exists(Kept(id))) return done[key] = GD.Load<Texture2D>(Kept(id));
        done[key] = null;
        var s = new Stand(new(256, 256)); AddChild(s);
        s.Put(Game, id, skin); s.Face(Game); for (int i = 0; i < 30; i++) s.Draw(0.02f);
        s.RenderTargetUpdateMode = SubViewport.UpdateMode.Always; busy.Add((key, s, 3));
        return null;
    }

    public Texture2D? Stage(string id, int fighters)
    {
        var def = Game.Data.StageFor(id, fighters); string key = def.Right > 10 ? id + "_big" : id;
        if (done.TryGetValue(key, out var t)) return t;
        if (!Fresh && ResourceLoader.Exists(Kept("stage_" + key))) return done[key] = GD.Load<Texture2D>(Kept("stage_" + key));
        done[key] = null;
        var v = new SubViewport { Size = new(640, 360), OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa4X }; AddChild(v);
        var st = new StageView(); v.AddChild(st); st.Build(id, def);
        st.Follow(new Core.World(Game.Data.Rules, Game.Feel, def), 1);
        var c = new Camera3D { Fov = 36, Current = true }; v.AddChild(c); c.LookAtFromPosition(new(0, 2.6f, def.Right > 10 ? 33 : 25), new(0, 1.8f, 0));
        v.RenderTargetUpdateMode = SubViewport.UpdateMode.Always; busy.Add((key, v, 3));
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
