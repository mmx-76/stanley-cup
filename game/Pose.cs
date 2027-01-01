using System.Text.Json;
using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Joint angles for one instant. Blending two poses gives the in-between motion.
public sealed class Pose
{
    public static readonly string[] Joints = ["aR", "fR", "aL", "fL", "tR", "sR", "tL", "sL", "ch", "hd", "kR", "kL"];
    public Vector3[] A = new Vector3[Joints.Length];
    public float Squat, Root, Spin, Flip, X, Y, Z;
    public float Front;          // 1 turns the whole body to face the camera, whichever way the fighter was facing
    public Vector3 Hip;          // turns the hips alone
    public float Lift;           // recorded movement: how high the hips are, in leg lengths, for jumps, handstands and spins on the floor
    public bool Planted;         // keeps the lowest foot on the floor, whatever the legs are doing
    public string Face = "";

    public Pose Copy() { var p = (Pose)MemberwiseClone(); p.A = (Vector3[])A.Clone(); return p; }

    public static Pose Lerp(Pose a, Pose b, float t)
    {
        t = Math.Clamp(t, 0, 1);
        var p = new Pose { Face = t < 0.5f ? a.Face : b.Face, Squat = Mathf.Lerp(a.Squat, b.Squat, t), Root = Mathf.Lerp(a.Root, b.Root, t), Spin = Mathf.Lerp(a.Spin, b.Spin, t), Front = Mathf.Lerp(a.Front, b.Front, t), Flip = Mathf.Lerp(a.Flip, b.Flip, t), X = Mathf.Lerp(a.X, b.X, t), Y = Mathf.Lerp(a.Y, b.Y, t), Z = Mathf.Lerp(a.Z, b.Z, t), Hip = a.Hip.Lerp(b.Hip, t), Planted = a.Planted || b.Planted, Lift = Mathf.Lerp(a.Lift, b.Lift, t) };
        for (int i = 0; i < p.A.Length; i++) p.A[i] = a.A[i].Lerp(b.A[i], t);
        return p;
    }

    /// Goes past b, away from a. Used for follow-through.
    public static Pose Past(Pose a, Pose b, float by)
    {
        var p = b.Copy();
        for (int i = 0; i < p.A.Length; i++) p.A[i] += (b.A[i] - a.A[i]).Clamp(new Vector3(-160, -160, -160), new Vector3(160, 160, 160)) * by;
        p.Squat = Math.Clamp(p.Squat + (b.Squat - a.Squat) * by, 0, 80); p.X += (b.X - a.X) * by;
        return p;
    }

    public void Add(string joint, float z) => A[Array.IndexOf(Joints, joint)].X += z;
}

/// Every pose of one fighter: the shared ones, then Perfect Tom's, then changes from the fighter's own file.
public sealed class PoseBook
{
    public sealed record MovePoses(Pose Windup, Pose Strike, Pose Recover)
    {
        /// For moves made side-on to the camera, such as a golf swing ("sideon" in the file): the same move the other way round, for facing left.
        public MovePoses? Left { get; init; }
    }
    readonly Dictionary<string, JsonElement> raw = [];
    readonly Dictionary<string, Pose> poses = [];
    readonly Dictionary<string, MovePoses> moves = [];
    readonly Pose guard;

    public Pose this[string id] => poses[id];
    public MovePoses? Move(string id) => moves.GetValueOrDefault(id);

    public PoseBook(string dir, string fighter)
    {
        foreach (var f in new[] { "shared", "perfect_tom" }) foreach (var (k, v) in Load(Path.Combine(dir, f + ".json"))) raw[k] = v.ValueKind == JsonValueKind.String ? raw[v.GetString()!] : v;
        var own = fighter == "perfect_tom" || !File.Exists(Path.Combine(dir, fighter + ".json")) ? [] : Load(Path.Combine(dir, fighter + ".json"));
        guard = new Pose();
        guard = Read(own.TryGetValue("guard", out var g) ? g : raw["guard"], guard);
        foreach (var (k, v) in raw) if (!own.ContainsKey(k)) Store(k, v);
        foreach (var (k, v) in own) Store(k, v);
    }

    static Dictionary<string, JsonElement> Load(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path), new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        return doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.Clone());
    }

    void Store(string id, JsonElement v)
    {
        if (v.ValueKind == JsonValueKind.String) { moves[id] = Build(raw[v.GetString()!], default); return; }
        if (v.TryGetProperty("use", out var u)) moves[id] = Build(raw[u.GetString()!], v);
        else if (v.TryGetProperty("windup", out _)) moves[id] = Build(v, default);
        else poses[id] = Read(v, guard);
    }

    MovePoses Build(JsonElement from, JsonElement change)
    {
        Pose Part(string name)
        {
            var p = Read(from.GetProperty(name), guard);
            return change.ValueKind == JsonValueKind.Object && change.TryGetProperty(name, out var c) ? Read(c, p) : p;
        }
        Pose a = Part("windup"), b = Part("strike"), c = Part("recover"); bool side = change.ValueKind == JsonValueKind.Object && change.TryGetProperty("sideon", out _) || from.TryGetProperty("sideon", out _);
        return new(a, b, c) { Left = side ? new(Dance.Flipped(a, true), Dance.Flipped(b, true), Dance.Flipped(c, true)) : null };
    }

    public static Pose Read(JsonElement e, Pose from)
    {
        var p = from.Copy();
        foreach (var f in e.EnumerateObject())
        {
            switch (f.Name)
            {
                case "sq": p.Squat = f.Value.GetSingle(); break;
                case "rt": p.Root = f.Value.GetSingle(); break;
                case "flip": p.Flip = f.Value.GetSingle(); break;
                case "spin": p.Spin = f.Value.GetSingle(); break;
                case "x": p.X = f.Value.GetSingle(); break;
                case "y": p.Y = f.Value.GetSingle(); break;
                case "z": p.Z = f.Value.GetSingle(); break;
                case "front": p.Front = f.Value.GetSingle(); break;
                case "hp": p.Hip = new(f.Value[0].GetSingle(), f.Value[1].GetSingle(), f.Value[2].GetSingle()); break;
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
