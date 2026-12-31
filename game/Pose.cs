using System.Text.Json;
using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Joint angles for one instant. Blending two poses gives the in-between motion.
public sealed class Pose
{
    public static readonly string[] Joints = ["aR", "fR", "aL", "fL", "tR", "sR", "tL", "sL", "ch", "hd", "kR", "kL"];
    public Vector3[] A = new Vector3[Joints.Length];
    public float Squat, Root, Spin, X, Y;
    public string Face = "";

    public Pose Copy() { var p = (Pose)MemberwiseClone(); p.A = (Vector3[])A.Clone(); return p; }

    public static Pose Lerp(Pose a, Pose b, float t)
    {
        t = Math.Clamp(t, 0, 1);
        var p = new Pose { Face = t < 0.5f ? a.Face : b.Face, Squat = Mathf.Lerp(a.Squat, b.Squat, t), Root = Mathf.Lerp(a.Root, b.Root, t), Spin = Mathf.Lerp(a.Spin, b.Spin, t), X = Mathf.Lerp(a.X, b.X, t), Y = Mathf.Lerp(a.Y, b.Y, t) };
        for (int i = 0; i < p.A.Length; i++) p.A[i] = a.A[i].Lerp(b.A[i], t);
        return p;
    }

    public void Add(string joint, float z) => A[Array.IndexOf(Joints, joint)].X += z;
}

public sealed class PoseBook
{
    public sealed record MovePoses(Pose Windup, Pose Strike, Pose Recover);
    readonly Dictionary<string, Pose> poses = [];
    readonly Dictionary<string, MovePoses> moves = [];

    public Pose this[string id] => poses[id];
    public MovePoses? Move(string id) => moves.GetValueOrDefault(id);

    public PoseBook(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path), new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var guard = Read(doc.RootElement.GetProperty("guard"), new Pose());
        foreach (var p in doc.RootElement.EnumerateObject())
        {
            if (p.Value.TryGetProperty("windup", out var w))
                moves[p.Name] = new(Read(w, guard), Read(p.Value.GetProperty("strike"), guard), Read(p.Value.GetProperty("recover"), guard));
            else poses[p.Name] = Read(p.Value, guard);
        }
    }

    static Pose Read(JsonElement e, Pose from)
    {
        var p = from.Copy();
        foreach (var f in e.EnumerateObject())
        {
            switch (f.Name)
            {
                case "sq": p.Squat = f.Value.GetSingle(); break;
                case "rt": p.Root = f.Value.GetSingle(); break;
                case "spin": p.Spin = f.Value.GetSingle(); break;
                case "x": p.X = f.Value.GetSingle(); break;
                case "y": p.Y = f.Value.GetSingle(); break;
                case "face": p.Face = f.Value.GetString()!; break;
                default:
                    int i = Array.IndexOf(Pose.Joints, f.Name);
                    if (i < 0) throw new InvalidDataException($"Unknown joint '{f.Name}' in poses");
                    // Stored as lean, roll, twist
                    var v = Vector3.Zero; int k = 0;
                    foreach (var n in f.Value.EnumerateArray()) v[k++] = n.GetSingle();
                    p.A[i] = v;
                    break;
            }
        }
        return p;
    }
}
