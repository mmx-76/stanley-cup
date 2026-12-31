using Godot;

namespace StanleyCup;

/// Lightning for the knockout moment: the scene behind the fighters goes dark, and forked bolts strike down through it.
public sealed partial class Fx
{
    readonly List<(MeshInstance3D node, StandardMaterial3D mat, int from, int until, Color c)> bolts = [];
    MeshInstance3D? dark; ShaderMaterial? darkMat; OmniLight3D? stormLamp; int stormAge = 999; Color stormC;
    public bool Storming => stormAge < 46;

    static readonly Color Blue = new(0.25f, 0.55f, 1), Red = new(1, 0.16f, 0.12f);

    public void EndStorm() { foreach (var b in bolts) b.node.QueueFree(); bolts.Clear(); if (dark != null) dark.Visible = false; if (stormLamp != null) stormLamp.Visible = false; stormAge = 999; }

    public void Storm(Vector3 at, bool red, float ground)
    {
        EndStorm(); stormAge = 0; stormC = red ? Red : Blue;
        if (dark == null)
        {
            darkMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/storm.gdshader"), RenderPriority = -1 };
            dark = new MeshInstance3D { Mesh = new QuadMesh { Size = new(90, 60) }, MaterialOverride = darkMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(dark);
            stormLamp = new OmniLight3D { OmniRange = 12, ShadowEnabled = false }; AddChild(stormLamp);
        }
        dark.Position = new(at.X, at.Y, -1.35f); dark.Visible = true; darkMat!.SetShaderParameter("colour", stormC); darkMat.SetShaderParameter("strength", 0f);
        stormLamp!.Position = new(at.X, at.Y + 1.5f, -1f); stormLamp.LightColor = stormC; stormLamp.LightEnergy = 0; stormLamp.Visible = true;
        float low = MathF.Max(ground, at.Y - 2.6f);
        Strike(new(at.X + R(-0.4f, 0.4f), low, -1.15f), at.Y + 6.5f, 0.17f, 0, 40);
        Strike(new(at.X - R(2.2f, 3), low, -1.25f), at.Y + 6, 0.10f, 5, 26);
        Strike(new(at.X + R(2.2f, 3), low, -1.25f), at.Y + 6, 0.10f, 10, 34);
        TickStorm();
    }

    /// A small burst of light where it landed, for a fight with others still in it.
    public void Glint(Vector3 at, bool red)
    {
        var c = red ? Red : Blue; at.Z = 0.4f;
        Add(at, default, Vector3.One * 0.8f, 9, new(1, 1, 1, 0.8f), 0.8f);
        for (int i = 0; i < 12; i++) { float a = i * MathF.Tau / 12 + R(-0.15f, 0.15f); var d = new Vector3(MathF.Cos(a), MathF.Sin(a), 0); Add(at + d * 0.4f, d * R(7, 13), new(R(0.35f, 0.7f), 0.05f, 0.05f), R(9, 15), c.Lightened(R(0, 0.5f)), 0, 0.86f, new(0, 0, Mathf.RadToDeg(a))); }
    }

    void Strike(Vector3 foot, float top, float thick, int from, int until)
    {
        var path = Jag(foot + new Vector3(R(-1.6f, 1.6f), top - foot.Y, 0), foot, 11, 0.42f);
        Bolt(path, thick, from, until);
        // Forks leave the main bolt and thin out to nothing
        for (int n = 0; n < 4; n++)
        {
            var start = path[2 + rng.Next(7)]; float side = n % 2 == 0 ? 1 : -1;
            Bolt(Jag(start, start + new Vector3(side * R(0.8f, 1.9f), -R(0.9f, 2), 0), 6, 0.2f), thick * 0.45f, from + 1, until - 6);
        }
    }

    List<Vector3> Jag(Vector3 a, Vector3 b, int n, float wild)
    {
        var l = new List<Vector3>(); for (int i = 0; i <= n; i++) l.Add(a.Lerp(b, i / (float)n) + (i == 0 || i == n ? default : new Vector3(R(-wild, wild), R(-wild, wild) * 0.4f, 0))); return l;
    }

    void Bolt(List<Vector3> path, float thick, int from, int until)
    {
        for (int layer = 0; layer < 3; layer++)
        {
            float w = thick * (layer == 0 ? 3.4f : layer == 1 ? 1.3f : 0.5f); var c = layer == 0 ? stormC with { A = 0.22f } : layer == 1 ? stormC.Lightened(0.25f) with { A = 0.9f } : new Color(1, 1, 1, 1);
            var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.TriangleStrip);
            for (int i = 0; i < path.Count; i++)
            {
                var d = (path[Math.Min(i + 1, path.Count - 1)] - path[Math.Max(i - 1, 0)]).Normalized(); var side = new Vector3(-d.Y, d.X, 0) * w * (1 - 0.75f * i / (path.Count - 1f)); var z = new Vector3(0, 0, layer * 0.02f);
                st.AddVertex(path[i] - side + z); st.AddVertex(path[i] + side + z);
            }
            var m = Mats.Flat(c); m.CullMode = BaseMaterial3D.CullModeEnum.Disabled; m.RenderPriority = layer; if (layer == 0) m.BlendMode = BaseMaterial3D.BlendModeEnum.Add;
            var node = new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }; AddChild(node); bolts.Add((node, m, from, until, c));
        }
    }

    /// Once a tick, slowed down or not, so it keeps its own time.
    public void TickStorm()
    {
        if (stormAge >= 46) return;
        int t = stormAge++;
        if (t == 45) { EndStorm(); return; }
        // One quick rise and a slow fall: no strobing
        float k = MathF.Min(1, (t + 1) / 4f) * Math.Clamp((44 - t) / 14f, 0, 1);
        darkMat!.SetShaderParameter("strength", k); stormLamp!.LightEnergy = 5 * k;
        foreach (var (node, mat, from, until, c) in bolts)
        {
            node.Visible = t >= from && t < until; if (!node.Visible) continue;
            mat.AlbedoColor = c with { A = c.A * Math.Clamp((until - t) / 12f, 0, 1) };
        }
    }
}
