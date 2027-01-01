using Godot;

namespace StanleyCup;

public sealed partial class Rig
{
    /// How each surface of a sculpted fighter answers the light: texture, tiles per metre, dents, contrast, shine, metal.
    static readonly Dictionary<string, (string tex, float size, float dents, float contrast, float shine, float metal)> Surfaces = new()
    {
        ["skin"] = ("skin", 3.0f, 0.28f, 0.45f, -0.10f, 0), ["cotton"] = ("cotton", 5, 0.50f, 0.55f, -0.12f, 0), ["flannel"] = ("cotton", 4, 0.45f, 0.45f, -0.05f, 0), ["felt"] = ("cotton", 4, 0.45f, 0.45f, -0.05f, 0), ["waxed"] = ("waxed", 2.4f, 0.45f, 0.75f, 0.10f, 0), ["twill"] = ("twill", 4.5f, 0.60f, 0.70f, -0.12f, 0),
        ["leather"] = ("leather", 3.4f, 0.40f, 0.65f, 0.14f, 0), ["steel"] = ("steel", 2.5f, 0.10f, 0.5f, 0.02f, 0.85f), ["wood"] = ("wood", 3, 0.5f, 0.8f, 0.25f, 0), ["hair"] = ("hair", 2.2f, 0.45f, 0.60f, -0.12f, 0), ["eye"] = ("skin", 2, 0, 0, 0.35f, 0), ["glass"] = ("skin", 2, 0, 0.1f, 0.42f, 0), ["nylon"] = ("waxed", 3.2f, 0.18f, 0.25f, 0.06f, 0), ["screen"] = ("skin", 2, 0, 0, 0.2f, 0),
    };

    /// Joints of its own that a fighter's model hangs pieces on, such as a belly that wobbles.
    public readonly Dictionary<string, Node3D> Parts = [];

    /// A human face that moves: the pieces of it that carry the looks made in art/human.py, and how much of each look shows now.
    public readonly List<MeshInstance3D> Faces = []; static readonly string[] Looks = ["blink", "shout", "hurt", "strain", "worn"]; readonly float[] shown = new float[5];

    /// For looking at one look up close in the self-tests.
    public string? Only;

    void Express(string face, bool blink, bool yell, bool worn)
    {
        string now = Only != null ? Only : face is "hurt" or "dizzy" ? "hurt" : yell || face == "shout" ? "shout" : blink || face == "sleep" ? "blink" : face == "effort" ? "strain" : worn && face == "" ? "worn" : "";
        for (int i = 0; i < Looks.Length; i++)
        {
            float to = Looks[i] == now ? 1 : 0; if (MathF.Abs(shown[i] - to) < 0.004f) { if (shown[i] == to) continue; shown[i] = to; } else shown[i] = Mathf.Lerp(shown[i], to, 0.45f);
            foreach (var f in Faces) { int at = f.FindBlendShapeByName(Looks[i]); if (at >= 0) f.SetBlendShapeValue(at, shown[i]); }
        }
    }

    /// A whole fighter from art/bodies.py. Each piece is named joint__surface__flags__number.
    public void Painted(string id, float headSize, float mouthY, float mouthW, Color edge, float thick = 1)
    {
        var scene = Packed($"res://models/{id}_body.glb").Instantiate(); Brows = new Node3D[2]; BrowRest = 0; Head.Scale = Vector3.One * headSize; var kept = new Dictionary<string, ShaderMaterial>();
        ShaderMaterial Mat(string surface, string flag, bool line, bool limb)
        {
            string key = $"{surface}{flag.Contains('s')}{flag.Contains('c')}{line}{flag.Contains('p') && limb}{flag.Contains('p')}"; if (kept.TryGetValue(key, out var m)) return m; var s = Surfaces[surface];
            m = Real.Make(s.tex, Colors.White, s.size, s.dents, new Color(0.5f, 0.48f, 0.52f), s.contrast, s.shine, s.metal).With("edge", edge with { A = surface == "eye" ? 0 : surface == "felt" ? 0.2f : 0.55f }).With("edge_cool", new Color(0.55f, 0.74f, 1, surface == "eye" ? 0 : surface == "felt" ? 0.15f : 0.45f)); if (surface == "skin") m.With("under", 0f); if (surface == "screen") m.With("glow", 1.3f); if (flag.Contains('p')) m.With("flannel", new Vector2(limb ? 5 : 11, 9.5f)); if (flag.Contains('c')) m.Check("6d7fa8", 15, 0.55f); if (flag.Contains('s') && Skin > 0) m.With("hue", Skin * 1.7f);
            Mats.Add(m);      // no ink line: these are meant to look solid, not drawn
            return kept[key] = m;
        }
        foreach (var piece in scene.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
        {
            string[] n = ((string)piece.Name).Split("__"); int side = n[0].EndsWith("_l") ? 1 : 0; string flag = n[2].Length > 3 ? n[2].TrimEnd('o') : n[2]; bool word = flag is "mouth" or "lids" or "shut" or "brow_r" or "brow_l";
            Node3D to = Parts.TryGetValue(n[0], out var own) ? own : n[0] switch { "chest" => Chest, "hips" => Hips, "head" => flag switch { "mouth" => MouthShut, "lids" => Eyes, "shut" => Shut, _ => Head }, "arm_r" or "arm_l" => J[side * 2], "fore_r" or "fore_l" => J[side * 2 + 1], "leg_r" or "leg_l" => J[4 + side * 2], "shin_r" or "shin_l" => J[5 + side * 2], _ => J[10 + side] };
            if (piece.Mesh is ArrayMesh { } shaped && shaped.GetBlendShapeCount() > 0) Faces.Add(piece); piece.GetParent().RemoveChild(piece); piece.Owner = null; to.AddChild(piece); piece.MaterialOverride = Mat(n[1], word ? "" : flag, !word && !flag.Contains('o'), n[0].StartsWith("arm")); if (word) piece.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            if (own != null) { } else if (n[0].StartsWith("arm")) Bends(piece, side * 2, 0.085f * thick); else if (n[0].StartsWith("leg")) Bends(piece, 4 + side * 2, 0.10f * thick); if (flag == "brow_r") Brows[0] = piece; else if (flag == "brow_l") Brows[1] = piece;
        }
        scene.Free(); if (Faces.Count == 0) Lips(id + "_body", Head, mouthY, mouthW); else foreach (var n in new[] { MouthOpen, MouthShut, Eyes, Shut }) n.Visible = true;
    }
}
