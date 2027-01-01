using Godot;

namespace StanleyCup;

/// How a fighter is drawn. The numbers match "style" in shaders/toon.gdshader.
public enum Style { Plain, Comic, Anime, Console, Enamel, Lifelike, Knitted, Ink, Fur, Watercolour, Oils, Clay, Sticker, Poster, Kit, Tabloid, Armour, Graph, Brush, Noir }

/// Things made once and kept, asked for by the game and by the thread that gets the fighters ready.
public static class Shared
{
    /// Nothing is made while holding the lock: making it may have to wait for the main thread, which may be waiting here. If both make it, the first one counts.
    public static V Get<K, V>(Dictionary<K, V> kept, K key, Func<V> make) where K : notnull
    {
        lock (kept) if (kept.TryGetValue(key, out var old)) return old;
        var made = make(); lock (kept) return kept.TryGetValue(key, out var first) ? first : kept[key] = made;
    }
}

/// Shared materials: soft painted shading with a thin dark outline, and lights that don't need a lamp.
public static class Mats
{
    /// The styles, by the number the shader knows them by, with the line each is drawn with: width against the usual, colour, and how uneven it is.
    static readonly Dictionary<Style, (float width, string colour, float wobble)> inks = new()
    {
        [Style.Plain] = (0.55f, "1a121a", 0), [Style.Comic] = (1.35f, "0c0808", 0.35f), [Style.Anime] = (0.62f, "1b2350", 0), [Style.Console] = (0, "000000", 0), [Style.Enamel] = (0, "000000", 0), [Style.Lifelike] = (0, "000000", 0),
        [Style.Knitted] = (0, "000000", 0), [Style.Ink] = (1.05f, "0d0a18", 0.7f), [Style.Fur] = (0, "000000", 0), [Style.Watercolour] = (0.75f, "5a3320", 0.8f), [Style.Oils] = (0.30f, "3a2414", 0.5f), [Style.Clay] = (0, "000000", 0), [Style.Sticker] = (0.95f, "fdfdff", 0), [Style.Poster] = (0.40f, "f2dfae", 0), [Style.Kit] = (0.22f, "14141a", 0), [Style.Tabloid] = (1.0f, "1c0a22", 0.6f), [Style.Armour] = (0.45f, "1a1c12", 0), [Style.Graph] = (0.60f, "20304f", 0.5f), [Style.Brush] = (1.10f, "150b22", 0.9f), [Style.Noir] = (0.70f, "0b1a1c", 0.25f),
    };
    static readonly Shader FurLayer = GD.Load<Shader>("res://shaders/fur.gdshader");

    /// A material in a fighter's own style.
    public static ShaderMaterial Styled(Style style, Color c, float outline, Color? second, float check, float pattern = 1, float metal = 0)
    {
        var (w, ink, wobble) = inks[style]; var m = Make(c, 0, second, check, 0.05f, style == Style.Enamel ? 0.6f : 0.22f); m.SetShaderParameter("style", (int)style); m.SetShaderParameter("pattern", pattern); m.SetShaderParameter("metal", metal);
        if (outline > 0 && w > 0) { m.NextPass = Shared.Get(styledLines, (style, outline), () => { var l = new ShaderMaterial { Shader = Line }; l.SetShaderParameter("width", outline * w); l.SetShaderParameter("line", new Color(ink)); l.SetShaderParameter("wobble", wobble); return l; }); }
        return m;
    }
    static readonly Dictionary<(Style, float), ShaderMaterial> styledLines = [];

    /// Fur: a skin with layers of hair standing on it. Every layer is added to the list, so they all light up together.
    public static ShaderMaterial Fur(Color c, float length, List<ShaderMaterial> all, int layers = 14)
    {
        var skin = Styled(Style.Fur, c, 0, null, 0); all.Add(skin); var last = skin;
        for (int i = 1; i <= layers; i++) { var f = new ShaderMaterial { Shader = FurLayer }; f.SetShaderParameter("colour", c); f.SetShaderParameter("layer", i / (float)layers); f.SetShaderParameter("long", length); f.SetShaderParameter("locks", Mathf.Clamp(0.95f / length, 17, 27)); last.NextPass = f; last = f; all.Add(f); }
        return skin;
    }

    static readonly Shader Toon = GD.Load<Shader>("res://shaders/toon.gdshader");
    static readonly Shader Line = GD.Load<Shader>("res://shaders/outline.gdshader");
    static readonly Shader Sheet = new() { Code = Toon.Code.Replace("specular_disabled", "specular_disabled, cull_disabled") }, Shaft = GD.Load<Shader>("res://shaders/beam.gdshader");
    static readonly Dictionary<float, ShaderMaterial> outlines = [];

    public static ShaderMaterial Ink(float w, Color c) { var m = new ShaderMaterial { Shader = Line }; m.SetShaderParameter("width", w); m.SetShaderParameter("line", c); return m; }

    static ShaderMaterial Outline(float w)
    {
        return Shared.Get(outlines, w, () => { var m = new ShaderMaterial { Shader = Line }; m.SetShaderParameter("width", w * 0.55f); return m; });
    }

    public static ShaderMaterial Make(Color c, float outline = 0.022f, Color? second = null, float check = 0, float grain = 0.05f, float gloss = 0.22f, float fine = 7, bool bothSides = false)
    {
        var m = new ShaderMaterial { Shader = bothSides ? Sheet : Toon };
        m.SetShaderParameter("colour", c);
        m.SetShaderParameter("colour2", second ?? c);
        m.SetShaderParameter("check", check); m.SetShaderParameter("grain", grain); m.SetShaderParameter("gloss", gloss); m.SetShaderParameter("fine", fine); m.SetShaderParameter("rim", grain > 0.055f || bothSides ? 0.05f : 1);
        if (outline > 0) m.NextPass = Outline(outline);
        return m;
    }

    public static StandardMaterial3D Flat(Color c, bool front = false) => new()
    {
        AlbedoColor = c,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = c.A < 1 ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        NoDepthTest = front,
        RenderPriority = front ? 5 : 0,
    };

    /// Bright enough to glow.
    public static StandardMaterial3D Lamp(string c, float power) => new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = (new Color(c) * MathF.Pow(power, 1 / 2.2f)) with { A = 1 }, DisableFog = true };

    /// A shaft of light from one place to another.
    public static MeshInstance3D Beam(Node3D parent, string c, float strength, Vector3 from, Vector3 to, float width, float spread = 0.25f)
    {
        var m = new ShaderMaterial { Shader = Shaft }; m.SetShaderParameter("colour", new Color(c) with { A = strength }); m.SetShaderParameter("spread", spread); var d = to - from;
        var n = new MeshInstance3D { Mesh = new QuadMesh { Size = new(width, d.Length()) }, MaterialOverride = m, Position = (from + to) / 2, Rotation = new(0, 0, MathF.Atan2(d.X, -d.Y)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        parent.AddChild(n); return n;
    }

    static readonly SphereMesh ball = new() { Radius = 1, Height = 2, RadialSegments = 24, Rings = 12 };

    static readonly SphereMesh bigBall = new() { Radius = 1, Height = 2, RadialSegments = 96, Rings = 48 };

    static readonly Shader Shield = GD.Load<Shader>("res://shaders/shield.gdshader");
    /// The shield's skin, in the player's colour.
    public static ShaderMaterial Bubble(Color c) { var m = new ShaderMaterial { Shader = Shield, RenderPriority = 2 }; m.SetShaderParameter("colour", c); return m; }
    public static MeshInstance3D BigBall(Node3D parent, Material m) { var n = new MeshInstance3D { Mesh = bigBall, MaterialOverride = m }; parent.AddChild(n); return n; }

    public static MeshInstance3D Ball(Node3D parent, Material m, Vector3 pos, Vector3 radii, Vector3 rotDeg = default)
    {
        var n = new MeshInstance3D { Mesh = radii.X > 5 ? bigBall : ball, MaterialOverride = m, Position = pos, Scale = radii, RotationDegrees = rotDeg };
        parent.AddChild(n);
        return n;
    }

    public static MeshInstance3D Capsule(Node3D parent, Material m, Vector3 pos, float r, float h, Vector3 rotDeg = default, Vector3? scale = null)
    {
        var n = new MeshInstance3D { Mesh = new CapsuleMesh { Radius = r, Height = MathF.Max(h, r * 2), RadialSegments = 20, Rings = 6 }, MaterialOverride = m, Position = pos, RotationDegrees = rotDeg, Scale = scale ?? Vector3.One };
        parent.AddChild(n);
        return n;
    }

    public static MeshInstance3D Box(Node3D parent, Material m, Vector3 pos, Vector3 size, Vector3 rotDeg = default)
    {
        var n = new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = m, Position = pos, RotationDegrees = rotDeg };
        parent.AddChild(n);
        return n;
    }

    public static MeshInstance3D Cone(Node3D parent, Material m, Vector3 pos, float bottom, float top, float h, Vector3 rotDeg = default)
    {
        var n = new MeshInstance3D { Mesh = new CylinderMesh { BottomRadius = bottom, TopRadius = top, Height = h, RadialSegments = 20 }, MaterialOverride = m, Position = pos, RotationDegrees = rotDeg };
        parent.AddChild(n);
        return n;
    }

    public static MeshInstance3D Ring(Node3D parent, Material m, Vector3 pos, float r, float thick, Vector3 rotDeg = default)
    {
        var n = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = r - thick, OuterRadius = r + thick, Rings = 28, RingSegments = 8 }, MaterialOverride = m, Position = pos, RotationDegrees = rotDeg };
        parent.AddChild(n);
        return n;
    }
}
