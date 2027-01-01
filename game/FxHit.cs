using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// The flash where a hit lands. A jab gives a small quick sparkle, a smash a big one with flame behind it.
public sealed partial class Fx
{
    sealed class Flash { public MeshInstance3D Node = null!; public int Age, Life; public float Seed, Hard, Way, Size; }
    readonly List<Flash> flashes = []; readonly Stack<Flash> spent = []; ShaderMaterial? starry; static readonly StringName Rim = "glow";
    public int Flashes => flashes.Count; public float FlashSize => flashes.Count > 0 ? flashes[^1].Size : 0; public Vector3 FlashAt => flashes.Count > 0 ? flashes[^1].Node.Position : default;

    void HitFlash(World w, GameEvent e)
    {
        float hard = Math.Clamp((e.Value - 1.5f) / 17, 0, 1), size = 0.50f + 0.95f * hard; var at = new Vector3(e.Pos.X, e.Pos.Y, 0.46f);
        // Quick hits in the same place take over the last flash instead of piling up
        var near = flashes.Find(f => f.Node.Position.DistanceTo(at) < 0.7f && f.Age < 7); if (near != null && near.Size > size * 1.2f) return; if (near != null) Drop(near); if (flashes.Count >= 6) Drop(flashes[0]);
        if (!spent.TryPop(out var made)) { starry ??= new() { Shader = GD.Load<Shader>("res://shaders/hitstar.gdshader"), RenderPriority = 3 }; made = new() { Node = new MeshInstance3D { Mesh = Sheet, MaterialOverride = starry, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off } }; AddChild(made.Node); }
        var to = e.Fighter >= 0 && e.Fighter < w.Fighters.Count ? w.Fighters[e.Fighter] : null; float side = e.Other >= 0 && e.Other < w.Fighters.Count && to != null ? MathF.Sign(to.Pos.X - w.Fighters[e.Other].Pos.X) : 1;
        made.Age = 0; made.Life = 11 + (int)(8 * hard); made.Seed = R(0, 1); made.Hard = hard; made.Way = side < 0 ? MathF.PI : 0; made.Size = size; made.Node.Position = at; made.Node.Scale = Vector3.One * size; made.Node.Visible = true; flashes.Add(made); Lit(made);
        int n = 2 + (int)(7 * hard); for (int i = 0; i < n; i++) { float a = (side < 0 ? MathF.PI : 0) + R(-1.1f, 1.1f); var d = new Vector3(MathF.Cos(a), MathF.Sin(a) + 0.15f, 0); Add(at + d * size * 0.4f, d * R(6, 9 + 9 * hard), new(R(0.10f, 0.16f) + 0.14f * hard, 0.022f + 0.016f * hard, 0.02f), R(8, 14), i % 2 == 0 ? new(1, 0.88f, 0.35f) : new(1, 0.45f, 0.18f), 0, 0.87f, new(0, 0, Mathf.RadToDeg(MathF.Atan2(d.Y, d.X)))); }
    }
    static void Lit(Flash f) => f.Node.SetInstanceShaderParameter(Stage, new Vector4(f.Age / (float)f.Life, f.Seed, f.Hard, f.Way));
    void Drop(Flash f) { f.Node.Visible = false; flashes.Remove(f); spent.Push(f); }
    void TickFlashes() { for (int i = flashes.Count - 1; i >= 0; i--) { var f = flashes[i]; if (++f.Age >= f.Life) Drop(f); else Lit(f); } }
}
