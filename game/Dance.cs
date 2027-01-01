using System.Text.Json;
using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// One fighter's winning dance, read from data/dances.json.
public sealed class Dance
{
    public const float Beat = 0.5f;      // seconds: the results tune plays at 120 beats a minute
    public string Name = "";
    string hold = ""; float holdFrom, holdTo;
    /// What is in the right hand at this moment of the dance: "hold": ["sax", 4, 8] is a saxophone from beat 4 to beat 8.
    public string Holds(float time) { float t = time / Beat % beats; return film == null && t >= holdFrom && t < holdTo ? hold : ""; }
    float beats = 8, snap = 1, bob; readonly List<(float at, Pose p)> keys = [];

    // Recorded from a real person: every frame, as the angles of the 12 joints and the hips, then the height of the hips, and how far they are to the side and in front
    float[][]? film; float seconds; readonly float wide;
    /// Goes round and round, or is done once.
    public bool Loops = true;
    public float Seconds => film != null ? seconds : beats * Beat;

    /// Each fighter's winning dance and four emotes, from data/emotes.json.
    public sealed record Set(Dance Win, Dance[] Emotes);
    public static Dictionary<string, Set> ReadSets(string dir, Dictionary<string, Dance> own)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "emotes.json")), new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }); var films = new Dictionary<string, JsonDocument>();
        return doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p =>
        {
            float wide = p.Value.TryGetProperty("wide", out var w) ? w.GetSingle() : 0;
            Dance One(string id) { if (id == "own") return own[p.Name]; if (!films.TryGetValue(id, out var f)) films[id] = f = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "moves", id + ".json"))); return new Dance(f.RootElement, wide); }
            var four = p.Value.GetProperty("emotes").EnumerateArray().Select(e => One(e.GetString()!)).ToArray(); if (four.Length != 4) throw new InvalidDataException($"emotes.json: {p.Name} needs four emotes"); return new Set(One(p.Value.GetProperty("dance").GetString()!), four);
        });
    }

    Dance(JsonElement e, float wide)
    {
        Name = e.GetProperty("name").GetString()!; seconds = e.GetProperty("seconds").GetSingle(); Loops = e.GetProperty("loop").GetBoolean(); face = e.GetProperty("face").GetString()!; this.wide = wide;
        film = e.GetProperty("frames").EnumerateArray().Select(f => f.EnumerateArray().Select(x => x.GetInt32() / 10f).ToArray()).ToArray();
    }
    readonly string face = "";

    Pose Film(float t)
    {
        int n = film!.Length; float at = Loops ? t / seconds % 1 * n : Math.Clamp(t / seconds, 0, 1) * (n - 1); int i = (int)at % n; float k = at - (int)at; float[] a = film[i], b = film[Loops ? (i + 1) % n : Math.Min(i + 1, n - 1)];
        // Turning past the join of a loop goes the short way round
        float V(int q) { float d = b[q] - a[q]; if (q < 39) d -= 360 * MathF.Round(d / 360); return a[q] + d * k; }
        var p = new Pose { Planted = true, Face = face, Lift = V(39) / 100, Z = V(40) / 100, X = V(41) / 100, Hip = new(V(36), V(37), V(38)) }; for (int j = 0; j < 12; j++) if (j < 10) p.A[j] = new(V(j * 3), V(j * 3 + 1), V(j * 3 + 2));
        foreach (int j in new[] { 0, 2 }) { float down = MathF.Max(0, MathF.Cos(Mathf.DegToRad(p.A[j].X)) * MathF.Cos(Mathf.DegToRad(p.A[j].Y))); p.A[j].Y += (j == 0 ? wide : -wide) * down; }
        return p;
    }

    public static Dictionary<string, Dance> Read(string dir)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "dances.json")), new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        return doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => new Dance(p.Value));
    }

    Dance(JsonElement e)
    {
        Name = e.GetProperty("name").GetString()!; beats = e.GetProperty("beats").GetSingle(); snap = e.GetProperty("snap").GetSingle(); bob = e.GetProperty("bob").GetSingle(); string mirror = e.GetProperty("mirror").GetString()!;
        if (e.TryGetProperty("hold", out var h)) { hold = h[0].GetString()!; holdFrom = h[1].GetSingle(); holdTo = h[2].GetSingle(); }
        var from = PoseBook.Read(e.GetProperty("base"), new Pose { Planted = true });
        foreach (var k in e.GetProperty("keys").EnumerateArray()) keys.Add((k[0].GetSingle(), PoseBook.Read(k[1], from)));
        if (mirror != "none") foreach (var (at, p) in keys.ToArray()) keys.Add((at + beats / 2, Flipped(p, mirror == "all")));
        if (keys[0].at != 0 || keys[^1].at >= beats || keys.Zip(keys.Skip(1)).Any(x => x.Second.at <= x.First.at)) throw new InvalidDataException($"Dance '{Name}': the keys must start at 0, go up, and end before {beats}");
    }

    public static Pose Flipped(Pose p, bool arms)
    {
        var q = p.Copy(); static Vector3 M(Vector3 v) => new(v.X, -v.Y, -v.Z);
        foreach (var (a, b) in new[] { (0, 2), (1, 3), (4, 6), (5, 7), (10, 11) }) { if (!arms && a is 0 or 1 or 10 && !arms) continue; q.A[a] = M(p.A[b]); q.A[b] = M(p.A[a]); }
        q.A[8] = M(p.A[8]); q.A[9] = M(p.A[9]); q.Hip = M(p.Hip); q.Z = -p.Z; q.Spin = -p.Spin; return q;
    }

    public Pose At(float seconds)
    {
        if (film != null) return Film(seconds);
        float t = seconds / Beat % beats; int i = keys.Count - 1; while (i > 0 && keys[i].at > t) i--;
        var (at, a) = keys[i]; bool last = i == keys.Count - 1; var b = last ? keys[0].p : keys[i + 1].p; float next = last ? beats : keys[i + 1].at;
        if (last && (a.Spin != 0 || a.Flip != 0)) { b = b.Copy(); b.Spin = MathF.Round(a.Spin / 360) * 360; b.Flip = MathF.Round(a.Flip / 360) * 360; }      // whole turns don't unwind
        float k = Math.Clamp((t - at) / (next - at) * snap, 0, 1); k = k * k * (3 - 2 * k); var p = Pose.Lerp(a, b, k); p.Planted = true;
        p.Squat += bob * (1 - MathF.Abs(MathF.Sin(t * MathF.PI))); return p;
    }
}
