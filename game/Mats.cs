using Godot;

namespace StanleyCup;

/// Shared toy-style materials: stepped shading with a dark outline.
public static class Mats
{
    static readonly Shader Toon = GD.Load<Shader>("res://shaders/toon.gdshader");
    static readonly Shader Line = GD.Load<Shader>("res://shaders/outline.gdshader");
    static readonly Dictionary<float, ShaderMaterial> outlines = [];

    static ShaderMaterial Outline(float w)
    {
        if (outlines.TryGetValue(w, out var m)) return m;
        m = new ShaderMaterial { Shader = Line };
        m.SetShaderParameter("width", w);
        return outlines[w] = m;
    }

    public static ShaderMaterial Make(Color c, float outline = 0.022f, Color? second = null, float check = 0)
    {
        var m = new ShaderMaterial { Shader = Toon };
        m.SetShaderParameter("colour", c);
        m.SetShaderParameter("colour2", second ?? c);
        m.SetShaderParameter("check", check);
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

    static readonly SphereMesh ball = new() { Radius = 1, Height = 2, RadialSegments = 24, Rings = 12 };

    static readonly SphereMesh bigBall = new() { Radius = 1, Height = 2, RadialSegments = 96, Rings = 48 };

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
