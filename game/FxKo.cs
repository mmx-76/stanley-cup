using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// The blast when somebody leaves the picture: a beam from where they went, across the stage, with sparkles and broken pieces in their colour.
public sealed partial class Fx
{
    /// How long it lasts. It is at its brightest for the first third, and it stays behind the fighters so nobody is hidden by it.
    public const int KoLife = 58;
    static readonly Shader KoShader = GD.Load<Shader>("res://shaders/koblast.gdshader"); static readonly StringName KoTint = "tint", KoState = "state";
    static readonly QuadMesh KoSheet = new() { Size = Vector2.One }; static readonly PrismMesh KoShard = new() { Size = new(1, 1.25f, 0.28f), LeftToRight = 0.28f };
    sealed class Blast
    {
        public int Age = -1; public float Seed; public Color C; public MeshInstance3D Beam = null!, Burst = null!; public Node3D All = null!; public float Long;
        public readonly List<(MeshInstance3D node, Vector3 at, Vector3 vel, float size, int from, int life)> Stars = [];
        public readonly List<(MeshInstance3D node, Vector3 at, Vector3 vel, Vector3 turn, float size)> Bits = []; public StandardMaterial3D[] Paint = [];
    }
    readonly List<Blast> blasts = [];
    /// A KO happening now, for the tests.
    public int Blasting => blasts.Count(b => b.Age >= 0);

    public override void _Ready() { for (int i = 0; i < 2; i++) { var b = NewBlast(); b.Age = KoLife - 4; Show(b); } }     // drawn once, unseen, at the start, so the first KO is smooth

    Blast NewBlast()
    {
        var b = new Blast { All = new Node3D() }; AddChild(b.All); var m = new ShaderMaterial { Shader = KoShader, RenderPriority = -1 }; var over = new ShaderMaterial { Shader = KoShader, RenderPriority = 2 };
        MeshInstance3D Flat(Material mat) { var n = new MeshInstance3D { Mesh = KoSheet, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 4 }; b.All.AddChild(n); return n; }
        b.Beam = Flat(m); b.Burst = Flat(m); for (int i = 0; i < 16; i++) b.Stars.Add((Flat(over), default, default, 0, 0, 1));
        b.Paint = [new() { Roughness = 0.45f, EmissionEnabled = true }, new() { Roughness = 0.6f }];
        for (int i = 0; i < 22; i++) { var n = new MeshInstance3D { Mesh = KoShard, MaterialOverride = b.Paint[i % 2], CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; b.All.AddChild(n); b.Bits.Add((n, default, default, default, 0)); }
        blasts.Add(b); return b;
    }

    void KoBlast(System.Numerics.Vector2 p, StageDef s, Color colour)
    {
        // It points back in from whichever edge they crossed, leaning towards the middle of the stage
        var inward = p.Y <= s.BlastBottom ? Vector3.Up : p.Y >= s.BlastTop ? Vector3.Down : p.X < 0 ? Vector3.Right : Vector3.Left;
        var edge = new Vector3(Math.Clamp(p.X, s.BlastLeft, s.BlastRight), Math.Clamp(p.Y, s.BlastBottom, s.BlastTop), 0); var middle = new Vector3((s.Left + s.Right) / 2, s.Top + 2.5f, 0);
        var dir = inward.Lerp((middle - edge).Normalized(), 0.55f).Normalized(); var side = new Vector3(-dir.Y, dir.X, 0); bool tall = inward.X == 0;
        var b = blasts.FirstOrDefault(x => x.Age < 0) ?? blasts.FirstOrDefault(x => x.Age > KoLife / 2) ?? NewBlast();
        b.Age = 0; b.Seed = R(0, 1); b.C = colour; b.Long = tall ? (s.BlastTop - s.BlastBottom) * 1.15f : (s.BlastRight - s.BlastLeft) * 0.86f; float wide = tall ? 6.2f : 7.4f;
        b.All.Visible = true; var back = edge - dir * 3; float turn = MathF.Atan2(dir.Y, dir.X) - MathF.PI / 2;
        b.Beam.Position = (back + dir * b.Long / 2) with { Z = -1.1f }; b.Beam.Rotation = new(0, 0, turn); b.Beam.Scale = new(wide, b.Long, 1);
        b.Burst.Position = edge with { Z = -1.0f }; b.Burst.Scale = new(13, 13, 1);
        for (int i = 0; i < b.Stars.Count; i++)
        {
            float a = R(0.05f, 0.85f); var at = edge + dir * a * b.Long * 0.85f + side * R(-0.62f, 0.62f) * wide;
            b.Stars[i] = (b.Stars[i].node, at with { Z = R(0.4f, 1.2f) }, dir * R(0.5f, 3) + side * R(-1, 1), i < 4 ? R(1.8f, 2.7f) : R(0.5f, 1.3f), (int)(a * 12 + R(0, 9)), (int)R(18, 34));
        }
        for (int i = 0; i < b.Bits.Count; i++)
            b.Bits[i] = (b.Bits[i].node, edge + side * R(-2, 2) + dir * R(-1, 2), dir * R(9, 34) + side * R(-9, 9) + new Vector3(0, R(0, 5), R(-2, 5)), new(R(-9, 9), R(-9, 9), R(-9, 9)), R(0.14f, 0.46f));
        b.Paint[0].AlbedoColor = colour; b.Paint[0].Emission = colour; b.Paint[0].EmissionEnergyMultiplier = 0.5f; b.Paint[1].AlbedoColor = colour.Darkened(0.55f);
        for (int i = 0; i < 9; i++) Add(edge + side * R(-1.5f, 1.5f), dir * R(6, 30) + side * R(-5, 5), Vector3.One * R(0.3f, 0.7f), R(26, 44), colour.Lerp(Colors.White, R(0.5f, 0.9f)) with { A = 0.55f }, 0, 0.92f);
        Show(b);
    }

    void TickBlasts() { foreach (var b in blasts) if (b.Age >= 0) { if (++b.Age >= KoLife) { b.Age = -1; b.All.Visible = false; } else Show(b); } }

    static void Show(Blast b)
    {
        float t = b.Age / (float)KoLife, s = b.Age / 60f;
        b.Beam.SetInstanceShaderParameter(KoTint, b.C); b.Beam.SetInstanceShaderParameter(KoState, new Vector4(t, b.Seed, 0, 0));
        b.Burst.SetInstanceShaderParameter(KoTint, b.C); b.Burst.SetInstanceShaderParameter(KoState, new Vector4(t, b.Seed, 1, 0));
        foreach (var (node, at, vel, size, from, life) in b.Stars)
        {
            float k = (b.Age - from) / (float)life; node.Visible = k is > 0 and < 1; if (!node.Visible) continue;
            float big = size * MathF.Sin(MathF.PI * MathF.Pow(k, 0.6f)) * (0.85f + 0.15f * MathF.Sin(b.Age * 1.9f + from)); node.Position = at + vel * s; node.Scale = new(big, big * 1.25f, 1);
            node.SetInstanceShaderParameter(KoTint, b.C with { A = 1 }); node.SetInstanceShaderParameter(KoState, new Vector4(k, 0, 2, 0));
        }
        float slow = (1 - MathF.Exp(-2.2f * s)) / 2.2f;      // they start fast and the air slows them, then they fall
        foreach (var (node, at, vel, turn, size) in b.Bits) { node.Position = at + vel * slow + new Vector3(0, -9 * s * s, 0); node.Rotation = turn * s; node.Scale = Vector3.One * MathF.Max(0.001f, size * (1 - MathF.Pow(t, 4))); }
    }
}
