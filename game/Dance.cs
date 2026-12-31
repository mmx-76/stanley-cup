using System.Text.Json;
using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// One fighter's winning dance, read from data/dances.json.
public sealed class Dance
{
    public const float Beat = 0.5f;      // seconds: the results tune plays at 120 beats a minute
    public string Name = "";
    float beats = 8, snap = 1, bob; readonly List<(float at, Pose p)> keys = [];

    public static Dictionary<string, Dance> Read(string dir)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "dances.json")), new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        return doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => new Dance(p.Value));
    }

    Dance(JsonElement e)
    {
        Name = e.GetProperty("name").GetString()!; beats = e.GetProperty("beats").GetSingle(); snap = e.GetProperty("snap").GetSingle(); bob = e.GetProperty("bob").GetSingle(); string mirror = e.GetProperty("mirror").GetString()!;
        var from = PoseBook.Read(e.GetProperty("base"), new Pose { Planted = true });
        foreach (var k in e.GetProperty("keys").EnumerateArray()) keys.Add((k[0].GetSingle(), PoseBook.Read(k[1], from)));
        if (mirror != "none") foreach (var (at, p) in keys.ToArray()) keys.Add((at + beats / 2, Flipped(p, mirror == "all")));
        if (keys[0].at != 0 || keys[^1].at >= beats || keys.Zip(keys.Skip(1)).Any(x => x.Second.at <= x.First.at)) throw new InvalidDataException($"Dance '{Name}': the keys must start at 0, go up, and end before {beats}");
    }

    static Pose Flipped(Pose p, bool arms)
    {
        var q = p.Copy(); static Vector3 M(Vector3 v) => new(v.X, -v.Y, -v.Z);
        foreach (var (a, b) in new[] { (0, 2), (1, 3), (4, 6), (5, 7), (10, 11) }) { if (!arms && a is 0 or 1 or 10 && !arms) continue; q.A[a] = M(p.A[b]); q.A[b] = M(p.A[a]); }
        q.A[8] = M(p.A[8]); q.A[9] = M(p.A[9]); q.Hip = M(p.Hip); q.Z = -p.Z; q.Spin = -p.Spin; return q;
    }

    public Pose At(float seconds)
    {
        float t = seconds / Beat % beats; int i = keys.Count - 1; while (i > 0 && keys[i].at > t) i--;
        var (at, a) = keys[i]; bool last = i == keys.Count - 1; var b = last ? keys[0].p : keys[i + 1].p; float next = last ? beats : keys[i + 1].at;
        if (last && (a.Spin != 0 || a.Flip != 0)) { b = b.Copy(); b.Spin = MathF.Round(a.Spin / 360) * 360; b.Flip = MathF.Round(a.Flip / 360) * 360; }      // whole turns don't unwind
        float k = Math.Clamp((t - at) / (next - at) * snap, 0, 1); k = k * k * (3 - 2 * k); var p = Pose.Lerp(a, b, k); p.Planted = true;
        p.Squat += bob * (1 - MathF.Abs(MathF.Sin(t * MathF.PI))); return p;
    }
}
